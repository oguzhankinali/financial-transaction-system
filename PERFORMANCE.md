# Performans Ölçümleri

## Sorgu ölçümleri: ortam ve yöntem

- İşlemci: AMD Ryzen 5 7500F (6 çekirdek, 12 iş parçacığı), 16 GB RAM. Docker'a 12 CPU ve yaklaşık 7,6 GB bellek ayrılmış.
- PostgreSQL 18.7, varsayılan ayarlar (`shared_buffers` 128 MB, `work_mem` 4 MB, `random_page_cost` 4, JIT açık, sorgu başına en fazla 2 paralel işçi).
- Veri: `database/bulk-data.sql` ile 1.000 müşteri, 2.000 hesap, 1.000.000 işlem (%5,02 başarısız). `Transactions` tablosu 132 MB, indeksleriyle 358 MB.
- Ölçümden önce `VACUUM (ANALYZE)` ve `ANALYZE` çalıştırıldı.
- Geçmiş sorgularında, API'ye istek atılırken PostgreSQL günlüğüne düşen SQL aynı parametrelerle (`PREPARE`/`EXECUTE`) `EXPLAIN (ANALYZE, BUFFERS)` altında çalıştırıldı. Rapor sorgularında SQL EF Core günlüğünden alındı ve parametreler sabit değerlerle değiştirildi.
- Her sorgu 6 kez çalıştırıldı, ilki atıldı; tablolarda kalan 5 ölçümün medyanı var.
- Süreler yalnızca veritabanı yürütme süresidir (ağ, EF Core ve JSON dönüşümü hariç). Tek kullanıcılı ölçümdür; eşzamanlı yük için aşağıdaki "Yük testi" bölümüne bakın.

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

Süre, aralıktaki satır sayısıyla orantılıdır. 366 günlük sınır dönem özetinin zaman aralığını sınırlar; süre yine o aralıktaki işlem yoğunluğuna bağlıdır. Durum raporunda tarih verilmezse tüm tablo okunur.

## Ölçümleri tekrarlama

Var olan verinizi korumak için ayrı bir Compose projesi kullanın (ayrı kapsayıcı ve ayrı disk alanı). Komutlar depo kökünden çalıştırılır ve `.env` dosyası gerektirir. 5432 ve 8080 doluysa önce boş portlar seçin:

```powershell
$env:POSTGRES_PORT = "55432"; $env:API_PORT = "18080"
```

