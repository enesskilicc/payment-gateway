# EnesPay PSP — Ön Analiz

| | |
|---|---|
| **Doküman** | Ön Analiz |
| **Versiyon** | 0.3 (taslak — ilk banka simülatörü kararı) |
| **Tarih** | 17.12.2026 |
| **Hazırlayan** | Enes KILIÇ |
| **Sonraki doküman** | İş Analizi |
| **Repo** | github.com/enesskilicc/payment-gateway |

---

## 1. Amaç ve Arka Plan

Bu proje, iyzico benzeri, **finansal sorumluluğu üstlenen bir ödeme hizmet sağlayıcısının (PSP)** çekirdeğini sıfırdan inşa etmeyi hedefler.

Projenin iki amacı vardır:

1. **Alan uzmanlığı:** Ödeme sistemlerinde paranın ve verinin nasıl aktığını, bir PSP'nin tahsilat, komisyon, hakediş ve mutabakat sorumluluklarını uygulamalı olarak öğrenmek.
2. **Gösterilebilir ürün:** Analizden koda kadar kurumsal bir yazılım sürecini (ön analiz → iş analizi → teknik analiz → geliştirme) uçtan uca işletmek.

Proje bir **sandbox**'tır. Gerçek para hareketi, gerçek kart verisi ve gerçek banka bağlantısı yoktur. Bankalar, gerçek entegrasyon yapılarını taklit eden simülatörlerle temsil edilir.

## 2. Referans Model

Referans alınan model **iyzico pazaryeri** modelidir.

Bu modelde PSP yalnızca bankaya istek ileten bir ödeme geçidi (gateway) değildir:

- Alıcıdan tahsil edilen para **PSP'nin sorumluluğuna** geçer.
- PSP, kendi komisyonunu keser.
- Pazaryeri, satıcıların payını ödeme anında belirtir. Kalan tutar pazaryerinin komisyonudur.
- Satıcıların hakedişi belirli bir bekletme süresinden (T+N) sonra satıcının banka hesabına ödenir.
- PSP, bankadan gelen günsonu kayıtlarıyla kendi kayıtlarını karşılaştırır (mutabakat).

Hem **tek satıcılı üye işyerleri** (bağımsız e-ticaret siteleri) hem de **pazaryerleri** (altında satıcı barındıran platformlar) PSP'nin müşterisi olabilir.

## 3. Aktörler

| Aktör | Rolü |
|---|---|
| **Alıcı (kart sahibi)** | Ürünü satın alan, kartıyla ödeme yapan kişi |
| **Üye işyeri** | PSP ile sözleşmeli firma. Tek satıcılı site ya da pazaryeri olabilir |
| **Pazaryeri** | Altında birden fazla satıcı barındıran üye işyeri |
| **Alt satıcı** | Pazaryerinde satış yapan bireysel, şahıs ya da tüzel kişi |
| **PSP** | Ödemeyi alan, komisyonu kesen, hakedişi dağıtan, mutabakatı yapan kuruluş (bu proje) |
| **PSP operasyon ekibi** | Satıcı onayı, mutabakat farkları ve hakediş takibini yapan iç kullanıcılar |
| **Acquirer banka** | PSP'nin sanal POS aldığı, kart işlemini kart şemasına ileten banka (simüle) |
| **Issuer banka** | Kartı çıkaran banka. 3D Secure doğrulamasını yapar (simüle) |
| **Kart şeması** | Visa, Mastercard, Troy. Bu projede doğrudan modellenmez, kuralları dikkate alınır |

## 4. Ana Para Akışı

Aşağıdaki örnek pazaryeri modelinde tek bir ödemenin yaşam döngüsünü gösterir. **Oranlar örnektir.**

**Senaryo:** Alıcı, pazaryerinden iki farklı satıcıdan toplam **1.000,00 TL**'lik alışveriş yapar.

| Sepet kalemi | Kalem tutarı | Pazaryerinin belirttiği satıcı payı |
|---|---|---|
| Satıcı A ürünü | 600,00 TL | 540,00 TL |
| Satıcı B ürünü | 400,00 TL | 360,00 TL |
| **Toplam** | **1.000,00 TL** | **900,00 TL** |

