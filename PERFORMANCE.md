# Sorgu Performansı Ölçümleri

## Ortam ve yöntem

- İşlemci: AMD Ryzen 5 7500F (6 çekirdek, 12 iş parçacığı), 16 GB RAM. Docker'a 12 CPU ve yaklaşık 7,6 GB bellek ayrılmış.
- PostgreSQL 18.7, varsayılan ayarlar (`shared_buffers` 128 MB, `work_mem` 4 MB, `random_page_cost` 4, JIT açık, sorgu başına en fazla 2 paralel işçi).
- Veri: `database/bulk-data.sql` ile 1.000 müşteri, 2.000 hesap, 1.000.000 işlem (%5,02 başarısız). `Transactions` tablosu 132 MB, indeksleriyle 358 MB.
- Ölçümden önce `VACUUM (ANALYZE)` ve `ANALYZE` çalıştırıldı.
- Geçmiş sorgularında, API'ye istek atılırken PostgreSQL günlüğüne düşen SQL aynı parametrelerle (`PREPARE`/`EXECUTE`) `EXPLAIN (ANALYZE, BUFFERS)` altında çalıştırıldı. Rapor sorgularında SQL EF Core günlüğünden alındı ve parametreler sabit değerlerle değiştirildi.
- Her sorgu 6 kez çalıştırıldı, ilki atıldı; tablolarda kalan 5 ölçümün medyanı var.
- Süreler yalnızca veritabanı yürütme süresidir (ağ, EF Core ve JSON dönüşümü hariç). Tek kullanıcılı ölçümdür, yük testi değildir.

## İşlem geçmişi

| Örnek hesap | Hareket sayısı |
|---|---|
| Hareketsiz | 0 |
| Az hareketli | 3 (hepsi eski tarihli) |
| Normal | 726 |
| Yoğun | 99.913 |

Hareketsiz ve az hareketli hesaplar `bulk-data.sql` yüklendikten sonra ölçüm için elle eklendi.

### Yapılan değişiklik

Önceki sorgu `SourceAccountId = x OR TargetAccountId = x` koşulunu kullanıyordu. PostgreSQL bu koşulu tek bir indeksle hem süzüp hem tarihe göre sıralayamadığı için `CreatedAt` indeksini geriye doğru tarayabiliyor, 20 satır bulamayınca **tablonun tamamını** okuyordu. Az hareketli hesapta bu 105–116 ms sürdü ve süre tablo büyüdükçe artar.

Yeni sorgu (`TransactionRepository`):

- Giden ve gelen hareketleri ayrı sorgulayıp `UNION ALL` ile birleştirir; filtreler iki kola da uygulanır. Kaynak ve hedef aynı hesap olamadığı için tekrar eden satır oluşmaz.
- Tarihe göre sıralamada her kol en fazla istenen sayfanın sonuna kadar (`OFFSET + pageSize`) satır getirir.
- `type=Deposit` için yalnızca hedef, `type=Withdraw` için yalnızca kaynak kolu çalışır. Boş kalacağı kesin olan kol, yoğun hesapta tüm tabloyu tarıyordu (100 ms).
- Tutara göre sıralamada sayfa için önceki `OR` sorgusu korundu. Bu sıralamayı veren bir indeks yoktur; `UNION ALL` biçimi yoğun hesapta 30 ms yerine 92 ms sürdü.
- `totalCount` sıfırsa sayfa sorgusu hiç çalıştırılmaz.

Kol başına sınır olmayan düz `UNION ALL` da denendi (elle yazılmış SQL): yoğun hesabın ilk sayfası 47 ms, az hareketli hesabınki 3,9 ms sürdüğü için kullanılmadı.

### Önce / sonra: sayfa sorgusu (ms)

Aynı veri üzerinde, aynı oturumda ölçüldü. Sayfa boyutu 20. Hareketsiz hesapta sayfa sorgusu çalışmadığı için sütunu yoktur.

