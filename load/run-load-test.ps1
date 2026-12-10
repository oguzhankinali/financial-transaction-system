[CmdletBinding()]
param(
    [int]$Runs = 2,
    [int]$StageSeconds = 60,
    # Regular expression for the stages to run, for example "A-mixed-100|C-mixed-200". The warmup always runs.
    [string]$StagePattern = ".*",
    [string]$ResultsDirectory = (Join-Path $env:TEMP "fts-load-results")
)

# Builds a temporary "fts-load" Compose project, loads it, checks the database after every stage
# and removes the project again. The default project and the .env file are not touched.
$ErrorActionPreference = "Continue"

$project = "fts-load"
$k6Image = "grafana/k6:2.4.0"
$k6Container = "$project-k6"
$apiContainer = "$project-api-1"
$dbContainer = "$project-db-1"
$database = "financial_transaction_system"
$user = "fts_user"
$apiPort = 18083
$root = Split-Path $PSScriptRoot -Parent
$invariant = [Globalization.CultureInfo]::InvariantCulture

function New-Secret([int]$bytes) {
    $buffer = New-Object byte[] $bytes
    $generator = [Security.Cryptography.RandomNumberGenerator]::Create()
    $generator.GetBytes($buffer)
    return [Convert]::ToBase64String($buffer)
}

function Assert-Success([string]$step) {
    if ($LASTEXITCODE -ne 0) { throw "$step failed with exit code $LASTEXITCODE" }
}

function Invoke-Sql([string[]]$arguments) {
    $output = docker exec $dbContainer psql -U $user -d $database -At -v ON_ERROR_STOP=1 @arguments
    Assert-Success "psql"
    return $output
}

function Wait-Api {
    for ($attempt = 0; $attempt -lt 120; $attempt++) {
        try { Invoke-WebRequest -UseBasicParsing "http://127.0.0.1:$apiPort/api/customers" | Out-Null; return }
        catch {
            if ($_.Exception.Response) { return }
            Start-Sleep -Milliseconds 500
        }
    }
    throw "The API did not start"
}

# True when an administrator can still open a connection of their own.
function Test-AdminConnection {
    "SELECT 1" | docker exec -i $dbContainer psql -U $user -d $database -At 2>$null | Out-Null
    return $LASTEXITCODE -eq 0
}

function Get-Snapshot {
    '(SELECT max("Id") FROM "Transactions")', '(SELECT SUM("Balance") FROM "Accounts")' | ForEach-Object {
        $value = "SELECT $_" | docker exec -i $dbContainer psql -U $user -d $database -At
        Assert-Success "snapshot"
        $value
    }
}

function Get-Usage([string[]]$lines, [string]$name) {
    $samples = @($lines | Where-Object { $_.StartsWith("$name|") } | ForEach-Object {
        $parts = $_.Split("|")
        $memory = ($parts[2] -split " / ")[0]
        $number = [double]::Parse(($memory -replace "[A-Za-z]", ""), $invariant)
        if ($memory.EndsWith("GiB")) { $number *= 1024 }
        if ($memory.EndsWith("KiB")) { $number /= 1024 }
        [pscustomobject]@{ Cpu = [double]::Parse($parts[1].TrimEnd("%"), $invariant); Memory = $number }
    })
    if (-not $samples) { return $null }
    $cpu = $samples | Measure-Object Cpu -Average -Maximum
    [pscustomobject]@{
        cpuAverage = [math]::Round($cpu.Average)
        cpuMax = [math]::Round($cpu.Maximum)
        memoryMaxMb = [math]::Round(($samples | Measure-Object Memory -Maximum).Maximum)
    }
}

function Get-Metric($metrics, [string]$name, [string]$value) {
    if (-not $metrics.$name) { return 0 }
    return $metrics.$name.values.$value
}

