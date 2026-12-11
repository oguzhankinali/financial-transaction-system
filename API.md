# API Başvurusu

## Çalıştırma

1. `.env.example` dosyasını `.env` olarak kopyalayın ve boş değerleri doldurun.
2. Depo kökünde:

```powershell
docker compose up -d --build
```

Sırasıyla veritabanı açılır, `migrate` servisi şemayı kurar ve kapanır, ardından API `http://127.0.0.1:8080` adresinde başlar. `operator` ve `viewer` kullanıcıları ilk açılışta `.env` içindeki parolalarla oluşturulur.

- API'yi Visual Studio'dan çalıştıracaksanız veritabanını başlatıp şemayı kurun: `docker compose up -d migrate`
- Bu durumda `ConnectionStrings__Default` (örneğin `Host=localhost;Port=5432;Database=...;Username=...;Password=...`), `Jwt__SigningKey`, `Seed__OperatorPassword` ve `Seed__ViewerPassword` değerlerini siz vermelisiniz: ortam değişkeni olarak ya da API projesinde *Manage User Secrets* ile (anahtarlarda `__` yerine `:` yazılır). `.env` dosyasını yalnızca Docker Compose okur.
- Swagger (`/swagger`) yalnızca `Development` ortamında açıktır (`API_ENVIRONMENT=Development`).
- Kapsayıcı HTTP sunar ve portlar yalnızca `127.0.0.1` üzerinde yayınlanır. Gerçek bir dağıtımda TLS için ters vekil sunucu gerekir.

