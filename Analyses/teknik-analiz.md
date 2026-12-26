# EnesPay PSP — Teknik Analiz

| | |
|---|---|
| **Doküman** | Teknik Analiz |
| **Versiyon** | 0.4 (G12–G19 önerileri işlendi) |
| **Tarih** | 26.12.2026 |
| **Hazırlayan** | Enes KILIÇ |
| **Önceki doküman** | İş Analizi v0.6 |
| **Sonraki aşama** | Geliştirme (Faz 1a) |
| **Kapsam** | Faz 1 (1a + 1b + 1c) |
| **Repo** | github.com/enesskilicc/payment-gateway (incelenen commit `ec4e26c`, 16.12.2026) |

---

## 1. Amaç ve Kapsam

Bu doküman, iş analizinde tanımlanan kuralların **nasıl** gerçekleştirileceğini tanımlar: çalışan süreçler, modüller, veri modeli, akışlar, banka simülatörleri, güvenlik, test stratejisi ve geliştirme sırası.

Doküman kod içermez. Kod geliştirme aşamasında yazılır. Burada yer alan alan adları, uç noktalar ve tablo adları öneridir; geliştirme sırasında değişebilir, ama kurallar ve kararlar değişirse doküman güncellenir.

**Okuma notu:**

- Teknik kararlar karar kaydının devamıdır: **K42–K80** (Bölüm 2). K42–K70 17.12.2026'da, K71–K80 25.12.2026'da onaylandı.
- Önemli teknik kurallar **TK-nn** ile numaralanır. Testler ve kod incelemeleri bu numaralara referans verebilir.
- Kaynak etiketleri `banka-vpos-arastirma.md` dosyasındaki gibidir: **[RESMİ]** bankanın kamuya açık dokümanı, **[OSS]** açık kaynak kütüphane, **[DOĞRULANMADI]** hiçbir kaynakta teyit edilemeyen bilgi.
- Teknik analiz sırasında iş analizinde düzeltilmesi gereken noktalar bulundu (Bölüm 19.1). Tamamı kabul edildi: G1–G10 İş Analizi v0.4'e, G11 v0.5'e, G12–G19 v0.6'ya işlendi.
- Ön analizin 10. bölümünde teknoloji yığını PostgreSQL olarak yazılıdır. Bu artık geçerli değildir: veritabanı K71 ile SQL Server olmuştur.

**İş analizinden devredilen konuların karşılığı (iş analizi §19):**

| # | Konu | Karar | Bölüm |
|---|---|---|---|
| 1 | Defterin veri modeli, bakiye okuma | K50, K76 | 8 |
| 2 | Mevcut kodun yeni kapsamla eşleştirilmesi | K45, K66 | 3, 6.1 |
| 3 | Simülatörlerin yapısı, ortak çekirdek | K56 | 7 |
| 4 | Zamanlanmış işler | K53 | 12 |
| 5 | Webhook teslimatının işlemle tutarlı yazılması | K52 | 11 |
| 6 | Belirsiz işlem döngüsü, çift çekim engeli | K46–K49 | 6.5 |
| 7 | Keycloak rolleri, dört göz | K61 | 14 |
| 8 | Garanti 3D dönüş imzası çelişkisi | K57 | 7.2 |
| 9 | Simülatör test kartları | K58 | 7.3 |
| 10 | Günsonu dosya formatı ve iletim yolu | K59 | 7.4 |
| 11 | EFT simülatörünün arayüzü | K60 | 7.7 |

## 2. Kararlar

Ön analizdeki dayanak türlerine (mevzuat, standart, sektör pratiği, proje kararı) bir tür eklenir:

- **Mühendislik pratiği:** Yazılım mühendisliğinde yaygın kabul gören, tasarımın doğruluğunu ya da sürdürülebilirliğini artıran yaklaşım.

