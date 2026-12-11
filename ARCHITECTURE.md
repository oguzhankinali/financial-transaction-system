# Mimari ve Teknik Kararlar

## Katmanlar

```
Api ──────────► Application ──► Domain
 │                   ▲            ▲
 └──► Infrastructure ┴────────────┘
```

| Proje | Sorumluluk |
|---|---|
| `Domain` | Entity'ler ve değişmez kurallar (bakiye eksiye düşemez, pasif hesap hareket görmez). Hiçbir projeye bağlı değildir. |
| `Application` | Servisler, doğrulayıcılar, DTO'lar, hata kodları, repository ve `IUnitOfWork` arayüzleri. |
| `Infrastructure` | EF Core, migration'lar, repository ve `UnitOfWork` uygulamaları. |
| `Api` | Controller'lar, kimlik doğrulama, hata yanıtları, çeviri dosyaları. |

Akış `Controller → Service → Repository` şeklindedir. Servisler arayüzlere bağlıdır; bu sayede iş kuralları veritabanı olmadan birim testine alınır. Transaction sınırını servis belirler, repository'ler kaydetme veya commit yapmaz.

**Bilinçli olarak kullanılmayanlar:** CQRS, MediatR, AutoMapper, generic repository, mikroservis, kuyruk, Redis. Bu ölçekte çözdükleri bir sorun yok; kodu izlemeyi zorlaştırırlardı.

## Para işlemlerinde tutarlılık

Tutarlar `decimal` / `numeric(18,2)` olarak tutulur. Yatırma, çekme ve transfer aynı akışı izler:

1. Girdi doğrulanır. `Idempotency-Key` daha önce kullanılmışsa istek özeti (SHA-256) karşılaştırılır: eşleşirse kayıtlı sonuç döner, eşleşmezse `409` verilir. Anahtar kullanıcıya özel değil, sistem genelinde benzersizdir.
2. `Read Committed` transaction açılır, ilgili hesap satırları `SELECT ... FOR UPDATE` ile kilitlenir.
3. İş kuralları kilitten **sonra** kontrol edilir, bakiye güncellenir.
4. İşlem kaydı ve bakiye aynı transaction içinde commit edilir.

| Karar | Gerekçe |
|---|---|
| Satır kilidi (iyimser eşzamanlılık yerine) | Yoğun bir hesapta çakışan istekler hata alıp tekrar denemek yerine sıraya girer. |
| Transferde küçük `Id` önce kilitlenir | Karşılıklı transferlerde deadlock riskini azaltır. Her deadlock'u önlediği iddia edilmez. |
| `lock_timeout = 3s` | Bekleyen istek sonsuza dek asılı kalmaz; `409 ConcurrencyConflict` döner, otomatik tekrar yapılmaz. Süre toplam değil, her kilit bekleyişi içindir. |
| Hesap durumu değişikliği aynı kilidi kullanır | Pasifleştirme ile transfer yarışırsa ikinci gelen güncel durumu görür. |
| İş kuralı reddi de kaydedilir | Yetersiz bakiye veya pasif hesapta `Failed` kayıt commit edilir ve `422` döner. `400`, `404` ve kilit hatasında kayıt oluşmaz. |
| Son savunma veritabanında | `Balance >= 0`, `Amount > 0`, tür–hesap uyumu ve durum alanları `CHECK` kısıtlarıyla korunur. |

**Neden `Read Committed` + `FOR UPDATE`?** İyimser eşzamanlılıkta (sürüm kontrolü) kilit tutulmaz, ama yoğun bir hesapta çakışan istekler başarısız olur ve baştan denenmelidir. `Serializable` daha güçlü bir garanti verir, buna karşılık serileştirme hatalarında transaction'ın yeniden çalıştırılmasını gerektirir. Burada korunması gereken satırlar baştan belli olduğu için yalnız onları kilitlemek yeterli ve anlaşılırdır.

`Pending`, entity'nin yalnızca bellekteki ilk durumudur; veritabanında ve API'de gözlenmez.

### Idempotency

Aynı isteğin iki kez gönderilmesi parayı iki kez hareket ettirmez. Anahtar benzersiz indekslidir; yanında işlem türü, hesaplar ve tutarın özeti (SHA-256) saklanır. Aynı anahtar ve aynı özet önceki sonucu döndürür, farklı özet `409` verir. Eşzamanlı iki istekte biri benzersiz indekse takılır, geri alınır ve kazananın sonucunu okur.

Arayüz anahtarı ve isteği **göndermeden önce** `sessionStorage`'a yazar. Sonuç alınamazsa (ağ hatası, `500`, kilit çakışması) sayfa yenilense bile aynı anahtarla tekrar denenebilir.

## Veri modeli ve sorgular

```mermaid
erDiagram
    Customers ||--o{ Accounts : "sahiptir"
    Accounts |o--o{ Transactions : "kaynak"
    Accounts |o--o{ Transactions : "hedef"
    Users {
        string UserName
        string Role
    }
```

`Users` tablosunun `Transactions` ile ilişkisi yoktur; yalnızca kimlik doğrulama için kullanılır.

- Benzersiz: e-posta, hesap numarası, referans numarası, idempotency anahtarı, kullanıcı adı.
- İndeksler: `(SourceAccountId, CreatedAt)`, `(TargetAccountId, CreatedAt)`, `(CreatedAt)`, `Accounts.CustomerId`.
- İşlem kayıtlarını silen veya güncelleyen bir kod yolu yoktur; yabancı anahtarlar `Restrict`'tir.
- Hesap geçmişinde sayım ve tarihe göre sıralama, her hesap indeksi kullanılabilsin diye giden ve gelen hareketleri `UNION ALL` ile birleştirir. Ölçümler ve vazgeçilen alternatifler [PERFORMANCE.md](PERFORMANCE.md) dosyasındadır.
- Okumalar `AsNoTracking` ve projeksiyonla yapılır; raporlar veritabanında toplanır.