PSP komisyonu: %2,49 + 0,25 TL = **25,15 TL** (pazaryerinin payından düşülür).

| Taraf | Alacağı | Ne zaman |
|---|---|---|
| Satıcı A | 540,00 TL | T+N (satıcının bekletme süresi) |
| Satıcı B | 360,00 TL | T+N |
| Pazaryeri | 100,00 − 25,15 = **74,85 TL** | T+N |
| PSP | **25,15 TL** | Tahsilat anında gelir olarak |
| **Toplam** | **1.000,00 TL** | |

**Adımlar:**

1. Üye işyeri, sepeti ve satıcı paylarını PSP'ye iletir, bir ödeme oturumu açar.
2. Alıcı, PSP'nin ödeme sayfasında kart bilgisini girer. Kart verisi üye işyerine hiç uğramaz.
3. PSP, banka simülatörü üzerinden 3D Secure doğrulamasını başlatır, alıcı doğrulamayı tamamlar.
4. Banka provizyonu onaylar, tutar tahsil edilir.
5. PSP, ödemeyi kayıt altına alır ve tutarı taraflara göre ayırır.
6. PSP, üye işyerine webhook ile sonucu bildirir.
7. Günsonunda banka simülatörü günsonu dosyası üretir, PSP mutabakat yapar.
8. Bekletme süresi dolan hakedişler için PSP EFT talimatı üretir, banka simülatörü sonucunu döner.
9. Hakediş ödendikten sonra iade gelirse, tutar satıcının sonraki hakedişlerinden mahsup edilir.

> **Açık soru (iş analizi):** PSP'nin acquirer bankaya ödediği maliyet (banka komisyonu) PSP'nin 25,15 TL'lik gelirinden mi karşılanır, ayrı mı modellenir?

## 5. Kapsam ve Fazlar

### 5.1 Faz 1a — Tek satıcı, uçtan uca kart ödemesi

- Tek satıcılı üye işyeri
- PSP'nin ödeme sayfası (hosted payment page)
- Kartla ödeme: provizyon, çekim, iptal, iade, kısmi iade
- 3D Secure akışı
- Garanti BBVA sanal POS simülatörü (bkz. K20, EK-A.4)
- Üye işyerine webhook bildirimi
- Mevcut kodun bu kapsamla uyumlu hale getirilmesi

**Sonuç:** Bir üye işyeri, PSP'nin ödeme sayfasıyla 3DS'li kart ödemesi alabilir, iade yapabilir ve sonucu webhook ile öğrenebilir.

### 5.2 Faz 1b — Pazaryeri ve finansal sorumluluk

- Para hareketlerinin defteri (çift taraflı kayıt)
- PSP komisyonu (yüzde + sabit ücret, üye işyeri bazında)
- Pazaryeri ve alt satıcı modeli
- Alt satıcı kaydı: form + PSP operasyonunun manuel onayı
- Sepetin satıcılara bölünmesi (pazaryeri belirtir)
- Hakediş: üye işyeri bazında T+N
- Hakediş ödemesi: simüle EFT talimatı ve sonucu
- Hakediş sonrası iadenin sonraki hakedişten mahsubu
- PSP operasyon paneli (temel)

**Sonuç:** Bir pazaryeri, tek ödemeyi birden fazla satıcıya bölebilir. Her kuruşun kime ait olduğu ve ne zaman ödeneceği izlenebilir.

### 5.3 Faz 1c — Mutabakat ve banka çeşitliliği

- Banka günsonu dosyası ile mutabakat, farkların raporlanması
- Araştırmada bulunan diğer banka altyapılarının simülatörleri

**Sonuç:** PSP, birden fazla banka altyapısıyla çalışır ve her gün kendi kayıtlarını bankanın kayıtlarıyla doğrular.

### 5.4 Faz 2

- Kayıtlı kart (tokenizasyon)
- Chargeback (kart sahibi itirazı)
- Taksitli ödeme
- Bankalar arası yönlendirme (BIN, maliyet)