| Senaryo | Az hareketli | Normal | Yoğun |
|---|---|---|---|
| İlk sayfa | 105 → 0,03 | 2,4 → 0,05 | 0,05 → 0,11 |
| 10. sayfa | – | 0,44 → 0,16 | 0,20 → 0,39 |
| Son sayfa | – | 0,38 → 0,52 | 76 → 132 |
| Tutara göre (sorgu aynı) | 0,02 → 0,02 | 0,43 → 0,43 | 30 → 32 |
| 1 aylık aralık | – | 0,05 → 0,05 | 0,05 → 0,10 |
| `type=Deposit` | 0,03 → 0,02 | 0,27 → 0,05 | 0,11 → 0,10 |
| `type=Withdraw` | 0,02 → 0,02 | 0,28 → 0,05 | 0,11 → 0,09 |
| `type=Transfer` | 116 → 0,02 | 4,1 → 0,06 | 0,06 → 0,13 |
| `minAmount=499` (az eşleşen) | – | 0,27 → 0,32 | 11 → 31 |

### Önce / sonra: toplam sayı (ms)

| Senaryo | Hareketsiz | Az hareketli | Normal | Yoğun |
|---|---|---|---|---|
| Filtresiz | 0,02 → 0,02 | 0,02 → 0,02 | 0,29 → 0,15 | 32 → 9,0 |
| 1 aylık aralık | 0,02 → 0,02 | 0,02 → 0,02 | 0,04 → 0,03 | 3,8 → 0,87 |
| `type=Deposit` | 0,02 → 0,01 | 0,02 → 0,02 | 0,23 → 0,14 | 36 → 19 |
| `type=Withdraw` | 0,02 → 0,01 | 0,03 → 0,01 | 0,23 → 0,14 | 42 → 15 |
| `type=Transfer` | 0,02 → 3,7 | 0,02 → 3,7 | 0,31 → 3,7 | 44 → 41 |
| `minAmount=499` | 0,02 → 3,7 | 0,02 → 3,6 | 0,28 → 3,6 | 38 → 70 |

### Bilinen ödünleşimler

- **Filtreli sayımda sabit ek yük:** `type=Transfer` veya tutar filtresiyle PostgreSQL iki kolu paralel işçilerle çalıştırmayı seçiyor; küçük hesaplarda bu yaklaşık 3,6 ms'lik bir başlangıç maliyeti ekliyor. Tablo büyüklüğüyle artan taramaya karşılık kabul edildi.
- **Yoğun hesapta derin sayfa:** Her kol `OFFSET + pageSize` satır sıraladığı için son sayfa 76 ms yerine 132 ms. `OFFSET` sayfalamanın doğal maliyetidir.
- **Yoğun hesapta az eşleşen tutar filtresi:** Sayfa 11 ms yerine 31 ms, sayım 38 ms yerine 70 ms. Tutar için indeks yoktur.

## Raporlar

Rapor sorguları değiştirilmedi.

| Sorgu | Süre | Okunan satır | Kullanılan plan |
|---|---|---|---|
| Dönem özeti, 1 ay, günlük | 19,1 ms | 41 bin | `CreatedAt` indeksi + sıralama |
| Dönem özeti, 1 yıl, aylık | 175,8 ms | 492 bin | `CreatedAt` indeksi + HashAggregate |
| Durum raporu (tüm zamanlar) | 71,9 ms | 1 milyon | Paralel sıralı tarama |
| Hesap raporu, normal hesap | 0,46 ms | 725 | Kaynak ve hedef indeksleri (BitmapOr) |
| Hesap raporu, yoğun hesap | 30,6 ms | 99.913 | BitmapOr + paralel gruplama |

Süre, aralıktaki satır sayısıyla orantılıdır. 366 günlük sınır dönem özetinin en kötü durumunu belirler. Durum raporunda tarih verilmezse tüm tablo okunur.

## Ölçümleri tekrarlama

Var olan verinizi korumak için ayrı bir Compose projesi kullanın (ayrı kapsayıcı ve ayrı disk alanı). Komutlar depo kökünden çalıştırılır ve `.env` dosyası gerektirir. 5432 ve 8080 doluysa önce boş portlar seçin:

```powershell
$env:POSTGRES_PORT = "55432"; $env:API_PORT = "18080"
```

```powershell
docker compose -p fts-perf up -d --build
```

```powershell
docker compose -p fts-perf cp database/bulk-data.sql db:/tmp/bulk-data.sql
```

```powershell
docker compose -p fts-perf exec db sh -c 'psql -U $POSTGRES_USER -d $POSTGRES_DB -f /tmp/bulk-data.sql'
```

Script boş olmayan bir veritabanında hata verip durur. İşiniz bitince yalnızca bu geçici projeyi silin (`-p fts-perf` olmadan `down -v` çalıştırmayın, geliştirme veriniz silinir):

```powershell
docker compose -p fts-perf down -v
```