## Hatalar, güvenlik, loglama

- Tüm hatalar `ProblemDetails` biçimindedir ve dilden bağımsız bir `code` taşır; mesajlar `.resx` dosyalarından İngilizce veya Türkçe gelir. Beklenmeyen hatada ayrıntı sızdırılmaz.
- Login dışındaki tüm uçlar JWT ister (60 dakika); yazma uçları `Operator` rolü ister. Parolalar `PasswordHasher` ile özetlenir. Login'de IP başına dakikada 5 deneme sınırı vardır.
- Sırlar ortam değişkeninden gelir. Loglarda işlem numarası, tür, sonuç ve süre bulunur; ad, e-posta, parola ve token yazılmaz.

## Arayüz

`app` (yönlendirme, sayfalar), `features` (auth, customers, accounts, transactions, reports) ve `shared` olarak ayrılır. Feature'lar birbirini import edemez; bunu ESLint kuralı zorlar. Sunucu verisi yalnızca TanStack Query'de tutulur, ek bir durum kütüphanesi yoktur. API tipleri OpenAPI şemasından üretilir. Rol kontrolü arayüzde yalnızca görünümü düzenler; asıl yetkilendirme API'dedir.

## Test yaklaşımı

- **Birim testleri:** domain kuralları, servis akışları ve doğrulayıcılar, sahte repository'lerle.
- **Entegrasyon testleri:** gerçek PostgreSQL (Testcontainers) üzerinde uçlar, kısıtlar, paralel çekim, karşılıklı transfer, aynı anahtarla eşzamanlı istek.
- **Arayüz testleri:** rol görünürlüğü, tekrar deneme ve idempotency davranışı.
- **Yük testi:** k6 ile dağıtık ve tek yoğun hesap senaryoları. Dağıtık yükte (50–200 kullanıcı) saniyede yaklaşık 3.300–3.700 istek, tek hesaba yazmada eşzamanlılık arttıkça yaklaşık 330'dan 200'e inen istek ölçüldü; her kademeden sonra bakiyeler hareketlerle tutarlıydı. Bu sayılar bağlantı havuzu 100 iken yapılan ilk tam koşudandır; havuzu 80'e indiren karşılaştırmada (100 ve 200 kullanıcı) belirgin bir throughput düşüşü görülmedi. Tek geliştirme makinesinde alınan bu sayılar üretim kapasitesi değildir.

## Bilinçli kararlar ve bilinen sınırlar

Aşağıdakiler **uygulanmamıştır**.

| Sınır | Şu anki durum | Gerçek ortamda yapılacak |
|---|---|---|
| Veritabanı yetkileri | API, migration ile aynı veritabanı kullanıcısını kullanır. "İşlem kaydı değiştirilmez" kuralını yalnızca uygulama kodu korur. | Migration ve API için ayrı rol; API'ye işlem tablosunda yalnızca okuma ve ekleme. |
| İşlemi yapan kullanıcı | İşlem kaydında operatör bilgisi (audit alanı) yoktur. | `Transactions` tablosuna kullanıcı alanı eklemek. |
| Tek API kopyası | Tasarım tek kopya varsayar: login sınırı bellekte, kullanıcı oluşturma açılışta, bağlantı havuzu (80) tek süreç için ayarlı. | Ortak rate limit, kullanıcı oluşturmayı ayrı adıma almak, havuzu kopya sayısına bölmek. |
| Müşteri güncellemesi | İyimser eşzamanlılık yoktur; son yazan kazanır. Bakiyeyi etkilemez. | PostgreSQL `xmin` ile sürüm kontrolü. |
| Sayfalama | `OFFSET` tabanlıdır; derin sayfalar yavaşlar. Toplam sayı ve sayfa ayrı sorgulandığı için araya yeni kayıt girerse kayabilir. | Keyset sayfalama. |
| Arayüzde sayı hassasiyeti | Arayüz JavaScript `number` (IEEE 754) kullanır; kesin ondalık temsil garantisi bulunmaz ve büyük tutarlarda kuruş hassasiyeti kaybolabilir. API `decimal` kullanır. | Tutarları metin olarak taşımak. |
| Bekleyen işlem ve oturum | `sessionStorage` tarayıcı sekmesine özeldir; sekme kapanırsa bekleyen işlem kaydı kaybolur. Token da buradadır ve bir XSS açığında okunabilir. | `HttpOnly` çerez; bekleyen işlemleri sunucudan sorgulamak. |
| Token iptali | Çıkış yalnızca tarayıcıdan siler; token süresi dolana kadar geçerlidir. | Anında iptal için sunucu tarafında bir iptal mekanizması. Kısa ömürlü token yalnızca süreyi kısaltır, verilmiş token'ı anında iptal etmez. |
| Kayıt bazlı yetki | Operatör paneli olarak tasarlandı; her kullanıcı tüm müşterileri görür. | Sahiplik kontrolü. |
| Hesap arama | Hesaba müşteri üzerinden veya hesap ID ile ulaşılır. | Hesap numarasıyla arama ucu. |
| Taşıma güvenliği | Kapsayıcılar HTTP sunar, portlar yalnızca `127.0.0.1`'e açıktır. | TLS sonlandıran ters vekil sunucu. |