function Invoke-Stage([string]$run, [string]$name, [string]$scenario, [int]$users, [int]$seconds, [string]$token) {
    if ($name -ne "warmup" -and $name -notmatch $StagePattern) { return }

    $before = @(Get-Snapshot)
    $since = (Get-Date).ToUniversalTime().ToString("o")

    if ($scenario -eq "locked") {
        # Another session holds the hot account row for 5 seconds out of every 6.
        $holder = 'BEGIN; SELECT 1 FROM "Accounts" WHERE "Id" = 2 FOR UPDATE; SELECT pg_sleep(5); COMMIT; SELECT pg_sleep(1);'
        $cycles = [math]::Floor($seconds / 6)
        [IO.File]::WriteAllText($holderFile, ("$holder`n" * $cycles))
        docker cp $holderFile "${dbContainer}:/tmp/hold-lock.sql" 2>$null | Out-Null
        docker exec -d $dbContainer psql -U $user -d $database -q -o /dev/null -f /tmp/hold-lock.sql
        Assert-Success "lock holder"
    }

    docker run -d --name $k6Container --network "${project}_default" -v "${PSScriptRoot}:/scripts:ro" `
        -e K6_NO_USAGE_REPORT=true -e "TOKEN=$token" -e "SCENARIO=$scenario" -e "VUS=$users" `
        -e "DURATION=${seconds}s" -e "KEY_PREFIX=$run-$name" $k6Image run --quiet /scripts/load-test.js | Out-Null
    Assert-Success "k6 start"

    $usage = @()
    $connections = 0
    $adminAccepted = 0
    $adminRefused = 0
    while ((docker inspect -f "{{.State.Running}}" $k6Container) -eq "true") {
        $usage += docker stats --no-stream --format "{{.Name}}|{{.CPUPerc}}|{{.MemUsage}}" $apiContainer $dbContainer $k6Container 2>$null
        # Counts server processes instead of querying, so that monitoring never takes a connection from the API.
        $count = docker exec $dbContainer sh -c 'grep -l ''postgres: [f]ts_user'' /proc/[0-9]*/cmdline 2>/dev/null | wc -l'
        $connections = [math]::Max($connections, [int]$count)
        if (Test-AdminConnection) { $adminAccepted++ } else { $adminRefused++ }
    }
    $exitCode = docker wait $k6Container
    $output = docker logs $k6Container 2>$null
    docker rm $k6Container | Out-Null
    $summary = $output | Where-Object { $_.StartsWith("SUMMARY ") } | Select-Object -Last 1
    if ($exitCode -ne "0" -or -not $summary) { throw "k6 failed in stage $name (exit $exitCode)" }
    $metrics = $summary.Substring(8) | ConvertFrom-Json

    # The pause lets requests that are still running finish.
    Start-Sleep -Seconds 5
    $adminAfterLoad = Test-AdminConnection
    # Every stage starts with a fresh API process and an empty connection pool.
    docker restart $apiContainer | Out-Null
    Assert-Success "API restart"
    Wait-Api
    $check = (Invoke-Sql @("-v", "since=$($before[0])", "-v", "start=$($before[1])", "-f", "/tmp/verify.sql")).Split("|")

    $apiLog = @(docker logs --since $since $apiContainer 2>$null)
    $errors = @($apiLog | Where-Object { $_ -match '"LogLevel":"(Error|Critical)"' })
    if ($errors) { $errors | Set-Content (Join-Path $ResultsDirectory "$run-$name-api-errors.log") -Encoding UTF8 }

    $statuses = [ordered]@{}
    foreach ($status in "200", "201", "409", "422", "500", "other") {
        $statuses[$status] = Get-Metric $metrics "status_$status" "count"
    }
    $total = ($statuses.Values | Measure-Object -Sum).Sum

    $result = [ordered]@{
        run = $run
        stage = $name
        users = $users
        seconds = $seconds
        requests = $total
        requestsPerSecond = [math]::Round((Get-Metric $metrics "http_reqs" "rate"), 1)
        statuses = $statuses
        read = $metrics.read_ms.values
        write = $metrics.write_ms.values
        new201 = Get-Metric $metrics "new_201" "count"
        new422 = Get-Metric $metrics "new_422" "count"
        replayOk = Get-Metric $metrics "replay_ok" "count"
        replayMismatch = Get-Metric $metrics "replay_mismatch" "count"
        retriedAfter409 = Get-Metric $metrics "retried_after_409" "count"
        ledgerMismatches = [long]$check[0]
        moneyDifference = [decimal]::Parse($check[1], $invariant)
        negativeBalances = [long]$check[2]
        newSucceeded = [long]$check[3]
        newFailed = [long]$check[4]
        deadlocks = [long]$check[5]
        maxConnections = $connections
        adminAccepted = $adminAccepted
        adminRefused = $adminRefused
        adminAfterLoad = $adminAfterLoad
        apiErrorLogs = $errors.Count
        api = Get-Usage $usage $apiContainer
        db = Get-Usage $usage $dbContainer
        k6 = Get-Usage $usage $k6Container
    }
    $result.consistent = $result.ledgerMismatches -eq 0 -and $result.moneyDifference -eq 0 -and
        $result.negativeBalances -eq 0 -and $result.newSucceeded -eq $result.new201 -and
        $result.newFailed -eq $result.new422 -and $result.replayMismatch -eq 0

    $object = [pscustomobject]$result
    $object | ConvertTo-Json -Depth 5 -Compress | Add-Content (Join-Path $ResultsDirectory "results.jsonl") -Encoding UTF8
    Write-Host ("{0} {1}: {2} req/s, 500={3}, other={4}, 409={5}, consistent={6}" -f
        $run, $name, $result.requestsPerSecond, $statuses["500"], $statuses["other"], $statuses["409"], $result.consistent)
}

