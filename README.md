# Finansal İşlem ve Para Transferi Sistemi

[![CI](https://github.com/oguzhankinali/financial-transaction-system/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/oguzhankinali/financial-transaction-system/actions/workflows/ci.yml)

Müşteri ve hesap yönetimi, para yatırma, çekme, hesaplar arası transfer, işlem geçmişi ve raporlar sunan bir REST API ile bu API'yi kullanan bir web arayüzü. Tek para birimi TRY'dir.

- **Backend:** .NET 10, ASP.NET Core controller API, EF Core, PostgreSQL 18, JWT
- **Arayüz:** React, TypeScript, Vite, TanStack Query
- **Test:** xUnit, Testcontainers, Vitest

Belgeler: [Mimari ve teknik kararlar](ARCHITECTURE.md) · [API başvurusu](API.md) · [Performans ölçümleri](PERFORMANCE.md) · [Veritabanı şeması](database/schema.sql)

## Öne çıkan özellikler

- **Satır kilitleme:** bakiyeyi değiştiren işlemler hesap satırını `FOR UPDATE` ile kilitler.
- **Atomik transfer:** iki bakiye ve işlem kaydı tek transaction içinde commit edilir.
- **Idempotency:** aynı `Idempotency-Key` ile tekrarlanan istek parayı ikinci kez hareket ettirmez.
- **Gerçek veritabanıyla test:** entegrasyon testleri Testcontainers ile PostgreSQL üzerinde çalışır.
- **Ölçülmüş performans:** 1 milyon işlem satırında sorgu analizi ve k6 yük testi ([ölçümler](PERFORMANCE.md)).
- **Sürekli entegrasyon:** derleme, testler ve paket güvenlik denetimi GitHub Actions'ta çalışır.

## Ekran görüntüleri

**Müşteri detayı ve hesaplar (koyu tema)**

![Müşteri detayı ve hesap listesi](docs/screenshots/customer-accounts.png)

**Transfer öncesi hesap önizlemesi (açık tema)**

![Transfer formu ve hesap önizlemeleri](docs/screenshots/transfer-preview.png)

**Raporlar: işlem durumları (koyu tema)**

![İşlem durumları raporu](docs/screenshots/reports.png)

## Kurulum

Gereken tek şey çalışır durumda Docker (Windows'ta Docker Desktop). Komutlar depo kökünde, PowerShell ile verilmiştir.

**1. Ayar dosyasını oluşturun.**

```powershell
Copy-Item .env.example .env
```

**2. `.env` içindeki değerleri doldurun.**

| Değişken | Açıklama |
|---|---|
| `POSTGRES_PASSWORD` | Veritabanı parolası (tek tırnak ve `$` kullanmayın) |
| `Jwt__SigningKey` | En az 32 rastgele baytın Base64 hali |
| `Seed__OperatorPassword` | `operator` kullanıcısının parolası, 12–128 karakter |
| `Seed__ViewerPassword` | `viewer` kullanıcısının parolası, 12–128 karakter |

`Jwt__SigningKey` için değer üretmek:

```powershell
$bytes = New-Object byte[] 32; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes); [Convert]::ToBase64String($bytes)
```

**3. Çalıştırın.**

```powershell
docker compose up -d --build
```

Veritabanı açılır, `migrate` servisi şemayı kurup kapanır (`Exited (0)` normaldir), ardından API ve arayüz başlar.

| Adres | İçerik |
|---|---|
| http://localhost:5173 | Web arayüzü |
| http://localhost:8080 | API |
| http://localhost:8080/swagger | Swagger, yalnızca `.env` içinde `API_ENVIRONMENT=Development` iken |

Portlar doluysa `.env` içindeki `WEB_PORT`, `API_PORT`, `POSTGRES_PORT` değerlerini değiştirip 3. adımı tekrarlayın. Arayüz API adresini derleme sırasında aldığı için `--build` gereklidir.

## Kullanıcılar ve roller

| Kullanıcı adı | Yetki |
|---|---|
| `operator` | Okur; müşteri, hesap ve para işlemi yapar |
| `viewer` | Yalnızca görüntüler |

Parolalar `.env` içine yazdığınız değerlerdir. Kayıt olma ve parola sıfırlama ekranı yoktur.

> **Parola sonradan güncellenmez.** Kullanıcılar yalnızca veritabanında yoksa oluşturulur. `.env` içindeki parolayı sonradan değiştirmek eski parolayı geçerli bırakır.

Aşağıdaki adımlar **yalnızca yerel demo ortamı** içindir ve daha önce verilmiş JWT token'larını iptal etmez; bu token'lar süreleri dolana kadar geçerli kalır.

Parolaları yenilemek için (müşteri, hesap ve işlem kayıtları kalır) `.env` dosyasını güncelleyip veritabanı oturumu açın:

```powershell
docker compose exec db sh -c 'psql -U $POSTGRES_USER -d $POSTGRES_DB'
```

Açılan `psql` satırında sırayla `DELETE FROM "Users";` ve `\q` yazın, sonra API'yi yeniden oluşturun:

```powershell
docker compose up -d --force-recreate --no-deps api
```

## Durdurma

```powershell
docker compose down
```

Veriler korunur. `docker compose down -v` veritabanını da **siler**.

## Testler

Backend testleri için .NET 10 SDK ([`global.json`](global.json) dosyasındaki sürüm esas alınır: 10.0.404 veya aynı bandın daha yeni yaması) ve Docker gerekir; entegrasyon testleri kendi PostgreSQL kapsayıcısını açar, `.env` kullanmaz.

```powershell
dotnet test
```

Arayüz testleri için Node.js 22.12 veya üstü gerekir (CI'da 26):

```powershell
cd web; npm ci; npm run lint; npm run typecheck; npm test; npm run build
```

PowerShell betik çalıştırma politikası `npm` komutunu engellerse politikayı değiştirmeden `npm.cmd` kullanabilirsiniz.

Aynı kontroller `main` dalına yapılan her gönderimde [GitHub Actions](.github/workflows/ci.yml) ile çalışır.

## Arayüzü geliştirme modunda çalıştırma

API Compose ile çalışırken ve 5173 portu boşken (`docker compose stop web`):

```powershell
cd web; npm ci; npm run dev
```

API adresi farklıysa `web/.env.example` dosyasını `web/.env` olarak kopyalayıp `VITE_API_URL` değerini değiştirin.

## Klasör yapısı

```
src/        Domain, Application, Infrastructure, Api projeleri
tests/      UnitTests, IntegrationTests
web/        React arayüzü
database/   Şema ve toplu test verisi
load/       Yük testi betikleri
```

## Yapay zekâ kullanımı

Geliştirme sürecinde mimari alternatiflerin değerlendirilmesi, kod ve test yazımı, dokümantasyon ve bağımsız kod incelemeleri için yapay zekâ araçlarından (Claude Code, Gemini, ChatGPT) yararlanılmıştır. Tüm teknik kararların seçimi, kodun doğrulanması, manuel testler ve projenin sorumluluğu proje sahibine aittir.