| # | Karar | Dayanak | Bölüm | Durum |
|---|---|---|---|---|
| K42 | PSP **tek kod tabanı ve tek veritabanıdır**, birden fazla süreç olarak çalışır. Süreçler göreve göre ayrılır: veritabanına yalnızca PSP.CORE, bankalara yalnızca PSP.POSWS bağlanır. Modüller ayrı servislere ve ayrı veritabanlarına bölünmez | Mühendislik pratiği | 4 | Onaylandı |
| K43 | Çalışan süreçler: PSP.CORE (iş kuralları ve veritabanı), PSP.POSWS (banka ve EFT bağlantıları), PSP.API, PSP.CHECKOUT (ödeme sayfası), PSP.WORKER (arka plan işleri), PSP.WEB (işyeri paneli), PSP.BACKOFFICE (operasyon paneli, 1b). Simülatörler ayrı süreçlerdir | Mühendislik pratiği + standart (PCI-DSS kapsamının ayrılması) | 4.1 | Onaylandı |
| K44 | Mevcut dört katman PSP.CORE'un içinde korunur, modüller klasör ve namespace ile ayrılır. Veritabanında modül başına şema kullanılır | Mühendislik pratiği | 4.2, 4.3 | Onaylandı |
| K45 | **Ödeme oturumu** ayrı bir aggregate'tir. `Payment` yalnızca başarılı provizyondan sonra oluşur. Kart alanları işyeri API'sinden kaldırılır. Yeni uçlar `/api/v1` altındadır | Standart (K7) + proje kararı | 6.1, 6.7 | Onaylandı |
| K46 | Banka sonucu üç değerlidir: **Onay, Ret, Belirsiz**. Para hareketi doğuran banka isteği otomatik tekrarlanmaz, yalnızca sorgu tekrarlanır | Sektör pratiği (K39) | 6.4 | Onaylandı |
| K47 | **Önce yaz, sonra gönder:** bankaya giden her finansal istek, gönderilmeden önce `Sent` durumunda kalıcı yazılır. Banka çağrısı sırasında açık veritabanı transaction'ı tutulmaz | Sektör pratiği | 4.6, 6.5 | Onaylandı |
| K48 | Çift işlem engeli veritabanı kısıtlarıyla da sağlanır: tekil ve filtreli tekil indeksler, `rowversion` ile iyimser kilit | Mühendislik pratiği | 5.5, 6.5 | Onaylandı |
| K49 | Banka sipariş numarası her denemede yeniden üretilir: 32 karakter (UUIDv7'nin onaltılık hali). Çekim, iptal, iade ve sorgu, asıl işlemin sipariş numarasıyla yapılır | Standart (Garanti `OrderID` en fazla 36 bayt ve siparişe tekil [RESMİ]) | 5.2 | Onaylandı |
| K50 | Defter, çift taraflı ve değiştirilemez yevmiye tablolarıdır. Bakiye satırlardan türetilir. Olay kaynaklı yapı (event sourcing) kullanılmaz. Değişmezliği veritabanı, dengeyi C# kodu korur (K76) | Mühendislik pratiği | 8 | Onaylandı |
| K51 | Oranlar **baz puan** (1/10.000) cinsinden tam sayıdır. Komisyon hesabında ondalıklı sayı tipi kullanılmaz | Mühendislik pratiği (FOG-1) | 5.1 | Onaylandı |
| K52 | Ayrı mesaj kuyruğu yoktur. Dışarıya giden işler (webhook teslimatı, ödeme talimatı, sorgu bekleyen banka işlemi) iş kaydıyla aynı transaction'da yazılan satırlardır (transactional outbox). PSP.WORKER bu satırları PSP.CORE'dan kısa süreliğine kiralayarak işler | Sektör pratiği | 11, 12 | Onaylandı |
| K53 | Zamanlanmış işler kütüphane kullanmadan, hafif bir zamanlayıcıyla çalışır: iş tarihi anahtarlı tekil çalışma kaydı, yarıda kalan işin yeniden alınması, kaçırılan günlerin telafisi | Mühendislik pratiği + proje kararı (öğrenme değeri) | 12 | Onaylandı |
| K54 | Webhook imzası `EnesPay-Signature: t=<zaman>,v1=<imza>` başlığıyla gönderilir, imza `HMAC-SHA256(t + "." + gövde)`dir. Gizli anahtar geri çözülebilir şekilde şifreli saklanır | Sektör pratiği (K27) | 11 | Onaylandı |
| K55 | Zaman her yerde `TimeProvider`'dan okunur. İş günü takvimi ayrı bir servistir | Mühendislik pratiği | 5.3 | Onaylandı |
| K56 | Banka simülatörleri tek bir uygulamadır (`SIM.BANKS`): ortak çekirdek ve her altyapı için ayrı bir kabuk projesi. Her banka bir ayar kaydıdır. `SIM.EFT` ayrı uygulamadır. PSP ve simülatörler birbirinin kodunu referans almaz | Proje kararı (K18, FOG-8) | 7 | Onaylandı |
| K57 | Her altyapının imza tarifi (alanlar, sıra, ayraç, kaçış, algoritma, kodlama, çıktı biçimi) o altyapının adaptöründe ve simülatör kabuğunda kodla tanımlanır. Algoritma sürümü banka ayarıdır. Garanti 3D dönüşünde varsayılan, resmi sayfadaki SHA1'dir | Standart (resmi doküman) + proje kararı | 6.9, 7.2 | Onaylandı |
| K58 | Simülatör test kartları senaryo numarasını kart numarasında taşır | Proje kararı | 7.3 | Onaylandı |
| K59 | Günsonu dosyası `;` ayraçlı CSV'dir: H/D/T kayıt tipleri, kuruş cinsinden işaretli tam sayılar. Paylaşılan klasöre atomik yazılır ve SHA-256 özet dosyasıyla tamamlanır | Proje kararı (ön analiz A.5) | 7.4 | Onaylandı |
| K60 | EFT simülatörü: talimat numarasıyla idempotent tekil transfer API'si. Sonuç sorguyla öğrenilir. Ayrıca hesap hareketi API'si vardır | Proje kararı (K40) | 7.7 | Onaylandı |
| K61 | Keycloak'ta tek realm, ayrı istemciler ve roller (iş analizi 4.1). Dört göz kuralı genel bir **onay talebi** mekanizmasıyla uygulanır | Sektör pratiği | 14 | Onaylandı |
| K62 | TCKN, VKN ve IBAN uygulama düzeyinde şifreli saklanır. Tekillik kontrolü kör indeksle (HMAC) yapılır | Mevzuat (KVKK) + sektör pratiği | 15.3 | Onaylandı |
| K63 | Testler gerçek SQL Server ile çalışır (Testcontainers). Defter ve bölüşüm için özellik tabanlı testler yazılır. Zaman `FakeTimeProvider` ile kontrol edilir | Mühendislik pratiği | 17 | Onaylandı |
| K64 | Yerel ortam Aspire AppHost ile tek komutta ayağa kalkar. Faz 1a'nın ilk adımında kurulur | Mühendislik pratiği | 4.4 | Onaylandı |
| K65 | Ödeme sayfasında dış kaynaklı script bulunmaz; katı CSP ve `Cache-Control: no-store` uygulanır. Kart numarası yalnızca tek bir kart gönderimi süresince bellekte bulunur (K79) | Standart (PCI-DSS) | 6.8, 15.1 | Onaylandı |
| K66 | Mevcut veritabanındaki veriler test verisidir. Yeni modele geçişte veri taşınmaz, şema yeniden kurulabilir | Proje kararı | 3 | Onaylandı |
| K67 | Kodun birimi banka değil **altyapıdır**. Mevcut bir altyapıyı kullanan banka yalnızca ayar kaydıyla eklenir; yeni altyapı için bir PSP adaptörü ve bir simülatör kabuğu yazılır | Proje kararı (K18) | 6.9 | Onaylandı |
| K68 | Banka ve terminal ayarları PSP veritabanında tutulur. Şifreler ve mağaza anahtarları şifreli saklanır; yalnızca PSP.POSWS çözer (K75) | Mühendislik pratiği | 6.9 | Onaylandı |
| K69 | Her altyapı ve banka için bir **yetenek tablosu** vardır. PSP, bankanın desteklemediği bir işlemi bankaya göndermeden reddeder | Mühendislik pratiği | 6.9 | Onaylandı |
| K70 | Projeler `src/` ve `tests/` klasörlerine taşınır. Taşıma Faz 1a'nın ilk adımında yapılır | Mühendislik pratiği | 4.2 | Onaylandı |
| K71 | Veritabanı **SQL Server 2022**'dir. PSP, simülatörler ve Keycloak aynı sunucuda ayrı veritabanları kullanır. PostgreSQL bırakılır | Proje kararı | 4.4, 5.8 | Onaylandı |
| K72 | PSP veritabanına yalnızca **PSP.CORE** bağlanır. Diğer uygulamalar ondan **işlem adı ve parametreyle** iş ister; hiçbirinde veritabanı bağlantısı yoktur | Proje kararı | 4.5 | Onaylandı |
| K73 | İş kodu PSP.CORE'da **C# ve EF Core** ile yazılır. Tablolara doğrudan yazılır; stored procedure ve tetikleyici (trigger) yazılmaz | Proje kararı + mühendislik pratiği | 4.5, 8.2 | Onaylandı |
| K74 | Para kuralları (kalan tutar, durum, sınırlar) core'da, kaydı yazan transaction'ın **içinde** kontrol edilir. Her core işlemi tek bir transaction'dır | Mühendislik pratiği | 4.5 | Onaylandı |
| K75 | Banka ve EFT bağlantıları ayrı bir uygulamadadır: **PSP.POSWS**. Banka şifrelerini yalnızca o açar. Bankaya gitmeden önce ve yanıttan sonra kaydı core'a yazdırır | Proje kararı | 4.6 | Onaylandı |
| K76 | Yevmiye tabloları SQL Server'ın **yalnızca eklemeye açık defter tablolarıdır** (append-only ledger table). Borç ve alacağın eşitliğini C# kontrol eder, günlük kontrol işi ayrıca denetler | Proje kararı | 8.1, 8.2 | Onaylandı |
| K77 | Veritabanı adları: şema + İngilizce, tekil, PascalCase tablo ve kolon (`payments.PaymentSession`, `MerchantId`) | Proje kararı | 5.8 | Onaylandı |
| K78 | Her uygulama yalnızca **kendisine açılan** core ve POSWS işlemlerini çağırabilir. Açılmamış işlem herkese kapalıdır | Mühendislik pratiği | 4.5 | Onaylandı |
| K79 | Kart numarası yalnızca PSP.CHECKOUT ve PSP.POSWS'in belleğinde bulunur. PSP.CORE'a ve veritabanına hiç gitmez | Standart (PCI-DSS) | 6.8, 15.1 | Onaylandı |
| K80 | Geliştirme mevcut `payment-gateway` reposunda, yeni bir dalda sürer. Bugünkü hal bir etiketle (tag) saklanır | Proje kararı | 18 | Onaylandı |

## 3. Mevcut Kodun Değerlendirmesi

Ön analizdeki R5 riski ("mevcut kodun yeni kapsamla uyumsuzluğu") bu bölümde değerlendirilir. İncelenen sürüm: `ec4e26c` (16.12.2026).

**Genel sonuç:** Temel sağlam. Katman yapısı, `Money`, durum makineleri, API anahtarı ve idempotency tasarımı korunur. Ödeme akışı yeniden kurulur, çünkü kart verisi işyeri API'sinden alınıyor (K7 ile çelişki) ve banka yanıtı alınamayan işlem modellenmemiş (K39). Veri erişimi de değişir: PostgreSQL'in yerine SQL Server gelir (K71) ve bugün PSP.API'nin açtığı veritabanı bağlantısı PSP.CORE'a taşınır (K72).

| Alan | Mevcut durum | Değerlendirme | Karar |
|---|---|---|---|
| Katman yapısı | DOMAIN bağımsız, bağımlılıklar içe doğru | Hedef mimariyle uyumlu | Korunur. APPLICATION ve INFRASTRUCTURE artık yalnızca PSP.CORE'un içinde çalışır (4.2) |
| Veri erişimi | EF Core + Npgsql, snake_case adlar, 8 migration; PSP.API veritabanına kendisi bağlanıyor | K71, K72 ve K77 ile değişti | EF Core sağlayıcısı SQL Server olur, snake_case ayarı kalkar, `jsonb` kolon `nvarchar(max)` olur, tekil ihlal kontrolü SQL Server hata numaralarına (2601, 2627) çevrilir. Eski migration'lar silinir, tek bir başlangıç migration'ı üretilir |
| APPLICATION servisleri | `PaymentService`, `MerchantService`, `ApiKeyService` ve `ApiKeyAuthenticator` PSP.API'nin içinde çalışıyor | Kurallar doğru yerde, çağrı biçimi değişir | Metotları core işlemlerine dönüşür (4.5); PSP.API bunları HTTP ile çağırır |
| `Money` | `long` kuruş + para birimi, `checked` aritmetik | FOG-1 ile uyumlu | Korunur. Yüzde hesabı için `Rate` eklenir (5.1) |
| Durum makineleri | `private` setter, `Ensure*` kontrolleri; `Payment`, `Merchant` ve `ApiKey`'de domain hata kodları. `PaymentAttempt`, `Transaction` ve `Payment.Expire` kodsuz `InvalidOperationException` fırlatıyor (yanıt `500` oluyor) | İyi temel | Korunur. Durumlar 6.1'e göre güncellenir, kodsuz hatalar domain hata koduna çevrilir |
| `ApiKey` | 32 bayt rastgele, SHA-256 özet; doğrulama, özet üzerindeki tekil indekste aranarak yapılıyor | Uyumlu | Korunur. PSP.API anahtarın yalnızca özetini core'a gönderir |
| Idempotency filtresi | Tekil indeks, `InProgress` durumu, HMAC'li istek özeti, yanıt tekrarı; kayıt `merchant_id` claim'ine bağlı | Uyumlu, eksikleri var | Korunur. Başlık para hareketi doğuran uçlarda zorunlu olur, iş kaydına idempotency anahtarı eklenir, kayıt operasyon kullanıcısını da destekler (5.6) |
| `PaymentCardDetail` | İlk 6 + son 4, Luhn, marka tespiti | İK-14 ile uyumlu | Korunur, denemeye bağlı kalır |
| `PaymentAttempt` | Deneme numarası ve kart detayı | Kavram doğru, yeri değişir | Ödeme oturumuna taşınır, durumları genişler |
| `Transaction` | Banka yanıt alanları, üst işlem bağı | Kavram doğru, ama hiçbir akışta oluşturulmuyor | `BankTransaction` olarak yeniden adlandırılır, her banka çağrısında yazılır |
| Ödeme API'si | `CreatePaymentRequest` kart numarası ve CVV'yi doğrudan alıyor | **K7 ile çelişiyor**, R5 gerçekleşti | Kart alanları kaldırılır; ödeme oturumu + ödeme sayfası (6) |
| `PaymentService` (`ConfirmAsync`, `CaptureAsync`, `VoidAsync`, `RefundAsync`) | Banka çağrısından sonra tek `SaveChanges`. Çekim, iptal ve iadede bankanın reddi yanıta yansımıyor: ödeme değişmeden `200` dönüyor | Banka parayı çekip yanıt gelmezse hiçbir iz kalmaz (K39) | "Önce yaz, sonra gönder" (6.5, 6.6) |
| `IPaymentProcessor` | `bool Approved` dönüyor | Zaman aşımını ifade edemiyor | Üç değerli sonuç (6.4) |
| `FakePaymentProcessor` | Her zaman onay | Geçici | PSP.POSWS'teki Garanti adaptörü + SIM.BANKS ile değişir |
| Eşzamanlılık | Belirteç yok | Aynı ödemeye farklı idempotency anahtarlarıyla gelen eşzamanlı iki iade, ikisi de kontrolden geçip çift iade yapabilir | `rowversion` iyimser kilit + filtreli tekil indeks (5.5, 6.5) |
| Zaman | `DateTimeOffset.UtcNow` doğrudan kullanılıyor | T+N, 6 ve 30 günlük kurallar test edilemez | `TimeProvider` (5.3). `Payment.Expire(now)` doğru örnek |
| `PaymentRepository.GetByIdAsync` | Alt koleksiyonları yüklemiyor | `StartPaymentAttempt` deneme numarasını `Count + 1` ile ürettiği için eksik yüklemede tekrarlanan numara üretir | Aggregate tam yüklenir; `(oturum, deneme no)` tekil indeks |
| `PaymentService.CreateAsync` | `CaptureMethod.Manual` ve `PaymentChannel.Web` sabit yazılmış | İstekteki değerler yok sayılıyor | İşlem tipi yeni oturum API'sinde istekten alınır (6.7). `PaymentChannel` kaldırılır, oturum isteğinde kanal yoktur |
| Para birimi, taksit | Üç büyük harfli her para birimi ve 1, 2, 3, 6, 9, 12 taksit kabul ediliyor | K4 ve K5 ile çelişiyor | Yalnızca `TRY`; taksit alanı kaldırılır |
| Ödeme süresi | `ExpiresAt` 1 saat | İK-11'de 30 dakika | Süre oturuma taşınır, 30 dakika |
| `MerchantsController` | `Create` ve `GetById` uçlarında yetki kontrolü yok; `PUT me/details` API anahtarıyla da çağrılabiliyor | **Kimliği doğrulanmamış herkes üye işyeri oluşturup görebiliyor** | `Create` ve `GetById` operasyon rolüne, `me/details` ve `me/api-keys` uçları panel politikalarına bağlanır (14) |
| API → INFRASTRUCTURE | `IdempotencyFilter`, `IsUniqueViolation` için INFRASTRUCTURE'daki bir sınıfı kullanıyor | Küçük katman sızıntısı | PSP.API artık INFRASTRUCTURE'ı referans almadığı için kendiliğinden kalkar; tekil ihlal core'da hata koduna çevrilir |
| Üye işyeri modeli | Ad, durum, detaylar | Tür, komisyon, N, IBAN, webhook, izinli dönüş adresleri yok | Genişler (10.1) |
| Keycloak | `merchant_id` claim'i var, rol yok. Realm ayarı repoda değil, yalnızca yerel Keycloak veritabanında | İş analizi 4.1 rolleri yok | Roller eklenir (14). Realm dışa aktarılıp repoya alınır; Keycloak'un veritabanı da SQL Server olur (K71) |
| PSP.WEB | MVC + OIDC (PKCE) + kullanıcı token'ıyla API çağrısı | Uyumlu. "Test Ödemesi" ekranı kart verisini API'ye taşıyor, "İşlemler" ekranı kaldırılacak `/api/payments` ucunu kullanıyor | Korunur. "Test Ödemesi", "test oturumu aç ve ödeme sayfasına git" ekranına dönüşür; "İşlemler" yeni uca geçer |
| Testler | 61 domain test metodu | Uygulama ve veritabanı düzeyinde test yok | Testcontainers ile entegrasyon testleri (17) |

**TK-01:** Mevcut PostgreSQL veritabanındaki kayıtlar yeni modele taşınmaz (K66). SQL Server şeması boş bir veritabanında sıfırdan kurulur.

## 4. Mimari

### 4.1 Çalışan süreçler

PSP tek kod tabanı ve tek veritabanıdır (K42). Kod, görevleri ve güvenlik gereksinimleri farklı olan birden fazla süreç olarak çalışır. Bu süreçlerden yalnızca **PSP.CORE** veritabanına bağlanır; diğerleri ihtiyaç duyduğu işi ondan ister (K72). Bankalara da yalnızca **PSP.POSWS** bağlanır (K75).

```
 1. İstek alanlar     PSP.API      PSP.CHECKOUT      PSP.WORKER
                          |
                          |  bankaya ya da EFT'ye gidilecekse
                          v
 2. Bankalar          PSP.POSWS  -------------------------------->  SIM.BANKS, SIM.EFT
                          |
                          |  işlem adı + parametre (1. sıradakiler de doğrudan çağırır)
                          v
 3. İş kuralları      PSP.CORE
                          |
                          |  EF Core
                          v
 4. Veri              SQL Server (Psp)
```

| Süreç | Görevi | Kim çağırır | Faz |
|---|---|---|---|
| **PSP.CORE** | Veritabanına bağlanan tek uygulama. İş kuralları, para kontrolleri, defter, hakediş, webhook olayları (4.5) | PSP.API, PSP.CHECKOUT, PSP.POSWS, PSP.WORKER | 1a |
| **PSP.POSWS** | Banka ve EFT bağlantıları: 3D formu, 3DS dönüşünün doğrulanması, provizyon, çekim, iptal, iade, sorgu; 1b'de EFT ve hesap hareketi, 1c'de günsonu dosyası (4.6) | PSP.API, PSP.CHECKOUT, PSP.WORKER | 1a |
| **PSP.API** | İşyeri API'si (API anahtarı), panellerin kullandığı API (JWT), operasyon API'si | İşyeri sunucusu, PSP.WEB, PSP.BACKOFFICE | Mevcut |
| **PSP.CHECKOUT** | Ödeme sayfası, kart formu, 3DS dönüşünün karşılanması | Alıcının tarayıcısı (kimliksiz) | 1a |
| **PSP.WORKER** | Zamanlanmış işleri başlatır, webhook'ları gönderir | — | 1a |
| **PSP.WEB** | İşyeri paneli | İşyeri yöneticisi ve izleyicisi | Mevcut |
| **PSP.BACKOFFICE** | Operasyon paneli | Operasyon uzmanı ve yöneticisi | 1b |
| **SIM.BANKS** | Banka sanal POS simülatörü: 1a'da Garanti BBVA, 1c'de NestPay bankaları. Yeni altyapılar aynı uygulamaya kabuk olarak eklenir | PSP.POSWS, alıcının tarayıcısı | 1a |
| **SIM.EFT** | PSP'nin hesap bankası | PSP.POSWS, banka simülatörü | 1b |
| SQL Server | `Psp` (bugünkü adı `paymentgateway`), `SimBanks`, `SimEft` ve `Keycloak` veritabanları | `Psp`'ye yalnızca PSP.CORE; diğerlerine kendi uygulamaları | 1a |
| Keycloak | Kimlik sağlayıcı | Paneller, PSP.API | Mevcut |

```
İşyeri sunucusu   --API anahtarı-->     PSP.API  <--JWT--  PSP.WEB, PSP.BACKOFFICE
Alıcı tarayıcısı  --kart, 3DS dönüşü--> PSP.CHECKOUT
Alıcı tarayıcısı  --3D formu, 3DS-->    SIM.BANKS

PSP.API       --çekim, iptal, iade-->              PSP.POSWS
PSP.CHECKOUT  --kart, 3DS dönüşü-->                PSP.POSWS
PSP.WORKER    --sorgu, süre dolumu, EFT, dosya-->  PSP.POSWS

PSP.API, PSP.CHECKOUT, PSP.POSWS, PSP.WORKER  --işlem adı + parametre-->  PSP.CORE

PSP.POSWS   --XML, sunucudan sunucuya-->           SIM.BANKS
PSP.POSWS   --EFT talimatı, hesap hareketi-->      SIM.EFT
SIM.BANKS   --valör (net tutar)-->                 SIM.EFT
SIM.BANKS   --günsonu dosyası-->  paylaşılan klasör  -->  PSP.POSWS
PSP.WORKER  --webhook-->                           işyerinin adresi
```

**Neden veritabanına tek kapı:** Para kuralları tek yerde çalışır; hiçbir uygulama bir kontrolü atlayarak tabloya yazamaz. İnternete açık uygulamalarda (API, ödeme sayfası) veritabanı adresi ve şifresi bulunmaz; bunlardan biri ele geçirilse bile saldırgan tablolara değil, yalnızca o uygulamaya açılmış işlemlere erişir (K78). Bedeli, her istekte bir ağ adımı daha ve durduğunda her şeyi durduran bir bileşendir (TR9, TR10).

**Neden bankalar ayrı uygulamada:** Banka şifreleri yalnızca burada açılır. Yavaş ya da yanıt vermeyen bir banka core'u ve veritabanı bağlantılarını bekletmez. Yeni bir altyapı eklendiğinde core'daki iş kuralları değişmez.

**Neden mikroservis değil:** Bir ödemenin onayı, yevmiye kaydı, hakediş kalemleri ve webhook olayı aynı anda ya hep ya hiç yazılmalıdır. Hepsi core'da ve tek veritabanında olduğu için bu tek bir transaction'dır. Her modül ayrı servis ve ayrı veritabanı olsaydı aynı garanti dağıtık transaction ya da saga gerektirirdi; tek kişilik bir projede bu, Faz 1'in asıl öğrenme konusu olan para akışının önüne geçer. Modül sınırları yine de net tutulur (4.3), ileride bir modül ayrı servise çıkarılabilir.

**Neden ödeme sayfası ayrı süreç:** Kart numarası tarayıcıdan yalnızca PSP.CHECKOUT'a gelir, oradan da yalnızca PSP.POSWS'e gider (K79). API, paneller, worker ve core kart verisine hiç dokunmaz. Gerçek bir PSP'de bu ayrım, PCI-DSS denetim kapsamını (kart verisi ortamı) küçültmenin temel yoludur. Ayrıca ödeme sayfasının güvenlik başlıkları (CSP), kullanıcı tipi (kimliksiz alıcı) ve hız sınırları API'den farklıdır.

### 4.2 Çözüm yapısı ve bağımlılık kuralları

```
PSP.slnx
  src/
    PSP.DOMAIN              bağımlılık yok                              mevcut
    PSP.CONTRACTS           bağımlılık yok; işlem adları, istek ve      yeni, 1a
                            yanıt tipleri, hata kodları
    PSP.APPLICATION         -> DOMAIN, CONTRACTS                        mevcut
    PSP.INFRASTRUCTURE      -> APPLICATION, DOMAIN                      mevcut
    PSP.CORE                -> APPLICATION, INFRASTRUCTURE (DI)         yeni, 1a
    PSP.CLIENTS             -> CONTRACTS; core ve POSWS için tipli      yeni, 1a
                            HTTP istemcileri
    PSP.POSWS               -> CLIENTS, DOMAIN                          yeni, 1a
    PSP.CHECKOUT            -> CLIENTS, DOMAIN (kart doğrulama)         yeni, 1a
    PSP.API                 -> CLIENTS                                  mevcut
    PSP.WORKER              -> CLIENTS                                  yeni, 1a
    PSP.WEB                 -> PSP.API (yalnızca HTTP)                  mevcut
    PSP.BACKOFFICE          -> PSP.API (yalnızca HTTP)                  yeni, 1b
    PSP.APPHOST             Aspire, yalnızca yerel orkestrasyon         yeni, 1a
    SIM.BANKS               banka simülatörü uygulaması                 yeni, 1a
    SIM.BANKS.CORE          PSP'ye bağımlılık yok                       yeni, 1a
    SIM.BANKS.GARANTI       -> SIM.BANKS.CORE                           yeni, 1a
    SIM.BANKS.NESTPAY       -> SIM.BANKS.CORE                           yeni, 1c
    SIM.EFT                 bağımsız                                    yeni, 1b
  tests/
    PSP.DOMAIN.TEST                                                     mevcut
    PSP.APPLICATION.TEST    birim testleri (core işlemleri, kurallar)
    PSP.POSWS.TEST          resmi test vektörleri, mesaj fikstürleri
    PSP.INTEGRATION.TEST    Testcontainers + WebApplicationFactory
    PSP.ARCHITECTURE.TEST   bağımlılık kuralları (TK-02…04, TK-28)
    SIM.BANKS.TEST          resmi test vektörleri, mesaj fikstürleri
```

Projeler `src/` ve `tests/` klasörlerine taşınır (K70). Taşıma 1a-1 adımındadır; `git mv` ile yapılırsa dosyaların geçmişi korunur.

- **TK-02:** `SIM.*` projeleri hiçbir `PSP.*` projesini referans almaz, `PSP.*` projeleri de `SIM.*` projelerini almaz. Banka adaptörü ile simülatör aynı hash ya da XML kodunu **paylaşmaz**. Paylaşırlarsa bir hata iki tarafta da aynı olur ve testler geçmesine rağmen gerçek bankaya uymaz (TR2). Tek istisna `PSP.APPHOST`'tur: süreçleri başlatmak için simülatör projelerine başvurur, kodlarını kullanmaz.
- **TK-03:** Bağımlılık kuralları bir mimari testiyle korunur (NetArchTest ya da ArchUnitNET). PSP.API, PSP.CHECKOUT, PSP.POSWS ve PSP.WORKER; PSP.APPLICATION'ı, PSP.INFRASTRUCTURE'ı, EF Core'u ya da SQL istemcisini referans alamaz.

### 4.3 Modüller ve veritabanı şemaları

Modüller ayrı proje değil, DOMAIN, APPLICATION ve INFRASTRUCTURE katmanlarında birer klasör ve namespace'tir (K44). Hepsi PSP.CORE'un içinde çalışır ve tek `DbContext` kullanır; böylece bir ödeme onayı ile yevmiye kaydı aynı transaction'a girer.

| Modül | Sorumluluk | Şema | Faz |
|---|---|---|---|
| Merchants | Üye işyeri, ayarlar, API anahtarı, alt satıcı, banka hesabı | `merchants` | Mevcut, 1b |
| Payments | Ödeme oturumu, deneme, ödeme, iade, banka işlemi | `payments` | 1a |
| Acquiring | Banka, terminal ve yetenek kayıtları. Banka adaptörleri PSP.POSWS'tedir (4.6) | `acquiring` | 1a |
| Notifications | Webhook uç noktası, olay, teslimat | `notifications` | 1a |
| Ledger | Hesap, yevmiye kaydı, yevmiye satırı | `ledger` | 1b |
| Settlement | Tahsis, hakediş kalemi, ödeme talimatı, bloke, hesap hareketi, iş günü takvimi | `settlement` | 1b |
| Operations | Alarm ve güvenlik olayı (1a), onay talebi (dört göz) ve denetim izi (1b) | `ops` | 1a, 1b |
| Reconciliation | Günsonu dosyası, satır, fark, mutabakat çalışması | `reconciliation` | 1c |
| Platform | Idempotency, iş çalıştırma kaydı, alan şifreleme servisi (anahtarlar veritabanında değil yapılandırmadadır, 15.3) | `platform` | 1a |

- **TK-04:** Bir modül başka bir modülün tablosuna doğrudan yazmaz, o modülün APPLICATION servisini çağırır.
- **TK-05:** Deftere yalnızca `LedgerPostingService` yazar (8.3).

### 4.4 Teknoloji seçimleri

| Alan | Seçim | Not |
|---|---|---|
| Platform | .NET 10, C# | Mevcut |
| Web | ASP.NET Core: Web API (PSP.API), Minimal API (PSP.CORE, PSP.POSWS), Razor Pages (PSP.CHECKOUT, simülatör sayfaları), MVC (paneller) | |
| Veritabanı | SQL Server 2022, EF Core 10 (`Microsoft.EntityFrameworkCore.SqlServer`), şema + PascalCase | K71, K77. Kurallar 5.8'de |
| Uygulamalar arası | HTTP ve JSON, PSP.CLIENTS'taki tipli istemcilerle | K72. Alternatif: gRPC; daha hızlıdır ama isteği okuyup elle denemek daha zordur |
| Kimlik | Keycloak (OIDC), API anahtarı; uygulamalar arasında servis anahtarı | 14, 4.5 |
| Arka plan işleri | `BackgroundService` + `PeriodicTimer`; kuyruk ve çalışma kaydı PSP.CORE'da | K52, K53. Alternatif: Quartz.NET |
| HTTP istemcisi | `IHttpClientFactory` + `Microsoft.Extensions.Http.Resilience` | Finansal isteklerde yalnızca zaman aşımı, tekrar yok (K46) |
| XML | `System.Xml.Linq`. ISO-8859-9 için `CodePagesEncodingProvider` kaydı | Garanti ve NestPay mesajları |
| Alan şifreleme | `AesGcm`, anahtar yapılandırmadan, sürüm önekli şifreli metin | K54, K62 |
| Gözlemlenebilirlik | OpenTelemetry (iz, metrik, log) | Aspire panosunda görünür |
| Yerel orkestrasyon | Aspire AppHost: tüm süreçler + SQL Server + Keycloak tek komutla | K64 |
| Test | xUnit, Testcontainers (SQL Server), WebApplicationFactory, FsCheck, FakeTimeProvider, Playwright (isteğe bağlı) | K63 |

**Aspire'ın gerekçesi:** Faz 1 sonunda 9 uygulama, SQL Server ve Keycloak olur. Her birini ayrı terminalde başlatmak ve bağlantı adreslerini elle yönetmek, geliştirmeyi yavaşlatır (TR1). AppHost tüm süreçleri, veritabanlarını ve Keycloak'u tek komutla başlatır, servis anahtarlarını üretip süreçlere verir ve dağıtık izleri tek panoda gösterir. Bilgisayarda kurulu bir SQL Server 2022 varsa AppHost kapsayıcı yerine ona bağlanacak şekilde ayarlanabilir. Mevcut `docker-compose.dev.yml` yalnızca Keycloak'u başlatır; Aspire kullanılmadığında veritabanı bağlantısı SQL Server'a çevrilerek kullanılabilir.

### 4.5 PSP.CORE: veritabanına giden tek kapı (K72–K74, K78)

Diğer uygulamalar tablo, sorgu ya da bağlantı bilgisi bilmez. Core'a bir **işlem adı** ve **parametreler** gönderir, sonucu alır. Örneğin PSP.POSWS'in bir iadeyi yazdırması:

```
POST /core/CreateRefund
X-Service-Key: <PSP.POSWS'in servis anahtarı>
X-Merchant-Id: 0197a2c4-...         PSP.API'nin doğruladığı kimlikten gelir

{ "paymentId": "01a28317-...", "amount": 30000, "idempotencyKey": "iade-1001",
  "bankTransactionId": "01a2b1c0-..." }

200  { "refundId": "...", "proceed": true, "bankOrderId": "...", "terminal": { ... } }
409  { "code": "operation_in_progress", "title": "Bu ödemede sonucu beklenen bir işlem var" }
```

**Core bir işlemi nasıl çalıştırır:**

| # | Adım |
|---|---|
| 1 | Çağıran uygulama servis anahtarından tanınır. İşlem o uygulamaya açık değilse `403` döner (K78) |
| 2 | Parametreler biçim olarak doğrulanır |
| 3 | Transaction açılır, gereken kayıtlar EF Core ile okunur |
| 4 | İş kuralları C#'ta kontrol edilir: kayıt bu işyerinin mi, durumu uygun mu, kalan tutar yeterli mi, süresi geçmiş mi |
| 5 | Değişiklikler yazılır. Gerekiyorsa yevmiye kaydı, hakediş kalemi ve webhook olayı da aynı transaction'a girer |
| 6 | Commit edilir. O arada başka bir istek aynı kaydı değiştirdiyse `rowversion` ya da tekil indeks çakışır ve hiçbir şey yazılmaz (5.5) |

Para kuralları 4. adımda, yani kaydı yazan transaction'ın içinde kontrol edilir (K74). Kontrol PSP.API'de ya da PSP.POSWS'te yapılsaydı, kontrol ile yazma arasına giren ikinci bir iade fark edilmeyebilirdi.

**Bir işlemin parçaları.** Yeni işlem eklemek için yeni bir controller gerekmez:

| Parça | Nerede | Örnek |
|---|---|---|
| İşlem adı, istek ve yanıt tipi, hata kodları | PSP.CONTRACTS | `CreateRefund`, `CreateRefundRequest`, `CreateRefundResponse` |
| İşlemin kodu | PSP.APPLICATION, modülün klasörü | `Payments/CreateRefund` |
| Varlıklar, durum geçişleri, hesaplar | PSP.DOMAIN | `Payment`, `Refund`, `Money` |
| Tablo eşlemeleri, kilit ve kuyruk sorguları | PSP.INFRASTRUCTURE | `RefundConfiguration` |
| Tek HTTP ucu, servis anahtarı, izin kontrolü, transaction | PSP.CORE | `POST /core/{işlem adı}` |
| Çağıranın kullandığı metot | PSP.CLIENTS | `core.CreateRefundAsync(...)` |

**Kurallar:**

- **TK-28:** Veritabanına yalnızca PSP.CORE bağlanır. Diğer PSP uygulamalarının yapılandırmasında bağlantı bilgisi, projelerinde EF Core ya da SQL istemcisi bulunmaz. Simülatörler bankayı temsil ettiği için bu kuralın dışındadır; kendi veritabanlarını kullanırlar (FOG-8).
- **TK-29:** Her core işlemi tek bir transaction'dır: ya tamamı yazılır ya hiçbiri. Core hiçbir uygulamaya, bankaya ya da işyerine istek göndermez; yalnızca kendisine geleni yanıtlar.
- **TK-30:** Yazan her core işlemi, aynı anahtarla ikinci kez çağrıldığında yeni kayıt oluşturmaz, mevcut kaydın sonucunu döner. Anahtar işleme göre bellidir: idempotency anahtarı, deneme no, banka işlem no, talimat no, çalışma anahtarı. Yanıtı alamayan uygulama aynı core isteğini güvenle tekrarlar.
- **TK-31:** İşyeri, kullanıcı ve rol bilgisi, çağıran uygulamanın doğruladığı kimlikten başlık olarak gelir; dışarıdan gelen istek gövdesindeki bir alandan alınmaz. PSP.POSWS bu başlıkları değiştirmeden iletir. İşyeri bilgisiyle gelen bir işlem yalnızca o işyerinin kayıtlarını görür; core bunu tek tek sorgularda değil, EF Core'un genel sorgu filtresiyle uygular. İşyeri bilgisi isteyen bir işlem bu bilgi olmadan gelirse reddedilir.

**Uygulamaların kimliği ve izinleri (K78):**

- Her uygulamanın kendi servis anahtarı vardır. Core anahtarların yalnızca SHA-256 özetini bilir. PSP.POSWS de kendisini çağıranları aynı yöntemle tanır.
- Bir işlemin hangi uygulamalara açık olduğu kodda, işlemin yanında yazılır. Yazılmamışsa işlem kimseye açık değildir; bir test her işlem için bunu kontrol eder.
- Bu iş için Keycloak kullanılmaz: Keycloak durduğunda ödeme alınmaya devam edebilmelidir.
- Core ve POSWS dışarıya kapalıdır, yalnızca iç ağdan erişilir. Gerçek bir kurulumda buna karşılıklı TLS (mTLS) eklenir.

**Core işlemleri.** Liste geliştirme sırasında genişler; her satır bir ya da birkaç işlemdir.

| İşlem | Çağıran | Ne yapar | Faz |
|---|---|---|---|
| `AuthenticateApiKey` | API | API anahtarının özetiyle işyerini bulur | 1a |
| `BeginIdempotentRequest`, `CompleteIdempotentRequest`, `ReleaseIdempotentRequest` | API | Tekrar gelen isteğin kaydı (5.6) | 1a |
| `CreateMerchant`, `GetMerchant`, `UpdateMerchantDetails`, `SaveReturnDomains` | API | Üye işyeri ve izinli dönüş adresleri | 1a |
| `CreateApiKey`, `ListApiKeys`, `RevokeApiKey` | API | API anahtarları | 1a |
| `CreateSession` | API | Ödeme oturumu açar (TX-1) | 1a |
| `GetSession`, `ListPayments`, `GetPayment`, `GetRefund` | API | Durum ve liste sorguları | 1a |
| `GetCheckoutPage`, `GetCheckoutStatus` | CHECKOUT | Ödeme sayfasının bilgileri ve son durum | 1a |
| `StartAttempt` | POSWS | Denemeyi ve maskeli kartı yazar (TX-2) | 1a |
| `GetAttemptForReturn` | POSWS | 3DS dönüşünün ait olduğu denemeyi ve terminali getirir | 1a |
| `RecordAuthentication` | POSWS | 3DS sonucunu değerlendirir; uygunsa banka işlemini `Sent` yazar (TX-3) | 1a |
| `BeginCapture`, `BeginVoid`, `CreateRefund` | POSWS | Kuralları kontrol eder, banka işlemini `Sent` yazar | 1a |
| `CompleteBankTransaction` | POSWS | Banka sonucunu ve ona bağlı her şeyi yazar (TX-4) | 1a |
| `GetBankTransaction`, `RecordInquiry` | POSWS | Belirsiz işlemin sorgusu | 1a |
| `SaveBank` | API | Banka ayarları (6.9) | 1a |
| `SaveTerminal` | POSWS | Terminali şifreli sırlarıyla yazar | 1a |
| `SaveWebhookEndpoint`, `RotateWebhookSecret`, `ListWebhookEvents`, `ResendWebhookEvent` | API | Webhook ayarları ve kayıtları | 1a |
| `StartJob`, `FinishJob` | WORKER | Günlük işlerin tekil çalışma kaydı (12) | 1a |
| `MarkStaleTransactions`, `ClaimDueInquiries`, `ExpireSessions`, `ClaimExpiredPreAuths`, `CleanupTemporaryRecords` | WORKER | Belirsiz işlemler, süre dolumları ve temizlik (12) | 1a |
| `ClaimDueWebhooks`, `RecordWebhookDelivery` | WORKER | Webhook kuyruğu (11) | 1a |
| `RegisterSubmerchant`, `ChangeSubmerchantStatus`, `ProposeBankAccount`, `SaveFeePlan`, `SaveSettlementSetting` | API | Alt satıcı, IBAN, komisyon, N | 1b |
| `PreparePayoutDay`, `CreatePayout`, `ClaimDuePayouts` | WORKER | Ödeme günü; talimat taraf başına ayrı transaction'dır (10.3) | 1b |
| `BeginPayoutSend`, `RecordPayoutResult`, `RecordAccountMovements` | POSWS | EFT talimatı ve hesap hareketleri | 1b |
| `ListAgedNegativeBalances`, `TransferNegativeBalance`, `RunInvariantChecks` | WORKER | Eksi bakiye ve günlük kontroller | 1b |
| `CreateApprovalRequest`, `DecideApprovalRequest`, `ListAlerts` | API | Dört göz ve alarmlar (14.3, 16) | 1b |
| `ImportSettlementFile` | POSWS | Doğrulanmış günsonu dosyasının satırlarını yazar | 1c |
| `MatchSettlementFile`, `RunCashReconciliation`, `RunLedgerReconciliation` | WORKER | Mutabakat (13) | 1c |
| `ResolveDifference` | API | Fark çözümü | 1c |

### 4.6 PSP.POSWS: bankalara giden tek kapı (K75, K79)

Bankalarla ve EFT ile konuşan tek uygulamadır. Veritabanı yoktur: bankaya göndermeden önce ve yanıt geldikten sonra kaydı core'a yazdırır.

PSP.POSWS'te **iş kuralı yoktur**, yalnızca çeviri vardır: ortak isteği bankanın mesajına, bankanın yanıtını ortak sonuca çevirir. Kalan tutar, durum ya da süre kontrolünü core yapar; core'un hata kodu çağırana değiştirilmeden iletilir. Her altyapının adaptörü kendi klasöründedir (`Garanti`, 1c'de `NestPay`), EFT bağlantısı da ayrı bir klasördür (`Eft`, 1b).

| İşlem | Çağıran | Ne yapar | Faz |
|---|---|---|---|
| `Start3D` | CHECKOUT | Kartı alır, denemeyi yazdırır, 3D formunun alanlarını döner | 1a |
| `Complete3D` | CHECKOUT | Banka dönüşünü doğrular, provizyonu gönderir, sonucu yazdırır | 1a |
| `Capture`, `Refund` | API | Çekim ve iade | 1a |
| `Void` | API, WORKER | İptal; worker yalnızca süresi dolan ön provizyon için çağırır | 1a |
| `Inquire` | WORKER | Belirsiz işlemi bankaya sorar | 1a |
| `SaveTerminal` | API | Banka şifrelerini şifreler, core'a yazdırır | 1a |
| `SendPayout`, `InquirePayout`, `FetchStatement` | WORKER | EFT talimatı, sonucu ve hesap hareketleri | 1b |
| `ImportSettlementFiles` | WORKER | Günsonu dosyalarını okur, özetini ve toplamlarını doğrular, satırları core'a yazdırır | 1c |

**Örnek: iade.** İki core çağrısının arasında banka çağrısı vardır; her core çağrısı ayrı bir transaction'dır.

```
 İşyeri              PSP.API            PSP.POSWS                      PSP.CORE                    Banka
    |-- iade isteği --->|                   |                              |                         |
    |                   |-- Refund -------->|                              |                         |
    |                   |                   |-- CreateRefund ------------->| kural + işlem Sent      |
    |                   |                   |<-- sipariş no, terminal -----|                         |
    |                   |                   |-- iade mesajı ---------------------------------------->|
    |                   |                   |<-- Code = 00 ------------------------------------------|
    |                   |                   |-- CompleteBankTransaction -->| sonuç + defter          |
    |                   |<-- sonuç ---------|                              |                         |
    |<-- 200 -----------|                   |                              |                         |
```

**Kurallar:**

- **TK-32:** Para hareketi doğuran bir istek, core "gönderebilirsin" (`proceed`) demeden bankaya gönderilmez (K47). Core yanıt vermiyorsa bankaya hiçbir istek gitmez. Banka işlem numarasını POSWS üretir ve bu istekle gönderir. Aynı iş için başka bir numarayla gelen ikinci isteğe core mevcut durumu döner ve "gönderme" der; böylece iki kez gelen bir 3DS dönüşü iki provizyon üretmez.
- **TK-33:** Çağıran uygulama bağlantıyı kapatsa bile POSWS başladığı banka çağrısını ve sonucun yazılmasını yarıda bırakmaz.
- **TK-34:** Sonucu yazdıran core isteği, core'a ulaşana kadar kısa aralıklarla tekrarlanır. Banka işlem no ile idempotenttir (TK-30), ikinci kez yazılmaz. İşlem bu arada kurtarma işiyle `Uncertain` olduysa gelen sonuç yine yazılır; kesinleşmiş bir işlemin sonucu değişmez.
- **TK-35:** PSP.API ve PSP.CHECKOUT, POSWS'e giden para hareketi isteğini otomatik tekrarlamaz. Yanıt gelmezse PSP.API kaydı core'dan idempotency anahtarıyla okuyup güncel durumu döner; ödeme sayfası "İşleminiz kontrol ediliyor" ekranına geçer.
- Dıştaki zaman aşımı içtekinden uzundur: banka 30 sn, POSWS'ten core'a 5 sn, PSP.API ve PSP.CHECKOUT'tan POSWS'e 45 sn. Testlerde kısaltılır.

**Ara adımda bağlantı koparsa:**

| Nerede koptu | Bankaya istek gitti mi | Ne olur |
|---|---|---|
| POSWS, core'a "önce yaz" isteğini ulaştıramadı | Hayır | İstek hatayla döner. Core yazmış ama yanıtı kaybolmuşsa POSWS işlemi `NotSent` olarak yazdırmayı dener (TK-34); bu da olmazsa `Sent` satırı kurtarma işiyle bulunur ve sorguyla kapanır (12) |
| POSWS bankaya hiç bağlanamadı | Hayır | İşlem `NotSent` olur; provizyonda alıcı yeniden deneyebilir (6.2, 6.4) |
| Bankadan yanıt gelmedi | Bilinmiyor | İşlem `Uncertain` olur, sorgu döngüsü başlar (6.5) |
| Banka yanıtladı, sonuç core'a yazılamadı | Evet | Yazma tekrarlanır (TK-34). Olmazsa ya da POSWS çökerse `Sent` satırı `Uncertain` olur, gerçek sonuç bankaya sorularak bulunur |
| PSP.API ya da PSP.CHECKOUT, POSWS'in yanıtını alamadı | Bilinmiyor | TK-35 uygulanır |


## 5. Ortak Teknik Kurallar

### 5.1 Para ve oran

- Tutarlar mevcut `Money` ile tutulur: `long` kuruş + para birimi. Faz 1'de para birimi her zaman `TRY`'dir (K4).
- **Oran** (`Rate`) yeni bir değer nesnesidir: baz puan cinsinden tam sayı. %2,49 = 249, %1,70 = 170 (K51).
- Bir tutara oran uygulanması: `(tutar × baz puan + 5.000) / 10.000`, tam sayı bölmesi. Bu, pozitif tutarlarda kuruşa yarım yukarı yuvarlamadır (K38).
  - Örnek: 25.000 kuruş × 249 = 6.225.000 → (6.225.000 + 5.000) / 10.000 = 623 kuruş = 6,23 TL (iş analizi İK-41).
- **TK-06:** Oran yalnızca pozitif tutara uygulanır. İade gibi eksi yönlü hareketlerde hesap pozitif tutar üzerinden yapılır, işaret sonra verilir. Böylece eksi sayılarda yuvarlama yönü belirsizliği oluşmaz.
- Komisyon planı = oran + sabit ücret (`Money`). İki ondalıktan hassas oran gerekirse ölçek tek yerde değiştirilir.
- Taşma sınırı: en büyük tutar (1.000.000.000 kuruş) × 10.000 = 10¹³, `long` sınırının çok altındadır.

### 5.2 Kimlikler

| Kimlik | Biçim | Neden |
|---|---|---|
| Birincil anahtarlar | UUIDv7 (`Guid.CreateVersion7()`) | Kayıt yazılmadan önce uygulamada üretilebilir; "önce yaz, sonra gönder" (K47) ve idempotent core işlemleri (TK-30) buna dayanır. Tablonun fiziksel sırası değildir (5.8) |
| URL'deki belirteçler (ödeme oturumu, 3DS dönüşü) | 32 bayt kriptografik rastgele, Base64Url | Tahmin edilemez olmalı. UUIDv7 oluşturulma zamanını sızdırır ve rastgele kısmı daha kısadır |
| Banka sipariş numarası | Denemeye ait UUIDv7'nin 32 karakterlik onaltılık hali | Garanti `OrderID` en fazla 36 bayt [RESMİ]. Her denemede yenidir (K49) |
| Webhook olay numarası | UUIDv7 | İşyeri tekrarları bununla ayıklar (İK-61) |

### 5.3 Zaman ve iş günü

- **TK-07:** Kod, saati yalnızca `TimeProvider` üzerinden okur. Domain metotları "şimdi"yi parametre olarak alır (mevcut `Payment.Expire(now)` gibi). `DateTimeOffset.UtcNow` doğrudan kullanılmaz.
- Veritabanında tüm anlar `datetimeoffset` tipinde ve UTC olarak saklanır. İş tarihleri (çekim tarihi T, vade, ödeme günü, günsonu tarihi) `date` tipindedir ve **Europe/Istanbul** saatine göre hesaplanır (FOG-2).
- **Günsonu tarihi ve T (G14):** Bir banka işleminin günsonu tarihi, işlemden sonraki ilk günsonu saatinin tarihidir (saat banka ayarıdır, 6.9). Satışta ve çekimde çekim tarihi T budur. Örneğin günsonu 23:00'teyse 22:30'daki çekimde T aynı gün, 23:30'daki çekimde ertesi gündür. İptal ve iade kontrolleri de aynı hesabı kullanır (6.6). İşlemin anı, bankanın döndürdüğü `ProvDate`'tir; yanıtta saat yoksa isteğin gönderildiği andır. Böylece 22:59'da gönderilip sonucu 23:05'te sorguyla öğrenilen işlem de bankadaki günsonuna yazılır.
- `IBusinessCalendar`: bir tarihin iş günü olup olmadığı ve "T'den sonraki N. iş günü" hesabı. Faz 1'de Pazartesi–Cuma (İK-53). Resmi tatiller için ileride bir tablo eklenebilir.
- T + N hesabı: T'den sonraki iş günleri sayılır. T Cuma, Cumartesi ya da Pazar ise N = 3 için vade Çarşamba'dır.

### 5.4 Hata modeli

Mevcut ProblemDetails yapısı ve `code` uzantısı korunur. Kodlar PSP.CONTRACTS'ta tanımlıdır, core'da üretilir; PSP.POSWS ve PSP.API aynı kodu değiştirmeden iletir. Yeni hata kodlarından bazıları:

| Kod | Kural |
|---|---|
| `idempotency_key_required` | FOG-3 |
| `currency_not_supported` | K4 |
| `return_url_not_allowed` | İK-05 |
| `marketplace_share_below_fee` | İK-08 |
| `submerchant_not_active` | İK-09 |
| `preauth_not_allowed_for_marketplace` | İK-10, K34 |
| `session_expired`, `session_not_open` | İK-11, iş analizi 5.3 |
| `attempt_limit_reached` | İK-12 (10 denemeden sonra yeni deneme; oturum kapanır) |
| `batch_closed` | İK-23 (iptal yerine iade yapılmalı) |
| `void_required` | İK-27 (günsonundan önce tam tutar: iade yerine iptal yapılmalı) |
| `refund_period_expired` | İK-31 |
| `refund_exceeds_item_remaining` | İK-28 |
| `operation_in_progress` | Ödemede sonucu beklenen bir banka işlemi var (6.5) |
| `operation_not_supported_by_bank` | Banka bu işlemi desteklemiyor (K69) |
| `concurrent_modification` | İyimser kilit çakışması (5.5) |

### 5.5 Eşzamanlılık

- **TK-08:** Durum değiştiren her aggregate (ödeme oturumu, ödeme, iade, ödeme talimatı, alt satıcı) bir `rowversion` kolonunu iyimser kilit belirteci olarak kullanır: kayıt okunduktan sonra değişmişse yazma başarısız olur ve istek `409 concurrent_modification` alır; istemci aynı idempotency anahtarıyla tekrar dener. İade kaydı yazılırken ödeme satırındaki ayrılmış iade tutarı da güncellenir (6.6); böylece aynı ödemeye aynı anda gelen iki iade aynı `rowversion` üzerinde çakışır. Aynı nedenle kart gönderimi (TX-2) ve 3DS sonucunun yazılması (TX-3) oturum satırını da günceller; ikisi aynı anda gelirse biri çakışma alır ve oturumun son haline göre yeniden değerlendirilir.
- **TK-09:** Kod içi kontroller tek başına yeterli sayılmaz. Para açısından kritik kurallar ayrıca veritabanı kısıtıyla korunur (6.5'teki tablo).
- **Taraf kilidi:** Aynı taraf için hakediş işlemleri (talimat oluşturma, aktarım, mahsup) sıraya sokulur. Bunun için SQL Server'ın hazır uygulama kilidi (`sp_getapplock`, transaction'a bağlı) taraf numarasıyla alınır. SQL Server'ın kendi işlevidir, projede yazılan bir prosedür değildir (K73). Kilit transaction kapanınca kendiliğinden kalkar.

### 5.6 Idempotency

- **TK-10:** Para hareketi doğuran uçlarda `Idempotency-Key` başlığı zorunludur; yoksa `400 idempotency_key_required` (FOG-3). Mevcut filtre başlık yoksa isteği geçiriyor; bu değişir.
- **TK-11:** Idempotency iki katmanda uygulanır:
  1. **HTTP katmanı** (PSP.API'deki mevcut filtre): aynı anahtarla gelen istek, kaydedilmiş yanıtı tekrar döner. Filtre kaydı core işlemleriyle tutar (`BeginIdempotentRequest`, `CompleteIdempotentRequest`). Mevcut kayıt `(işyeri, anahtar)` ile tekildir ve `merchant_id` claim'i olmayan operasyon token'ında hata verir; 1b'de kaydın sahibi işyeri ya da operasyon kullanıcısı olur.
  2. **İş kaydı katmanı:** anahtar iş kaydında da saklanır ve tekil indeksle korunur: oturumda `(işyeri, anahtar)`, iadede `(ödeme, anahtar)`. Filtre bir hata sonrası kaydını silse bile, tekrar gelen istek yeni bir oturum ya da iade üretmez, mevcut kaydın güncel durumunu döner.
- **Yarım kalan istek:** Süreç istek sırasında çökerse kayıt `InProgress` kalır ve mevcut kod aynı anahtara 24 saat boyunca `409` döner. Bu yüzden `InProgress` kayda, banka zaman aşımından (TK-16) uzun ama kısa bir kilit süresi verilir (ör. 2 dakika); süresi geçen kayıt yok sayılır. Tekrar gelen istekte oturum ve iadeyi iş kaydındaki anahtar, çekim ve iptali ödemenin durumu ve 6.5'teki kısıtlar korur.

### 5.7 Loglama

- **TK-12:** Kart numarası, CVV ve 3DS şifresi hiçbir log, hata mesajı, iz (trace) etiketi ya da veritabanı kaydında yer almaz. API anahtarı, servis anahtarı, webhook gizli anahtarı, banka şifreleri ve terminal anahtarları log, hata mesajı ve iz etiketinde yer almaz; veritabanında yalnızca API anahtarının özeti ve diğerlerinin şifreli hali bulunur (FOG-5, K54, K68). Ayrıntı: 15.1 ve 15.3.
- Loglar yapılandırılmıştır (JSON) ve her kayıt bir korelasyon kimliği taşır. Kimlik (`traceparent`) uygulamadan uygulamaya iletilir; bir isteğin API, POSWS ve core'daki kayıtları birlikte görülür. Ödeme akışında banka sipariş numarası da log alanı olarak eklenir; bu, PSP ve simülatör loglarını birleştirmenin anahtarıdır.

### 5.8 SQL Server kuralları (K71, K76, K77)

**Adlar:**

| Nesne | Kural | Örnek |
|---|---|---|
| Şema | Küçük harf, modül adı (4.3) | `payments`, `ledger` |
| Tablo | İngilizce, tekil, PascalCase | `payments.PaymentSession` |
| Kolon | İngilizce, PascalCase | `MerchantId`, `BankOrderId`, `CreatedAt` |
| Birincil ve yabancı anahtar | `PK_`, `FK_` öneki | `PK_Payment`, `FK_Refund_Payment` |
| İndeks ve kontrol | `UX_` tekil, `IX_` normal, `CK_` kontrol | `UX_Payment_SessionId` |

SQL Server'ın ayrılmış kelimeleri (`Transaction`, `Plan`, `Percent`, `Rule`, `Key`, `Order`, `User`) tablo ve kolon adı olarak kullanılmaz. Bu yüzden `BankTransaction`, `FeePlan`, `RateBps`, `PostingRule`, `LineNumber` gibi adlar seçilir.

**Veri tipleri:**

| Veri | Tip |
|---|---|
| Kimlik | `uniqueidentifier` (UUIDv7) |
| Tutar | `bigint`, kuruş; oran `int`, baz puan |
| An, iş tarihi | `datetimeoffset` (UTC), `date` |
| Durum ve tip | `varchar(30)`; kodda enum, veritabanında adı yazılır (en uzunu `AwaitingAuthentication`, 22 karakter) |
| Kod, sipariş no, özet, belirteç | `varchar`, büyük-küçük harfe duyarlı karşılaştırma |
| Ad, açıklama | `nvarchar` |
| JSON (webhook gövdesi, onay talebi içeriği, denetim izi) | `nvarchar(max)` + `ISJSON` kontrolü |

**Kurallar:**

- **TK-36 (karşılaştırma düzeni):** Veritabanı `Latin1_General_100_CI_AS_SC` ile açıkça oluşturulur; sunucunun varsayılanına bırakılmaz. Türkçe düzende (`Turkish_CI_AS`) `I` ile `i` farklı harf sayıldığı için `merchantid` yazan bir sorgu `MerchantId` kolonunu bulamaz. Kod, sipariş no, özet ve belirteç kolonları `Latin1_General_100_BIN2` ile harfe duyarlıdır; ada göre aranan Türkçe metin kolonları `Turkish_100_CI_AS_SC` alır.
- **TK-37 (okuma):** `READ_COMMITTED_SNAPSHOT` açıktır; okuyan yazanı, yazan okuyanı bekletmez. PostgreSQL'de varsayılan davranış budur, SQL Server'da açılması gerekir. Core açılışta bu ayarı ve karşılaştırma düzenini kontrol eder, yanlışsa başlamaz.
- **TK-38 (tablo sırası):** Sürekli büyüyen tablolarda (banka işlemi, yevmiye, webhook) birincil anahtar UUIDv7'dir ama tablo ona göre dizilmez; `Seq bigint IDENTITY` kolonu kümelenmiş (clustered) indekstir. SQL Server `uniqueidentifier` değerlerini kendi sırasına göre karşılaştırdığı için UUIDv7'nin zaman sırası indekste korunmaz (ölçüm: 19.4).
- **TK-39 (filtreli indeks):** Filtreli tekil indekslerin koşulu yalnızca `IN (...)` ya da `<> ... AND <> ...` biçiminde yazılır; SQL Server filtrede `OR` ve `NOT IN` kabul etmez. Tekil indekste iki boş (`NULL`) değer aynı sayılır; bu yüzden boş olabilen kolonda filtreye `IS NOT NULL` eklenir. Tekil ihlal 2601 ve 2627 hata numaralarıyla tanınır ve domain hata koduna çevrilir.
- **TK-40 (kuyruk):** Kuyruk satırları `UPDLOCK, READPAST, ROWLOCK` ipuçlarıyla seçilir ve `LeaseUntil` kolonuyla kiralanır. İki worker aynı satırı alamaz ve birbirini beklemez. Worker çökerse kira süresi dolunca satır yeniden alınır.
- **TK-41 (geçici hata):** Kilitlenme (deadlock) ve bağlantı kopması gibi geçici hatalarda core işlemi transaction'ın başından yeniden çalıştırılır, ortasından devam edilmez. İşlemler idempotent olduğu için güvenlidir (TK-30).
- **Kullanıcılar:** Core'un çalışma kullanıcısı tablo oluşturamaz; `ledger` şemasında yalnızca okuma ve ekleme yetkisi vardır. Şemayı ayrı bir kullanıcı değiştirir: `PSP.CORE --migrate` komutu migration'ları uygulayıp kapanır. Aspire'da bu adım core'dan önce kendiliğinden çalışır.
- **EF Core migration'ları:** Şema değişiklikleri migration ile yönetilir. Defter tabloları istisnadır; nedeni 8.2'dedir.

## 6. Ödeme Oturumu, 3D Secure ve Provizyon (Faz 1a)

### 6.1 Domain modeli

```
PaymentSession 1 ── * PaymentAttempt 1 ── 0..1 PaymentCardDetail
      │                     └── 0..1 BankTransaction (Sale / PreAuth)
      └── 0..1 Payment 1 ── * BankTransaction (PostAuth / Void / Refund)
                       1 ── * Refund 1 ── 1 BankTransaction
                       1 ── * PaymentItem
```

| Varlık | Yeni / mevcut | Anlamı |
|---|---|---|
| `PaymentSession` | Yeni | İş analizindeki ödeme oturumu. Sepet, tutar, işlem tipi, dönüş adresi, komisyon kopyası (1b), denemeler |
| `PaymentAttempt` | Mevcut, oturuma taşınır | Tek bir kart denemesi. Banka sipariş numarası, maskeli kart, alıcının IP adresi, 3DS sonucu |
| `PaymentCardDetail` | Mevcut | İlk 6, son 4, marka |
| `PaymentCustomer`, `PaymentAddress` | Mevcut, oturuma taşınır | Alıcı adı, e-postası ve adresleri; hepsi isteğe bağlı olur (6.7) |
| `Payment` | Mevcut, sadeleşir | Başarılı provizyon ya da satış sonrası oluşan finansal kayıt |
| `PaymentItem` | Mevcut, genişler | Sepet kalemi. 1b'de alt satıcı, satıcı payı ve iade edilen tutar eklenir |
| `BankTransaction` | Mevcut `Transaction`; yeniden adlandırılır ve genişler (ödeme bağı eklenir, deneme bağı isteğe bağlı olur; işlem tipleri yukarıdaki şemaya, durumlar aşağıdaki banka işlemi tablosuna göre değişir) | Bankaya giden her finansal istek ve sonucu. Mutabakatın PSP tarafındaki kaydı |
| `Refund` | Yeni | İade isteği, durumu ve kalem dağılımı |

**Kodda İngilizce adlar korunur** (mevcut kod düzeni). İş analizindeki Türkçe durum adları aşağıdaki eşlemelerle izlenir.

**Ödeme oturumu (iş analizi 5.3):**

| İş analizi | Kod | Not |
|---|---|---|
| `AÇIK` | `Open` | |
| `3DS_BEKLİYOR` | `AwaitingAuthentication` | Aktif bir deneme var |
| `BELİRSİZ` | `Uncertain` | Provizyon yanıtı alınamadı |
| `TAMAMLANDI` | `Completed` | Bir `Payment` oluştu (İK-13) |
| `BAŞARISIZ` | `Failed` | 3 deneme hakkı bitti ya da 10 denemeden sonra yeni deneme istendi (İK-12) |
| `SÜRESİ_DOLDU` | `Expired` | 30 dakika doldu |

**Deneme (yeni teknik durumlar):**

| Durum | Anlamı | Hak düşer mi |
|---|---|---|
| `Created` | Kart ön doğrulamadan geçti, 3D formu tarayıcıya verildi | — |
| `Abandoned` | Alıcı 3DS sayfasından dönmeden yeni deneme başlattı ya da sınıra takıldığı için başlatamadı | Hayır; toplam 10 deneme sınırına girer (G8) |
| `AuthenticationFailed` | 3DS sonucu `TAM` değil ya da dönüş imzası geçersiz | Evet |
| `AuthorizationSent` | Provizyon isteği yazıldı, bankaya gönderiliyor | — |
| `Succeeded` | Banka onayladı | — |
| `Declined` | Banka reddetti ya da sorgu işlemi bulamadı | Evet |
| `NotSent` | Bankaya bağlanılamadı, istek hiç gitmedi (A7) | Hayır; toplam 10 deneme sınırına girer |
| `Uncertain` | Yanıt alınamadı, sorgu bekliyor | — |

Bir oturumda en fazla 3 başarısız ve toplam 10 deneme olabilir (İK-12, G8). 10 denemeden sonra yeni kart gönderilirse (G19):

- Deneme yazılmaz; açık deneme varsa `Abandoned`, oturum `Failed` olur ve `session.failed` olayı yazılır. Bu değişiklik kaydedilir, istek `attempt_limit_reached` hatası alır. Alıcı, 3 deneme hakkı bittiğindeki gibi işyerine başarısız sonuçla döndürülür.
- 3DS sayfasında kalmış son denemenin dönüşü artık provizyona gitmez (6.3 kontrol 2).
- Sonucu beklenen bir provizyon varken oturum kapanmaz, istek yalnızca reddedilir (İK-18). Süresi dolmuş oturumda bu kural değil süre kuralı uygulanır (İK-11).

**Ödeme (iş analizi 6.6):**

| İş analizi | Kod | Mevcut koddaki karşılığı |
|---|---|---|
| `PROVİZYONLU` | `Authorized` | `Authorized` |
| `ÇEKİLDİ` | `Captured` | `Captured` |
| `KISMİ_İADE` | `PartiallyRefunded` | `PartiallyRefunded` |
| `İADE_EDİLDİ` | `Refunded` | `Refunded` |
| `İPTAL_EDİLDİ` | `Voided` | `Voided` (anlamı genişler: mevcut kod yalnızca `Authorized` ödemeyi iptal ediyor, artık günsonundan önce `Captured` ödeme de iptal edilebilir) |
| `SÜRESİ_DOLDU` | `Expired` | `Expired` (anlamı değişir: artık provizyonun 6 günde çekilmemesi) |
| — | `Pending`, `Failed` kaldırılır | Bu durumlar artık oturuma ait |

**İade (iş analizi 7.2):**

| İş analizi | Kod | Not |
|---|---|---|
| `BEKLİYOR` | `Pending` | İade yazıldı, banka işlemi `Sent`, sonuç bekleniyor |
| `BELİRSİZ` | `Uncertain` | Yanıt alınamadı, sorgu bekliyor |
| `BAŞARILI` | `Succeeded` | Banka onayladı |
| `BAŞARISIZ` | `Failed` | Banka reddetti ya da istek bankaya ulaşmadı (`NotSent`) |

**İşlem tipi:** Mevcut `CaptureMethod` korunur. `Automatic` = `SATIŞ` (Garanti `sales`), `Manual` = `ÖN_PROVİZYON` (Garanti `preauth`).

**Banka işlemi:**

| Durum | Anlamı |
|---|---|
| `Sent` | İstek yazıldı, yanıt bekleniyor (K47) |
| `Approved` | Banka onay verdi (`Code = 00`) |
| `Declined` | Banka açıkça reddetti ya da sorgu işlemi bulamadı |
| `Uncertain` | Bağlantı kurulduktan sonra zaman aşımı ya da başka bir hata; sorgu bekliyor |
| `NotSent` | Bağlantı hiç kurulamadı; istek bankaya ulaşmadı |

Banka işleminde saklanan alanlar: tip, tutar, banka ve terminal, banka sipariş numarası, gönderim ve tamamlanma zamanı, `Code`, `ReasonCode`, mesaj, `RetrefNum`, `AuthCode`, `BatchNum`, `SequenceNum`, `ProvDate`, günsonu tarihi (5.3), bir sonraki sorgu zamanı ve sorgu sayısı.

Bankayla alınıp verilen mesajlar ayrı bir tabloda (`payments.BankMessage`) saklanır. PSP.POSWS mesajı core'a göndermeden önce 3DS doğrulama verisini (`cavv`, `md`, `xid`), altyapıda hangi alanda taşınırsa taşınsın maskeler (TK-15; Garanti'de `Secure3D` bloğundaki `AuthenticationCode`, `Md` ve `TxnID`). Mesajda açık giden banka şifresi (ör. NestPay'de `Password`) de maskelenir (TK-12). Garanti'nin 3D sonrası provizyon, iptal, iade ve sorgu mesajları kart numarası içermez (6.4).

**Komisyon kopyası (K41, 1b):** Komisyon planı oturum açılırken oturuma kopyalanır; ödeme ve iadeleri bu kopyayı kullanır (G19). İK-08 kontrolü de oturum açılırken yapıldığı için, oturum açıkken oran değişse bile kontrol ile hesap aynı oranla yapılır. Geçerli komisyon planı olmayan işyerinin oturum isteği reddedilir (İK-02).

### 6.2 Ana akış

```
Tarayıcı           PSP.CHECKOUT             PSP.POSWS                      PSP.CORE                 SIM.BANKS
    |-- POST kart ------>|                      |                              |                        |
    |                    | ön doğrulama         |                              |                        |
    |                    |-- Start3D (kart) --->|                              |                        |
    |                    |                      |-- StartAttempt ------------->| TX-2: deneme           |
    |                    |                      |<-- sipariş no, terminal -----|                        |
    |                    |<-- form alanları ----|                              |                        |
    |<-- otomatik form --|                      |                              |                        |
    |-- POST gt3dengine (kart + secure3dhash) --------------------------------------------------------->|
    |<-- 3DS sayfası (SİMÜLASYON ORTAMI) ---------------------------------------------------------------|
    |-- tek kullanımlık şifre ------------------------------------------------------------------------->|
    |<-- otomatik form (mdstatus, hash, hashparams) ----------------------------------------------------|
    |-- 3ds/return ----->|                      |                              |                        |
    |                    |-- Complete3D ------->|                              |                        |
    |                    |                      |-- GetAttemptForReturn ------>|                        |
    |                    |                      | imza, sipariş no, 3DS sonucu |                        |
    |                    |                      |-- RecordAuthentication ----->| TX-3: işlem Sent       |
    |                    |                      |-- XML sales (md, cavv, eci) ------------------------->|
    |                    |                      |<-- Code = 00 -----------------------------------------|
    |                    |                      |-- CompleteBankTransaction -->| TX-4: ödeme, defter    |
    |                    |<-- sonuç ------------|                              |                        |
    |<-- işyerine dön ---|                      |                              |                        |
```

| # | Adım | Süreç | Core işlemi |
|---|---|---|---|
| 1 | İşyeri `POST /api/v1/payment-sessions` ile oturum açar. 1a'da İK-04, İK-05 ve İK-11, 1b'de ayrıca İK-06…10 kontrol edilir ve komisyon planı kopyalanır | PSP.API | `CreateSession` (TX-1) |
| 2 | Alıcı ödeme sayfası adresine yönlendirilir (`/pay/{belirteç}`) | PSP.CHECKOUT | `GetCheckoutPage` |
| 3 | Alıcı kartı girer. Luhn, son kullanma tarihi, CVV uzunluğu kontrol edilir. Hata varsa deneme oluşmaz (A1) | PSP.CHECKOUT | — |
| 4 | Kart, POSWS'e `Start3D` ile verilir. Deneme `Created` olarak yazılır: banka sipariş numarası, maskeli kart, alıcının IP adresi, 3DS dönüş belirteci. Oturum `AwaitingAuthentication` olur. 10 denemeden sonra gelen istekte deneme yazılmaz, oturum `Failed` olur (6.1) | PSP.POSWS | `StartAttempt` (TX-2) |
| 5 | POSWS form alanlarını ve `secure3dhash`'i hazırlar. Ödeme sayfası bunları, Garanti 3D motoruna kendiliğinden gönderilen bir HTML formu olarak döner. Kart verisi bu yanıt dışında hiçbir yere yazılmaz | PSP.POSWS, PSP.CHECKOUT | — |
| 6 | Simülatör 3DS sayfasını gösterir, alıcı şifreyi girer, simülatör sonucu PSP'nin dönüş adresine form POST'u ile gönderir | SIM.BANKS | — |
| 7 | Dönüş, POSWS'e `Complete3D` ile verilir. POSWS denemeyi ve terminali core'dan alır, imzayı ve alanları doğrular (6.3) | PSP.POSWS | `GetAttemptForReturn` |
| 8 | Ortak 3DS sonucu core'a bildirilir. Core sonucu, oturumun süresini ve denemenin durumunu kontrol eder. Uygunsa banka işlemi `Sent`, deneme `AuthorizationSent` olarak yazılır ve **commit edilir**. 3DS `TAM` değilse deneme `AuthenticationFailed` olur ve akış biter | PSP.CORE | `RecordAuthentication` (TX-3) |
| 9 | Provizyon isteği gönderilir. Bu sırada açık transaction yoktur | PSP.POSWS | — |
| 10 | Sonuç yazılır. Onayda: `Payment` oluşur, oturum `Completed` olur, 1b'de tahsis, yevmiye ve hakediş kalemleri, webhook olayı. Hepsi tek transaction'dır. Bankaya hiç bağlanılamadıysa deneme `NotSent`, oturum yeniden `Open` olur ve alıcı kartını yeniden girebilir (A7) | PSP.CORE | `CompleteBankTransaction` (TX-4) |
| 11 | Alıcı, işyerinin dönüş adresine oturum numarası ve sonuçla yönlendirilir. Bu bilgi güvenilir değildir (İK-16) | PSP.CHECKOUT | — |

**TK-13:** Banka çağrısı sırasında açık veritabanı transaction'ı ya da satır kilidi tutulmaz (K47). Her core işlemi yanıt dönmeden önce transaction'ını kapattığı ve core bankaya istek göndermediği için (TK-29) bu kural yapıdan gelir.

### 6.3 3DS dönüşünün doğrulanması

Banka dönüşü, alıcının tarayıcısı üzerinden gelir. Bu yüzden içeriği alıcı tarafından değiştirilebilir ve her alanı doğrulanmalıdır. Resmi Garanti sayfası da tutarın formdan değil işyerinin kendi kaydından alınmasını ister [RESMİ].

| # | Kontrol | Nerede | Başarısızlıkta |
|---|---|---|---|
| 1 | URL'deki dönüş belirteciyle deneme bulunur | Core | 404, güvenlik olayı |
| 2 | Deneme `Created` durumunda olmalıdır. Aynı dönüş ikinci kez gelirse (sayfa yenileme, çift POST) provizyon tekrar gönderilmez, mevcut sonuç gösterilir | Core | Mevcut sonuca yönlendirme |
| 3 | `hashparams` boş olmamalı ve listede en az `oid`, `mdstatus`, `cavv`, `eci` ve `md` bulunmalıdır. Listedeki alanlar sırayla birleştirilir, sona mağaza anahtarı eklenir, banka ayarındaki algoritmayla özetlenir ve `hash` ile sabit zamanlı karşılaştırılır (K57) | POSWS | Deneme `AuthenticationFailed`, güvenlik olayı (A6) |
| 4 | İmzanın kapsadığı `oid`, denemenin banka sipariş numarasına eşit olmalıdır. `orderid` ve `txnamount` resmi örnekte imzaya girmez, tek başına kanıt sayılmaz; yine de beklenen değerlerle karşılaştırılır | POSWS | Aynı |
| 5 | Ham 3DS değeri (`mdstatus`) ortak sonuca çevrilir (6.4) ve ham değerle birlikte saklanır (İK-75) | POSWS | — |
| 6 | Ortak sonuç `TAM` değilse provizyon gönderilmez (K37) | Core | Deneme `AuthenticationFailed` |
| 7 | Oturumun süresi dolmuşsa provizyon gönderilmez | Core | Deneme `AuthenticationFailed`, oturum `Expired` |

- Provizyona gönderilen tutar her durumda PSP'nin kendi kaydındaki tutardır; dönüşten gelen tutar hiçbir yerde kullanılmaz.
- `procreturncode` saklanır ama 3DS dönüşünde karar için kullanılmaz. Resmi sayfa bu alanı provizyon yanıtı olarak tanımlar ve kontrolünü, provizyonu bankanın yaptığı `3D_PAY` örneğinde verir. 3D Model'de provizyon ayrı bir istekle yapıldığı için karar, ortak 3DS sonucu ve provizyon yanıtındaki `Code` ile verilir. Alanın 3D Model dönüşündeki değeri [DOĞRULANMADI].

- **TK-14:** 3DS dönüş uç noktası çerezlere dayanmaz. Bankadan gelen POST siteler arası bir istektir; `SameSite=Lax` çerezler bu istekte tarayıcı tarafından gönderilmez. Deneme yalnızca URL'deki belirteçle bulunur.
- **TK-15:** `cavv`, `md` ve `xid` yalnızca provizyon isteğinde kullanılır. PSP.POSWS'in belleğinden çıkmaz, core'a gönderilmez, kalıcı yazılmaz. Süreç provizyondan önce çökerse kurtarma yolu sorgudur, yeniden gönderim değil (6.5).
- 3D Model'de para, PSP provizyon isteğini gönderene kadar hareket etmez. Bu yüzden geç gelen, terk edilmiş ya da süresi dolmuş bir dönüşü reddetmek güvenlidir.

### 6.4 Banka adaptörü sözleşmesi

Banka adaptörü PSP.POSWS'te bir arayüzdür (`IAcquirerGateway`), her altyapı için ayrı bir klasörde bir uygulaması vardır. Ödeme kuralları (core) yalnızca ortak alanları bilir; Garanti'ye ya da NestPay'e özgü hiçbir alan core'a geçmez (İK-73). Tek istisna, inceleme için olduğu gibi saklanan ham kodlar ve maskeli mesajlardır. Altyapı, banka ve terminal ayrımı 6.9'dadır.

| İşlem | Girdi | Çıktı |
|---|---|---|
| 3D formu hazırla | Deneme, kart verisi (bellekte), dönüş adresleri | Form adresi + alan listesi |
| 3DS dönüşünü çözümle | Bankadan gelen form alanları | İmza geçerli mi, sipariş no, tutar, ortak 3DS sonucu, ham değer, provizyon için doğrulama verisi |
| Provizyon / satış | Banka sipariş no, tutar, doğrulama verisi | Banka sonucu |
| Çekim | Asıl sipariş no, tutar | Banka sonucu |
| İptal | Asıl sipariş no, tutar | Banka sonucu |
| İade | Asıl sipariş no, tutar | Banka sonucu |
| Sorgu | Banka sipariş no, işlem tipi, tutar | Bulundu mu, durum, tutar, sorulan işlemin banka referansları (`RetrefNum`, `AuthCode`, `BatchNum`, varsa `ProvDate`) |

- Bankaya istek gönderen her işlemin girdisinde alıcının IP adresi de bulunur. IP, kart gönderiminde denemeye yazılır; çekim, iptal, iade ve sorgu alıcının tarayıcısı olmadan yapıldığı için bu kayıttan okunur. İncelenen bütün Garanti istek sayfalarında IP zorunludur ve en fazla 20 bayttır [RESMİ]; uzun yazılmış bir IPv6 adresi bu alana sığmaz (19.3).
- İptal ve sorguda tutar da gönderilir, çünkü `HashData` tutarı içerir (7.2).
- **Hangi sorgu:** Satış ve provizyon `orderinq` ile sorulur. Çekim, iptal ve iade asıl işlemin sipariş numarasını taşır (K49); `orderinq` bu numarayla satışı bulur ve iadeyi yanlışlıkla onaylı gösterebilir. Bu yüzden üçü, siparişin işlemlerini listeleyen `orderhistoryinq` ile sorulur [RESMİ]. Listede aynı tip ve tutarda, durumu onaylı ve `RetrefNum` değeri PSP'de kayıtlı olmayan bir işlem varsa sonuç onaydır; yoksa işlem bulunamamış ya da reddedilmiştir. Bir ödemede aynı anda tek bekleyen işlem olduğu için (6.5) sonuç başka bir işlemle karışmaz.
- Sorguyla onaylandığı öğrenilen işlemin banka referansları yanıttan alınıp banka işlemine yazılır; mutabakat onu `RetrefNum` ile eşler (13.2). Garanti `RetrefNum`, `AuthCode` ve `BatchNum` alanlarını iki sorguda da döner [RESMİ].

**Banka sonucu** üç değerlidir (K46): `Approved`, `Declined`, `Uncertain`, ayrıca `NotSent`. Hepsinde ham kodlar ve banka referansları (`RetrefNum`, `AuthCode`, `BatchNum`, `ProvDate`) döner.

| Durum | Sonuç |
|---|---|
| Banka yanıt verdi, `Code = 00` | `Approved` |
| Banka yanıt verdi, başka bir kod | `Declined` |
| Bağlantı kurulduktan sonra zaman aşımı | `Uncertain` |
| Bağlantı kurulduktan sonra kopma, 5xx, çözümlenemeyen yanıt | `Uncertain` |
| Bağlantı hiç kurulamadı | `NotSent` (istek bankaya ulaşmamıştır, para hareketi yoktur) |

- **TK-16:** Satış, provizyon, çekim, iptal ve iade istekleri **otomatik olarak tekrarlanmaz**. Yalnızca sorgu tekrarlanabilir. HTTP dayanıklılık katmanında finansal istemciler için retry politikası tanımlanmaz, yalnızca zaman aşımı tanımlanır (varsayılan 30 sn, testte 2 sn; bunun içinde bağlantı kurma en çok 5 sn). `NotSent` yalnızca bağlantının kurulamadığı kesinse yazılır; kesin değilse sonuç `Uncertain` olur.
- **TK-17:** Kart verisi adaptöre yalnızca "3D formu hazırla" işleminde, bellekte bir nesne olarak verilir. Bu nesnenin `ToString` ve varsayılan JSON çıktısı maskelidir. Kart numarasını açık yazan tek yer, PSP.CHECKOUT'tan PSP.POSWS'e giden `Start3D` isteğinin özel dönüştürücüsüdür; bu isteğin ve yanıtının gövdesi loglanmaz, bağlantı her ortamda HTTPS'tir.
- Garanti'de 3D sonrası provizyon isteği, kart numarası yerine 3DS doğrulama verisini (`Secure3D`: `AuthenticationCode`, `SecurityLevel`, `TxnID`, `Md`) ve `CardholderPresentCode = 13` taşır [RESMİ: 13 değeri; OSS: `Secure3D` alanları].

**Garanti ham 3DS değeri → ortak sonuç (İK-73, İK-74):**

| `mdstatus` | Ortak sonuç | Kaynak |
|---|---|---|
| `1` | `TAM` | OSS |
| `2`, `3`, `4` | `YARIM` | OSS |
| `0` | `BAŞARISIZ` | OSS |
| `5`, `6`, `7`, `8`, `9` | `HATA` | OSS, anlamları doğrulanmadı |
| Diğer her değer (boş, harf, çok haneli) | `HATA` | İK-74 |

### 6.5 Belirsiz işlemler ve çift çekim engeli

**Önce yaz, sonra gönder (K47):**

1. PSP.POSWS, core'dan işlemi yazmasını ister. Core kuralları kontrol eder, banka işlemini `Sent` durumunda yazar ve commit eder.
2. PSP.POSWS isteği bankaya gönderir.
3. PSP.POSWS sonucu core'a yazdırır: `Approved`, `Declined`, `Uncertain` ya da `NotSent`.

Süreçlerden biri 1. ve 3. adımlar arasında çökerse, `Sent` durumunda kalan işlem bir kurtarma işiyle bulunur ve `Uncertain` olur (12). Hiçbir işlem iz bırakmadan kaybolmaz. Ara adımların her birinde ne olacağı 4.6'daki tablodadır.

**Sorgu döngüsü (iş analizi 6.4):**

| Zaman (yanıtın alınamamasından sonra) | Eylem |
|---|---|
| 1, 2, 5, 10. dakika | Banka sorgusu (6.4) |
| Sorgu onaylı işlem döner | İşlem `Approved` olur, akış adım 10'dan devam eder |
| Sorgu işlemi bulamaz ya da ret döner | İşlem `Declined` olur, deneme hakkı varsa oturum `Open`, yoksa `Failed` olur |
| 15. dakikada hâlâ belirsiz | Operasyon kuyruğuna düşer, ödeme sayfası "kontrol ediliyor" mesajıyla kalır |

Alıcı belirsiz durumda "İşleminiz kontrol ediliyor" sayfasını görür. Sayfa durum uç noktasını birkaç saniyede bir sorgular ve sonuç netleşince yönlendirir.

**Veritabanı kısıtları (TK-09):**

| Kısıt | Korunan kural |
|---|---|
| `PaymentAttempt(BankOrderId)` tekil | Aynı sipariş numarasıyla iki işlem açılamaz |
| `Payment(SessionId)` tekil | Bir oturum en fazla bir ödeme üretir (İK-13) |
| `PaymentAttempt(SessionId)` filtreli tekil: durum `Created`, `AuthorizationSent`, `Uncertain` | Oturumda aynı anda tek aktif deneme. Belirsiz bir deneme varken yeni deneme açılamaz (İK-18) |
| `PaymentAttempt(SessionId, AttemptNo)` tekil | Deneme numarası tekrarlanamaz |
| `BankTransaction(PaymentId)` filtreli tekil: ödeme no dolu ve durum `Sent`, `Uncertain` | Bir ödemede sonucu beklenen tek banka işlemi olabilir. Örneğin belirsiz bir iade varken ikinci iade ya da iptal gönderilmez |
| `Refund(PaymentId, IdempotencyKey)` tekil | İK-29 |
| `PaymentSession(MerchantId, IdempotencyKey)` tekil | Aynı istekle iki oturum açılamaz |
| `PaymentSession(MerchantId, MerchantOrderId)` filtreli tekil: durum `Failed` ve `Expired` dışında | İşyerinin sipariş numarası tekilliği (G7) |

### 6.6 Çekim, iptal ve iade

Üç işlem de aynı kalıbı izler (4.6'daki örnek): PSP.API isteği POSWS'e iletir, core kuralları kontrol edip banka işlemini `Sent` yazar, POSWS bankaya gider ve sonucu core'a yazdırır.

**Çekim (İK-19…22):** Yalnızca `Authorized` ödemede, bir kez, tutar provizyondan küçük ya da eşit. Komisyon, defter ve hakediş kalemleri çekim onayıyla oluşur.

**İptal (İK-23…26):**

- Günsonu bilgisi bankadan gelir: her banka yanıtı işlemin `BatchNum` değerini taşır. Simülatör kapanmış bir batch'teki satış ya da çekimin iptalini reddeder.
- Core, bankaya gidilmeden önce hızlı bir ön kontrol yapar: işlemin yapıldığı andan sonraki ilk günsonu saati (banka ayarı, 6.9; simülatörde varsayılan 23:00) geçmişse istek `409 batch_closed` ile reddedilir. Örneğin 22:30'daki bir satış aynı gün 23:00'e, 23:30'daki bir satış ertesi gün 23:00'e kadar iptal edilebilir. Son karar yine bankanındır; banka "batch kapalı" derse aynı hata döner.
- Provizyonlu ödemenin iptali, provizyonun serbest bırakılmasıdır. Günsonu kısıtı yoktur (İK-26); ne core'un ön kontrolü ne simülatörün batch kontrolü uygulanır.
- İptal onayında (1b) `VOID` yevmiye kaydıyla birlikte ters hakediş kalemi yazılır; çekim ve iptal kalemleri aynı transaction'da `Netted` olur ve ödenebilir bakiyeye girmez (PS-5).

**İade (İK-27…31):**

- **TK-18:** İade edilebilir tutar, sonucu beklenen iadeleri de düşer: `çekilen − (Succeeded + Pending + Uncertain iadeler)`. Böylece belirsiz bir iade varken aynı tutar ikinci kez iade edilemez. Başarısız iade bu ayırmayı serbest bırakır. Ayrılan toplam, ödeme satırındaki `ReservedRefundAmount` kolonunda tutulur ve iade kaydıyla aynı transaction'da güncellenir (TK-08).
- İK-31'deki 180 günlük süre, ödemenin çekim tarihinden (T, 5.3) sayılır ve 180. gün dahildir; ön provizyonlu ödemede provizyon tarihi değil çekim tarihi esastır (G19).
- Pazaryeri iadesinde kalem bazında kalan tutar kontrol edilir (İK-28), dağılım 9'daki hesaplayıcıyla yapılır.
- **Günsonundan önce iade (İK-27, G12):** Kısmi iade aynı gün de yapılabilir. Hiç iadesi olmayan bir ödemenin tam tutarı istenirse istek `409 void_required` ile reddedilir; işyeri iptal yapar. Günsonunun alınıp alınmadığı, iptaldeki ön kontrolle aynı hesapla bulunur. Banka o ödemenin iptalini "batch kapalı" diye reddettiyse günsonu alınmış sayılır; böylece işyeri iki ret arasında kalmaz. Banka tam iadeyi batch hâlâ açık diye reddederse de aynı hata döner; bundan sonra bu ödemenin iptalinde core'un ön kontrolü uygulanmaz, kararı banka verir.
- Kısmi iadesi yapılmış ödeme (`PartiallyRefunded`) iptal edilemez, çünkü iptal tam tutar içindir (İK-24). Kalan tutar aynı gün de iade edilebilir.

**Ön provizyon süre dolumu (K35, 6 gün):** PSP.WORKER, 6 günü dolan `Authorized` ödemeler için PSP.POSWS'ten iptal ister. Onayda ödeme `Expired` olur ve `payment.expired` olayı oluşur. İptal belirsiz kalırsa sorgu döngüsü uygulanır.

### 6.7 İşyeri API'si

Yeni uçlar `/api/v1` altındadır (K45). Mevcut `/api/payments` uçları geliştirme sırasında kaldırılır.

| Uç nokta | Açıklama | Idempotency | Faz |
|---|---|---|---|
| `POST /api/v1/payment-sessions` | Oturum aç; yanıt: oturum no, ödeme sayfası adresi, son geçerlilik zamanı | Zorunlu | 1a |
| `GET /api/v1/payment-sessions/{id}` | Oturum durumu ve varsa ödeme no | — | 1a |
| `GET /api/v1/payments`, `GET /api/v1/payments/{id}` | Liste (filtre, sayfalama) ve detay (denemeler, banka kodları, iadeler) | — | 1a |
| `POST /api/v1/payments/{id}/capture` | Çekim (isteğe bağlı tutar) | Zorunlu | 1a |
| `POST /api/v1/payments/{id}/void` | İptal | Zorunlu | 1a |
| `POST /api/v1/payments/{id}/refunds` | İade; pazaryerinde kalem listesiyle. Günsonundan önce tam tutar için `/void` kullanılır (6.6) | Zorunlu | 1a, 1b |
| `GET /api/v1/payments/{id}/refunds`, `GET /api/v1/refunds/{id}` | İade durumu | — | 1a |
| `GET/PUT /api/v1/webhook-endpoint`, `POST .../rotate-secret` | Webhook ayarı ve gizli anahtar yenileme (yalnızca panel) | — | 1a |
| `GET /api/v1/webhook-events`, `POST /api/v1/webhook-events/{id}/resend` | Teslimat kayıtları, elle tekrar gönderme | — | 1a |
| `POST/GET/PUT /api/v1/submerchants...` | Alt satıcı kaydı ve durumu | Zorunlu (POST) | 1b |
| `GET /api/v1/settlement-items`, `GET /api/v1/payouts` | Hakediş kalemleri ve ödeme talimatları | — | 1b |
| `/api/v1/ops/...` | Operasyon API'si (14) | Para etkili uçlarda zorunlu | 1b |

**Oturum açma isteği** (iş analizi 5.2'ye göre): işyerinin sipariş numarası, tutar, işlem tipi (`Automatic` / `Manual`), sepet kalemleri (kalem no, ad, kategori, tür, adet, birim fiyat; pazaryerinde alt satıcı ve satıcı payı), dönüş adresi, isteğe bağlı alıcı adı ve e-postası, açıklama. Para birimi gönderilirse `TRY` olmalıdır.

- Alıcının IP adresi işyerinden istenmez; ödeme sayfası isteğinden alınır. Garanti isteklerinde müşteri IP'si zorunludur [RESMİ] (G10).
- Fatura ve teslimat adresleri Faz 1'de isteğe bağlıdır (KVKK: yalnızca gereken veri).
- Bu uçların hiçbiri veritabanına doğrudan erişmez. PSP.API okuma ve kayıt isteklerini PSP.CORE'a, bankaya gidecek üç isteği (çekim, iptal, iade) PSP.POSWS'e iletir (4.5, 4.6).

### 6.8 Ödeme sayfası (PSP.CHECKOUT)

| Yol | Açıklama |
|---|---|
| `GET /pay/{belirteç}` | Ödeme sayfası: işyeri adı, tutar, sepet özeti, kalan süre, kart formu |
| `POST /pay/{belirteç}/card` | Kart gönderimi; yanıt, banka 3D motoruna kendiliğinden gönderilen form (`Start3D`) |
| `POST /3ds/return/{belirteç}` | Bankanın başarılı ve başarısız dönüşleri aynı uçtadır (`Complete3D`) |
| `GET /pay/{belirteç}/status` | Belirsiz durumda sayfanın sorguladığı JSON durum |
| `POST /pay/{belirteç}/cancel` | Alıcıyı işyerine `İPTAL` sonucuyla döndürür (iş analizi 14.1) |

- PSP.CHECKOUT sayfaları gösterir ve kartı PSP.POSWS'e iletir; 3D formunu, imzaları ve banka mesajlarını PSP.POSWS üretir. Kartı saklamaz (K79).
- Kart formu ASP.NET Core antiforgery belirteci kullanır; 3DS dönüş uç noktası kullanmaz (TK-14).
- Kart gönderimi IP ve oturum başına hız sınırına tabidir (kart deneme saldırıları).
- Ödeme sayfası Türkçedir ve mobil uyumludur. Kart alanlarında tarayıcının `autocomplete="cc-number"` gibi standart değerleri kullanılır.
- Ret mesajları iş analizi 6.3'teki tablodan gelir; bilinmeyen kod genel ret mesajını gösterir (İK-17). Bankaya hiç bağlanılamadığında kod yoktur; mesaj iş analizi 6.2'deki A7'den gelir.
- Güvenlik başlıkları ve script kuralları: 15.1.

### 6.9 Altyapı, banka ve yetenekler (K67–K69)

Proje, ileride Türkiye'deki tüm sanal POS altyapılarını destekleyecek şekilde kurulur. Kodun birimi banka değil **altyapıdır**, çünkü birçok banka aynı altyapıyı kullanır (ör. NestPay: İş Bankası, Halkbank, TEB, Şekerbank; ön analiz EK-A).

| Kavram | Nerede tanımlı | İçerik |
|---|---|---|
| **Altyapı** | Kod: PSP.POSWS'te bir adaptör, simülatörde bir kabuk | Mesaj biçimi, uç nokta yolları, imza tarifi, yanıt kodu ve 3DS eşlemesi, varsayılan yetenekler |
| **Banka** | PSP veritabanı (`acquiring.Bank`) | Ad, altyapı kodu, API ve 3D adresleri, imza sürümü (ör. Garanti 3D dönüşünde SHA1 ya da SHA-512, NestPay'de `ver3`), yetenekler, günsonu saati, banka komisyon oranı, valör günü, durum |
| **Terminal** | PSP veritabanı (`acquiring.Terminal`) | Banka, işyeri no, terminal no, kullanıcı bazında şifreli şifreler (Garanti'de `PROVAUT` ve `PROVRFN` için ayrı), şifreli mağaza anahtarı, anahtar sürümü |

- **TK-26:** Ödeme kuralları bir bankayı yalnızca banka numarasıyla bilir. Adaptör, bankanın altyapı koduna göre seçilir. Hiçbir iş kuralında belirli bir bankaya özel dal bulunmaz.
- **TK-27:** Terminal şifreleri ve mağaza anahtarları yalnızca PSP.POSWS'te, istek imzalanırken çözülür. Core bu alanları şifreli haliyle saklar ve işlemin yanıtında şifreli haliyle POSWS'e verir; çözecek anahtar core'da yoktur. Loglanmaz, API'de ve panelde gösterilmez (K68); panel yalnızca "tanımlı" bilgisini ve son değiştirilme zamanını gösterir.
- Yeni bir şifre girilirken PSP.API değeri doğrudan POSWS'e iletir (`SaveTerminal`); POSWS şifreler ve core'a şifreli halini yazdırır. Faz 1a'da banka ve terminal kayıtları başlangıç verisiyle, yine bu işlemler (`SaveBank`, `SaveTerminal`) üzerinden oluşturulur; ayar ekranı 1b'dedir (14.2).
- Günsonu saati, valör günü ve banka komisyon oranı bankadakiyle aynı girilir (simülatörde panel ayarı, 7.5). Günsonu saati farklıysa iptal, iade ve vade kontrolleri yanlış güne bakar; oran farklıysa mutabakatta F6 çıkar.
- Çekim, iptal, iade ve sorgu, asıl işlemin geçtiği terminal kaydıyla gönderilir. İşyeri ya da terminal numarası değişirse yeni bir terminal kaydı açılır; eski kayıt eski ödemeler için kalır.

**İmza tarifi (K57).** Her altyapının adaptörü kendi tarifini kodla tanımlar: imzaya giren alanlar ve sırası, ayraç, kaçış kuralları, algoritma, karakter kodlaması ve çıktı biçimi (büyük harf hex ya da Base64). SHA-1, SHA-256, SHA-512, HMAC, hex ve Base64 gibi yapı taşları PSP.POSWS içinde ortak bir yardımcıdan gelir. Simülatörün kendi ayrı yardımcısı vardır (TK-02).

| Altyapı | Tarifin özeti | Kaynak |
|---|---|---|
| Garanti GVPS | Alanlar ayraçsız birleştirilir, şifre özeti eklenir; SHA-512, büyük harf hex, ISO-8859-9. 3D dönüşü `hashparams` listesiyle | Resmi (7.2) |
| NestPay | Alanlar ada göre sıralanır, ters bölü ve dikey çizgi kaçışlanır, alanlar dikey çizgiyle birleştirilir, mağaza anahtarı eklenir; SHA-512, Base64 | OSS (7.6) |
| Posnet V1 | Alanlar ayraçsız birleştirilir; SHA-256. 3D dönüşü `MacParams` listesiyle | OSS |

**Yetenekler (K69).** Altyapının varsayılan yetenekleri kodda, core ile POSWS'in ortak kullandığı PSP.CONTRACTS'ta tanımlıdır; banka kaydı bunları daraltabilir. Yeteneği core kontrol eder: desteklenmeyen işlem için `Sent` satırı hiç yazılmaz ve istek `operation_not_supported_by_bank` hatasıyla reddedilir.

| Yetenek | Değer |
|---|---|
| Ön provizyon ve çekim | Var / yok |
| Kısmi çekim | Var / yok |
| Kısmi iade, birden fazla kısmi iade, günsonundan önce kısmi iade | Var / yok |
| İptal | Günsonundan önce; günsonu saati banka ayarıdır |
| Sipariş sorgusu, sipariş geçmişi sorgusu (6.4) | Var / yok. Yoksa belirsiz işlem doğrudan operasyon kuyruğuna düşer |
| Kart markaları ve 3DS | Visa, Mastercard, Troy, Amex (G2, D7) |
| Taksit | Faz 2 |

**Yeni banka ekleme:**

| Durum | Yapılacaklar |
|---|---|
| Mevcut bir altyapıyı kullanan banka (ör. NestPay altyapısındaki Halkbank) | Simülatörde banka ayar kaydı; PSP'de banka ve terminal kaydı. Kod değişmez |
| Yeni altyapı (ör. Posnet) | PSP.POSWS'te adaptör, imza tarifi, yanıt kodu ve 3DS eşlemeleri; PSP.CONTRACTS'ta varsayılan yetenekler; simülatörde kabuk; resmi örnek mesajlar varsa test vektörleri. Ardından bir üstteki satır. Core'daki iş kuralları değişmez |

Bir işyerinin hangi bankadan geçeceği Faz 1c'de işyeri kaydındaki banka numarasıdır (İK-72). Bankalar arası otomatik yönlendirme Faz 2'dir.

## 7. Banka Simülatörleri

### 7.1 Ortak çekirdek (SIM.BANKS.CORE)

Altyapıların temel işlemleri ortaktır; farklar mesaj biçimi, alan adları, imza yöntemi, yanıt kodları ve desteklenen işlemlerdedir (ön analiz A.4; yetenekler 6.9). Bu yüzden simülatör iki katmanlıdır:

| Katman | İçerik |
|---|---|
| **Çekirdek** (`SIM.BANKS.CORE`) | Bankanın kendi terminal kayıtları, test kartları ve limitleri, 3DS oturumları, finansal işlemler (satış, provizyon, çekim, iptal, iade), batch (günsonu), valör ve komisyon, senaryo motoru, gecikme/kopma enjeksiyonu, günsonu dosyası üretimi, fark enjeksiyonu, simülatör paneli bileşenleri |
| **Kabuk** (`SIM.BANKS.GARANTI`, `SIM.BANKS.NESTPAY`, ileride diğer altyapılar) | Uç noktalar, form ve XML biçimi, alan adları, imza doğrulama ve üretimi, yanıt kodlarının o altyapının diline çevrilmesi |

- Tüm bankalar tek bir uygulamada (`SIM.BANKS`) ve tek veritabanında (`SimBanks`) çalışır. Her banka bir ayar kaydıdır: ad, altyapı, yol öneki, terminaller, banka komisyon oranı, valör günü, günsonu saati, imza sürümü (K57), zaman aşımı gecikmesi. Her bankanın uç noktaları kendi yol önekinin altındadır (ör. `/garanti/VPServlet`, `/isbank/fim/api`). İşlemler, batch'ler ve günsonu dosyaları bankaya göre ayrıdır. Aynı altyapıyı kullanan ikinci bir banka yalnızca yeni bir ayar kaydıdır (K67).
- Simülatör PSP'ye yalnızca gerçek bir bankanın sunduğu yollarla bağlanır: HTTP isteği, tarayıcı üzerinden form POST'u, dosya (FOG-8). Kendi veritabanına kendisi bağlanır; PSP.CORE'u kullanmaz, çünkü başka bir kuruluşu temsil eder (TK-28).
- Simülatör, 3D doğrulaması tamamlanmamış ya da başarısız bir 3DS oturumuna ait doğrulama verisiyle gelen provizyonu reddeder. Böylece PSP'nin 3DS sonucunu atlayan bir hatası testte yakalanır.
- Banka tarafındaki işlem durumu, iptal ve iadelerde kart limitini geri artırır (İK-33).

### 7.2 Garanti kabuğu (SIM.BANKS.GARANTI)

Aşağıdaki yollar bankanın yol önekinin altındadır (ör. `/garanti/servlet/gt3dengine`).

| Uç nokta | Gerçek karşılığı | Davranış |
|---|---|---|
| `POST /servlet/gt3dengine` | Garanti 3D motoru [RESMİ] | Form alanlarını ve `secure3dhash`'i doğrular, 3DS sayfasına yönlendirir |
| `GET/POST /sim/3ds/{id}` | Kartı çıkaran bankanın doğrulama sayfası | Tek kullanımlık şifre ekranı, "SİMÜLASYON ORTAMI" ibaresi, logo yok (İK-35) |
| `POST /VPServlet` | Garanti XML API'si [RESMİ] | `sales`, `preauth`, `postauth`, `void`, `refund`, `orderinq`, `orderhistoryinq`; 1c'de `orderlistinq` |

İmzası yanlış her istek reddedilir (İK-32). Desteklenmeyen her işlem tipi (bonus, taksit, DCC, tekrarlı satış vb.) bilinmeyen işlem hatası döner (TR5).

**İmzalar:**

| İmza | Hesap | Kaynak |
|---|---|---|
| Şifre özeti | `UPPER(SHA1(provizyon şifresi + "0" + terminal no))`, yani terminal no 9 haneye sıfırla tamamlanır. Şifre, istekteki `ProvUserID`'nin şifresidir: iptal ve iadede `PROVRFN`, diğerlerinde `PROVAUT` (test terminalinde ikisi aynıdır) | Resmi |
| API isteği (`HashData`) | `UPPER(SHA512(OrderID + TerminalID + kart no + Amount + CurrencyCode + şifre özeti))`. Çekim, iade ve tarih aralıklı sorguda kart no boştur (test vektörleriyle doğrulandı). 3D sonrası provizyon, iptal ve iki sipariş sorgusunda da boş olduğu varsayılır [DOĞRULANMADI] | Resmi |
| 3D formu (`secure3dhash`) | `UPPER(SHA512(terminalid + orderid + txnamount + txncurrencycode + successurl + errorurl + txntype + txninstallmentcount + storekey + şifre özeti))` | Resmi (kod örneği) |
| 3D dönüşü (`hash`) | `hashparams` alanında sayılan alanların değerleri sırayla + mağaza anahtarı; resmi sayfanın kod örneğinde SHA1 | Resmi (K57) |
| Karakter kodlaması | ISO-8859-9 | Resmi |
| İptal ve iade kullanıcısı | `PROVRFN` | Resmi |

**K57 — ön analiz A.7 çelişkisinin çözümü:** Resmi sayfanın kod örneği 3D dönüş imzasını açıkça SHA1 ile hesaplıyor; mews/pos SHA-512 kullanıyor. Fark API sürümünden kaynaklanıyor olabilir, ama resmi sayfa bunu doğrulamıyor: aynı sayfanın form örneği `apiversion = 512` kullandığı halde dönüş örneği SHA1'dir. Garanti'nin imza tarifi bu yüzden algoritmayı sabit kodlamaz: `hashparams` listesi her dönüşte dinamik okunur, algoritma banka ayarıdır (6.9). Varsayılan resmi sayfadaki SHA1'dir. Aynı yaklaşım diğer altyapılarda da geçerlidir; örneğin NestPay'de imza sürümü (`ver3`) banka ayarıdır.

**Resmi test vektörleri.** Garanti dokümanındaki üç örnek isteğin `HashData` değeri, yukarıdaki algoritmayla birebir üretildi. Girdiler, portalda kamuya açık test terminalinin değerleridir:

```
Ortak girdiler: TerminalID 30691297, provizyon şifresi 123qweASD/, CurrencyCode 949, kart no boş
Şifre özeti   : BAF0BF326B0261A4288A7273F18674FF35E9826F

refund   OrderID ec2e065b7e32496a8986a18957a7e60e  Amount 10000
         F252824795D1128797922A61320819721E5D178BDF6401C09EF742DF5833A885
         59978CCC164B8161FD4424DBB77D80BAC470991A549E774A8F490C47EC717B38

postauth OrderID 53b266e069f14adaa6300884e71ff2cf  Amount 10000
         6A21825BA607634F6578BEE04B3D36DE608FF213034AAECB6384BA1CA374AC9D
         A767654591CA8430A781C72FDF85C813A47BE5F2910B27A8A63E65740607BAA4

orderlistinq OrderID 0f9413e5c7a142e6a716e0ade227c987  Amount 10000
         0E39F1DCB96BE8CD291EC64D74F3751F08755726DE95CC0E0C6C8F13B8249A29
         D51899FB969DB3A6EF708E583C9A7B83988BC54F02CE1716258F79F61CE1DC39
```

- **TK-19:** Bu üç vektör hem PSP'nin Garanti adaptörünün hem de simülatördeki Garanti kabuğunun birim testlerinde yer alır. İki taraf birbirinden bağımsız yazıldığı için (TK-02), ikisinin de resmi örnekle uyuşması, simülatörün gerçeğe uyduğunun en güçlü kanıtıdır.
- Simülatör kendi terminal değerlerini kullanır (aynı biçimde: 8 haneli terminal, 7 haneli işyeri). Resmi test değerleri yalnızca test vektörlerinde geçer.
- Taksitsiz işlemde `txninstallmentcount` değeri resmi sayfalar arasında farklı (boş ya da `0`). Simülatör ikisini de kabul eder; imzaya formdaki değer girer.

### 7.3 Senaryo motoru ve test kartları (K58)

**Senaryonun seçilme sırası:**

1. Panelden zorlanmış bir sonraki istek senaryosu (kapsamı: 3DS, provizyon, iade ya da sorgu)
2. Kart numarasındaki senaryo
3. Kart limiti (limit aşılırsa `51`, İK-33)
4. Başarı

**Test kartları.** Biçim: `BIN (6) + 00000 + senaryo no (2) + 00 + Luhn kontrol hanesi`. Senaryo numarası kartın son dört hanesinden önce okunabilir. Tümü Luhn geçerlidir ve mevcut kodun marka tespitiyle doğru markaya düşer.

| Senaryo | Açıklama | Visa | Mastercard | Troy |
|---|---|---|---|---|
| SS-01 | Başarılı | 4000 0000 0000 1000 | 5400 0000 0000 1003 | 9792 0000 0000 1001 |
| SS-02 | Genel ret (`05`) | 4000 0000 0000 2008 | 5400 0000 0000 2001 | 9792 0000 0000 2009 |
| SS-03 | Yetersiz bakiye (`51`) | 4000 0000 0000 3006 | 5400 0000 0000 3009 | 9792 0000 0000 3007 |
| SS-04 | Süresi dolmuş kart (`54`) | 4000 0000 0000 4004 | 5400 0000 0000 4007 | 9792 0000 0000 4005 |
| SS-05 | İnternete kapalı (`57`) | 4000 0000 0000 5001 | 5400 0000 0000 5004 | 9792 0000 0000 5002 |
| SS-06 | 3DS şifresi yanlış (`mdstatus = 0`) | 4000 0000 0000 6009 | 5400 0000 0000 6002 | 9792 0000 0000 6000 |
| SS-07 | Yarım doğrulama (`mdstatus = 2`) | 4000 0000 0000 7007 | 5400 0000 0000 7000 | 9792 0000 0000 7008 |
| SS-08 | Zaman aşımı, bankada başarılı | 4000 0000 0000 8005 | 5400 0000 0000 8008 | 9792 0000 0000 8006 |
| SS-09 | Zaman aşımı, bankada yok | 4000 0000 0000 9003 | 5400 0000 0000 9006 | 9792 0000 0000 9004 |
| SS-10 | Banka sistem hatası (`91`) | 4000 0000 0001 0001 | 5400 0000 0001 0004 | 9792 0000 0001 0002 |
| SS-11 | Geçersiz dönüş imzası | 4000 0000 0001 1009 | 5400 0000 0001 1002 | 9792 0000 0001 1000 |
| SS-12 | İade reddi | 4000 0000 0001 2007 | 5400 0000 0001 2000 | 9792 0000 0001 2008 |
| SS-13 | İade zaman aşımı, sorguda başarılı | 4000 0000 0001 3005 | 5400 0000 0001 3008 | 9792 0000 0001 3006 |
| SS-14 | Tanınmayan 3DS değeri (`mdstatus = X`) | 4000 0000 0001 4003 | 5400 0000 0001 4006 | 9792 0000 0001 4004 |

**Kart kuralları:**

- Son kullanma tarihi: gelecekteki herhangi bir tarih. SS-04'te tarih geçerli görünür ama banka `54` döner.
- CVV: herhangi üç hane.
- 3DS şifresi: `123456` başarılı, başka her değer SS-06 gibi `mdstatus = 0` üretir.
- Limit: varsayılan 100.000,00 TL. SS-03 kartlarının limiti 0'dır.
- SS-12 ve SS-13 kartlarıyla satış başarılıdır; senaryo yalnızca iadede uygulanır.

**Zaman aşımı senaryoları:** SS-08'de simülatör işlemi kaydeder, yanıtı PSP'nin zaman aşımından uzun süre (varsayılan 40 sn, panelden ayarlanır) bekletir. SS-09'da işlemi kaydetmeden bekletir. Sorguda SS-08 onaylı, SS-09 "bulunamadı" döner. Testlerde PSP zaman aşımı 2 sn, simülatör gecikmesi 3 sn yapılır.

**Doğrulanamayan yanıtlar [DOĞRULANMADI]:** Hash hatası, kapanmış batch'teki iptal, açık batch'teki tam iade ve sorguda bulunamayan sipariş için Garanti'nin gerçek kodları bilinmiyor. Simülatör bunlar için kendi kodlarını kullanır ve kodlar adaptörde tek bir eşleme tablosunda tutulur. Garanti hata kodu tablosu incelendiğinde güncellenir (D2).

### 7.4 Günsonu, valör ve günsonu dosyası (K59)

- Simülatör her bankanın açık batch'ini o bankanın günsonu saatinde (varsayılan 23:00, Europe/Istanbul) kapatır; panelden elle de kapatılabilir (İK-34). Her işlem, oluştuğu anda açık olan batch'in numarasını alır; kapanış işi birkaç saniye gecikse de günsonu saatinden sonraki işlem yeni batch'e girer. Bu numara yanıtta `BatchNum` olarak döner. Her satış, çekim, iptal ve iade ayrıca kendi `RetrefNum` değerini alır. Simülatör günsonu ya da valör ödemesi saatinde kapalıysa kaçırdığını açılışta, ait olduğu tarihle yapar.
- Açık batch'teki bir satış ya da çekim iptal ya da kısmen iade edilebilir; tam tutarının tek seferde iadesi reddedilir. Kısmen iade edilmişse iptali reddedilir, kalan tutarı iade edilebilir. Batch kapanınca iptal reddedilir, kısmi ve tam iade kabul edilir. Resmi iade sayfası da kısmi iadeyi aynı gün ve sonrası, tam iadeyi sonraki günler için tanımlar [RESMİ].
- Batch kapanınca simülatör günsonu dosyasını üretir. Valör gününün sabahında (varsayılan T+1 iş günü; PSP'nin 09:00'daki hesap hareketi içe aktarmasından önce, 12), valörü gelmiş ve henüz ödenmemiş batch'lerin net toplamını tek ödemede SIM.EFT'deki PSP hesabına yatırır (İK-36); örneğin cuma, cumartesi ve pazar batch'leri pazartesi birlikte ödenir. Toplam artı değilse (iadeler satışları aşıyorsa) ödeme yapmaz, bu batch'ler bir sonraki valörün toplamına girer (G17). Örneğin art arda üç gün −589,80, +400,00 ve +500,00 netle kapanırsa ilk iki valörde para yatmaz, üçüncüde 310,20 yatar. Ödemenin açıklamasında banka ve kapsadığı bütün batch numaraları yer alır. Yatan tutar 1b'de batch'lerin, 1c'de dosyaların net toplamıdır; panelden eklenen farklar (FE-1…FE-5) dosyayla birlikte yatan tutarı da değiştirir, yalnızca FE-6 ikisini birbirinden ayırır.
- Banka komisyonu işlem bazında hesaplanır, yarım yukarı yuvarlanır. İadede İK-44 simülatörde de uygulanır: geri verilen komisyon = yuvarla(bu iade dahil toplam iade × asıl işlemin oranı) − daha önce geri verilen. PSP ve simülatör aynı formülü ayrı ayrı uygular (9, TK-02); böylece dosya ile PSP kaydı arasında kuruş farkı (F6) oluşmaz. Toplamlar satırların toplamıdır.

**Dosya adı:** `EOD_<BANKA>_<terminal>_<yyyyMMdd>_<batchNo>.csv` (ör. `EOD_GARANTI_30000001_20261217_000127.csv`)

**Biçim:** UTF-8, `;` ayraçlı. İlk sütun kayıt tipidir. Tutarlar kuruş cinsinden tam sayıdır; iade satırlarında eksi işaretlidir, böylece toplam satırı düz toplamdır. İptal edilmiş işlemler ve çekilmemiş provizyonlar dosyada yer almaz.

| Kayıt | Alanlar |
|---|---|
| `H` (başlık) | biçim sürümü, banka, terminal, batch no, batch tarihi, oluşturulma zamanı |
| `D` (işlem) | satır no, işlem tipi (`SALE`, `POSTAUTH`, `REFUND`), sipariş no, `RetrefNum`, onay kodu, işlem zamanı, brüt tutar, banka komisyonu, net tutar, para birimi (949), maskeli kart, valör tarihi |
| `T` (toplam) | işlem adedi, brüt toplam, komisyon toplamı, net toplam |

```
H;1;GARANTI;30000001;000127;2026-12-17;2026-12-17T23:00:04+03:00
D;1;SALE;01a28316ae3a7c3e9d1f20a4b5c6d7e8;635100000421;815204;2026-12-17T11:21:08+03:00;100000;1700;98300;949;400000******1000;2026-12-18
D;2;REFUND;01a27ef4f44a7b219c40e5d8a1f2036b;635100000437;815219;2026-12-17T16:02:11+03:00;-30000;-510;-29490;949;540000******1003;2026-12-18
T;2;70000;1190;68810
```

Örnekteki iade, bir gün önceki bir satışa aittir; asıl satış önceki batch'in dosyasındadır.

**İletim:** Simülatör dosyayı paylaşılan bir klasöre (SFTP klasörünün yerine) yazar:

1. Dosya önce `.tmp` uzantısıyla yazılır, tamamlanınca yeniden adlandırılır (yarım dosya okunmaz).
2. Ardından aynı adla `.sha256` özet dosyası yazılır. PSP yalnızca özet dosyası olan ve özeti tutan dosyayı okur.
3. PSP dosyayı değiştirmez ve silmez. Aynı dosyanın ikinci kez işlenmesi özet değerinin tekilliğiyle engellenir.

Bu tasarım, gerçek banka dosya entegrasyonlarının tipik sorunlarını (yarım dosya, aynı dosyanın iki kez gelmesi, yeniden işleme) bilinçli olarak modellemek için seçildi.

Gerçekte her bankanın günsonu dosyası farklı biçimdedir. Bu yüzden PSP'de dosya okuyucu banka bazında bir arayüzdür. Simülatördeki tüm bankalar Faz 1'de bu ortak biçimi kullanır; gerçek bir bankanın biçimi yeni bir okuyucu olarak eklenir.

### 7.5 Simülatör paneli

Panel `/_panel` adresindedir ve tüm bankaları yönetir. Her sayfada sabit "SİMÜLASYON ORTAMI" ibaresi bulunur. Panel Faz 1'de yalnızca yerel ağdan erişilebilir; `sim-admin` rolü Keycloak'ta tanımlıdır ve ileride bağlanabilir.

| Ekran | İçerik |
|---|---|
| Senaryo zorlama | Bir sonraki isteğin senaryosu, kapsamı ve kaç istek süreceği |
| Test kartları | Liste, limitler, limit sıfırlama |
| Bankalar | Banka ekleme ve ayarları: ad, altyapı, yol öneki, terminaller, banka komisyon oranı, valör günü, günsonu saati, imza sürümü, zaman aşımı gecikmesi |
| İşlemler ve batch'ler | Banka tarafındaki kayıtlar, günsonu tetikleme, dosya görüntüleme |
| Fark enjeksiyonu (1c) | FE-1…FE-6 (iş analizi 12.5) |

### 7.6 NestPay kabuğu (SIM.BANKS.NESTPAY, Faz 1c)

Aynı çekirdeği kullanır. NestPay birçok bankanın altyapısı olduğu için (İş Bankası, Halkbank, TEB, Şekerbank vb.), kabuk bir kez yazıldıktan sonra bu bankalar simülatöre ve PSP'ye yalnızca ayar kaydıyla eklenir (K67). Farklar [OSS]:

| Konu | NestPay |
|---|---|
| 3D formu | `/fim/est3Dgate`, alanlar `clientid`, `storetype = 3d`, `oid`, `okUrl`, `failUrl`, `rnd`, `hashAlgorithm = ver3`, kart alanları |
| API | `/fim/api`, kök `CC5Request`, işlem tipleri `Auth`, `PreAuth`, `PostAuth`, `Void`, `Credit`; sorgu `Extra` alanında `ORDERSTATUS`; çekim, iptal ve iade için `ORDERHISTORY` (6.4) |
| İmza | ver3: `hash`, `encoding` ve `nationalidno` dışındaki alanlar ada göre (büyük-küçük harf duyarsız) sıralanır, değerlerde ters bölü ve dikey çizgi kaçışlanır, değerler dikey çizgiyle birleştirilir, sona mağaza anahtarı eklenir, SHA-512, Base64 |
| Başarı | `ProcReturnCode = 00`; 3DS'de `mdStatus` iş analizi 6.7'deki NestPay satırına göre |

NestPay'in resmi dokümanı kamuya açık olmadığı için resmi test vektörü yoktur. Adaptör ve simülatör yine bağımsız yazılır; açık kaynak kütüphanelerin test fikstürleri karşılaştırma için kullanılır (lisansları uygunsa, yalnızca değerler).

### 7.7 EFT simülatörü (SIM.EFT, Faz 1b, K60)

PSP'nin müşteri fonlarının bulunduğu hesap bankasıdır (hesap 100). PSP tarafında yalnızca PSP.POSWS bağlanır (`Eft` klasörü, 4.6).

| Uç nokta | Açıklama |
|---|---|
| `POST /api/transfers` | Talimat: talimat no (idempotency anahtarı), gönderen IBAN, alıcı IBAN, alıcı adı, tutar, açıklama. Yanıt `202`, durum `RECEIVED` |
| `GET /api/transfers/{talimatNo}` | Durum: `RECEIVED`, `PROCESSING`, `COMPLETED`, `REJECTED` + neden kodu |
| `GET /api/accounts/{iban}/statement?date=` | Hesap hareketleri: gelen valörler, gelen havaleler, giden transferler; her hareketin türü, açıklaması ve tekil numarası |
| `POST /internal/incoming-transfers` | Banka simülatörünün valör yatırması (yalnızca simülatörler arası) |

- Aynı talimat numarasıyla gelen ikinci istek yeni transfer açmaz, mevcut transferi döner. Böylece PSP, talimatın yanıtını alamazsa (belirsiz) aynı isteği güvenle tekrar gönderebilir ya da sorgulayabilir. K46'daki otomatik tekrar yasağı kart işlemleri içindir (TK-16); EFT talimatı idempotent olduğu için bu yasağın dışındadır (K60).
- PSP sonucu sorguyla öğrenir (12). Geri çağrı (callback) Faz 1'de yoktur; daha az hareketli parça demektir.
- **Senaryolar:** Simülatör IBAN'ları bir hesap kaydında tutar (IBAN, hesap sahibi adı, durum). Bilinmeyen IBAN gelen adla kaydedilir. Hesap numarasının son iki hanesi senaryo seçer: `91` `IBAN_GEÇERSİZ` (hesap yok), `92` `İSİM_UYUŞMAZLIĞI`, `93` `HESAP_KAPALI`, `94` `ZAMAN_AŞIMI`. Panel, mod-97 geçerli senaryo IBAN'ı üretir, hesap sahibi adını değiştirebilir ve PSP hesabına gelen havale girebilir (İK-59, 10.4).
- PSP hesabının bakiyesi eksiye düşemez; yetersiz bakiyede transfer `YETERSİZ_BAKİYE` ile reddedilir (G3, G9).

## 8. Defter (Faz 1b)

### 8.1 Veri modeli (K50)

| Tablo | Alanlar | Not |
|---|---|---|
| `LedgerAccount` | hesap kodu (100, 110, …), taraf tipi ve no (alt hesap), para birimi, normal bakiye yönü | `(kod, taraf tipi, taraf no)` tekil. Normal tablodur |
| `JournalEntry` | kayıt no, sıra no (`Seq`), kural (`CAPTURE`, `REFUND`, …), kaynak tipi ve no, iş tarihi (banka işlemlerinde günsonu tarihi, 5.3), oluşma zamanı, açıklama, ters kaydı ise asıl kayıt no, oluşturan (kullanıcı ya da iş) | `(kural, kaynak no)` tekil. Değiştirilemez defter tablosu |
| `JournalLine` | kayıt no, satır no, hesap no, yön (B/A), tutar (> 0), işaretli tutar (borç +, alacak −) | Değiştirilemez defter tablosu |

İki yevmiye tablosu SQL Server'ın **yalnızca eklemeye açık defter tabloları** olarak kurulur (`LEDGER = ON (APPEND_ONLY = ON)`, K76). Bu tablolara satır eklenebilir; değiştirme ve silme isteğini, sistem yöneticisinden gelse bile, SQL Server reddeder. Hatalı bir kayıt silinmez, ters kaydı yazılır (İK-38).

**Neden olay kaynaklı yapı değil:** Defterin kendisi zaten değiştirilemez bir olay günlüğüdür. Tüm sistemi olay kaynaklı kurmak (projeksiyonlar, olay sürümleme, yeniden oynatma) Faz 1'e büyük bir yük ekler ve asıl öğrenme konusunu (çift taraflı kayıt) gölgeler. Ödeme, oturum ve hakediş gibi operasyonel kayıtlar normal tablolardır; para hareketinin kesin kaydı defterdir.

### 8.2 Defterin korunması

| Koruma | Nerede | Uygulama | Kural |
|---|---|---|---|
| Denge | C# (PSP.CORE) | `JournalEntry` nesnesi, borç ve alacak toplamı eşit değilse oluşturulamaz. Deftere yazan tek yer `LedgerPostingService`'tir (TK-05) | İK-37 |
| Değişmezlik | SQL Server | Defter tablosu `UPDATE`, `DELETE` ve `TRUNCATE` isteğini reddeder. Core'un kullanıcısının bu şemada zaten yalnızca okuma ve ekleme yetkisi vardır (5.8) | İK-38 |
| Bağ | SQL Server | Kural ve kaynak kolonları boş olamaz | İK-39 |
| Tekrar | SQL Server | `(kural, kaynak no)` tekil indeks: aynı olay iki kez deftere yazılamaz | Idempotent kayıt |
| Bağımsız kontrol | Günlük iş | Her kaydın dengesi ve defter ile hakediş tutarlılığı yeniden hesaplanır (8.4). Bozulma alarm üretir | İK-57, İK-60 |

- **TK-20:** Denge yalnızca C#'ta korunur, çünkü deftere yazan tek program PSP.CORE'dur ve projede tetikleyici yazılmaz (K73). Veritabanına elle eklenen dengesiz bir kaydı günlük kontrol yakalar.
- SQL Server ayrıca defter tablolarının özetini tutar. İsteğe bağlı olarak günlük kontrol işi `sp_verify_database_ledger` ile bu özetlerin tuttuğunu da doğrulayabilir.

**EF Core ile kullanım.** EF Core defter tablosu oluşturmayı bilmez. Bu yüzden iki tablo ve `ledger` şeması migration içinde elle yazılan SQL ile kurulur, EF modelinde yalnızca eşlenir (`ExcludeFromMigrations`). 25.12.2026'daki denemede çıkan iki tuzak:

- `Seq` kolonu EF'de "veritabanı üretir" diye eşlenirse EF eklemeyi `MERGE` ile yapar ve SQL Server defter tablosunda bunu reddeder (hata 37359). `Seq` salt okunur eşlenir: EF eklerken kolonu yazmaz, okurken kullanır.
- Defter tablosu boşaltılamaz; silindiğinde bile eski içeriği SQL Server'da saklanır. Bu yüzden entegrasyon testleri tabloyu temizlemez, her test sınıfı kendi veritabanıyla çalışır (17).

### 8.3 Kayıt kuralları

Her iş olayı bir **kayıt kuralına** karşılık gelir. Kural, olayın verisinden (ödemenin tahsisi, iadenin dağılımı) yevmiye satırlarını üreten saf bir fonksiyondur ve tek başına test edilir.

| Kural | Tetikleyen | Borç | Alacak | Kaynak |
|---|---|---|---|---|
| `CAPTURE` | Satış ya da çekim onayı | 110 banka (net), 500 banka | 200 her taraf, 400 | ödeme |
| `VOID` | İptal onayı | `CAPTURE` kaydının tersi | | ödeme |
| `REFUND` | İade onayı | 200 taraflar, 400 (yüzde kısmı) | 110 banka, 500 banka (iade oranında) | iade |
| `SETTLEMENT_DEPOSIT` | Hesap hareketinde valör girişi | 100 | 110 banka | hesap hareketi |
| `PAYOUT_INSTRUCTED` | Ödeme talimatı oluştu | 200 taraf | 210 | talimat |
| `PAYOUT_SUCCEEDED` | EFT başarılı | 210 | 100 | talimat |
| `PAYOUT_FAILED` | EFT başarısız | 210 | 200 taraf | talimat |
| `BALANCE_TRANSFER` | Eksi bakiyenin pazaryerine aktarımı (K23) | 200 pazaryeri | 200 alt satıcı | aktarım |
| `RECEIVABLE_TRANSFER` | Eksi bakiyenin operasyon alacağına aktarımı (K23) | 120 taraf | 200 taraf | aktarım |
| `RECEIVABLE_COLLECTED` (G5) | Operasyon alacağının tahsil edildiği kaydı (İK-59) | 100 | 120 taraf | onay talebi |
| `RECON_SUSPENSE` (G5) | Tutar etkili mutabakat farkı | 13.3'e göre 110 ya da 290 | 13.3'e göre | fark |
| `RECON_CORRECTION` (G5) | Onaylanmış düzeltme | Onay talebinde tanımlı | | onay talebi |

- **TK-21:** İş analizindeki PS-1…PS-7 senaryoları, kayıt kurallarının birim testlerinde birebir yer alır (KK-1b-1). Örneğin PS-2'nin `CAPTURE` kaydı 110 983,00 + 500 17,00 = 200 540,00 + 360,00 + 74,85 + 400 25,15 üretmelidir.
- Tutarı 0 çıkan yevmiye satırı ve hakediş kalemi yazılmaz; örneğin çok küçük bir iadede geri verilen komisyon 0 kuruş olabilir.
- Ödemenin onayı, tahsis kayıtları, `CAPTURE` yevmiye kaydı, hakediş kalemleri ve webhook olayı aynı core işleminde, aynı transaction'da yazılır (6.2 adım 10).

### 8.4 Bakiye okuma ve fon sahipliği

- Bakiye, satırların toplamıdır: `JournalLine(AccountId)` üzerinde işaretli tutarı da içeren (`INCLUDE`) bir indeksle hızlıdır.
- **Neden ayrı bakiye tablosu yok:** PSP hiçbir kaydı "bakiye yetersiz" diye reddetmez (iade alıcıya her zaman yapılır, İK-30; eksi bakiye izinlidir, İK-40). Bu yüzden yazma sırasında bakiyeyi okuyup kilitlemek gerekmez; bakiyeyi türetmek hem doğru hem basittir. Satır sayısı büyürse günlük bakiye fotoğrafı ve fotoğraftan sonraki satırların toplamı eklenir.
- Fon sahipliği raporu (PS-7): belirli bir andaki 200 alt hesapları, 210, 290 ve PSP'nin net kazancı (400 − 500); karşı tarafta 100, 110 ve 120.
- İK-60 dengesi, her kayıt dengeli olduğu sürece matematiksel olarak zaten sağlanır. Günlük kontrol işi yine de bunu bağımsız olarak doğrular ve bozulursa alarm üretir. Amaç, core'daki bir hata ya da elle yapılan bir veritabanı müdahalesi gibi beklenmeyen durumları yakalamaktır.

**Defter ile hakediş kalemleri arasındaki değişmezler (günlük kontrol, İK-57):**

| Defter | Operasyonel kayıt |
|---|---|
| 200 taraf bakiyesi | O tarafın ödenmemiş hakediş kalemlerinin toplamı (`Pending`, `Payable`, talimata girmemiş) |
| 210 bakiyesi | `Created` ve `Sent` durumundaki ödeme talimatlarının toplamı |
| 110 banka bakiyesi | O bankada onaylanmış ama parası henüz yatmamış işlemlerin net toplamı, devreden eksi tutarlar dahil (1c'de defter mutabakatı). İadeler satışları aşarsa bakiye eksiye düşer (İK-36) |

## 9. Komisyon ve Bölüşüm (Faz 1b)

Bölüşüm, saf bir domain servisidir: girdi olarak tutarı, sepet kalemlerini, satıcı paylarını ve komisyon oranlarını, iadede ayrıca önceki iadelerin dağılımını alır; her taraf ve her bileşen için tahsis satırları üretir. Veritabanına, saate ya da başka bir servise erişmez.

**Tahsis bileşenleri:** `MERCHANT_SHARE` (tek satıcılı işyeri), `SELLER_SHARE` (alt satıcı), `MARKETPLACE_SHARE` (pazaryerinin kalem payı), `PSP_FEE_PERCENT`, `PSP_FEE_FIXED`, `BANK_FEE`.

| Tablo | Alanlar |
|---|---|
| `settlement.PaymentAllocation` | ödeme, kalem (ödeme düzeyindeki bileşenlerde boş), taraf, bileşen, oran (yüzdeli bileşenlerde), tutar |
| `settlement.RefundAllocation` | iade, kalem, taraf, bileşen, tutar |

**Hesap kuralları:**

1. PSP komisyonu = oran(tutar) + sabit ücret. Tek satıcılı işyerinde işyerinin payından, pazaryerinde pazaryerinin payından düşülür (İK-42).
2. Pazaryerinde her kalem için: satıcı payı istekten gelir, kalem payı = kalem tutarı − satıcı payı.
3. Banka komisyonu = banka oranı(tutar). PSP'nin gideridir, taraflara yansımaz.
4. **İade, toplam üzerinden hesaplanır (İK-43, İK-44, G13):** Orantılı üç bileşende (satıcı payı, PSP komisyonunun yüzde kısmı, banka komisyonu) bu iadenin payı = yuvarla(bu iade dahil toplam iade × oran) − daha önce iade edilen. Daha önce iade edilen tutar, başarılı iadelerin `RefundAllocation` satırlarından toplanır.
   - Satıcı payı kalem bazındadır: oran = satıcı payı / kalem tutarı, toplam iade o kalemin iadeleridir. Pazaryerinden geri alınan = iade − satıcıdan geri alınan; artan kuruş pazaryerine yazılır (K38).
   - PSP komisyonunun yüzde kısmı ve banka komisyonu ödeme bazındadır. Sabit ücret iade edilmez.
   - Paylar, iade onaylanırken hesaplanıp yazılır. Bir ödemede aynı anda tek bekleyen banka işlemi olabildiği için (6.5) önceki iadeler o anda kesinleşmiştir.
5. İadede kullanılan oran, ödemede uygulanan orandır: PSP komisyonunda oturumdaki kopya (K41), banka komisyonunda çekim anında `PaymentAllocation` satırına yazılan oran. Sonradan oran değişse ya da F6 için düzeltme yapılsa da eski ödemenin iadesi bu oranla hesaplanır.
6. **Neden toplam üzerinden:** Her iade ayrı yuvarlansaydı iade edilen toplam, alınanı kuruş düzeyinde aşabilirdi. 1,01 TL'lik 10 kalemde alınan komisyon 0,25 TL'dir; dokuz ayrı iadede 0,27 TL geri verilirdi. Bu formülle iade edilen toplam alınanı aşmaz ve tutarın tamamı iade edildiğinde alınana eşit olur.

**Özellik tabanlı testler (K63).** Rastgele tutar, kalem ve iade dizileriyle şu değişmezler doğrulanır:

- Pay bileşenlerinin (`MERCHANT_SHARE`, `SELLER_SHARE`, `MARKETPLACE_SHARE`) toplamı ödeme tutarına eşittir. `PSP_FEE_*` işyerinin ya da pazaryerinin payından, `BANK_FEE` PSP'nin gelirinden karşılanır; bu toplama girmez.
- Her iadenin dağılımında pay bileşenlerinin toplamı iade tutarına eşittir.
- Hiçbir bileşende iade edilen toplam, alınan tutarı aşmaz.
- Bir kalemden aynı tutar tek seferde de parça parça da iade edilse, her bileşende iade edilen toplam aynıdır.
- Tam iadeden sonra her bileşenin neti sıfırdır; tek istisna sabit ücrettir. Örneğin PS-1'deki ödeme tamamen iade edilirse işyerinin bakiyesi −0,25 TL olur, PSP'nin bu ödemeden kazancı 0,25 TL'dir (banka komisyonu iade oranında geri dönerse, D1).
- Her yevmiye kaydı dengelidir.

## 10. Pazaryeri, Alt Satıcı ve Hakediş (Faz 1b)

### 10.1 Üye işyeri ve alt satıcı

Tablolar `merchants` şemasındadır.

| Tablo | Önemli alanlar |
|---|---|
| `Merchant` (mevcut, genişler) | tür (`Single`, `Marketplace`, kayıttan sonra değişmez), durum, banka ayarı (1c, İK-72) |
| `FeePlan` | oran, sabit ücret, geçerlilik başlangıcı. Değişiklik yeni satırdır; eski satırlar korunur (İK-02) |
| `SettlementSetting` | N (1–30, G3), geçerlilik başlangıcı |
| `ReturnDomain` (1a) | izinli dönüş alan adları (İK-05) |
| `BankAccount` | taraf, şifreli IBAN, hesap sahibi adı, durum (`PendingApproval`, `Approved`, `Rejected`, `Superseded`), öneren, onaylayan (İK-03) |
| `Submerchant` | pazaryeri, pazaryerindeki satıcı no, tip (bireysel, şahıs, tüzel), ad ya da ünvan, şifreli TCKN/VKN ve kör indeksleri, vergi dairesi, iletişim bilgileri, durum, durum gerekçesi, "elle doğrulandı" işareti (İK-48) |

- TCKN, VKN ve IBAN doğrulamaları (İK-45) domain değer nesneleridir ve birim testleriyle korunur.
- İK-47: `Submerchant(MarketplaceId, TcknHash)` ve `(MarketplaceId, VknHash)` üzerinde filtreli tekil indeks: özet dolu ve durum `PendingApproval`, `Active` ya da `Suspended`. Kör indeks 15.3'te.
- Alt satıcı durumları iş analizi 9.2'deki gibidir. Kodda: `PendingApproval`, `Active`, `Suspended`, `Rejected`, `Closed`.
- **Kapatma (İK-50):** Alt satıcı yalnızca hakediş bakiyesi (200 hesabındaki alt hesabı) sıfırken ve sonucu beklenen ödeme talimatı yokken `Closed` olabilir. Kontrol, taraf kilidi (5.5) altında, durum değişikliğiyle aynı transaction'da yapılır.
- **Olaylar (İK-51):** `submerchant.approved`, `submerchant.rejected`, `submerchant.suspended`, `submerchant.reactivated` ve `submerchant.closed` olayları durum değişikliğiyle aynı transaction'da yazılır (11).

### 10.2 Hakediş kalemleri

| Tablo | Alanlar |
|---|---|
| `settlement.SettlementItem` | taraf, tutar (işaretli), kaynak (çekim, iptal, iade, aktarım, düzeltme) ve no, vade tarihi, serbest bırakma koşulu (Faz 1'de her zaman `DUE_DATE`, K31), durum, ödeme talimatı no |

| İş analizi | Kod |
|---|---|
| `BEKLİYOR` | `Pending` |
| `ÖDENEBİLİR` | `Payable` |
| `BLOKELİ` | Ayrı durum olarak saklanmaz; tarafın blokesinden türetilir (aşağıda) |
| `TALİMATTA` | `InPayout` |
| `ÖDENDİ` | `Paid` |
| `MAHSUPLAŞTI` | `Netted`: toplamı sıfır olan kalemlerin ödemesiz kapanması (G4) |

- Çekimde vade = `IBusinessCalendar`'a göre T + N (N çekim anındaki ayardan). Diğer kalemlerde (iptal, iade, aktarım, düzeltme) vade olayın olduğu gündür (iş analizi 9.4).
- **Bloke (İK-55, K26):** Kalemlerin durumu toplu olarak değiştirilmez. Blokeler ayrı bir tabloda (`settlement.SettlementBlock`: taraf, neden, açan, kaldıran, onay talebi) tutulur. Ödeme günü işi bloke taraflara talimat açmaz; ekranlar bu tarafların kalemlerini "BLOKELİ" gösterir. Askıya alınan alt satıcı ve IBAN hatası (İK-56) bu tablonun iki farklı nedenidir.

### 10.3 Ödeme günü işi

Her iş günü 10:00'da (Europe/Istanbul), iş tarihi anahtarıyla bir kez çalışır (12). İşi PSP.WORKER başlatır; hesap ve kayıt core'da, EFT bağlantısı POSWS'tedir.

| # | Adım | Nerede | Transaction |
|---|---|---|---|
| 1 | Vadesi gelen `Pending` kalemler `Payable` olur | Core (`PreparePayoutDay`) | Tek |
| 2 | Her taraf için: taraf kilidi alınır, ödenebilir bakiye hesaplanır (vadesi gelmiş artı kalemler + tüm eksi kalemler) | Core (`CreatePayout`) | Taraf başına |
| 3 | Bakiye > 0, taraf aktif, bloke değil ve IBAN'ı onaylıysa: ödeme talimatı (`Created`) ve `PAYOUT_INSTRUCTED` kaydı yazılır, kalemler `InPayout` olur | Core (`CreatePayout`) | 2 ile aynı |
| 4 | Bakiye = 0 ve kalem varsa: kalemler `Netted` olur. Para çıkışı olmadığı için bu adım bloke ya da IBAN'ı onaysız taraflar için de çalışır | Core (`CreatePayout`) | 2 ile aynı |
| 5 | Talimatlar SIM.EFT'ye gönderilir: önce `Sent` yazılır, sonra istek gönderilir (K47) | POSWS (`SendPayout`), kayıt core'da | Talimat başına |
| 6 | Sonuç sorguyla öğrenilir: `COMPLETED` → `PAYOUT_SUCCEEDED`, kalemler `Paid`; `REJECTED` → `PAYOUT_FAILED`, kalemler `Payable`'a döner | POSWS (`InquirePayout`), kayıt core'da | Talimat başına |

**Ödeme talimatı (`settlement.Payout`, iş analizi 9.6):**

| İş analizi | Kod | SIM.EFT durumu |
|---|---|---|
| `OLUŞTURULDU` | `Created` | — |
| `GÖNDERİLDİ` | `Sent` | `RECEIVED`, `PROCESSING` |
| `BAŞARILI` | `Paid` | `COMPLETED` |
| `BAŞARISIZ` | `Failed` + neden kodu | `REJECTED` |

- `Payout(PartyId, BusinessDate)` tekil indeks: bir tarafa günde en fazla bir talimat (İK-54).
- IBAN'ı core çözer ve yalnızca `SendPayout` için POSWS'e verir (15.3).
- `İSİM_UYUŞMAZLIĞI`, `IBAN_GEÇERSİZ` ve `HESAP_KAPALI` sonuçları tarafa IBAN blokesi koyar (İK-56). `ZAMAN_AŞIMI` ve `YETERSİZ_BAKİYE` blokesizdir, kalemler ertesi ödeme gününe kalır. `YETERSİZ_BAKİYE` ayrıca operasyon alarmı üretir (G9).
- Adım 2'den önce İK-57 tutarlılık kontrolü yapılır: tarafın 200 bakiyesi kalemlerinin toplamına eşit değilse o taraf atlanır ve alarm üretilir.

### 10.4 Eksi bakiye yaşlandırma (K23)

Günlük iş:

1. Ödenebilir bakiyesi eksi olan ve açık eksi kalemlerinin en eskisi 30 günden eski alt satıcılar bulunur.
2. Eksi tutar pazaryerine aktarılır: alt satıcıya artı, pazaryerine eksi aktarım kalemi; `BALANCE_TRANSFER` kaydı; `balance.transferred` olayı. Alt satıcının kalemleri bundan sonra toplamı sıfır olduğu için `Netted` olur.
3. Aynı kural pazaryerine ve tek satıcılı işyerine (İK-58) uygulanır; bunlarda aktarım 120 operasyon alacağına yapılır (`RECEIVABLE_TRANSFER`) ve operasyon kuyruğunda görünür.

**Alacağın tahsili (İK-59, G19):** Tahsil edilen tutar önce SIM.EFT panelinden PSP hesabına gelen havale olarak girilir. Hesap hareketi içe aktarılırken havale deftere yazılmaz, eşleşmemiş hareket olarak bekler. `RecordReceivableCollection` onay talebi bu hareketi gösterir; tutarları aynıysa onayla birlikte `RECEIVABLE_COLLECTED` kaydı yazılır. Bir hareket tek talepte kullanılır ve tutar, tarafın o anki 120 bakiyesini aşamaz.

## 11. Webhook (Faz 1a, K52, K54)

Tablolar `notifications` şemasındadır.

| Tablo | Alanlar |
|---|---|
| `WebhookEndpoint` | işyeri, adres, şifreli gizli anahtar, şifreli eski anahtar ve geçerlilik sonu (İK-66), etkin mi |
| `WebhookEvent` | olay no, işyeri, tip, gövde (JSON, olay anındaki nesnenin tam hali), oluşma zamanı, durum (`Pending`, `Delivered`, `Failed`), deneme sayısı, sonraki deneme zamanı, kira sonu |
| `WebhookDelivery` | olay no, deneme no, gönderim zamanı, süre, HTTP kodu, hata, yanıt gövdesinin ilk 1 KB'ı |

- **Outbox:** Olay satırı, olayı doğuran değişiklikle aynı transaction'da yazılır. Ödeme onaylanıp olay yazılmaması ya da tersi mümkün değildir. `WebhookEvent` tablosu bu yüzden outbox'ın kendisidir; ayrı bir mesaj tablosu gerekmez.
- **Gönderim:** PSP.WORKER, core'dan zamanı gelmiş olayları ister (`ClaimDueWebhooks`). Core satırları 2 dakikalığına kiralar (TK-40), imzayı hesaplar ve adres, gövde, imza olarak verir. Worker gönderir ve sonucu yazdırır (`RecordWebhookDelivery`). Birden fazla worker çalışsa da aynı olay aynı anda iki kez gönderilmez. Gizli anahtar core'dan çıkmaz.
- Worker gönderdikten sonra sonucu yazamadan çökerse olay kira dolunca yeniden gönderilir. Bu yüzden teslimat "en az bir kez"dir; işyeri tekrarları olay numarasıyla ayıklar (İK-61).
- Zaman aşımı 10 sn (İK-63). İlk gönderim olay oluşunca yapılır; başarısız olursa 1 dk, 5 dk, 30 dk, 2 sa, 6 sa, 12 sa, 24 sa ve 24 sa aralıklarla 8 kez tekrarlanır (İK-64, G15). Aralık, önceki gönderimin sonucundan sayılır; HTTP istemcisi kendi başına ayrıca tekrar yapmaz. Sekizinci tekrar da başarısız olursa olay `Failed` olur.
- Elle gönderme (İK-67) takvimden bağımsız tek bir teslimat denemesidir ve deneme kayıtlarına eklenir, 8 tekrara sayılmaz. Başarılı olursa olay `Delivered` olur ve kalan tekrarlar yapılmaz.

**Olayların üretildiği yerler (iş analizi 11.1):**

| Olay | Üreten adım |
|---|---|
| `payment.succeeded` | 6.2 adım 10 (satış ya da ön provizyon onayı), 6.5 sorgu onayı |
| `session.failed` | Oturumun `Failed` olması (6.2 adım 4, 8 ve 10; 6.5) |
| `session.expired` | Oturum süre dolumu işi (12), 6.3 kontrol 7 |
| `payment.captured`, `payment.voided` | Çekim ve iptal onayı (6.6) |
| `payment.expired` | Ön provizyon süre dolumu (6.6) |
| `refund.succeeded`, `refund.failed` | İade sonucu (6.6) |
| `submerchant.*` | Alt satıcı durum geçişleri (10.1) |
| `payout.paid`, `payout.failed` | 10.3 adım 6 |
| `balance.transferred` | 10.4 adım 2 |

**İstek biçimi:**

```
POST <işyerinin webhook adresi>
Content-Type: application/json
EnesPay-Event-Id: 01a28317-40b0-7...
EnesPay-Signature: t=1797495670,v1=5f2b...e1

{"id":"01a28317-40b0-7...","type":"payment.succeeded","createdAt":"2026-12-17T08:21:08Z",
 "data":{"object":{ ...ödemenin olay anındaki hali... }}}
```

- İmza: `HMAC-SHA256(gizli anahtar, t + "." + ham gövde)`, onaltılık. `t` gönderim zamanıdır (Unix saniye); işyeri 5 dakikadan eski istekleri reddeder (İK-62).
- Anahtar yenilemeden sonraki 24 saat boyunca başlıkta iki `v1` değeri bulunur: yeni ve eski anahtarla (İK-66).
- Gizli anahtar, API anahtarından farklı olarak **özetlenemez**, çünkü PSP her gönderimde onunla imza üretmek zorundadır. Bu yüzden 15.3'teki alan şifrelemesiyle saklanır.
- Gövde hiçbir zaman kart numarası, CVV ya da kişisel verinin açık halini içermez; ödeme nesnesindeki kart bilgisi maskelidir.
- Entegrasyon dokümanında işyerine imza doğrulama adımları ve "olay numarasıyla tekrarları ayıkla" kuralı yazılır.

## 12. Zamanlanmış İşler ve PSP.WORKER (K53)

**Altyapı:**

- Zamanlayıcı PSP.WORKER'dadır. Her iş bir `BackgroundService` içinde `PeriodicTimer` ile uyanır ve işi yapacak core ya da POSWS işlemini çağırır. Worker'da iş kuralı ve veritabanı bağlantısı yoktur.
- **Tekil çalışma:** Günlük işler `StartJob` ile başlar. Core, `platform.JobRun(JobName, RunKey)` tekil indeksine bir satır ekler; çalışma anahtarı iş tarihidir (ör. `payout:2026-12-17`). Satır eklenemiyorsa iş o gün zaten çalışmıştır ya da başka bir worker'dadır. Durum, başlangıç, bitiş ve hata da bu tabloda tutulur.
- **Yarıda kalan iş:** Çalışma satırı da kuyruk satırları gibi kiralanır (TK-40) ve iş sürdükçe kira uzatılır. Worker çökerse kira dolunca aynı çalışma yeniden alınır ve kaldığı yerden sürer; adımların her biri idempotenttir (TK-30).
- **Telafi:** Worker açıldığında, kaçırılmış iş tarihleri sırayla çalıştırılır (ör. bilgisayar kapalıyken geçen ödeme günü).
- **Test edilebilirlik:** Her işin mantığı, zamanlayıcıdan bağımsız bir `RunOnceAsync(şimdi)` metodundadır. Testler zamanı `FakeTimeProvider` ile ilerletip işi doğrudan çağırır (TR3).

| İş | Zamanlama | İşi yapan | Faz |
|---|---|---|---|
| Sonuçsuz kalmış (2 dakikadan eski) `Sent` banka işlemlerini `Uncertain` yapma | Her dakika | Core | 1a |
| Belirsiz banka işlemi sorgusu | 15 saniyede bir; sonraki sorgu zamanı gelenler | POSWS | 1a |
| Ödeme oturumu süre dolumu (aktif denemesi `AuthorizationSent` ya da `Uncertain` olan oturumlar hariç; onlar banka sonucuyla kapanır) | Her dakika | Core | 1a |
| Ön provizyon süre dolumu (6 gün) | Saatlik | POSWS | 1a |
| Webhook teslimatı | Sürekli (birkaç saniyede bir) | Worker | 1a |
| Idempotency ve süresi dolmuş geçici kayıt temizliği | Günlük 03:00 | Core | 1a |
| Hesap hareketi içe aktarma (valör girişi) | İş günleri 09:00 ve elle | POSWS | 1b |
| Ödeme günü | İş günleri 10:00 | Core | 1b |
| Ödeme talimatı gönderimi ve sonucu | Sürekli | POSWS | 1b |
| Eksi bakiye yaşlandırma | Günlük 02:00 | Core | 1b |
| Defter ve hakediş değişmez kontrolleri (İK-57, İK-60) | Günlük 06:00 ve ödeme gününden önce | Core | 1b |
| Günsonu dosyası içe aktarma ve işlem mutabakatı | Dakikada bir klasör taraması | POSWS (dosya), core (mutabakat) | 1c |
| Nakit mutabakatı | Hesap hareketi ya da günsonu dosyası içe aktarıldıktan sonra | Core | 1c |
| Defter mutabakatı | Günlük 06:00, değişmez kontrolleriyle birlikte | Core | 1c |

## 13. Mutabakat (Faz 1c)

### 13.1 Veri modeli

Tablolar `reconciliation` şemasındadır.

| Tablo | Alanlar |
|---|---|
| `SettlementFile` | banka, terminal, batch no, batch tarihi, dosya adı, SHA-256, içe aktarma zamanı, durum, satır ve toplam bilgileri, valör tarihi, parasının yattığı hesap hareketi (boşsa henüz yatmadı). Özet tekil, `(banka, terminal, batch no)` tekil |
| `SettlementFileLine` | dosya, satır no, ayrıştırılmış alanlar, eşleşme durumu, eşleşen banka işlemi (doluysa tekil: bir işlem tek satırla eşleşir) |
| `ReconciliationRun` | iş tarihi (işlemde günsonu tarihi, nakitte valör günü), seviye (işlem, nakit, defter), durum, sayılar (İK-69) |
| `ReconciliationDifference` | fark tipi (F1…F7), durum, tutar etkisi, ilgili dosya satırı ve PSP kaydı (F7'de dosyalar ve hesap hareketi), çözüm türü, gerekçe, onay talebi, otomatik kapandı mı |

Fark durumları (iş analizi 12.4): `AÇIK` = `Open`, `İNCELEMEDE` = `InReview`, `ONAY_BEKLİYOR` = `PendingApproval`, `KAPANDI` = `Closed`.

### 13.2 İşlem mutabakatı

1. PSP.POSWS dosyayı okur ve doğrular: özet, başlık ve toplam satırı, adet ve tutar toplamları. Tutmazsa dosya reddedilir, alarm üretilir. Tutarsa satırları core'a yazdırır (`ImportSettlementFile`); sonraki adımlar core'dadır. Günsonundan önce gönderilip sonucu hâlâ beklenen (`Sent`, `Uncertain`) işlem varsa karşılaştırma o işlem netleşene kadar, en çok 15 dakika bekler.
2. Her `D` satırı için PSP'deki banka işlemi `(sipariş no, RetrefNum)` anahtarıyla aranır. İşlem tipi anahtara girmez; girseydi tip farkı (F5) hiç bulunamazdı (G18).
   - Bulunursa önce işlem tipi ve durum karşılaştırılır (F5). Durumda ödemenin son hali esastır: iptal edilmiş bir satış ya da çekim dosyada görünüyorsa F5'tir. İkisi de aynıysa tutar (F4) ve banka komisyonu (F6; PSP tarafında tahsis edilen `BANK_FEE`) karşılaştırılır. F5 açılan satırda F4 ve F6 ayrıca açılmaz. İşleme ait açık bir F1 farkı varsa otomatik kapanır (FE-2: ertesi güne kaydırılmış işlem).
   - Bulunamazsa ya da işlem başka bir satırla zaten eşleşmişse F3 oluşur.
3. PSP'nin bu batch'e ait onaylanmış satış, çekim ve iadeleri (yanıttaki `BatchNum`, yoksa günsonu tarihi, 5.3) dosyada yoksa F1 oluşur. İptal edilmiş işlem dosyada beklenmez.
4. Bir sonraki günsonu dosyasından sonra hâlâ eşleşmeyen F1, F2'ye dönüşür.
5. Açık farkı olmayan gün `ReconciliationRun` tablosunda "tamamlandı" olur (İK-69).
6. Fark, ilgili ödemenin hakedişini bloke etmez; bloke kaydı açılmaz (İK-70). F3'te ödeme kaydı olmadığı için hakediş kalemi de oluşmaz.

### 13.3 Farkların deftere etkisi (G5)

| Fark | Defter etkisi |
|---|---|
| F1 | Yok; PSP kaydı zaten var, zamanlama farkı |
| F2 | Yok; çözüm türü "PSP kaydı düzeltilecek" seçilirse `RECON_CORRECTION` (ör. `CAPTURE`'ın tersi) |
| F3 | Dosyadaki net tutar kadar: satış ve çekimde (artı) 110 B / 290 A, iadede (eksi) 290 B / 110 A |
| F4 | İşaretli brüt tutar farkı kadar (dosya − PSP): fark artıysa 110 B / 290 A, eksiyse 290 B / 110 A |
| F5 | Net tutar farkı kadar (dosya − PSP; iptal edilmiş işlemde PSP neti 0): fark artıysa 110 B / 290 A, eksiyse 290 B / 110 A. Net aynıysa kayıt yok |
| F6 | İşaretli banka komisyonu farkı kadar (dosya − PSP), ters yönde: banka fazla komisyon kesmişse net alacak azalır, 290 B / 110 A; az kesmişse 110 B / 290 A. Örneğin PS-2'de dosya 17,00 yerine 20,00 komisyon gösterirse 290 B 3,00 / 110 A 3,00 |
| F7 | Yatan para eksikse fark 290 B / 110 A, fazlaysa 110 B / 290 A ile askıya alınır |

290'daki bakiye, ilgili farkın çözümüyle (`RECON_CORRECTION`) kapanır. Defteri değiştiren her çözüm dört göz onayından geçer (14.3).

### 13.4 Nakit ve defter mutabakatı

- **Nakit (G17, G18):** Hesap hareketindeki valör girişi, PSP'nin ödeme kayıtlarıyla değil günsonu dosyalarının net toplamıyla karşılaştırılır.
   - Bir bankadan beklenen tutar, valörü gelmiş ve parası henüz yatmamış dosyaların net toplamıdır (7.4). Toplam artı değilse giriş beklenmez, tutar sonraki valöre devreder.
   - Giriş bu tutardan farklıysa ya da beklenen para o gün yatmadıysa fark F7'dir.
   - Giriş, açıklamasındaki batch numaralarıyla dosyalara bağlanır ve o dosyaların parası yatmış sayılır. Bir dosya yalnızca bir girişe bağlanabilir.
   - Açıklamadaki bir batch'in dosyası henüz gelmediyse karşılaştırma, dosya içe aktarılınca yapılır.
- **Defter:** Her gün 110 banka bakiyesi, o bankada onaylanmış ama parası henüz yatmamış işlemlerin net toplamıyla karşılaştırılır (8.4). Parası yatmamış dosya ve işlemler için 110'a yazılmış askı ve düzeltme kayıtları da (13.3) hesaba katılır.

## 14. Kimlik, Yetki ve Dört Göz (K61)

### 14.1 Keycloak

| İstemci | Tür | Kullanan |
|---|---|---|
| `enespay-api` | Kaynak (audience) | PSP.API |
| `enespay-web` | Gizli istemci, yetkilendirme kodu + PKCE | PSP.WEB (mevcut) |
| `enespay-backoffice` | Gizli istemci, yetkilendirme kodu + PKCE | PSP.BACKOFFICE |

| Rol | İş analizi karşılığı |
|---|---|
| `merchant-admin` | İşyeri yöneticisi |
| `merchant-viewer` | İşyeri izleyicisi |
| `ops-specialist` | Operasyon uzmanı |
| `ops-manager` | Operasyon yöneticisi |
| `sim-admin` | Simülatör yöneticisi |

- İşyeri kullanıcılarının token'ında `merchant_id` claim'i bulunur (kullanıcı özniteliği eşlemesi; bu ayar repoda değil, yerel Keycloak veritabanındadır). Operasyon kullanıcılarında bu claim yoktur.
- Realm ayarı 1a-1'de dışa aktarılıp `infra/keycloak` altına alınır (istemci gizli anahtarları hariç) ve Aspire açılışında içe aktarılır. Keycloak'un kendi veritabanı da SQL Server'dadır (K71); veri taşınmaz, realm dosyasından yeniden kurulur.
- Keycloak yalnızca insanları tanır. Uygulamalar birbirini servis anahtarıyla tanır (4.5): core ve POSWS kullanıcı token'ı doğrulamaz, PSP.API'nin doğruladığı kimliği başlıktan alır.
- Tek realm tercih edildi, çünkü PSP.API'nin tek bir token yayıncısını doğrulaması yeterli olur. Gerçek bir kuruluşta çalışan girişleri genellikle kurumsal kimlik sağlayıcısından ve ayrı bir realm'den gelir; bu ileride eklenebilir.

### 14.2 API yetki politikaları

| Politika | Şart | Kullanıldığı yer |
|---|---|---|
| `MerchantApi` | API anahtarı | Oturum, ödeme, iade, alt satıcı uçları |
| `MerchantPanelRead` | JWT + `merchant_id` + `merchant-admin` ya da `merchant-viewer` | Panelin okuma uçları |
| `MerchantPanelWrite` | JWT + `merchant_id` + `merchant-admin` | Panelden iptal ve iade, işyeri bilgileri, API anahtarı yönetimi, izinli dönüş adresleri, webhook ayarı ve yeniden gönderme, alt satıcı kaydı, IBAN önerisi |
| `Ops` | JWT + `ops-specialist` ya da `ops-manager` + `merchant_id` yok | `/api/v1/ops/...`; alt satıcı onayı, reddi ve askıya alma (İK-49) |
| `OpsManager` | JWT + `ops-manager` | Dört göz taleplerini karara bağlama (14.3), komisyon ve N değişikliği, banka ve terminal ayarları, işyerinin banka ayarı (İK-72) |

- **TK-22:** Varsayılan politika "reddet"tir. Politikası açıkça belirtilmemiş bir uç noktaya erişilemez. Mevcut `MerchantsController.Create` ve `GetById` `Ops` politikasına, `me/details` ve `me/api-keys` uçları `MerchantPanelRead` ve `MerchantPanelWrite` politikalarına bağlanır.

### 14.3 Dört göz (İK-01, K28)

Genel bir **onay talebi** mekanizması:

| Alan | Açıklama |
|---|---|
| tip | `LedgerCorrection`, `ReleaseSettlementBlock`, `ReactivateSubmerchant`, `RecordReceivableCollection` |
| içerik | Onaylanınca yapılacak işlemin tam verisi (JSON) |
| hazırlayan, hazırlama zamanı | Keycloak kullanıcı no |
| karar veren, karar zamanı, karar, gerekçe | |
| durum | `Pending`, `Approved`, `Returned`, `Cancelled` |

- **TK-23:** Hazırlayan ve karar veren aynı kişi olamaz; kural hem domain'de hem veritabanında (`ops.ApprovalRequest` üzerinde `CHECK (DecidedBy <> RequestedBy)`) uygulanır.
- Onaylanan talebin işlemi, onayla aynı core işleminde ve aynı transaction'da çalışır. Örneğin düzeltme kaydı ancak onayla birlikte deftere yazılır (KK-1c-3).

### 14.4 Denetim izi (FOG-4)

- `ops.AuditLog`: kim (kullanıcı ya da iş adı), ne zaman, işlem, varlık tipi ve no, eski değer, yeni değer (JSON), korelasyon kimliği. Faz 1b'den itibaren yazılır.
- Core'daki EF Core `SaveChanges` kesicisi (interceptor), işaretlenmiş varlıklardaki değişiklikleri otomatik yazar. Kullanıcı bilgisi core'a gelen başlıktan alınır (TK-31).
- Tablo, yevmiye gibi yalnızca eklemeye açık bir defter tablosudur (8.1); satırları değiştirilemez ve silinemez. Bu yüzden kişisel veri buraya yalnızca şifreli haliyle girer.

## 15. Güvenlik, PCI-DSS ve KVKK

### 15.1 Kart verisi

Kart numarasının bulunabileceği yerler (K79):

```
Alıcının tarayıcısı --> PSP.CHECKOUT (bellek) --> PSP.POSWS (bellek)
                                                      |
SIM.BANKS <-- tarayıcı (otomatik form) <-- PSP.CHECKOUT <-- form alanları
```

Kart numarasının **hiçbir zaman bulunmadığı** yerler: PSP.CORE, veritabanı (ilk 6 ve son 4 hariç), PSP.WORKER, işyeri API'si, paneller, loglar, izler, hata mesajları, webhook gövdeleri, banka ham mesaj kayıtları.

| Kontrol | Uygulama |
|---|---|
| Kalıcı yazmama | Kart verisi bir domain varlığında alan olarak bulunmaz; yalnızca ödeme sayfasının istek modelinde ve POSWS'teki adaptöre verilen bellek nesnesinde vardır (TK-17). Core'a yalnızca ilk 6, son 4 ve marka gider |
| Log | Ödeme sayfasının kart gönderimi, 3D formu yanıtı ve `Start3D` çağrısı için istek/yanıt gövdesi loglama kapalıdır. Kart taşıyan modellerin `ToString` çıktısı maskelidir (mevcut `PaymentCardRequest` örneği) |
| Uygulamalar arası | PSP.CHECKOUT ile PSP.POSWS arasındaki bağlantı her ortamda HTTPS'tir |
| Önbellek | Kart formu ve otomatik form yanıtları `Cache-Control: no-store` taşır |
| Script | Ödeme sayfasında dış kaynaklı script yoktur. Tüm scriptler aynı kaynaktan ve bütünlük özetiyle (SRI) yüklenir. PCI DSS v4.0.1'in ödeme sayfası scriptlerine ilişkin 6.4.3 ve sayfa değişikliği tespitine ilişkin 11.6.1 gereklilikleri bu ilkeyle uyumludur |
| Başlıklar | Katı CSP (`script-src 'self'`, `form-action 'self'` + banka ayarlarındaki 3D adresleri, `frame-ancestors 'none'`), HSTS, `X-Content-Type-Options` |
| CVV | Hiçbir koşulda saklanmaz (İK-14) |
| Doğrulama | **PAN avcısı testi** (KK-1a-9): bilinen test kartlarıyla tüm senaryolar çalıştırılır, ardından bütün süreçlerin logları ve tüm veritabanı metin kolonları bu numaralar için taranır. Tek bir eşleşme testi kırar |

### 15.2 Uygulama güvenliği

| Konu | Önlem |
|---|---|
| Açık yönlendirme | Dönüş adresi izinli alan adlarıyla tam eşleşmelidir (İK-05) |
| SSRF | Webhook adresi geliştirme ortamı dışında yalnızca `https` olabilir; özel ve yerel IP aralıklarına gönderim yapılmaz |
| Kart deneme saldırıları | Kart gönderiminde IP ve oturum başına hız sınırı; oturum başına en fazla 3 başarısız, toplam 10 deneme (İK-12) |
| Kimliksiz uçlar | Yalnızca ödeme sayfası, 3DS dönüşü, sağlık kontrolü (`/api/health`, ayrıntı döndürmez) ve API dokümanı (`/openapi/v1.json`, `/swagger`; panelin "API Dokümantasyonu" düğmesi buraya gider). Diğer her uç politika gerektirir (TK-22) |
| İç uygulamalar | PSP.CORE ve PSP.POSWS dışarıya kapalıdır; servis anahtarı ve işlem izni ister (K78). İnternete açık uygulamalarda veritabanı bilgisi, banka şifresi ve şifreleme anahtarı bulunmaz |
| Sırlar | Her anahtar yalnızca kullanan süreçtedir: terminal sırlarının anahtarı PSP.POSWS'te, kişisel veri ve webhook anahtarları PSP.CORE'da. Geliştirmede `user-secrets`'tadır (mevcut düzen). Terminal şifreleri ve mağaza anahtarları veritabanında şifreli saklanır (K68, TK-27) |
| Bağımlılıklar | `dotnet list package --vulnerable` ve GitHub bağımlılık uyarıları |

### 15.3 Kişisel veri (KVKK) ve alan şifreleme (K62)

- TCKN, VKN, IBAN ve webhook gizli anahtarlarını PSP.CORE, banka terminal sırlarını PSP.POSWS **AES-GCM** ile şifreler; ikisinin anahtarları ayrıdır. Şifreli metin anahtar sürümüyle öneklidir; anahtar yenilendiğinde eski veriler eski anahtarla okunmaya devam eder. Anahtarlar yapılandırmadan gelir (geliştirmede `user-secrets`).
- **Kör indeks:** Şifreli alan üzerinde tekillik kontrolü yapılamaz, çünkü aynı değer her seferinde farklı şifreli metin üretir. Bu yüzden normalleştirilmiş değerin ayrı bir anahtarla `HMAC-SHA256` özeti ayrı bir kolonda tutulur; tekil indeks bu kolondadır (İK-47).
- Paneller kişisel verileri maskeli gösterir (FOG-6). Açık hali görmek yetki gerektirir ve denetim izine yazılır.
- Alıcıdan yalnızca gereken veri alınır (6.7). Kayıtlar silinmez (FOG-7).

## 16. Gözlemlenebilirlik ve Operasyon Alarmları

- OpenTelemetry ile izler PSP süreçlerinden simülatörlere kadar uzanır; bir ödemenin tarayıcıdan bankaya ve geri dönüşü, aradaki POSWS ve core çağrılarıyla birlikte tek iz olarak görülür.
- Ölçümler: oturum dönüşüm oranı, provizyon onay oranı, banka yanıt süresi, core işlemlerinin süresi ve hata oranı, belirsiz işlem sayısı, webhook başarısızlık oranı, ödeme günü toplamları.
- Sağlık kontrolleri: core veritabanına, POSWS bankalara ve core'a, diğer uygulamalar core'a ve POSWS'e, PSP.API ayrıca Keycloak'a erişimini kontrol eder.

**Operasyon alarmları** (`ops.Alert`; tablo ve güvenlik olayı kaydı 1a'da, operasyon panelindeki ekranı 1b'de):

| Alarm | Kaynak |
|---|---|
| Defter dengesi bozuk | İK-60 kontrolü |
| Hakediş–defter tutarsızlığı | İK-57 kontrolü |
| 15 dakikayı aşan belirsiz işlem | Sorgu döngüsü |
| Geçersiz 3DS dönüş imzası | A6, güvenlik olayı |
| Reddedilen günsonu dosyası | 13.2 |
| Başarısız ödeme talimatı, PSP hesabında yetersiz bakiye | 10.3 |

## 17. Test Stratejisi (K63)

| Katman | Araç | Kapsam |
|---|---|---|
| Domain birim testleri | xUnit (mevcut) | Durum makineleri, değer nesneleri (oran, TCKN, VKN, IBAN), 3DS eşlemesi |
| Kural testleri | xUnit | Bölüşüm hesaplayıcısı, kayıt kuralları, PS-1…PS-7 (KK-1b-1) |
| Özellik tabanlı testler | FsCheck | 9'daki değişmezler, yevmiye dengesi |
| Simülatör ve adaptör testleri | xUnit | Resmi hash test vektörleri (TK-19), XML üretimi ve ayrıştırma, senaryo motoru. Adaptörler PSP.POSWS.TEST'te, simülatör SIM.BANKS.TEST'te |
| Entegrasyon testleri | Testcontainers (SQL Server) + WebApplicationFactory | API akışları, core işlemleri ve izinleri, idempotency, eşzamanlı iade, veritabanı kısıtları, defter tablolarının değişmezliği, kuyruk kiralama, zamanlanmış işler |
| Senaryo testleri | Entegrasyon testleri + gerçek SIM.BANKS süreci | SS-01…SS-14 (KK-1a-1…4, KK-1a-6) |
| Uçtan uca | Playwright (isteğe bağlı) | Tarayıcıda ödeme sayfası → 3DS → işyerine dönüş (KK-1a-1) |
| Mimari testleri | NetArchTest ya da ArchUnitNET | TK-02, TK-03, TK-04, TK-28 |

- **TK-24:** Veritabanı davranışına bağlı testler bellek içi veritabanıyla değil, gerçek SQL Server ile çalışır. Filtreli tekil indeksler, `rowversion`, `READPAST` ve defter tabloları bellek içi sağlayıcıda yoktur.
- Tek bir SQL Server kapsayıcısı bütün testlerde ortaktır, her test sınıfı kendi veritabanını oluşturur ve sonunda siler. Defter tabloları temizlenemediği için (8.2) ortak veritabanı kullanılmaz.
- **Kopma testleri:** 4.6'daki tablonun her satırı bir testtir: POSWS ile core ya da banka arasındaki bağlantı belirli bir adımda kesilir, sonunda tek bir banka işlemi ve doğru bir ödeme durumu kaldığı doğrulanır. Bankaya hiç bağlanılamayan satırda hakkın düşmediği ve oturumun yeniden `Open` olduğu da doğrulanır (KK-1a-10).
- **TK-25:** Zamana bağlı her kural (T + N, 6 gün, 30 gün, 180 gün, 30 dakika, günsonu, ödeme günü, webhook takvimi) `FakeTimeProvider` ile saniyeler içinde test edilir.

**Kabul kriterleri → test türü:**

| Kriter | Test |
|---|---|
| KK-1a-1 | Uçtan uca ya da senaryo testi |
| KK-1a-2…4 | Senaryo testleri |
| KK-1a-5…7 | Entegrasyon testleri (zaman ilerletmeli) |
| KK-1a-8 | Entegrasyon testi (zaman ilerletmeli), `500` dönen sahte webhook alıcısıyla: ilk gönderim + 8 tekrar, sonra `Failed` |
| KK-1a-9 | PAN avcısı testi (15.1) |
| KK-1a-10 | Kopma testi (bankaya bağlantı kurulamıyor) |
| KK-1b-1, 1b-2 | Kural testleri + özellik tabanlı testler |
| KK-1b-3…7 | Entegrasyon testleri |
| KK-1c-1…3 | Fark enjeksiyonlu entegrasyon testleri; F5 için elle hazırlanmış dosya |
| KK-1c-4 | Senaryo testlerinin NestPay kabuğuyla çalıştırılması |

## 18. Geliştirme Planı

Her adım, bir önceki adımın çalışan sonucunun üzerine kurulur ve kendi testleriyle biter. Geliştirme mevcut repoda yeni bir dalda yapılır; başlamadan önce bugünkü hal bir etiketle saklanır (K80).

Faz 1b ve 1c tahminleri ön analizdeki aralıklarla uyumludur. Faz 1a'nın tahmini ön analizdeki 120–180 saati aşar: v0.2'de 139–198 saatti, SQL Server'a geçiş ve PSP.CORE ile PSP.POSWS'in ayrılmasıyla 167–238 saat oldu.

### 18.1 Faz 1a

| # | Adım | İçerik | Bitti sayılır | Efor (sa) |
|---|---|---|---|---|
| 1a-1 | Temel düzeltmeler | Etiket ve yeni dal, projelerin `src/` ve `tests/`'e taşınması, Aspire AppHost (`enespay` realm'inin dışa aktarımı `infra/keycloak` altına eklenir ve açılışta içe aktarılır), `TimeProvider`, UUIDv7, Keycloak rolleri ve yetki politikaları (14.1, 14.2), `MerchantsController` yetkisi, zorunlu idempotency başlığı, kodsuz domain hataları | Mevcut testler geçer; uygulama Aspire ile ayağa kalkar; yetkisiz üye işyeri oluşturulamaz | 14–20 |
| 1a-2 | SQL Server ve PSP.CORE | EF Core sağlayıcısı, şema ve PascalCase adlar, tek başlangıç migration'ı, `--migrate`, `rowversion`; PSP.CONTRACTS, PSP.CLIENTS, PSP.CORE; servis anahtarı, işlem izinleri, işyeri filtresi; mevcut üye işyeri, API anahtarı ve idempotency işlemlerinin taşınması; entegrasyon test projesi | PSP.API'de veritabanı bağlantısı yok (TK-28 testi geçer); mevcut uçlar core üzerinden çalışır; izni olmayan çağrı `403` alır | 20–30 |
| 1a-3 | SIM.BANKS + Garanti XML API | Çekirdek, banka ayar kaydı ve yol öneki, terminal, test kartları, limit, XML işlem tipleri, `HashData` doğrulama, batch numarası, batch kapatma (zamanlanmış ve elle), senaryo motoru (3DS hariç), simülatör panelinin 1a ekranları (7.5) | Resmi test vektörleri geçer; SS-02…05 ve SS-10 XML düzeyinde üretilir | 22–32 |
| 1a-4 | PSP.POSWS ve Garanti adaptörü | Banka, terminal ve yetenek kayıtları (başlangıç verisi), alan şifreleme, adaptör seçimi; XML üretimi ve ayrıştırma, imza tarifi, üç değerli sonuç, "önce yaz, sonra gönder" kalıbı (TK-32…35), maskeli mesaj kaydı | Adaptör tüm işlem tiplerini simülatöre karşı yapar; terminal sırları veritabanında şifreli; core kapalıyken bankaya istek gitmez | 26–36 |
| 1a-5 | Ödeme oturumu | Domain, API, izinli dönüş adresleri ayarı, İK-04, İK-05, İK-11…13, kart alanlarının API'den kaldırılması, PSP.WEB'de test oturumu ekranı (TR7) | Oturum açılır, kurallar testlerle doğrulanır | 10–15 |
| 1a-6 | Ödeme sayfası ve 3DS | PSP.CHECKOUT, `Start3D` ve `Complete3D`, `gt3dengine` ve 3DS sayfası, dönüş doğrulama, provizyon, işyerine dönüş, güvenlik olayı kaydı (`ops.Alert`) | KK-1a-1 (webhook hariç), KK-1a-4, SS-06, 07, 11, 14 | 25–35 |
| 1a-7 | PSP.WORKER ve belirsiz işlemler | Zamanlayıcı, çalışma kaydı, kiralama; sorgu döngüsü, kurtarma, oturum süre dolumu, kopma testleri (17) | KK-1a-3, KK-1a-10 | 15–20 |
| 1a-8 | Çekim, iptal, iade | Yeni modelle; iade ayırma, günsonu kuralı, ön provizyon süre dolumu; panelde işlem listesi, detayı, iptal ve iade | KK-1a-5…7 | 10–15 |
| 1a-9 | Webhook | Olay ve teslimat tabloları, imza, tekrar takvimi, panelde teslimat kayıtları | KK-1a-8 | 15–20 |
| 1a-10 | Kapanış | SS-01…SS-14 test paketi, PAN avcısı testi, uçtan uca test, işyeri entegrasyon dokümanı | KK-1a-1 (webhook dahil), KK-1a-2, KK-1a-9 | 10–15 |
| | **Toplam** | | | **167–238** |

### 18.2 Faz 1b

| # | Adım | Efor (sa) |
|---|---|---|
| 1b-1 | Üye işyeri ayarları (tür, komisyon planı, N, IBAN onayı), denetim izi | 18–28 |
| 1b-2 | Alt satıcı ve KYC: kayıt, doğrulama algoritmaları, şifreli alanlar (1a-4'teki altyapıyla), kör indeks, durumlar, olaylar | 25–35 |
| 1b-3 | Komisyon ve bölüşüm: `Rate`, hesaplayıcı, tahsis tabloları, pazaryeri oturum kuralları (İK-06…10), komisyon kopyası, özellik testleri | 20–30 |
| 1b-4 | Defter: değiştirilemez tablolar, kayıt kuralları, PS-1…PS-7 | 35–50 |
| 1b-5 | SIM.EFT, SIM.BANKS'te valör ödemesi (İK-36), POSWS'te EFT bağlantısı ve hesap hareketi içe aktarma | 20–30 |
| 1b-6 | Hakediş kalemleri, iş günü takvimi, ödeme günü işi, talimat gönderimi ve sonucu | 25–35 |
| 1b-7 | Mahsup, eksi bakiye yaşlandırma, aktarım, bloke | 15–25 |
| 1b-8 | Dört göz, kalan operasyon alarmları, değişmez kontrolleri | 15–20 |
| 1b-9 | PSP.BACKOFFICE ekranları (iş analizi 14.3), PSP.WEB'in 1b ekranları (iş analizi 14.2) ve 1b raporları (iş analizi 15) | 25–40 |
| | **Toplam** | **198–293** |

### 18.3 Faz 1c

| # | Adım | Efor (sa) |
|---|---|---|
| 1c-1 | Simülatörde günsonu dosyası üretimi ve fark enjeksiyonu | 10–15 |
| 1c-2 | Dosya içe aktarma (atomik yazım, özet, tekrar engeli) | 10–15 |
| 1c-3 | İşlem mutabakatı ve fark türleri | 20–30 |
| 1c-4 | Nakit ve defter mutabakatı | 10–15 |
| 1c-5 | Fark çözüm akışı, dört göz, panel ekranları | 10–20 |
| | **Mutabakat toplamı** | **60–95** |
| 1c-6 | NestPay kabuğu ve adaptörü, ikinci bir NestPay bankasının yalnızca ayarla eklenmesi (K67'nin kanıtı), işyeri bazında banka ayarı (İK-72) | 30–50 |

## 19. İş Analizine Geri Bildirimler ve Doğrulanan Varsayımlar

### 19.1 İş analizine geri bildirimler

Hepsi kabul edildi: G1–G10 İş Analizi v0.4'e, G11 v0.5'e, G12–G19 v0.6'ya işlendi.

| # | Konu | Bulgu | Öneri |
|---|---|---|---|
| G1 | K35, D5 (ön provizyon süresi) | Garanti'nin resmi sayfasına göre ön provizyon blokesi kartta **7–9 gün** kalır, sonra kalkar. PSP'nin 7 günlük süresi bu aralığın alt sınırına denk gelir; 7. gün yapılan bir çekimde bloke kalkmış olabilir | K35 6 güne çekilsin |
| G2 | K37, Troy kartlar | Resmi genel kavramlar sayfası 3DS'i Mastercard, Visa ve Amex için tanımlıyor ve diğer kartlarda 3D'siz provizyon öngörüyor. Aynı portalın test kartı listesinde ise 3D destekli Troy kartlar var | Simülatör Troy'da 3DS yapar, K37 değişmez. Yeni doğrulanacak varsayım: D7 "Troy kartlarda 3DS desteklenir" |
| G3 | K22 (N = 0) | Banka net tutarı T+1'de yatırır (İK-36). N = 0'da hakediş, para PSP hesabına gelmeden ödenir. Bunu karşılayacak PSP'nin kendi parası (özkaynak) hesap planında yok | N'nin alt sınırı 1 iş günü olsun |
| G4 | 9.4 hakediş kalemi durumları | K23 aktarımından sonra alt satıcının kalemlerinin toplamı sıfırdır ama kalemler ödemesiz kapanamıyor | `MAHSUPLAŞTI` durumu eklensin (kodda `Netted`) |
| G5 | 8.3 olay → yevmiye | İK-59 tahsilat kaydı ve 290 askı hesabına alma/çıkarma kayıtları tabloda yok | 8.3'e üç satır eklensin (bu dokümanın 8.3 ve 13.3 bölümlerindeki öneri) |
| G6 | 11.1 `payment.expired` | Ad hem oturumun süresinin dolmasını hem provizyonun süre dolumunu anlatabilir | `payment.expired` yalnızca provizyon süre dolumu için; oturum için `session.expired` eklensin |
| G7 | 5.2 sipariş numarası tekilliği | Başarısız ya da süresi dolmuş bir oturumdan sonra işyeri aynı siparişi yeniden denemek ister | Tekillik yalnızca `BAŞARISIZ` ve `SÜRESİ_DOLDU` dışındaki oturumlar arasında aransın |
| G8 | 6.2 A4 (terk edilen deneme) | Terk edilen denemenin hak düşürüp düşürmediği tanımlı değil | Hak düşürmesin; kötüye kullanıma karşı oturum başına toplam deneme sayısı 10 ile sınırlansın |
| G9 | 9.6 EFT neden kodları | PSP hesabında yeterli para yokken verilen talimatın sonucu tanımlı değil | `YETERSİZ_BAKİYE` neden kodu eklensin (G3 ile ilişkili) |
| G10 | 5.2 alıcı bilgisi | Garanti isteklerinde müşteri IP adresi zorunlu [RESMİ] | IP ödeme sayfası isteğinden alınır, işyerinden istenmez. Alıcı adı ve e-postası isteğe bağlı kalır |
| G11 | 11.1 `payment.failed` | Olay, oturum `BAŞARISIZ` olduğunda gönderiliyor; K45'e göre bu durumda ödeme kaydı yoktur | `session.failed` olarak adlandırılsın |
| G12 | Sözlük, İK-27 (iade) | İş analizi iadeyi günsonundan sonraki yol olarak tanımlıyor; günsonundan önce **kısmi** tutarın nasıl geri verileceği tanımlı değil. Garanti aynı gün kısmi iadeye izin veriyor [RESMİ] | Kısmi iade aynı gün de yapılabilsin; tam tutar için iptal kullanılsın |
| G13 | İK-43, İK-44 (kısmi iadede yuvarlama) | Her iade ayrı yuvarlanırsa çok sayıda küçük iadede geri verilen toplam, alınanı kuruş düzeyinde aşabilir | Satıcı payı, PSP komisyonu ve banka komisyonu toplam iade üzerinden hesaplansın: yuvarla(bu iade dahil toplam iade × oran) − daha önce iade edilen. PS-3 ve PS-4'ün sonuçları değişmez |
| G14 | T'nin tanımı (vade) | Günsonu saatinden (23:00) sonra yapılan çekimin hangi güne sayılacağı tanımlı değil | Günsonu saatinden sonraki çekimde çekim tarihi (T) ertesi gün sayılsın |
| G15 | K27, İK-64 (webhook) | "8 deneme" ile 8 aralık birbirini tutmuyor; 8 aralık, ilk gönderimle birlikte 9 gönderim demektir | İlk gönderim + 8 tekrar |
| G16 | 6.2 (alternatif akışlar) | Bankaya hiç bağlanılamadığında alıcının deneme hakkının düşüp düşmediği tanımlı değil | Hak düşmesin; yeni akış A7: "Şu an işleminiz yapılamıyor" mesajı, oturum yeniden `AÇIK` |
| G17 | İK-36 (valör) | İadeler satışları aşarsa günsonu net toplamı eksi olur (PS-4'teki gibi); ne olacağı tanımlı değil. PSP hesabında o gün yeterli para olmayabilir | Banka para yatırmasın, eksi tutar aynı bankanın sonraki valör ödemesinden düşülsün. Gerçek banka uygulaması doğrulanmadı |
| G18 | 12.2, 12.3 (mutabakat) | İşlem tipi eşleşme anahtarında olduğu için tip farkı (F5) bulunamaz. Nakit mutabakatının PSP kaydıyla mı dosyayla mı yapılacağı iki dokümanda farklı | Anahtar sipariş no + referans no olsun; nakit mutabakatı dosyanın net toplamıyla yapılsın |
| G19 | Küçük netleştirmeler | K41: oranın kopyalandığı an. İK-31: 180 günün başlangıcı. İK-12: toplam 10 deneme sınırında oturumun durumu. İK-47: bekleyen ve askıdaki satıcı. İK-51: kapatma olayı. İK-59: tahsil edilen paranın EFT simülatöründeki karşılığı. 4.1: banka ve terminal ayarlarını kimin yapacağı | Oran oturum açılırken kopyalansın; 180 gün çekim tarihinden sayılsın; 11. deneme istenirse oturum `BAŞARISIZ` olsun; İK-47 bekleyen ve askıdaki satıcıyı da kapsasın; `submerchant.closed` olayı eklensin; tahsilattan önce EFT panelinden PSP hesabına aynı tutar girilsin; banka ve terminal ayarları operasyon yöneticisinde olsun |

### 19.2 Resmi Garanti kaynağıyla doğrulananlar

| Konu | Sonuç |
|---|---|
| Tutar biçimi | Kuruş cinsinden tam sayı (`1,00 TL → 100`). FOG-1 ile birebir uyumlu |
| `CardholderPresentCode` | Normal işlemde `0`, 3D işlemde `13` (iş analizi 6.1 adım 9 doğrulandı) |
| İptal ve iade kullanıcısı | `PROVRFN` |
| `HashData` algoritması | Üç resmi örnek istekle birebir doğrulandı (7.2) |
| `OrderID` | En fazla 36 bayt, siparişe tekil, işyeri üretir |
| Karakter kodlaması | ISO-8859-9 |
| Aynı gün iade | Kısmi iade aynı gün ve sonrası, tam iade sonraki günler içindir (G12) |
| Sipariş geçmişi sorgusu | `orderhistoryinq` (portalda "Order Detail Inquiry" sayfası), siparişin işlemlerini liste halinde döner; her satırda tip, durum, tutar, `RetrefNum`, `AuthCode` ve `BatchNum` vardır (6.4) |
| 3D dönüş imzası (ön analiz A.7) | Resmi sayfanın kod örneği: `hashparams` sırası + mağaza anahtarı, SHA1. Çözüm: K57 |
| 3D dönüşünün kontrolü | Resmi örnek, provizyonu bankanın yaptığı modeller (`3D_PAY` vb.) içindir: orada `procreturncode` provizyon yanıtıdır ve yalnızca `00` başarıdır. 3D Model'de dönüş `mdstatus` ile değerlendirilir (6.3), `00` kontrolü provizyon yanıtının `Code` alanına uygulanır (6.4). Tutar formdan değil işyerinin kaydından alınmalıdır |
| `postauth` tutarı | Provizyondan büyük ya da küçük olabilir; izin verilen marj işyeri parametresidir, marj dışında `13` (geçersiz tutar) döner. PSP üst sınırı provizyon tutarı olarak belirler (K36) |
| D5 | Kısmen: genel kavramlar ve satış sayfalarına göre banka blokesi 7–9 gün, ön provizyon kapama sayfasına göre 15 gün. PSP'nin 6 günlük süresi ikisinin de altındadır (G1) |

### 19.3 Hâlâ doğrulanamayanlar

- Garanti `orderinq` ve `orderhistoryinq` yanıtlarındaki `Status` ve `Type` alanlarının değerleri; iade ve iptalin sipariş geçmişinde ayrı satır olup olmadığı.
- NestPay'de günsonundan önce kısmi iade yapılıp yapılamadığı (Garanti için doğrulandı, 19.2) ve sipariş geçmişinde (`ORDERHISTORY`) iade ile iptalin ayrı satır olup olmadığı.
- Kapanmış batch'teki iptal, açık batch'teki tam iade, hash hatası ve bulunamayan sipariş için Garanti'nin hata kodları (simülatörde proje tanımlı kodlar, 7.3).
- Günsonu neti eksi olduğunda bankanın gerçekte ne yaptığı (İK-36, D8).
- `secure3dsecuritylevel = 3D` değeri [OSS]: incelenen resmi sayfaların form örneklerinde `3D_PAY`, `3D_FULL`, `3D_HALF`, `CUSTOM_PAY`, `OOS_PAY` ve `3D_OOS_PAY` geçiyor, 3D Model için `3D` değeri geçmiyor. Simülatör `3D` değerini 3D Model olarak kabul eder.
- Garanti 3D Model provizyonundaki `Secure3D` bloğunun alanları [OSS].
- Taksitsiz işlemde `txninstallmentcount` değerinin boş mu `0` mı olduğu (resmi sayfalar arasında farklı).
- Garanti hata kodu tablosu hâlâ incelenmedi (D2).
- Garanti `mdstatus` değerlerinin anlamları [OSS]: resmi sayfalar alanı yalnızca sayısal 3D yanıtı olarak tanımlıyor, değerleri açıklamıyor.
- Garanti 3D Model dönüşünde `hashparams` listesinin gerçek içeriği: resmi örnek, provizyonu bankanın yaptığı model içindir. 6.3'teki en az beş alan şartına ilk gerçek dönüşte yeniden bakılacaktır.
- Garanti 3D dönüş imzasının `apiversion = 512` ile gerçekte hangi algoritmayı kullandığı (resmi örnek SHA1, mews/pos SHA-512).
- 3D sonrası provizyon, iptal ve iki sipariş sorgusunda (`orderinq`, `orderhistoryinq`) `HashData` içindeki kart no alanının boş olduğu (resmi örnek yok).
- Garanti ön provizyon blokesinin süresi (resmi sayfalar arasında farklı: 7–9 gün ya da 15 gün).
- Garanti `Customer` bilgisinde e-postanın zorunlu olup olmadığı ve alıcı IPv6 kullanıyorsa 20 baytlık IP alanına ne yazılacağı.

### 19.4 SQL Server'da denenerek doğrulananlar

25.12.2026'da yerel bir SQL Server 2022 ve EF Core 10.0 ile, geçici veritabanlarında denendi:

| Konu | Sonuç |
|---|---|
| Defter tablosunun değişmezliği | `UPDATE`, `DELETE` ve `MERGE` sistem yöneticisinden gelse bile reddedildi (hata 37359), `TRUNCATE` de reddedildi |
| EF Core ile ekleme | `Seq` salt okunur eşlenince 1–50 satırlık eklemeler çalıştı; veritabanı üretir diye eşlenince reddedildi (8.2) |
| Tek transaction | Aynı kaynağın ikinci yevmiye kaydı tekil indekse takıldı ve aynı kayıtla yazılan ödeme de geri alındı |
| `rowversion` | Aynı satırı değiştiren iki istekten ikincisi reddedildi |
| Filtreli tekil indeks | Bir ödemede ikinci bekleyen banka işlemi reddedildi, sonuçlanmış işlemin yanına yenisi eklenebildi. Filtrede `OR` ve `NOT IN` kabul edilmedi |
| Kuyruk | İki worker aynı anda dörder farklı satır aldı, ortak satır çıkmadı ve birbirlerini beklemediler |
| Taraf kilidi | Aynı taraf için ikinci istek kilidi alamadı, başka taraf alabildi; transaction kapanınca kilit kalktı |
| UUIDv7 ile kümelenmiş indeks | Sayfalar %66 dolu, parçalanma %99; `Seq` ile %97 dolu, parçalanma %16 |
| Türkçe karşılaştırma düzeni | `merchantid` yazan sorgu `MerchantId` kolonunu bulamadı (hata 207) |

## 20. Teknik Riskler

| # | Risk | Etki | Önlem |
|---|---|---|---|
| TR1 | Süreç sayısı (Faz 1 sonunda 9 uygulama, SQL Server ve Keycloak) | Yerel çalıştırma ve hata ayıklama yavaşlar. SQL Server kapsayıcısı tek başına en az 2 GB bellek ister | Aspire AppHost (K64); her süreç tek başına da test edilebilir; bilgisayarda kurulu SQL Server kullanılabilir |
| TR2 | Simülatörü ve adaptörü aynı kişi yazıyor | Aynı yanlış anlama iki tarafta da olur; testler geçer ama gerçek bankaya uymaz | Kod paylaşılmaz (TK-02); resmi test vektörleri (TK-19); resmi örnek mesajlarla fikstür testleri |
| TR3 | Zamana bağlı kurallar | Testler yavaş ya da kırılgan olur | `TimeProvider`, `FakeTimeProvider`, `RunOnceAsync(şimdi)` |
| TR4 | Defter hatası sessizce birikir. Denge yalnızca C#'ta korunur | Hakediş ve mutabakat yanlış olur | Deftere yazan tek yer (TK-05), dengesiz kaydı kabul etmeyen nesne (TK-20), günlük bağımsız kontroller, özellik tabanlı testler |
| TR5 | Simülatör kapsamının büyümesi (bonus, taksit, DCC…) | Faz 1a uzar | Yalnızca Faz 1'in kullandığı işlem tipleri; diğerleri bilinmeyen tip hatası |
| TR6 | Migration'larda elle yazılan SQL (`ledger` şeması, defter tabloları, yetkiler) | Şema ile EF modeli ayrışır | Elle yazılan SQL yalnızca bu tablolardadır ve migration içinde kalır; entegrasyon testleri tabloların defter tablosu olduğunu ve silme isteğini reddettiğini doğrular |
| TR7 | Mevcut PSP.WEB, kaldırılacak `/api/payments` uçlarını iki ekranda kullanıyor: "Test Ödemesi" (kart verisini API'ye taşıyor) ve "İşlemler" (liste) | API değişince iki ekran da kırılır | "Test Ödemesi", "test oturumu aç, ödeme sayfasına git" ekranına dönüşür (1a-5); "İşlemler" yeni listeye geçer (1a-8). Eski uçlar bundan sonra kaldırılır |
| TR8 | Yeni altyapıların çoğunun resmi dokümanı kamuya açık değil (NestPay, Posnet, PayFor, InterVPOS) | Simülatör ve adaptör, açık kaynaktaki bilgiyle aynı yanlışı yapabilir | Bilinmeyenler [DOĞRULANMADI] ile işaretlenir; imza tarifleri ve kod eşlemeleri altyapı başına tek yerde durur; gerçek doküman edinildiğinde fikstür testleriyle doğrulanır |
| TR9 | PSP.CORE tek hata noktasıdır | Core durursa ödeme alınamaz, paneller çalışmaz | Core dış sisteme bağlanmaz, yavaş bankadan etkilenmez; durum tutmadığı için birden fazla örneği çalıştırılabilir. Core kapalıyken bankaya para hareketi isteği gitmez (TK-32) |
| TR10 | Uygulamalar arasında ek ağ adımları: istek yarıda kopabilir | Bankada sonuçlanmış ama kaydı yazılamamış işlem | "Önce yaz, sonra gönder", idempotent core işlemleri (TK-30), kurtarma işi ve sorgu; her kopma noktası için test (4.6, 17) |

## 21. Açık Sorular

v0.1'deki üç açık soru 17.12.2026'da kapandı:

| Soru | Karar |
|---|---|
| Operasyon paneli ayrı bir uygulama mı olsun? | Evet, PSP.BACKOFFICE (K43) |
| Aspire'a ne zaman geçilsin? | Faz 1a'nın ilk adımında (K64) |
| Projeler `src/` ve `tests/` klasörlerine taşınsın mı? | Evet, Faz 1a'nın ilk adımında (K70) |

Faz 1a'yı etkileyen açık soru yoktur. Aşağıdaki üç soru, Faz 1b başlamadan cevaplanacak:

| Soru | Öneri |
|---|---|
| Askıdaki bir alt satıcı kapatılıp aynı TCKN ya da VKN ile yeniden kaydedilebilir (İK-47, İK-50). Böylece askının kaldırılması için gereken yönetici onayı atlanmış olur (İK-49) | Askıdayken kapatılmış bir satıcının yeni kaydını operasyon yöneticisi onaylasın |
| Askıdaki satıcının TCKN ya da VKN'si değiştirilirse aynı kişi eski numarasıyla ikinci bir kayıt açabilir (İK-47, İK-52) | Askıdaki satıcının kimlik bilgisi değiştirilemesin |
| Satıcı, adına açık bir ödeme oturumu varken kapatılırsa bu ödemeden doğan hakedişi ödenemez, çünkü talimat yalnızca aktif tarafa açılır (iş analizi 9.4) | Satıcının kaleminin bulunduğu açık oturum varken kapatma yapılamasın |

## 22. İzlenebilirlik

| İş analizi | Teknik analiz |
|---|---|
| §4 Roller ve dört göz (İK-01) | 14 |
| §5 Üye işyeri ve ödeme oturumu (İK-02…13) | 5.4, 6.1, 6.2, 6.5, 6.7, 10.1, 15.2 |
| §6 Kart ödemesi ve 3DS (İK-14…22, İK-73…76) | 5.3, 6.1–6.6, 6.8, 15.1 |
| §7 İptal, iade, simülatör (İK-23…36) | 5.3, 6.6, 7, 13.4 |
| §8 Defter ve komisyon (İK-37…44) | 5.1, 8, 9 |
| §9 Pazaryeri, bölüşüm ve hakediş (İK-45…59) | 5.3, 7.7, 8.3, 9, 10, 14.3 |
| §10 Para akışı senaryoları (PS-1…PS-7, İK-60) | 8.3, 8.4, 17 |
| §11 Webhook (İK-61…68) | 11 |
| §12 Günsonu ve mutabakat (İK-69, İK-70) | 7.4, 7.5, 13, 14.3 |
| §13 NestPay (İK-71, İK-72) | 6.9, 7.6 |
| §14 Ekranlar | 6.7, 6.8, 6.9, 7.5, 7.7, 18 |
| §15 Raporlar | 6.7 (işlem, hakediş), 8.4 (fon sahipliği, komisyon geliri), 13.1 (mutabakat), 18.2 |
| §16 FOG-1…8 | 4.2, 5, 7.1, 14.4, 15 |
| §17 Kabul kriterleri | 17 |

## 23. Değişiklik Geçmişi

| Versiyon | Tarih | Değişiklik |
|---|---|---|
| 0.1 | 17.12.2026 | İlk taslak. Mevcut kod değerlendirmesi (`ec4e26c`), mimari, Faz 1'in tamamının teknik tasarımı, K42–K66 kararları, Garanti `HashData` için resmi test vektörleri, simülatör test kartları, iş analizine 10 geri bildirim (G1–G10) |
| 0.2 | 17.12.2026 | K42–K66 onaylandı. Yeni kararlar: K67 (altyapı ve banka ayrımı), K68 (banka ayarları veritabanında, şifreli), K69 (yetenek tablosu), K70 (`src/` ve `tests/` düzeni). Değişen kararlar: K56 (banka simülatörleri tek uygulama: SIM.BANKS), K57 (imza tarifi altyapı başına), K64 (Aspire Faz 1a'nın ilk adımında). G1–G10 kabul edildi ve İş Analizi v0.4'e işlendi (ön provizyon süresi 6 gün, N en az 1). Yeni bölüm 6.9, yeni kurallar TK-26 ve TK-27, yeni risk TR8. Değişen bölümler: 1, 2, 3, 4.1, 4.2, 4.3, 4.4, 5.4, 6.2, 6.3, 6.4, 6.6, 7.1, 7.2, 7.4, 7.5, 7.6, 7.7, 10.1, 10.3, 12, 15.1, 15.2, 15.3, 16, 17, 18, 19.1, 20, 21, 22, 23 |
| 0.3 | 25.12.2026 | Veritabanı SQL Server oldu; veritabanına giden tek uygulama PSP.CORE ve bankalara giden tek uygulama PSP.POSWS eklendi. Yeni kararlar K71–K80. Bunlara göre değişen kararlar: K42, K43, K44, K47, K48, K50, K52, K53, K63, K65, K68. Yeni bölümler 4.5, 4.6, 5.8, 19.4; yeni kurallar TK-28…TK-41; yeni riskler TR9, TR10. Faz 1a planı 10 adıma çıktı. Doküman, iş analizi, resmi banka sayfaları ve mevcut kodla karşılaştırılıp düzeltildi. İş analizine yeni öneriler: G12–G19 (onay bekliyor) |
| 0.4 | 26.12.2026 | G12–G19 önerileri kabul edildi ve İş Analizi v0.6'ya işlendi; metindeki öneri işaretleri kalktı. Kuralların çalışması için eklenenler: `void_required` hatası, günsonu tarihinin hesabı, çekim, iptal ve iade sonucunun `orderhistoryinq` ile sorulması, banka komisyon oranının ödemeyle saklanması, aynı valör gününe düşen günsonlarının tek ödemede birleşmesi, mutabakatta F3 ve F5'in defter etkisi. Faz 1b'den önce cevaplanacak üç soru Bölüm 21'e yazıldı. Değişen bölümler: 1, 4.6, 5.3, 5.4, 5.5, 6.1, 6.2, 6.4, 6.5, 6.6, 6.7, 6.8, 6.9, 7.2, 7.3, 7.4, 7.6, 7.7, 8.1, 8.3, 8.4, 9, 10.1, 10.2, 10.3, 10.4, 11, 12, 13, 14.2, 17, 18.1, 19.1, 19.2, 19.3, 21, 22 |