$existing = docker ps -a --filter "label=com.docker.compose.project=$project" --format "{{.Names}}"
$volume = docker volume ls --filter "name=${project}_" --format "{{.Name}}"
if ($existing -or $volume) { throw "A '$project' project already exists. Remove it first: docker compose -p $project down -v" }

New-Item -ItemType Directory -Force $ResultsDirectory | Out-Null
$envFile = Join-Path $ResultsDirectory "fts-load.env"
$holderFile = Join-Path $ResultsDirectory "hold-lock.sql"
$operatorPassword = (New-Secret 24) -replace "[+/=]", "x"
$settings = [ordered]@{
    POSTGRES_USER = $user
    POSTGRES_PASSWORD = (New-Secret 24) -replace "[+/=]", "x"
    POSTGRES_DB = $database
    Jwt__SigningKey = New-Secret 48
    Seed__OperatorPassword = $operatorPassword
    Seed__ViewerPassword = (New-Secret 24) -replace "[+/=]", "x"
    POSTGRES_PORT = 55433
    API_PORT = $apiPort
    API_ENVIRONMENT = "Production"
}
$settings.GetEnumerator() | ForEach-Object { "$($_.Key)=$($_.Value)" } | Set-Content $envFile -Encoding ASCII

# Variables of the calling shell would otherwise win over the generated file.
$previous = @{}
foreach ($key in $settings.Keys) {
    $previous[$key] = [Environment]::GetEnvironmentVariable($key)
    [Environment]::SetEnvironmentVariable($key, $null)
}

$compose = @("compose", "-p", $project, "--env-file", $envFile, "-f", (Join-Path $root "compose.yaml"))
try {
    docker @compose up -d --build db migrate api
    Assert-Success "compose up"

    docker cp (Join-Path $root "database\bulk-data.sql") "${dbContainer}:/tmp/bulk-data.sql"
    docker cp (Join-Path $PSScriptRoot "verify.sql") "${dbContainer}:/tmp/verify.sql"
    Invoke-Sql @("-q", "-o", "/dev/null", "-f", "/tmp/bulk-data.sql") | Out-Null

    foreach ($number in 1..$Runs) {
        $run = "run$number"
        $login = $null
        for ($attempt = 0; $attempt -lt 60 -and -not $login; $attempt++) {
            try {
                $login = Invoke-RestMethod -Method Post "http://127.0.0.1:$apiPort/api/auth/login" `
                    -ContentType "application/json" -Body (@{ userName = "operator"; password = $operatorPassword } | ConvertTo-Json)
            }
            catch { Start-Sleep -Milliseconds 500 }
        }
        if (-not $login) { throw "Login failed" }
        $token = $login.accessToken

        Invoke-Stage $run "warmup" "mixed" 10 ([math]::Min(30, $StageSeconds)) $token
        foreach ($users in 10, 50, 100) { Invoke-Stage $run "A-mixed-$users" "mixed" $users $StageSeconds $token }
        foreach ($users in 10, 50, 100) { Invoke-Stage $run "B1-hot-$users" "hot" $users $StageSeconds $token }
        Invoke-Stage $run "B2-locked-20" "locked" 20 ([math]::Min(48, $StageSeconds)) $token
        Invoke-Stage $run "C-mixed-200" "mixed" 200 $StageSeconds $token
    }
}
finally {
    docker rm -f $k6Container 2>$null | Out-Null
    docker @compose down -v --rmi local
    Remove-Item -LiteralPath $envFile -ErrorAction SilentlyContinue
    foreach ($key in $previous.Keys) { [Environment]::SetEnvironmentVariable($key, $previous[$key]) }
}

Write-Host "Results: $(Join-Path $ResultsDirectory 'results.jsonl')"
