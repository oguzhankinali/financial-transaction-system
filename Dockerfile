FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /source

COPY global.json dotnet-tools.json ./
COPY src/FinancialTransactionSystem.Domain/*.csproj src/FinancialTransactionSystem.Domain/
COPY src/FinancialTransactionSystem.Application/*.csproj src/FinancialTransactionSystem.Application/
COPY src/FinancialTransactionSystem.Infrastructure/*.csproj src/FinancialTransactionSystem.Infrastructure/
COPY src/FinancialTransactionSystem.Api/*.csproj src/FinancialTransactionSystem.Api/
RUN dotnet restore src/FinancialTransactionSystem.Api/FinancialTransactionSystem.Api.csproj && dotnet tool restore

COPY src/ src/
RUN dotnet publish src/FinancialTransactionSystem.Api/FinancialTransactionSystem.Api.csproj \
    --configuration Release --no-restore --output /out/api -p:UseAppHost=false

# The design-time factory requires these variables to build the model; no database is contacted.
RUN POSTGRES_DB=build POSTGRES_USER=build POSTGRES_PASSWORD=build \
    dotnet ef migrations bundle --project src/FinancialTransactionSystem.Infrastructure \
    --configuration Release --output /out/migrate/efbundle

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16 AS runtime
WORKDIR /app

FROM runtime AS migrate
COPY --from=build /out/migrate/ ./
USER $APP_UID
ENTRYPOINT ["./efbundle"]

FROM runtime AS api
COPY --from=build /out/api/ ./
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "FinancialTransactionSystem.Api.dll"]