### 5.5 Faz 3

- Cüzdan / bakiye ile ödeme

### 5.6 Kapsam dışı

- Gerçek bankalara, kart şemalarına ya da resmi kurumlara bağlantı
- Gerçek kart verisi ve gerçek para
- Havale/EFT ile tahsilat
- TRY dışındaki para birimleri
- Gerçek lisans ve denetim süreçleri

> **Değerlendirilecek:** Korumalı alışveriş (alıcı onayına kadar paranın bekletilmesi) şu an hiçbir fazda yok.

## 6. Ana Yetenekler

| # | Yetenek | Faz |
|---|---|---|
| Y1 | Üye işyeri yönetimi ve API erişimi | Mevcut |
| Y2 | Ödeme sayfası | 1a |
| Y3 | Kart işlem yaşam döngüsü (provizyon, çekim, iptal, iade) | Mevcut, 1a'da tamamlanır |
| Y4 | 3D Secure | 1a |
| Y5 | Banka simülatörleri | 1a (bir altyapı), 1c (diğerleri) |
| Y6 | Webhook bildirimleri | 1a |
| Y7 | Para hareketleri defteri | 1b |
| Y8 | Komisyon yönetimi | 1b |
| Y9 | Pazaryeri ve alt satıcı yönetimi, KYC | 1b |
| Y10 | Hakediş hesaplama ve ödeme | 1b |
| Y11 | PSP operasyon paneli | 1b |
| Y12 | Mutabakat | 1c |
| Y13 | Kayıtlı kart | 2 |
| Y14 | Chargeback | 2 |
| Y15 | Taksit | 2 |
| Y16 | Banka yönlendirme | 2 |
| Y17 | Cüzdan | 3 |

## 7. Banka Simülatörleri

Gerçek bankalar çağrılmaz. Bunun yerine her banka altyapısı için, o altyapının **API yapısını, alanlarını, hata kodlarını ve 3D Secure akışını** taklit eden bir simülatör yazılır. Böylece ileride gerçek bir bankaya geçiş, adaptörün adresini değiştirmek kadar kolay olur.

**İlkeler:**

- Türkiye'de birçok banka ortak sanal POS altyapıları kullanır. Simülatörler **banka bazında değil, altyapı bazında** yazılır. Bir altyapının simülatörü, o altyapıyı kullanan tüm bankaları kapsar.
- Kodda, endpoint'lerde ve dokümantasyonda gerçek banka ve altyapı isimleri kullanılır.
- 3D Secure doğrulama sayfaları gerçek bankaların **logo ve kurumsal tasarımını taşımaz**. Sayfada banka adı metin olarak yer alabilir ve sabit bir **"SİMÜLASYON ORTAMI"** ibaresi bulunur. Akış ve alanlar gerçeğiyle birebir olabilir.
- Yalnızca **kamuya açık** entegrasyon dokümanları kullanılır. Sözleşmeyle paylaşılan gizli dokümanlar repoya girmez.
- Simülatörler başarılı işlemin yanında ret, zaman aşımı, yetersiz bakiye, 3DS başarısızlığı gibi senaryoları da üretebilmelidir.

**Altyapı listesi ve karşılaştırma:** EK-A. Araştırmada yaklaşık 10 farklı altyapı tespit edildi. Bunlardan yalnızca Garanti BBVA ve VakıfBank'ın resmi dokümanı kamuya açık.

## 8. Karar Kaydı

**Dayanak türleri:**
- **Mevzuat:** Uyulması yasal olarak zorunlu.
- **Standart:** Endüstri standardı (PCI-DSS, EMV 3DS, kart şeması kuralları).
- **Sektör pratiği:** Zorunlu değil, sektörde yaygın uygulama.
- **Proje kararı:** Bu projeye özgü kapsam ya da ticari tercih.