Veritabanı şeması ayrıca `database/schema.sql` dosyasındadır (migration'lardan üretilir).

## Genel kurallar

- İstek ve yanıtlar JSON'dur. Alan adları camelCase, sabit değerler metindir (`Deposit`, `Succeeded`).
- Login dışındaki tüm uçlar `Authorization: Bearer <token>` ister.
- Roller: **Operator** okur ve yazar, **Viewer** yalnızca okur. Tablolarda "Okuma", iki rolün de erişebildiği anlamına gelir.
- Hata mesajlarının dili `Accept-Language` ile seçilir: `en` (varsayılan) veya `tr`. `code` alanları dile göre değişmez.
- Tarihler UTC'dir. Saat dilimi belirtilmeyen değer UTC sayılır. `from` dahil, `to` hariçtir; `to`, `from` değerinden büyük olmalıdır.
- Tutarlar en fazla 2 ondalık basamaklıdır. Tek işlem tutarı 0'dan büyük ve en fazla 1.000.000,00'dır.
- Sayfalı uçlar `page` (varsayılan 1) ve `pageSize` (varsayılan 20, en fazla 100) alır ve şunu döner:

```json
{ "items": [], "page": 1, "pageSize": 20, "totalCount": 0 }
```

## Hatalar

Hatalar `application/problem+json` biçimindedir:

```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "code": "ValidationFailed",
  "traceId": "0HN...",
  "errors": [
    { "field": "amount", "code": "OutOfRange", "message": "This value is outside the allowed range." }
  ]
}
```

| HTTP | `code` | Anlamı |
|---|---|---|
| 400 | `ValidationFailed` | Geçersiz istek; ayrıntı `errors` içinde |
| 401 | `Unauthorized`, `InvalidCredentials` | Token yok/geçersiz; hatalı kullanıcı adı veya parola |
| 403 | `Forbidden` | Rol yetkisiz |
| 404 | `CustomerNotFound`, `AccountNotFound`, `TransactionNotFound` | Kayıt yok |
| 409 | `DuplicateEmail`, `IdempotencyKeyConflict`, `ConcurrencyConflict` | Çakışma |
| 422 | `AccountInactive`, `InsufficientBalance`, `BalanceLimitExceeded` | İş kuralı reddi |
| 429 | `TooManyRequests` | Login deneme sınırı |
| 500 | `Unexpected` | Beklenmeyen hata; iç ayrıntı yanıta yazılmaz, `traceId` ile günlükte bulunur |

Alan hata kodları: `Required`, `MaxLength`, `InvalidEmail`, `OutOfRange`, `InvalidValue`, `TooManyDecimalPlaces`, `SameAccountTransfer`.

422 yanıtında reddedilen işlem `Failed` durumunda kaydedilmiştir; yanıtta `transactionId` ve `referenceNo` bulunur.

## Kimlik doğrulama

### `POST /api/auth/login` — herkese açık

```json
{ "userName": "operator", "password": "<.env içindeki parola>" }
```

`200`:

```json
{ "accessToken": "eyJ...", "expiresAt": "2026-01-15T10:00:00Z", "role": "Operator" }
```

Hatalar: `400`, `401 InvalidCredentials`, `429` (`Retry-After` başlığıyla).

- Token 60 dakika geçerlidir (30 saniyelik saat toleransı vardır). Yenileme tokenı ve çıkış (iptal) yoktur.
- Sınır, IP başına dakikada 5 denemedir ve bellekte tutulur; uygulama yeniden başlayınca sıfırlanır. Vekil sunucu arkasında tüm istemciler tek IP görünebilir.

## Müşteriler

Müşteri yanıtı:

```json
{ "id": 1, "firstName": "Ayşe", "lastName": "Yılmaz", "email": "ayse@example.com",
  "createdAt": "2026-01-15T09:00:00Z", "updatedAt": "2026-01-15T09:00:00Z" }
```

| Uç | Rol | Başarı | Hatalar |
|---|---|---|---|
| `POST /api/customers` | Operator | `201` + `Location` | `400`, `401`, `403`, `409 DuplicateEmail` |
| `GET /api/customers` | Okuma | `200` sayfalı, `id` sırasıyla | `400`, `401` |
| `GET /api/customers/{id}` | Okuma | `200` | `401`, `404` |
| `PUT /api/customers/{id}` | Operator | `200` | `400`, `401`, `403`, `404`, `409 DuplicateEmail` |

Gövde (`POST` ve `PUT`):

```json
{ "firstName": "Ayşe", "lastName": "Yılmaz", "email": "ayse@example.com" }
```

Ad ve soyad en fazla 100, e-posta en fazla 254 karakterdir; üçü de zorunludur. E-posta kırpılıp küçük harfe çevrilir ve benzersizdir.

## Hesaplar

Hesap yanıtı:

```json
{ "id": 1, "customerId": 1, "accountNumber": "4821093355107264", "balance": 0.00,
  "isActive": true, "createdAt": "2026-01-15T09:05:00Z" }
```

| Uç | Rol | Başarı | Hatalar |
|---|---|---|---|
| `POST /api/customers/{customerId}/accounts` (gövdesiz) | Operator | `201` + `Location` | `401`, `403`, `404 CustomerNotFound` |
| `GET /api/customers/{customerId}/accounts` | Okuma | `200` sayfalı, `id` sırasıyla | `400`, `401`, `404 CustomerNotFound` |
| `GET /api/accounts/{id}` | Okuma | `200` | `401`, `404 AccountNotFound` |
| `PATCH /api/accounts/{id}/status` | Operator | `200` | `400`, `401`, `403`, `404`, `409 ConcurrencyConflict` |

Durum gövdesi:

```json
{ "isActive": false }
```

## Para işlemleri

Üç uç da **Operator** rolü ve `Idempotency-Key` başlığı (zorunlu, en fazla 100 karakter) ister.

| Uç | Gövde |
|---|---|
| `POST /api/accounts/{id}/deposit` | `{ "amount": 250.00 }` |
| `POST /api/accounts/{id}/withdraw` | `{ "amount": 100.00 }` |
| `POST /api/transfers` | `{ "sourceAccountId": 1, "targetAccountId": 2, "amount": 75.50 }` |

`201` + `Location: /api/transactions/{id}`:

```json
{ "id": 10, "referenceNo": "TRX-0198A1B2C3D47E5F8A9B0C1D2E3F4A5B", "type": "Transfer",
  "status": "Succeeded", "amount": 75.50, "sourceAccountId": 1, "targetAccountId": 2,
  "failureCode": null, "createdAt": "2026-01-15T09:10:00Z", "completedAt": "2026-01-15T09:10:00Z" }
```

Hatalar: `400`, `401`, `403`, `404 AccountNotFound`, `409`, `422`.

- **Tekrar güvenliği:** Aynı anahtar ve aynı istek tekrarlanırsa para ikinci kez hareket etmez; ilk sonuç (`201` veya `422`) aynen döner. Aynı anahtar farklı bir istekle kullanılırsa `409 IdempotencyKeyConflict` döner. Anahtarlar tüm sistemde ortaktır, her yeni işlem için yeni bir GUID kullanın.
- `400` ve `404` ile reddedilen istekler kaydedilmez; anahtar yeniden kullanılabilir.
- **Eşzamanlılık:** Hesap satırı kilitlenir. Her bir kilit bekleyişi için 3 saniye sınır uygulanır (isteğin toplam süresi için değil); sınır aşılırsa `409 ConcurrencyConflict` döner; sunucu kendiliğinden tekrar denemez, istemci aynı anahtarla yeniden gönderebilir.
- Pasif hesap reddi (`AccountInactive`) transferde kaynağın mı hedefin mi pasif olduğunu belirtmez.
- İşlemler tek istekte sonuçlanır; dışarıdan görülen durum yalnızca `Succeeded` veya `Failed` olur.

### İstemci ne zaman tekrar denemeli?

| Yanıt | Sunucuda ne oldu | İstemci davranışı |
|---|---|---|
| `201` | İşlem uygulandı ve kaydedildi | Tekrar gerekmez. Yeni işlem için yeni anahtar. |
| `422` | Başarısız işlem kaydedildi | Aynı anahtar aynı `422` yanıtını döndürür. Koşul düzeldiyse yeni anahtar. |
| `400` / `404` | Kayıt oluşmadı | İsteği düzeltip gönderin. |
| `409 ConcurrencyConflict` | Kayıt oluşmadı | Kısa süre bekleyip **aynı anahtar ve gövdeyle** tekrar deneyin. |
| `409 IdempotencyKeyConflict` | Anahtar başka bir istek için kayıtlı | Aynı anahtarla denemeyin. Önceki işlemi kontrol edin; yeni işlem için yeni anahtar. |
| `500` / ağ hatası | Sonuç bilinmiyor | **Aynı anahtar ve gövdeyle** tekrar deneyin; yeni anahtar parayı iki kez hareket ettirebilir. |

## İşlem geçmişi

### `GET /api/accounts/{id}/transactions` — okuma

| Parametre | Açıklama |
|---|---|
| `from`, `to` | `createdAt` aralığı (`from` dahil, `to` hariç) |
| `type` | `Deposit`, `Withdraw`, `Transfer` |
| `minAmount`, `maxAmount` | Tutar aralığı, iki sınır da dahil |
| `sortBy` | `createdAt` (varsayılan) veya `amount` |
| `sortDir` | `desc` (varsayılan) veya `asc` |
| `page`, `pageSize` | Sayfalama |

Hesabın kaynak veya hedef olduğu tüm işlemler döner; başarısız olanlar da dahildir. Eşit değerlerde sıra `id` ile belirlenir.

Örnek: `GET /api/accounts/1/transactions?from=2026-01-01&to=2026-02-01&type=Transfer&sortBy=amount`

Hatalar: `400`, `401`, `404 AccountNotFound`.

### `GET /api/transactions/{id}` — okuma

`200` işlem yanıtı. Hatalar: `401`, `404 TransactionNotFound`.

## Raporlar

Tutar toplamlarına yalnızca `Succeeded` işlemler girer.

### `GET /api/reports/summary` — okuma

`from` ve `to` zorunludur, aralık en fazla 366 gündür. `period`: `day` (varsayılan), `week` (pazartesi başlar), `month`.

```json
{ "from": "2026-01-01T00:00:00Z", "to": "2026-02-01T00:00:00Z", "period": "Month",
  "totalInflow": 250.00, "totalOutflow": 100.00, "netFlow": 150.00,
  "periods": [
    { "periodStart": "2026-01-01", "depositCount": 1, "depositAmount": 250.00,
      "withdrawCount": 1, "withdrawAmount": 100.00, "transferCount": 1, "transferAmount": 75.50 }
  ] }
```

- `totalInflow` yatırma, `totalOutflow` çekme toplamıdır. Transferler sistem içinde kaldığı için net akışa girmez.
- Hareketi olmayan dönemler listelenmez.
- `from` veya `to` dönem ortasına denk gelirse o dönem yalnızca aralıktaki işlemleri içerir; `periodStart` yine dönemin başıdır.

### `GET /api/reports/accounts/{id}` — okuma

`from` ve `to` isteğe bağlıdır.

```json
{ "accountId": 1, "from": null, "to": null,
  "depositCount": 1, "depositAmount": 250.00, "withdrawCount": 1, "withdrawAmount": 100.00,
  "incomingTransferCount": 0, "incomingTransferAmount": 0,
  "outgoingTransferCount": 1, "outgoingTransferAmount": 75.50,
  "totalIn": 250.00, "totalOut": 175.50, "netChange": 74.50 }
```

Hatalar: `400`, `401`, `404 AccountNotFound`.

### `GET /api/reports/status` — okuma

`from` ve `to` isteğe bağlıdır.

```json
{ "from": null, "to": null, "totalCount": 4, "succeededCount": 3, "failedCount": 1,
  "byType": [
    { "type": "Deposit", "succeededCount": 1, "failedCount": 0 },
    { "type": "Withdraw", "succeededCount": 1, "failedCount": 1 },
    { "type": "Transfer", "succeededCount": 1, "failedCount": 0 }
  ],
  "failureReasons": [ { "failureCode": "InsufficientBalance", "count": 1 } ] }
```

Başarısız sayıları yalnızca kaydedilen iş kuralı retlerini (`422`) kapsar; `400`, `404` ve `409` yanıtları işlem kaydı oluşturmaz.

## Bilinen sınırlar

- Tanımlı olmayan bir adrese tokensız istek `404` yerine `401` alır.
- Sorgu performansı ve bilinen yavaş durumlar için [PERFORMANCE.md](PERFORMANCE.md).