```powershell
docker compose -p fts-perf up -d --build db migrate api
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

## Yük testi

### Yöntem

- Yük üreteci: Docker içinde k6 2.4.0 (`load/load-test.js`), API ile aynı Docker ağında. Sorgu ölçümleriyle aynı makine.
- Ortam: `load/run-load-test.ps1` geçici `fts-load` Compose projesini Production modunda kurar, `bulk-data.sql` yükler ve işi bitince siler.
- Sanal kullanıcılar yanıtı bekleyip hemen yeni istek atar (bekleme süresi yoktur).
- Kademeler 60 sn (B2: 48 sn). Tüm set iki kez çalıştırıldı; tablolarda `1. koşu / 2. koşu` yazılıdır. İşlem tablosu iki koşu boyunca yaklaşık 1,0 milyondan 2,1 milyon satıra büyüdü.
- Her kademeden sonra API yeniden başlatılır; her kademe yeni bir süreç ve boş bir bağlantı havuzuyla başlar. Bu yüzden en yüksek gecikmeler, yeni başlayan sürecin ısınmasını da içerir. Koşu başındaki 30 sn'lik ısınma kademesi raporlanmamıştır.

| Senaryo | İçerik |
|---|---|
| A, dağıtık | 1.998 hesap; %60 yazma (yatırma 20, çekme 15, transfer 25), %40 okuma (hesap 20, geçmiş 15, işlem 5). Çekmelerin %5'i bilerek yetersiz bakiye; yazmaların %3'ü aynı anahtarla tekrar. |
| B1, tek yoğun hesap | Tüm yazmalar aynı hesaba; transferler iki yönlü, karşı hesap rastgele. |
| B2, tutulan kilit | B1 yükü sürerken ayrı bir oturum hesap satırını 6 saniyenin 5'inde kilitli tutar. `409` alan istek 1 sn sonra aynı anahtarla en fazla 5 kez tekrar dener. |
| C, sınır denemesi | A karışımı, 200 kullanıcı. |

### Throughput ve gecikme

Süreler ms'dir. B senaryolarında yalnızca yazma vardır. Bu bölümdeki tam koşu, bağlantı havuzu Npgsql varsayılanındayken (100) yapıldı; havuz sınırı sonrası ölçümler "Bağlantı havuzu sınırı" başlığındadır.

| Kademe (kullanıcı) | İstek/sn | Okuma p50 | Okuma p95 | Okuma p99 | Yazma p50 | Yazma p95 | Yazma p99 |
|---|---|---|---|---|---|---|---|
| A (10) | 2.375 / 2.565 | 1,8 / 1,6 | 4,5 / 4,0 | 6,5 / 5,2 | 5,0 / 4,8 | 8,6 / 7,3 | 12 / 9 |
| A (50) | 3.304 / 3.601 | 7,6 / 7,0 | 18 / 16 | 26 / 24 | 17 / 16 | 33 / 29 | 48 / 42 |
| A (100) | 3.671 / 3.442 | 14 / 15 | 32 / 33 | 44 / 45 | 32 / 34 | 58 / 61 | 75 / 77 |
| C (200) | 3.717 / 3.314 | 33 / 38 | 77 / 91 | 97 / 116 | 59 / 65 | 100 / 120 | 128 / 153 |
| B1 (10) | 339 / 322 | – | – | – | 9,3 / 9,8 | 82 / 92 | 582 / 560 |
| B1 (50) | 214 / 218 | – | – | – | 137 / 137 | 783 / 772 | 1.295 / 1.242 |
| B1 (100) | 200 / 204 | – | – | – | 347 / 340 | 1.472 / 1.456 | 2.280 / 2.344 |
| B2 (20) | 68 / 86 | – | – | – | 8,8 / 9,3 | 1.605 / 1.006 | 4.971 / 5.043 |

### HTTP durumları ve tutarlılık

| Kademe | `200` | `201` | `409` | `422` | `500` / diğer |
|---|---|---|---|---|---|
| A (10) | 56.376 / 60.613 | 85.025 / 92.150 | 0 | 1.082 / 1.142 | 0 |
| A (50) | 77.764 / 85.086 | 118.966 / 129.391 | 0 | 1.529 / 1.617 | 0 |
| A (100) | 86.526 / 81.360 | 132.031 / 123.680 | 0 | 1.715 / 1.538 | 0 |
| C (200) | 88.008 / 78.326 | 133.429 / 119.146 | 0 | 1.697 / 1.501 | 0 |
| B1 (10) | – | 20.332 / 19.308 | 0 | – | 0 |
| B1 (50) | – | 12.907 / 13.112 | 0 | – | 0 |
| B1 (100) | – | 12.064 / 12.284 | 0 | – | 0 |
| B2 (20) | – | 3.096 / 4.444 | 155 / 135 | – | 0 |

İki koşunun tüm kademelerinde (`load/verify.sql`):

- Her hesabın bakiyesi `Succeeded` hareketlerinin toplamına eşit.
- Toplam para = kademe öncesi toplam + yatırmalar − çekmeler.
- Negatif bakiye yok, deadlock sayısı 0.
- Yeni `Succeeded` ve `Failed` satır sayıları, benzersiz anahtarlı `201` ve `422` sayılarına birebir eşit. Tekrar gönderilen istekler (kademe başına yaklaşık 2.500–4.000) satır eklemedi ve ilk yanıttaki işlemi döndürdü.
- `409` alan istekler satır bırakmadı. B2'de 2. koşuda bir istek 5 yeniden denemeden sonra da `409` aldı; diğerlerinin tümü aynı anahtarla sonunda `201` aldı.

### Kaynak kullanımı

`docker stats` örnekleri; CPU'da %100 bir mantıksal çekirdektir. İki koşunun yaklaşık aralığı verilmiştir.

| Kademe | API CPU (ort.) | API bellek (en çok) | DB CPU (ort.) | k6 CPU (ort.) | DB bağlantısı (en çok) |
|---|---|---|---|---|---|
| A (10) | %410–425 | 150 MB | %220–225 | %68 | 10 |
| A (50) | %470–490 | 235 MB | %335–345 | %83 | 50 |
| A (100) | %490–495 | 236 MB | %355–360 | %82–84 | **100** |
| C (200) | %510–525 | 248 MB | %350–355 | %83–85 | **100** |
| B1 (10–100) | %85–120 | 180 MB | %90–205 | %9–13 | 10–**100** |

DB konteynerinin belleği test boyunca 260 MB'den 960 MB'ye çıktı (veri büyüdükçe dolan dosya önbelleği dahil).

### Bulgular

1. **API, PostgreSQL'in tüm bağlantılarını tüketebiliyordu (giderildi).** Npgsql havuzunun varsayılan üst sınırı 100, PostgreSQL'in `max_connections` değeri de 100. 100 ve üzeri eşzamanlı istekte havuz doluyor ve boşta kalan bağlantıları bir süre elinde tutuyor; deneme koşusunda yönetici `psql` oturumu `too many clients` hatasıyla reddedildi. Aynı veritabanına migration, yedekleme, izleme veya ikinci bir API kopyası bağlanamaz; başka bir istemci bağlantı tutarken API de hata verebilir. Testte yük altında API dışında bağlanan olmadığı ve havuz beklemeleri 15 saniyelik zaman aşımına ulaşmadığı için `500` görülmedi. `compose.yaml` bağlantı dizesine `Maximum Pool Size=80` eklendi (aşağıda).
2. **200 kullanıcı kırılma noktası değil, doyma noktasıdır.** İstek/sn artmıyor, gecikme yaklaşık iki katına çıkıyor; fazla istekler havuzda bekliyor, hata üretmiyor.
3. **Tek hesaba yazma sıraya girer.** Throughput yaklaşık 330 istek/sn'de kalıyor ve eşzamanlılık arttıkça 200'e düşüyor; veritabanı CPU'su da artıyor (olası neden, satır kilidi kuyruğundaki oturumların yönetim maliyeti).
4. **3 saniyelik `lock_timeout` toplam bekleme sınırı değildir.** B1'de en uzun yazma 5,5 sn sürdü ve hiç `409` üretilmedi. PostgreSQL bu süreyi her kilit bekleyişine ayrı uygular; kuyruktaki bir istek birden çok kez bekleyebilir. `409` yalnızca kilit tek seferde 3 sn'den uzun tutulduğunda (B2) görüldü.
5. **Log gürültüsü:** Doğru biçimde `409`'a çevrilen her kilit zaman aşımı için EF Core iki adet `Error` düzeyinde log yazıyor (B2'de 310 ve 270 satır). Gerçek hataları ayırt etmeyi zorlaştırır.

### Bağlantı havuzu sınırı: önce / sonra

`compose.yaml` içindeki bağlantı dizesine `Maximum Pool Size=80` eklendi; bu, PostgreSQL'in 100 bağlantısı içinde yönetim ve diğer istemciler için bağlantı payı bırakır. 100 ve 200 kullanıcılık dağıtık yük kademeleri değişiklikten önce ve sonra, aynı oturumda, aynı koşullarda (her seferinde sıfırdan kurulan 1 milyon satırlık veritabanı, ikişer koşu) ölçüldü. Yük sürerken yaklaşık her 2 saniyede bir ayrı bir `psql` oturumu açılmaya çalışıldı.

| Ölçüm (1. / 2. koşu) | 100 kullanıcı, önce (100) | 100 kullanıcı, sonra (80) | 200 kullanıcı, önce (100) | 200 kullanıcı, sonra (80) |
|---|---|---|---|---|
| Reddedilen `psql` / deneme | 21/30, 21/30 | 0/30, 0/30 | 30/30, 30/30 | 0/30, 0/30 |
| Yük bitince `psql` | reddedildi | bağlandı | reddedildi | bağlandı |
| DB bağlantısı (en çok) | 100 | 80 | 100 | 80 |
| İstek/sn | 3.413 / 3.218 | 3.530 / 3.474 | 3.267 / 3.424 | 3.023 / 3.497 |
| Okuma p95 (ms) | 35 / 37 | 34 / 36 | 88 / 84 | 103 / 88 |
| Okuma p99 (ms) | 49 / 55 | 47 / 52 | 109 / 105 | 139 / 110 |
| Yazma p95 (ms) | 65 / 72 | 60 / 64 | 115 / 109 | 124 / 101 |
| Yazma p99 (ms) | 84 / 110 | 77 / 90 | 144 / 138 | 164 / 124 |
| `500` / diğer | 0 | 0 | 0 | 0 |
| Tutarlılık | tamam | tamam | tamam | tamam |

Throughput ve gecikme farkları koşudan koşuya değişim aralığındadır; bu ölçümde sınırın ölçülebilir bir performans maliyeti görülmedi. 80'i aşan eşzamanlı istekler havuzda boş bağlantı bekler; bekleme 15 saniyeyi (Npgsql varsayılanı) aşarsa istek hata alır, bu testte aşılmadı.

Sınır yalnızca Compose ortamındadır. API başka biçimde dağıtılırsa bağlantı dizesinde ayrıca verilmelidir; birden fazla API kopyası çalışacaksa toplam havuz sunucu sınırının altında kalmalıdır.

### Sınırlar

- API, veritabanı ve k6 aynı makinede aynı işlemciyi paylaştı (A ve C'de toplam yaklaşık 7–10 mantıksal çekirdek, 12 çekirdeğin). Sonuçlar üretim kapasitesi değildir.
- Kapalı yük modeli: sunucu yavaşlayınca istek hızı da düşer, bu gecikmeleri olduğundan iyi gösterebilir.
- Kademeler 60 saniyedir; uzun süreli (dayanıklılık) davranış ölçülmedi.

### Tekrarlama

Docker çalışırken depo kökünden (yaklaşık 20 dakika, geçici ortamı kendisi kurup siler). Yalnızca bazı kademeler için `-StagePattern "A-mixed-100|C-mixed-200"` eklenebilir:

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File load\run-load-test.ps1
```