| # | Karar | Dayanak |
|---|---|---|
| K1 | Referans model iyzico pazaryeri; pazaryeri Faz 1'de | Proje kararı |
| K2 | Hem tek satıcılı üye işyerleri hem pazaryerleri desteklenir | Proje kararı |
| K3 | Faz 1'de yalnızca kartla ödeme | Proje kararı |
| K4 | Yalnızca TRY | Proje kararı |
| K5 | Taksit Faz 2'de | Proje kararı |
| K6 | 3D Secure Faz 1'de | Standart + sektör pratiği |
| K7 | Kart verisi PSP'nin ödeme sayfasından toplanır | Standart (PCI-DSS kapsamını küçültme) |
| K8 | Satıcı payını pazaryeri belirtir, kalan pazaryeri komisyonudur | Sektör pratiği |
| K9 | Hakediş üye işyeri bazında T+N | Sektör pratiği (N değeri ticari karar) |
| K10 | Hakediş simüle EFT talimatıyla ödenir | Sektör pratiği |
| K11 | Alt satıcı kaydı form + manuel onay | Mevzuat (KYC) + proje kararı (derinlik) |
| K12 | Mutabakat Faz 1'de | Sektör pratiği (parayı tutan PSP için zorunlu iş süreci) |
| K13 | Hakediş sonrası iade sonraki hakedişten mahsup edilir | Sektör pratiği |
| K14 | Chargeback Faz 2'de | Standart (süreç kart şeması kuralı) + proje kararı (faz) |
| K15 | PSP komisyonu yüzde + sabit ücret | Sektör pratiği (oranlar ticari karar) |
| K16 | PSP operasyon paneli Faz 1'de | Proje kararı |
| K17 | Webhook Faz 1'de | Sektör pratiği |
| K18 | Banka simülatörleri altyapı bazında, gerçek API yapısıyla | Proje kararı |
| K19 | Faz 1, 1a / 1b / 1c olarak bölünür | Proje kararı |
| K20 | Faz 1a'daki ilk banka simülatörü Garanti BBVA; Faz 1c'de ilk eklenecek altyapı NestPay | Proje kararı (resmi dokümanın açık olması; NestPay'de Halkbank üzerinden mevcut deneyim) |

## 9. Mevzuat ve Uyum Çerçevesi

Proje gerçek bir lisanslı kuruluş değildir, bu yükümlülükleri uygulamaz. Ancak tasarımda **nerede iz bıraktıkları** bilinmeli ve sistem bunlara uygun bir yapıda kurulmalıdır.

| Çerçeve | Projeye etkisi |
|---|---|
| 6493 sayılı Ödeme Hizmetleri Kanunu ve TCMB düzenlemeleri | Ödeme kuruluşu tanımı, müşteri fonlarının korunması, kayıt tutma |
| MASAK (müşterini tanı) | Alt satıcı kaydında kimlik ve vergi bilgisi, onay süreci |
| KVKK | Alıcı ve satıcı kişisel verilerinin işlenmesi ve saklanması |
| PCI-DSS | Kart verisinin saklanmaması, maskeleme, ödeme sayfası yaklaşımı |
| EMV 3-D Secure | 3DS akışının yapısı |
| Kart şeması kuralları | İade ve chargeback süreçleri |

> Bu tablo genel çerçevedir. İş analizinde madde ve hüküm düzeyinde referans verilecekse ilgili kaynaklar ayrıca doğrulanmalıdır.

## 10. Varsayımlar ve Kısıtlar

**Varsayımlar**
- Banka simülatörleri, kamuya açık dokümanlardan çıkarılabilen yapılarla gerçeğe yeterince yakın olacaktır.
- Tüm tutarlar TRY'dir ve kuruş cinsinden tam sayı olarak tutulur.
- Alt satıcıların banka hesapları (IBAN) kayıt sırasında alınır ve doğru kabul edilir.
- Resmi dokümanı kamuya açık olmayan altyapıların simülatörleri, açık kaynak kütüphanelerden çıkarılan yapılarla yazılır.
- Bankaların günsonu dosya formatları kamuya açık değildir. Mutabakat dosyasının formatı projede tasarlanır.

**Kısıtlar**
- Geliştirme tek kişi tarafından, mesai dışı zamanda yapılır.
- Gerçek bankaya erişim yoktur. Banka davranışı yalnızca dokümanlardan öğrenilebilir.
- Teknoloji yığını mevcut kodla aynıdır: .NET 10, PostgreSQL, Keycloak.

## 11. Riskler

| # | Risk | Etki | Önlem |
|---|---|---|---|
| R1 | Faz 1'in kapsamı çok geniş | Uzun süre çalışan bir sonuç çıkmaz, motivasyon düşer | 1a / 1b / 1c bölünmesi; her alt faz gösterilebilir bir sonuç verir |
| R2 | Banka dokümanlarına erişilememesi ya da eksik olması. **Gerçekleşti:** 10 altyapıdan yalnızca 2'sinin resmi dokümanı açık | Simülatörler gerçeği yansıtmaz | İlk simülatör resmi dokümanı olan altyapıdan seçilir; diğerleri açık kaynak kütüphanelerden çıkarılır ve kaynak etiketiyle işaretlenir (EK-A) |
| R3 | Simülatör 3DS sayfalarının oltalama sayfası gibi algılanması | Hukuki ve itibar riski | Logo ve kurumsal tasarım kullanılmaz, "SİMÜLASYON ORTAMI" ibaresi zorunlu |
| R4 | Finansal kavramların yanlış modellenmesi | Hakediş ve mutabakat hatalı olur | Para akışı senaryoları iş analizinde kuruşu kuruşuna hesaplanır, testlerle güvence altına alınır |
| R5 | Mevcut kodun yeni kapsamla uyumsuzluğu (ör. kartın doğrudan API'den alınması) | Yeniden yazım ihtiyacı | Teknik analizde mevcut kodun yeniden kullanılabilirliği değerlendirilir |
| R6 | Gizli banka dokümanlarının yanlışlıkla repoya girmesi | Sözleşme ve gizlilik ihlali | Yalnızca kamuya açık kaynaklar; kaynakların URL'leri kayıt altında |

## 12. Başarı Kriterleri

- Bir üye işyeri, PSP'nin ödeme sayfası üzerinden 3DS'li kart ödemesi alabilir ve iade yapabilir. **(1a)**
- Bir pazaryeri ödemesi satıcılara bölünür; her satıcının hakedişi doğru hesaplanır, T+N'de ödenir, iadeler mahsup edilir. **(1b)**
- Herhangi bir anda PSP'nin elindeki paranın kime ait olduğu kuruşu kuruşuna gösterilebilir. **(1b)**
- Günsonu mutabakatı, kasıtlı olarak oluşturulan farkları tespit eder. **(1c)**
- Her faz, analiz dokümanları ve otomatik testlerle birlikte teslim edilir.

## 13. Kaba Zaman Tahmini

Tahminler, mesai dışında tek kişinin çalışmasına göre **kaba büyüklük** düzeyindedir. İş ve teknik analizden sonra güncellenmelidir.

| Aşama | Tahmini efor |
|---|---|
| İş analizi + teknik analiz | 40–70 saat |
| Faz 1a | 120–180 saat |
| Faz 1b | 200–300 saat |
| Faz 1c — mutabakat | 60–100 saat |
| Faz 1c — her ek banka altyapısı | 30–50 saat / altyapı |

**Takvime çevirisi (ek altyapılar hariç):**

| Haftalık çalışma | İlk çalışan sistem (1a) | Faz 1b sonu | Faz 1c (mutabakat) sonu |
|---|---|---|---|
| ~10 saat | ~4–6 ay | ~9–14 ay | ~11–16 ay |
| ~20 saat | ~2–3 ay | ~5–7 ay | ~6–8 ay |

En büyük belirsizlik, Faz 1c'de simüle edilecek banka altyapısı sayısıdır. Araştırmada yaklaşık 10 altyapı tespit edildi. Faz 1a'daki dışındaki 9 altyapının tamamı simüle edilirse Faz 1c'ye **270–450 saat** daha eklenir. Bu, haftada 10 saatle 7–11 ay demektir.

## 14. İş Analizine Devredilen Açık Sorular

1. PSP'nin acquirer bankaya ödediği maliyet nasıl modellenecek?
2. T+N için varsayılan N değeri ne olacak, üye işyeri bazında nasıl değiştirilecek?
3. Hakediş sonrası iadede satıcının bakiyesi uzun süre eksi kalırsa ne olacak?
4. Kısmi iadede komisyonlar (PSP ve pazaryeri) iade edilecek mi, oransal mı?
5. Bir sepette bazı satıcıların kalemi iade edilirse hakediş nasıl yeniden hesaplanacak?
6. Alt satıcı onay süreci reddedilirse ya da satıcı askıya alınırsa bekleyen hakedişleri ne olacak?
7. Webhook'un tekrar deneme politikası ve imza yöntemi ne olacak?
8. Mutabakatta tespit edilen farklar nasıl çözülecek, kim onaylayacak?
9. Ödeme sayfası üye işyerine nasıl entegre edilecek (yönlendirme mi, gömülü form mu)?
10. Banka simülatörleri hangi senaryoları (ret, zaman aşımı, yetersiz bakiye vb.) üretebilecek?
11. Korumalı alışveriş ileride kapsama alınacak mı?
12. Faz 1c'de NestPay dışındaki altyapıların tamamı mı simüle edilecek, yoksa bir kısmı Faz 2'ye mi kalacak?
13. Simülatörler hangi 3D modellerini destekleyecek (3D, 3DPay, 3DHost, NS)? PSP'nin kendi ödeme sayfasıyla en uyumlu model 3D Model'dir.

## 15. Mevcut Durum

Repoda Faz 1a'nın bir kısmı mevcuttur:

- Para tutarlarının kuruş cinsinden ve para birimiyle birlikte tutulması
- Üye işyeri ve API anahtarı yönetimi, Keycloak ile kimlik doğrulama
- Ödeme yaşam döngüsü: provizyon, çekim, iptal, iade, kısmi iade, süre dolumu
- İdempotency
- Kart numarasının maskeli saklanması
- Üye işyeri paneli
- Domain katmanında birim testleri

Mevcut kodun yeni kapsamla uyumu teknik analizde değerlendirilecektir.

---

## EK-A — Banka Sanal POS Altyapıları

Bu ek, banka simülatörlerine temel olacak kamuya açık bilgilerin özetidir. Alan listeleri, hash dizilimleri, işlem kodları ve test uç noktalarını içeren ayrıntılı araştırma ayrı dosyadadır: **`banka-vpos-arastirma.md`**.

**Kaynak etiketleri:**
- **Resmi:** Bankanın kendi kamuya açık dokümanı.
- **OSS:** Gerçek bankalarla çalışan açık kaynak kütüphanelerin kodundan çıkarıldı. Güçlü ikincil kaynak, ama resmi değil.

### A.1 Genel tespit

- Tam teknik dokümanı herkese açık yayınlayan yalnızca **iki banka** bulundu: **Garanti BBVA** (geliştirici portalı, test terminali ve test kartları dahil) ve **VakıfBank** (entegrasyon dokümanı PDF).
- Diğer altyapıların resmi dokümanları üye işyeri sözleşmesiyle veriliyor. Bunların yapısı açık kaynak kütüphanelerden çıkarıldı.
- Türkiye'de yaklaşık **10 farklı sanal POS altyapısı** var. Bankaların çoğu bunlardan birini paylaşıyor.

### A.2 Altyapı → banka eşlemesi

| # | Altyapı | Bankalar | Kaynak |
|---|---|---|---|
| 1 | Asseco/Payten **NestPay** (EST) | İş Bankası, Halkbank, TEB, Şekerbank, Akbank (eski), QNB (bazı hesaplar) ve diğerleri | OSS |
| 2 | **Garanti BBVA** GVPS | Garanti BBVA | Resmi |
| 3 | **Yapı Kredi Posnet** (XML) | Yapı Kredi | OSS |
| 4 | **Posnet V1** (JSON) | Albaraka Türk | OSS |
| 5 | **VakıfBank VPOS 7/24 / PayFlex** | VakıfBank, Ziraat, İş Bankası (PayFlex hesapları) | Resmi (VakıfBank) + OSS |
| 6 | **Akbank yeni API** (JSON) | Akbank | OSS |
| 7 | **PayFor** | QNB, Enpara, Ziraat Katılım | OSS |
| 8 | **InterVPOS** | Denizbank | OSS |
| 9 | **Kuveyt Türk BOA** | Kuveyt Türk, Vakıf Katılım (türevi) | OSS |
| 10 | **Tosla** | Akbank iştiraki ödeme kuruluşu | OSS |

> Bazı bankaların (Ziraat, Denizbank, ING, Anadolubank vb.) güncel altyapısı kaynaklarda çelişkili. Ayrıntı: `banka-vpos-arastirma.md`, bölüm (d).

### A.3 Altyapıların karşılaştırması

| Altyapı | Mesaj formatı | 3D modelleri | İmza | Başarı kodu | Resmi doküman |
|---|---|---|---|---|---|
| NestPay | XML + form POST | 3D, 3DPay, 3DHost, NS | SHA-512 (ver3) | `ProcReturnCode=00` | Yok |
| Garanti | XML + form POST | 3D, 3DPay, 3D Full/Half, OOS, NS | SHA1 + SHA-512 | `Code=00` | **Var** |
| Posnet | Form içinde XML | 3D (OOS), NS | SHA-256 | `approved=1` | Yok |
| Posnet V1 | JSON | 3D, NS | SHA-256 | `ResponseCode=00` | Yok |
| VakıfBank / PayFlex | Form içinde XML veya SOAP | 3D (MPI), NS; ortak ödeme sayfası ayrı ürün | Klasik VPOS'ta yok (kullanıcı/şifre) | `ResultCode=0000` | **Var** |
| Akbank | JSON | 3D, 3DPay, 3DPay Hosting, Pay Hosting, NS | HMAC-SHA512 | `VPS-0000` | Okunamadı |
| PayFor | XML + form POST | 3D, 3DPay, 3DHost, NS | SHA1 | `ProcReturnCode=00` | Yok |
| InterVPOS | Form alanları | 3D, 3DPay, 3DHost, NS | SHA1 | `ProcReturnCode=00` | Yok |
| Kuveyt Türk | XML + SOAP | 3D, NS | SHA1 | `ResponseCode=00` | Yok |
| Tosla | JSON | 3DPay, 3DHost, NS | SHA-512 | `BankResponseCode=00` | Yok |

**3D modelleri:**
- **3D (3D Model):** Banka yalnızca 3DS doğrulamasını yapar. Provizyonu üye işyeri (bizde PSP) ayrı bir istekle gönderir.
- **3DPay:** Doğrulama ve provizyon bankada tek akışta yapılır, sonuç PSP'ye bildirilir.
- **3DHost:** Kart bilgisi bankanın kendi ödeme sayfasında girilir.
- **NS (Non-Secure):** 3DS olmadan doğrudan provizyon.

### A.4 Simülatör tasarımı için çıkarımlar

1. **Ortak bir çekirdek mümkün.** Tüm altyapılar aynı işlemleri destekliyor: satış, ön provizyon, kapama, iptal, iade, kısmi iade, sorgu. Farklar mesaj formatı, alan adları, imza yöntemi ve yanıt kodlarında. Simülatörler ortak bir banka çekirdeği üzerine altyapıya özel bir "kabuk" olarak kurulabilir.
2. **3D doğrulama sonucu standart değil.** Çoğu altyapı `mdStatus` alanı kullanıyor ama başarı sayılan değerler farklı: NestPay'de yalnızca `1`, Garanti/Posnet/InterVPOS'ta `1–4` (2–4 yarım doğrulama).
3. **İptal ve iade ayrımı gün sonuna bağlı.** VakıfBank dokümanına göre gün sonundan önce iptal, sonra iade yapılıyor. Diğer altyapılarda da sektör pratiği bu yönde ama resmi kaynakla doğrulanmadı.
4. **Kimlik bilgileri altyapıya göre değişiyor.** Mağaza anahtarı, kullanıcı/şifre, terminal numarası, ayrı iade kullanıcısı gibi. PSP tarafında altyapı başına farklı bir kimlik bilgisi modeli gerekecek.
5. **İlk simülatör Garanti BBVA (K20).** Resmi dokümanı, test terminali ve test kartları açık. Böylece simülatörün doğruluğu resmi kaynakla kontrol edilebilir.
6. **İkinci simülatör NestPay (K20).** Kapsadığı banka sayısı en fazla olan altyapı. Halkbank üzerinden NestPay deneyimi bulunduğu için, açık kaynak kütüphanelerden çıkarılan yapı bu deneyimle de karşılaştırılabilir. Bu karşılaştırmada sözleşmeyle alınmış dokümanlar ve kimlik bilgileri repoya girmez (bkz. R6).

### A.5 Gün sonu ve mutabakat

- Gün sonu süreci hakkında kamuya açık somut bilgi yalnızca **VakıfBank**'ta var: gün sonu otomatik yapılıyor, başarılı işlemler, gün sonu alınmamış işlemler ve kapanmış gün sonu için ayrı sorgular var.
- Garanti yanıtlarında gün sonu numarası (`BatchNum`) dönüyor, tarih aralıklı işlem sorgusu var. Gün sonu süreci bulunamadı.
- Diğer altyapılar için bilgi bulunamadı.
- **Sonuç:** Mutabakat dosyasının formatı gerçek bir bankadan alınamayacak, projede tasarlanacak (bkz. Varsayımlar).

### A.6 Referans açık kaynak kütüphaneler

| Kütüphane | Dil | Lisans | Not |
|---|---|---|---|
| mewebstudio/pos | PHP | MIT (composer.json) | En kapsamlısı, tüm altyapılar. Güncel. Simülatörler için birincil referans |
| cempehlivan/CP.VPOS | C# | MIT | .NET; 17 banka. Güncel |
| sefacan/3DPayment | C# | Apache-2.0 | .NET; 2023'ten beri güncellenmiyor |

Tam liste (17 kütüphane): `banka-vpos-arastirma.md`, bölüm (c).

### A.7 Doğrulanamayan başlıca bilgiler

- Bazı bankaların güncel altyapısı (Ziraat, Denizbank, ING, Anadolubank, Alternatif, Türkiye Finans, HSBC)
- Garanti 3D dönüş imzasının algoritması (resmi sayfa ile açık kaynak kütüphane çelişiyor)
- Posnet, PayFor, InterVPOS, Kuveyt Türk ve Tosla için test kartları ve tam hata kodu listeleri
- Akbank yeni API'nin resmi dokümanı (portal içeriği okunamadı)
- NestPay, Posnet, PayFor, InterVPOS, Kuveyt Türk ve Tosla'da gün sonu API'leri

Tam liste (15 madde): `banka-vpos-arastirma.md`, bölüm (d).

### A.8 Başlıca kaynaklar

- [Garanti BBVA geliştirici portalı](https://dev.garantibbva.com.tr/en/virtual-pos-common-payment-term)
- [Garanti BBVA test kartları](https://dev.garantibbva.com.tr/en/test-cards)
- [VakıfBank Sanal POS Entegrasyon Dokümanı v2.4 (PDF)](https://vbassets.vakifbank.com.tr/ticari/pos-uye-is-yeri-hizmetleri/vakifbank-sanal-pos-entegrasyon-dokumani-2.4-versiyon.pdf)
- [mewebstudio/pos (GitHub)](https://github.com/mewebstudio/pos)
- [cempehlivan/CP.VPOS (GitHub)](https://github.com/cempehlivan/CP.VPOS)

> VakıfBank dokümanının çoğaltılması yazılı izne bağlıdır. Repoya dokümanın kendisi konmamalı, yalnızca bağlantısı ve kendi cümlelerimizle özeti yer almalıdır.
