# EnesPay PSP — İş Analizi

| | |
|---|---|
| **Doküman** | İş Analizi |
| **Versiyon** | 0.6 (G12–G19 önerileri işlendi) |
| **Tarih** | 26.12.2026 |
| **Hazırlayan** | Enes KILIÇ |
| **Önceki doküman** | Ön Analiz v0.3 |
| **Sonraki doküman** | Teknik Analiz v0.4 |
| **Kapsam** | Faz 1 (1a + 1b + 1c) |
| **Repo** | github.com/enesskilicc/payment-gateway |

---

## 1. Amaç ve Kapsam

Bu doküman, ön analizde çerçevesi çizilen Faz 1'in **iş kurallarını, süreçlerini, durumlarını ve para hareketlerini** tanımlar. Teknik analiz bu dokümanı girdi olarak alır. Burada "nasıl kodlanacağı" değil, "sistemin ne yapması gerektiği ve hangi kurallara uyacağı" yazılır.

Kapsam ön analizdeki Faz 1'in tamamıdır:

| Alt faz | Konu | Bölümler |
|---|---|---|
| 1a | Tek satıcı, ödeme sayfası, 3DS, Garanti BBVA simülatörü, iptal/iade, webhook | 5, 6, 7, 11 |
| 1b | Defter, komisyon, pazaryeri, alt satıcı, hakediş, EFT, mahsup, operasyon paneli | 4.1, 8, 9, 10, 14.3 |
| 1c | Günsonu, mutabakat, NestPay simülatörü | 12, 13 |

**Okuma notu:** Ön analizde iş analizine devredilen 13 açık soru, sektör pratiğine dayanan kararlarla cevaplandı ve kararlar 17.12.2026 tarihinde onaylandı (Bölüm 3). İleride bir karar değişirse, kararın referans verildiği bölümler de güncellenmelidir.

## 2. Sözlük

| Terim | Anlamı |
|---|---|
| **Ödeme oturumu** | Üye işyerinin ödeme almadan önce PSP'de açtığı, sepeti ve tutarı taşıyan, tek kullanımlık kayıt. Alıcı bu oturumun ödeme sayfasına yönlendirilir |
| **Ödeme** | Bir ödeme oturumunun başarılı kart işlemiyle sonuçlanan hali. İade ve iptaller ödemeye bağlanır |
| **Provizyon (ön provizyon)** | Kartın limitinden tutarın bloke edilmesi. Para henüz tahsil edilmemiştir |
| **Çekim (kapama)** | Ön provizyonun tahsilata çevrilmesi. Garanti'de `postauth` |
| **Satış** | Provizyon ve çekimin tek adımda yapılması. Garanti'de `sales` |
| **İptal (void)** | Günsonu alınmadan önce işlemin bankada tamamen geri alınması. Kart ekstresine hiç yansımaz |
| **İade (refund)** | Tutarın tamamının ya da bir kısmının ayrı bir işlemle karta geri gönderilmesi. Kısmi iade günsonundan önce de yapılabilir; tam tutar günsonundan önce iptalle geri alınır (İK-27) |
| **Günsonu (batch)** | Bankanın gün içindeki işlemleri kapatıp takas sürecine gönderdiği an. Bu andan sonra iptal yapılamaz |
| **Valör** | Bankanın tahsil edilen tutarı PSP'nin hesabına yatırdığı tarih |
| **Sepet kalemi** | Ödemedeki tek bir ürün ya da hizmet satırı. Pazaryerinde her kalem tek bir alt satıcıya aittir |
| **Satıcı payı** | Pazaryerinin, bir kalem için alt satıcıya ödenmesini istediği tutar |
| **Hakediş** | Bir tarafın (satıcı, pazaryeri, tek satıcılı işyeri) PSP'den alacağı tutar |
| **Hakediş kalemi** | Tek bir olaydan (çekim, iptal, iade, aktarım, düzeltme) doğan, vade tarihi olan hakediş satırı |
| **Vade (T+N)** | Hakediş kaleminin ödenebilir hale geldiği tarih. T: çekim tarihi, N: iş günü. Bankanın günsonu saatinden sonra yapılan çekimde T ertesi gündür (9.4) |
| **Ödeme talimatı (payout)** | PSP'nin bir tarafa hakedişini göndermek için bankaya verdiği EFT talimatı |
| **Mahsup** | Bir tarafın eksi bakiyesinin sonraki hakedişlerinden düşülmesi |
| **Defter (ledger)** | Tüm para hareketlerinin çift taraflı kayıtlarla tutulduğu kayıt sistemi |
| **Yevmiye kaydı** | Defterde tek bir olayın borç ve alacak satırlarından oluşan kaydı. Borç toplamı her zaman alacak toplamına eşittir |
| **Mutabakat** | PSP kayıtlarının banka kayıtlarıyla karşılaştırılması |
| **3DS sonucu** | 3DS doğrulamasının PSP içindeki ortak sonucu: `TAM`, `YARIM`, `BAŞARISIZ`, `HATA`. Bankanın ham alanından (`mdStatus`, `Status`, `3DStatus` vb.) altyapıya özel kuralla çevrilir (bkz. 6.7) |
| **mdStatus** | Birçok altyapıda bankanın 3DS sonucunu döndüğü ham alan. Değerlerin anlamı altyapıdan altyapıya değişir |
| **Belirsiz işlem** | Bankaya gönderilen ama yanıtı alınamayan (zaman aşımı) işlem. Sonucu sorgu ile netleştirilir |
| **Dört göz (maker-checker)** | Bir kişinin hazırladığı finansal işlemin başka bir kişi tarafından onaylanması ilkesi |

## 3. Kararlar

Ön analizin 14. bölümündeki açık sorular aşağıdaki gibi cevaplandı. Karar numaraları ön analizdeki karar kaydının devamıdır.

| # | Soru (ön analiz §14) | Karar | Dayanak | Durum |
|---|---|---|---|---|
| K21 | 1. Banka maliyeti | Banka komisyonu **ayrı modellenir**. PSP'nin üye işyerinden aldığı komisyon brüt gelirdir, bankaya ödenen komisyon PSP'nin gideridir. Banka, tahsil edilen tutarı komisyonunu düşerek (net) valör gününde PSP'ye yatırır; net tutar eksiyse sonraki valör ödemelerinden düşer (İK-36, v0.6) | Sektör pratiği | Onaylandı |
| K22 | 2. T+N | N **iş günü** cinsindendir. Varsayılan **N = 3**. PSP operasyonu üye işyeri bazında 1–30 arasında değiştirebilir. Alt sınır 1'dir, çünkü banka parayı T+1'de yatırır; N = 0 PSP'nin kendi parasıyla ödeme yapması demek olurdu (v0.4). Değişiklik yalnızca sonraki çekimlere uygulanır. Alt satıcılar bağlı oldukları pazaryerinin N değerini kullanır | Sektör pratiği (değer proje kararı) | Onaylandı |
| K23 | 3. Uzun süreli eksi bakiye | Önce satıcının sonraki hakedişlerinden mahsup edilir. **30 gün** içinde kapanmazsa kalan tutar pazaryerinin hakedişinden mahsup edilir (pazaryeri, alt satıcılarından sözleşmesel olarak sorumludur). Pazaryeri de karşılayamazsa tutar PSP alacağı olarak operasyon kuyruğuna düşer | Sektör pratiği | Onaylandı |
| K24 | 4. Kısmi iadede komisyon | PSP komisyonunun **yüzde kısmı iade tutarı oranında** geri verilir, **sabit ücret iade edilmez**. Pazaryeri komisyonu, kalemdeki satıcı payı oranında geri alınır. Banka komisyonunun da iade oranında PSP'ye geri döndüğü varsayılır | Proje kararı (sektörde iki uygulama da var) | Onaylandı |
| K25 | 5. Kalem bazlı iade | Pazaryeri ödemelerinde iade **kalem bazında** yapılır. Tutar kalemin kalan iade edilebilir tutarını aşamaz. Tek satıcılı işyerinde iade ödeme düzeyindedir | Sektör pratiği (iyzico pazaryeri) | Onaylandı |
| K26 | 6. Red ve askı | Onaylanmamış ya da askıdaki satıcı içeren ödeme oturumu **reddedilir**. Askıya alınan satıcının bekleyen hakedişleri **bloke** edilir, iadeleri yapılmaya devam eder. Bloke, operasyonun kararıyla kaldırılır | Sektör pratiği | Onaylandı |
| K27 | 7. Webhook | İmza **HMAC-SHA256**, üye işyerine özel gizli anahtarla. En az bir kez teslim (at-least-once). Yalnızca 2xx başarılı sayılır. İlk gönderim + 8 tekrar, artan aralıklarla yaklaşık 3 gün (v0.6). Sonra "başarısız", panelden elle yeniden gönderilebilir | Sektör pratiği | Onaylandı |
| K28 | 8. Mutabakat farkları | Farklar otomatik sınıflandırılır. Zamanlama farkları ertesi gün otomatik kapanır. Diğerleri operasyon tarafından incelenir. Defteri değiştiren her düzeltme **dört göz** ilkesiyle onaylanır | Sektör pratiği | Onaylandı |
| K29 | 9. Ödeme sayfası entegrasyonu | Faz 1'de yalnızca **yönlendirme**. Gömülü form (iframe) Faz 2 | Proje kararı | Onaylandı |
| K30 | 10. Simülatör senaryoları | Bölüm 7.4'teki senaryo listesi. Senaryolar test kartıyla ve simülatör panelinden zorlanarak üretilir | Proje kararı | Onaylandı |
| K31 | 11. Korumalı alışveriş | Faz 1'de yok. Hakediş kaleminde "serbest bırakma koşulu" alanı tasarlanır ki ileride eklenebilsin | Proje kararı | Onaylandı |
| K32 | 12. Faz 1c altyapıları | Faz 1c'de yalnızca **NestPay**. Diğer altyapılar Faz 2 sonrası backlog'a | Proje kararı (R1) | Onaylandı |
| K33 | 13. 3D modelleri | Faz 1'de yalnızca **3D Model**. 3DPay, 3DHost ve NS desteklenmez. İptal, iade ve sorgu bankanın sunucudan sunucuya API'siyle yapılır | Proje kararı | Onaylandı |

Analiz sırasında ortaya çıkan ek kararlar:

| # | Karar | Dayanak | Durum |
|---|---|---|---|
| K34 | Ön provizyon + çekim yalnızca tek satıcılı işyerlerinde. Pazaryeri ödemeleri yalnızca tek adımlı satış | Proje kararı (bölüşümün kısmi çekimle karmaşıklaşmaması) | Onaylandı |
| K35 | Ön provizyon varsayılan **6 gün** içinde çekilmezse PSP tarafından otomatik iptal edilir. Garanti'nin resmi sayfalarında blokenin süresi 7–9 gün ile 15 gün arasında değiştiği için süre en kısasının altında tutulur (v0.4) | Sektör pratiği (süre proje kararı) | Onaylandı |
| K36 | Kısmi çekim desteklenir, tek seferliktir. Kalan provizyon serbest bırakılır | Sektör pratiği + proje kararı (Garanti `postauth`'ta işyeri parametresindeki marj içinde provizyonu aşan tutara da izin verir; PSP üst sınırı provizyon tutarı olarak belirler) | Onaylandı |
| K37 | Bankanın ham 3DS alanı **altyapıya özel kuralla** ortak 3DS sonucuna çevrilir (6.7). PSP yalnızca `TAM` sonucu kabul eder; `YARIM`, `BAŞARISIZ` ve `HATA` reddedilir. Kabul kuralı tüm altyapılarda aynıdır | Proje kararı (sahte işlem itirazında sorumluluğun issuer'a geçmesi her işlemde garanti altına alınır) | Onaylandı (v0.3'te altyapıdan bağımsız hale getirildi) |
| K38 | Para birimi kuruş cinsinden tam sayı. Yüzde hesaplar kuruşa **yarım yukarı** yuvarlanır, bölüşümde artan kuruş pazaryerine yazılır | Proje kararı | Onaylandı |
| K39 | Banka yanıtı alınamayan işlem "belirsiz" durumuna geçer ve bankaya sorgu ile netleştirilir. Asla otomatik olarak başarısız sayılmaz | Sektör pratiği | Onaylandı |
| K40 | Hakediş ödemesi için PSP'nin hesabının bulunduğu banka da simüle edilir (EFT simülatörü). Formatı projede tasarlanır | Proje kararı | Onaylandı |
| K41 | PSP komisyonu (yüzde ve sabit ücret) ödeme oturumu açılırken oturuma kopyalanır; ödeme ve iadeleri bu kopyayla hesaplanır (v0.6). Sonradan oran değişse de eski ödemeler ve iadeleri eski oranla hesaplanır | Sektör pratiği | Onaylandı |

## 4. Aktörler ve Kullanıcı Rolleri

### 4.1 Sistem kullanıcıları

| Rol | Kim | Erişim |
|---|---|---|
| **Alıcı** | Kart sahibi | Yalnızca ödeme sayfası ve banka 3DS sayfası. Hesabı yoktur |
| **İşyeri API istemcisi** | Üye işyerinin sunucusu | API anahtarıyla PSP API'si |
| **İşyeri yöneticisi** | Üye işyeri çalışanı | Üye işyeri paneli: işlemler, iptal ve iade, alt satıcılar, hakediş raporları, webhook ve API ayarları |
| **İşyeri izleyicisi** | Üye işyeri çalışanı | Üye işyeri paneli, salt okunur |
| **Operasyon uzmanı** | PSP çalışanı | Operasyon paneli: satıcı onayı, işlem arama, mutabakat farkı inceleme, düzeltme önerisi |
| **Operasyon yöneticisi** | PSP çalışanı | Uzmanın yetkileri + düzeltme ve bloke kaldırma onayı (dört göz), komisyon ve N ayarı, banka ve terminal ayarları |
| **Simülatör yöneticisi** | Geliştirici / test eden | Simülatör paneli: senaryo zorlama, günsonu tetikleme, fark enjeksiyonu, PSP hesabına gelen havale girişi |

**İK-01:** Dört göz gerektiren bir işlemi hazırlayan kişi, aynı işlemi onaylayamaz.

### 4.2 Dış sistemler (simüle)

| Sistem | Rolü | Faz |
|---|---|---|
| Garanti BBVA sanal POS simülatörü | 3DS, satış, provizyon, çekim, iptal, iade, sorgu, günsonu dosyası | 1a (günsonu dosyası 1c) |
| NestPay sanal POS simülatörü | Aynı yetenekler, NestPay yapısıyla | 1c |
| EFT simülatörü | PSP'nin hesap bankası. Hakediş EFT talimatlarını alır, sonuç döner, hesap hareketi üretir | 1b |

## 5. Üye İşyeri ve Ödeme Oturumu (Faz 1a)

### 5.1 Üye işyeri ayarları

Üye işyeri kaydı mevcut koddadır (ön analiz §15). Faz 1 ile eklenecek ayarlar:

| Ayar | Açıklama | Kim değiştirir |
|---|---|---|
| İşyeri türü | Tek satıcılı / pazaryeri. Kayıttan sonra değiştirilemez | Operasyon (kayıtta) |
| Komisyon | Yüzde + sabit ücret (ör. %2,49 + 0,25 TL) | Operasyon yöneticisi |
| N (hakediş vadesi) | 1–30 iş günü, varsayılan 3 | Operasyon yöneticisi |
| Banka hesabı (IBAN) | Tek satıcılı işyerinin ve pazaryerinin kendi hakedişi için | İşyeri yöneticisi önerir, operasyon onaylar |
| İzinli dönüş adresleri | Ödeme sonrası alıcının döneceği adreslerin alan adları | İşyeri yöneticisi |
| Webhook adresi ve gizli anahtar | Bkz. Bölüm 11 | İşyeri yöneticisi |

**İK-02:** Komisyon ve N değişiklikleri geriye dönük uygulanmaz. Yeni komisyon, değişiklikten sonra açılan oturumlarda (K41), yeni N değişiklikten sonraki çekimlerde (K22) geçerlidir. Komisyonu tanımlanmamış işyeri oturum açamaz (1b).
**İK-03:** IBAN değişikliği onaylanana kadar eski IBAN'a ödeme yapılmaya devam edilir. Onay bekleyen IBAN'a ödeme yapılmaz.

### 5.2 Ödeme oturumu açma

**Tetikleyen:** İşyeri API istemcisi.

**Girdi:**

| Alan | Zorunlu | Açıklama |
|---|---|---|
| İdempotency anahtarı | Evet | Aynı anahtarla tekrar gelen istek aynı oturumu döner |
| İşyerinin sipariş numarası | Evet | İşyeri içinde tekil. `BAŞARISIZ` ve `SÜRESİ_DOLDU` oturumlar sayılmaz; işyeri aynı siparişi yeni bir oturumla yeniden deneyebilir |
| Tutar | Evet | Kuruş, > 0 |
| İşlem tipi | Evet | `SATIŞ` ya da `ÖN_PROVİZYON` (K34) |
| Sepet kalemleri | Evet | En az bir kalem. Kalem: ad, kategori, tutar; pazaryerinde ek olarak alt satıcı ve satıcı payı |
| Dönüş adresi | Evet | Alıcının ödeme sonrası yönlendirileceği adres |
| Alıcı bilgisi | Hayır | Ad ve e-posta. KVKK gereği yalnızca gerekenler. Alıcının IP adresi işyerinden istenmez, ödeme sayfası isteğinden alınır (bankalar zorunlu tutar) |

**Kurallar:**

- **İK-04:** Sepet kalemlerinin toplamı ödeme tutarına eşit olmalıdır.
- **İK-05:** Dönüş adresinin alan adı işyerinin izinli adresleri arasında olmalıdır.
- **İK-06:** Pazaryeri oturumunda her kalemde alt satıcı ve satıcı payı zorunludur. Tek satıcılı işyerinde bu alanlar gönderilirse istek reddedilir.
- **İK-07:** Satıcı payı 0'dan büyük ve kalem tutarından küçük ya da eşit olmalıdır.
- **İK-08:** Pazaryerinin kalan payı (tutar − satıcı payları toplamı), PSP komisyonundan küçük olamaz. Aksi halde pazaryeri eksi hakedişle başlar; istek reddedilir. Kontrol, oturuma kopyalanan komisyonla yapılır (K41).
- **İK-09:** Kalemdeki alt satıcı bu pazaryerine bağlı ve **aktif** olmalıdır (K26).
- **İK-10:** Pazaryeri oturumunda işlem tipi yalnızca `SATIŞ` olabilir (K34).
- **İK-11:** Oturum **30 dakika** geçerlidir. Süresi dolan oturumla ödeme yapılamaz.

**Çıktı:** Oturum numarası ve ödeme sayfası adresi. İşyeri alıcıyı bu adrese yönlendirir.

### 5.3 Ödeme oturumu durumları

| Durum | Anlamı | Geçebileceği durumlar |
|---|---|---|
| `AÇIK` | Oluşturuldu, alıcı henüz ödemeyi tamamlamadı | `3DS_BEKLİYOR`, `BAŞARISIZ` (10 denemeden sonra yeni deneme istendi), `SÜRESİ_DOLDU` |
| `3DS_BEKLİYOR` | Alıcı bankanın 3DS sayfasında | `AÇIK` (3DS ya da provizyon başarısız ve deneme hakkı var; ya da bankaya hiç bağlanılamadı, A7), `TAMAMLANDI`, `BAŞARISIZ`, `BELİRSİZ`, `SÜRESİ_DOLDU` (yalnızca provizyon isteği gönderilmediyse) |
| `BELİRSİZ` | Provizyon isteğinin yanıtı alınamadı (K39) | `TAMAMLANDI`, `AÇIK` (sorgu işlemi bulamadı ya da ret döndü, deneme hakkı var), `BAŞARISIZ` |
| `TAMAMLANDI` | Ödeme başarılı, bir ödeme kaydı oluştu | — |
| `BAŞARISIZ` | 3 deneme başarısız oldu ya da 10 denemeden sonra yeni deneme istendi (İK-12) | — |
| `SÜRESİ_DOLDU` | 30 dakika doldu | — |

**İK-12:** Bir oturumda en fazla **3 kart denemesi** başarısız olabilir. Üçüncü başarısız denemeden sonra oturum `BAŞARISIZ` olur. Terk edilen (A4) ve bankaya hiç ulaşmayan (A7) denemeler bu sayıya girmez; ama kötüye kullanıma karşı bir oturumda toplam en fazla **10 deneme** başlatılabilir. 10 denemeden sonra yeni bir deneme istenirse oturum `BAŞARISIZ` olur; sonucu beklenen bir provizyon varsa oturum kapanmaz, istek yalnızca reddedilir (İK-18).
**İK-13:** Bir oturum en fazla bir başarılı ödeme üretir.

## 6. Kart Ödemesi ve 3D Secure (Faz 1a)

### 6.1 Ana akış (3D Model)

| # | Adım | Kim |
|---|---|---|
| 1 | Alıcı ödeme sayfasını açar. Sayfada işyeri adı, tutar ve sepet özeti görünür | Alıcı |
| 2 | Alıcı kart numarası, son kullanma tarihi, CVV ve kart sahibi adını girer | Alıcı |
| 3 | PSP kartı ön doğrular: Luhn, son kullanma tarihi geçmemiş, CVV 3 hane (Amex 4) | PSP |
| 4 | PSP, banka için sipariş numarasını üretir, 3D formunu ve imzasını hazırlar, alıcının tarayıcısını bankanın 3D motoruna otomatik form POST ile gönderir | PSP |
| 5 | Banka simülatörü 3DS doğrulama sayfasını gösterir (SİMÜLASYON ORTAMI ibaresiyle). Alıcı tek kullanımlık şifreyi girer | Alıcı, simülatör |
| 6 | Simülatör, alıcıyı sonuç alanları (`mdstatus`, `procreturncode`, imza vb.) ile PSP'nin dönüş adresine POST eder | Simülatör |
| 7 | PSP dönüşteki imzayı doğrular. İmza geçersizse işlem reddedilir ve güvenlik kaydı düşülür | PSP |
| 8 | PSP bankanın ham 3DS alanını ortak 3DS sonucuna çevirir (6.7). Sonuç `TAM` değilse deneme başarısız sayılır (K37) | PSP |
| 9 | PSP, bankanın API'sine provizyon isteği gönderir (`sales` ya da `preauth`, `CardholderPresentCode = 13`) | PSP |
| 10 | Banka onay verirse (`Code = 00`) PSP ödeme kaydını oluşturur, oturumu `TAMAMLANDI` yapar | PSP |
| 11 | Satışta defter kaydı ve hakediş kalemleri oluşur (Bölüm 8, 9). Ön provizyonda henüz oluşmaz | PSP |
| 12 | PSP webhook olayını kuyruğa alır (Bölüm 11) | PSP |
| 13 | Alıcı, işyerinin dönüş adresine sonuç ve oturum numarasıyla yönlendirilir | PSP |

**İK-14:** Kart numarası PSP'de hiçbir zaman açık halde saklanmaz ve loglanmaz. Yalnızca ilk 6 ve son 4 hane ile kart markası saklanır. CVV hiçbir koşulda saklanmaz.
**İK-15:** Kart bilgisi üye işyerine hiçbir aşamada gönderilmez (K7).
**İK-16:** İşyerinin dönüş adresine taşınan sonuç bilgisi **güvenilir değildir** (alıcı tarafından değiştirilebilir). İşyeri sonucu webhook ya da sorgu API'si ile doğrulamalıdır. Bu, entegrasyon dokümanında açıkça yazılmalıdır.

### 6.2 Alternatif akışlar

| Kod | Durum | Davranış |
|---|---|---|
| A1 | Ön doğrulama hatası (adım 3) | Alıcıya alan bazında hata gösterilir. Deneme hakkından düşmez |
| A2 | 3DS sonucu `TAM` değil: `YARIM`, `BAŞARISIZ` ya da `HATA` (adım 8) | "Kartınız doğrulanamadı" mesajı. Deneme hakkından düşer. Bankaya provizyon gönderilmez |
| A3 | Banka reddi (adım 10) | Alıcıya bölüm 6.3'teki mesaj gösterilir. Deneme hakkından düşer |
| A4 | Alıcı, banka sonuç döndürmeden 3DS sayfasından ayrılır (sayfayı kapatır ya da geri döner) | Oturum süresi dolana kadar `3DS_BEKLİYOR` kalır. Alıcı ödeme sayfasına dönüp yeniden denerse yarım kalan deneme terk edilmiş sayılır; deneme hakkından düşmez (İK-12). Alıcı 3DS sayfasında "vazgeç" seçer ve banka sonuç dönerse A2 uygulanır |
| A5 | Provizyon isteği gönderildi ama yanıtı alınamadı: zaman aşımı ya da kopma (adım 9) | Oturum `BELİRSİZ` olur, bölüm 6.4 |
| A6 | Dönüş imzası geçersiz (adım 7) | Deneme başarısız, güvenlik olayı olarak operasyon paneline düşer |
| A7 | Bankaya hiç bağlanılamadı, provizyon isteği gitmedi (adım 9) | "Şu an işleminiz yapılamıyor. Lütfen tekrar deneyin" mesajı. Deneme hakkından düşmez (İK-12), oturum yeniden `AÇIK` olur |

### 6.3 Banka yanıt kodlarının alıcıya yansıması

Alıcıya ret nedeni sınırlı ölçüde gösterilir. Kod listesi örnektir; kodlar ISO 8583 kökenlidir ve Garanti'nin resmi hata kodu tablosuyla **doğrulanmalıdır** (D2; `banka-vpos-arastirma.md` bölüm (d), madde 9).

| Banka kodu | Anlamı | Alıcıya mesaj |
|---|---|---|
| 00 | Onay | — |
| 05 | Genel ret | Kartınızla işlem yapılamadı. Bankanızla iletişime geçin |
| 51 | Yetersiz bakiye | Kart limitiniz yetersiz |
| 54 | Kartın süresi dolmuş | Kartınızın süresi dolmuş |
| 57 | Kart sahibine bu işlem kapalı | Kartınız internet alışverişine kapalı olabilir. Bankanızla iletişime geçin |
| 14 | Geçersiz kart | Kart numarası geçersiz |
| 91, 96 | Banka sistemi hatası | Şu an işleminiz yapılamıyor. Lütfen tekrar deneyin |

**İK-17:** Bilinmeyen her kod "genel ret" gibi ele alınır. Banka kodu ve mesajı ödeme denemesi kaydında saklanır, işyeri panelinde görünür.

### 6.4 Belirsiz işlemler

Bir PSP'nin en tehlikeli durumu: istek bankaya gitti, banka parayı çekti ama yanıt PSP'ye ulaşmadı. Bu durumda işlemi "başarısız" saymak, alıcıdan para alınıp ürünün verilmemesine yol açar.

| # | Adım |
|---|---|
| 1 | Provizyon isteği zaman aşımına uğrar. Oturum `BELİRSİZ` olur. Alıcıya "İşleminiz kontrol ediliyor" sayfası gösterilir |
| 2 | PSP, bankaya sipariş sorgusu gönderir (Garanti'de `orderinq`). 1, 2, 5 ve 10. dakikalarda tekrarlanır |
| 3a | Sorgu onaylı işlem döner → ödeme oluşturulur, normal akış adım 10'dan devam eder |
| 3b | Sorgu işlemi bulamaz ya da ret döner → oturum `BAŞARISIZ` olur (deneme hakkı varsa `AÇIK`) |
| 4 | 15 dakika içinde netleşmezse işlem operasyon kuyruğuna düşer. Nihai sonuç günsonu mutabakatında kesinleşir |

**İK-18:** Belirsiz işlem, sorgu sonucu gelmeden başarısız sayılmaz ve aynı kartla yeni bir deneme başlatılmaz (çift çekim riski) (K39).

### 6.5 Ön provizyon ve çekim

| Kural | |
|---|---|
| **İK-19** | Ön provizyon yalnızca tek satıcılı işyerlerinde kullanılabilir (K34) |
| **İK-20** | Çekim tutarı provizyon tutarından küçük ya da eşit olmalıdır. Çekim bir kez yapılır, kalan tutar serbest kalır (K36) |
| **İK-21** | 6 gün içinde çekilmeyen provizyon PSP tarafından bankaya iptal gönderilerek kapatılır, ödeme `SÜRESİ_DOLDU` olur (K35) |
| **İK-22** | Komisyon, defter kaydı ve hakediş **çekim anında** ve **çekilen tutar** üzerinden oluşur; komisyon oranı oturumdaki kopyadır (K41). Hakediş vadesi çekim tarihinden (T) sayılır |

### 6.6 Ödeme durumları

| Durum | Anlamı | Geçebileceği durumlar |
|---|---|---|
| `PROVİZYONLU` | Ön provizyon alındı, para tahsil edilmedi | `ÇEKİLDİ`, `İPTAL_EDİLDİ`, `SÜRESİ_DOLDU` |
| `ÇEKİLDİ` | Tahsilat yapıldı (satışta doğrudan bu durumla başlar) | `İPTAL_EDİLDİ`, `KISMİ_İADE`, `İADE_EDİLDİ` |
| `KISMİ_İADE` | Tutarın bir kısmı iade edildi | `KISMİ_İADE`, `İADE_EDİLDİ` |
| `İADE_EDİLDİ` | Tutarın tamamı iade edildi | — |
| `İPTAL_EDİLDİ` | Günsonu öncesi bankada geri alındı | — |
| `SÜRESİ_DOLDU` | Provizyon süresinde çekilmedi | — |

> Mevcut koddaki durum modeliyle eşleştirme teknik analizin 6.1 bölümündedir (ön analiz R5).

### 6.7 3DS sonucunun yorumlanması

Bankalar 3DS sonucunu farklı alanlarla ve farklı değerlerle döner. Bu fark PSP'nin iş kurallarına sızmamalıdır. Bu yüzden yorumlama iki katmanda yapılır:

1. **Çeviri (altyapıya özel):** Her altyapının adaptörü, bankanın ham alanını ortak 3DS sonucuna çevirir.
2. **Kabul (PSP'de tek):** Ödemenin devam edip etmeyeceğine ortak sonuç üzerinden karar verilir (K37).

| Ortak sonuç | Anlamı | PSP kararı |
|---|---|---|
| `TAM` | Kart sahibi issuer'da başarıyla doğrulandı | Provizyona devam edilir |
| `YARIM` | Kart ya da issuer 3DS'e kayıtlı değil, doğrulama denemesi yapıldı (half-secure) | Reddedilir |
| `BAŞARISIZ` | Kart sahibi doğrulanamadı (yanlış şifre, vazgeçme) | Reddedilir |
| `HATA` | Doğrulama sistemi hatası ya da tanınmayan değer | Reddedilir |

**Ham değer → ortak sonuç eşlemesi:**

| Altyapı | Ham alan | `TAM` | `YARIM` | `BAŞARISIZ` / `HATA` | Kaynak |
|---|---|---|---|---|---|
| Garanti BBVA | `mdstatus` | `1` | `2`, `3`, `4` | Diğerleri | OSS (resmi sayfalar değerleri açıklamıyor) |
| NestPay | `mdStatus` | `1` | `2`, `3`, `4` (doğrulanmadı) | `0`, `5`–`9` (anlamları doğrulanmadı) | OSS |
| Posnet | `mdStatus` | `1` | `2`, `3`, `4` | Diğerleri | OSS |
| InterVPOS | `mdStatus` | `1` | `2`, `3`, `4` | Diğerleri | OSS |
| PayFor | `3DStatus` | `1` | — | Diğerleri | OSS |
| VakıfBank / PayFlex | `Status` (+ `ECI`) | `Y` | `A` | `N`, `U`, `E` | Resmi + OSS |
| Akbank | `mdStatus` | `VPS-0000` | — | Diğerleri | OSS |
| Kuveyt Türk | `ResponseCode` (`AuthenticationResponse` içinde) | `00` | — | Diğerleri | OSS |
| Tosla | `MdStatus` | `1` | — | Diğerleri | OSS |

Faz 1'de yalnızca Garanti BBVA (1a) ve NestPay (1c) satırları uygulanır. Diğer satırlar, ileride eklenecek altyapılar için referanstır.

- **İK-73:** Ham 3DS değeri ortak sonuca yalnızca o altyapının adaptöründe çevrilir. PSP'nin hiçbir iş kuralı bankanın ham değerine (ör. `mdStatus = 1`) doğrudan bağlanmaz.
- **İK-74:** Eşleme tablosunda olmayan bir ham değer `HATA` sayılır ve işlem reddedilir. Bilinmeyen değer hiçbir zaman başarı olarak yorumlanmaz.
- **İK-75:** Ödeme denemesinde hem bankanın ham değeri hem de ortak sonuç saklanır. Ham değer, mutabakat ve banka ile yaşanan anlaşmazlıklarda kanıt olarak kullanılır.
- **İK-76:** Ortak sonuç `TAM` olsa bile provizyon sonucu ayrıca kontrol edilir. 3DS'nin başarılı olması ödemenin onaylandığı anlamına gelmez.

## 7. İptal, İade ve Banka Simülatörü (Faz 1a)

### 7.1 İptal

**İK-23:** İptal yalnızca ilgili işlemin günsonu alınmadan önce yapılabilir. Günsonu sonrasında gelen iptal isteği reddedilir ve işyerine iade yapması söylenir.
**İK-24:** İptal her zaman **tam tutar** içindir. Kısmi iptal yoktur.
**İK-25:** İptal edilen ödemenin tüm defter kayıtları ters kayıtla kapatılır. PSP komisyon almaz, banka da komisyon almaz (PS-5).
**İK-26:** Provizyonlu ödemenin iptali, provizyonun serbest bırakılmasıdır; günsonu kısıtı yoktur.

### 7.2 İade

**İK-27:** İade yalnızca `ÇEKİLDİ` ya da `KISMİ_İADE` durumundaki ödemeye yapılabilir. Kısmi iade günsonundan önce de yapılabilir. `ÇEKİLDİ` durumundaki bir ödemenin tam tutarı ise günsonundan önce iade edilmez: istek reddedilir ve işyerine iptal yapması söylenir. Kısmi iadesi yapılmış ödeme iptal edilemez (İK-24); kalan tutarı aynı gün de iade edilebilir.
**İK-28:** İadelerin toplamı çekilen tutarı aşamaz. Pazaryerinde kalem bazında, kalemin kalan tutarını aşamaz (K25).
**İK-29:** Her iade isteği idempotency anahtarı taşır. Aynı anahtarla gelen ikinci istek yeni iade üretmez.
**İK-30:** İade alıcıya her zaman yapılır, tarafların bakiyesi yetersiz olsa bile. Yetersizlik eksi bakiye olarak izlenir (Bölüm 9.5). Alıcı, PSP'nin iç hesaplaşması yüzünden mağdur edilmez.
**İK-31:** Ödemenin çekim tarihinden (T) **180 gün** sonra iade alınmaz; 180. gün iade alınan son gündür. Ön provizyonlu ödemede de süre provizyondan değil çekimden sayılır.

> 180 gün, kart şemalarının iade için tanıdığı süreye yakın bir proje değeridir. Doğrulanmalıdır.

İade durumları:

| Durum | Anlamı |
|---|---|
| `BEKLİYOR` | İstek alındı, bankadan sonuç bekleniyor |
| `BELİRSİZ` | Bankadan yanıt alınamadı, sorguyla netleştirilir (İK-18 ile aynı mantık) |
| `BAŞARILI` | Banka onayladı, defter kaydı oluştu |
| `BAŞARISIZ` | Banka reddetti ya da istek bankaya ulaşmadı. Defterde değişiklik yok |

### 7.3 Garanti BBVA simülatörü — davranış

Simülatör, Garanti BBVA'nın kamuya açık dokümanındaki yapıyı taklit eder (ön analiz EK-A, `banka-vpos-arastirma.md` §2).

| Yetenek | Garanti karşılığı | Faz |
|---|---|---|
| 3D form karşılama ve 3DS sayfası | `gt3dengine`, `secure3dsecuritylevel = 3D` ([OSS]; resmi form örneklerinde bu değer geçmiyor) | 1a |
| Satış | `sales` | 1a |
| Ön provizyon / çekim | `preauth` / `postauth` | 1a |
| İptal | `void` (ayrı iade kullanıcısı `PROVRFN`) | 1a |
| İade, kısmi iade | `refund` | 1a |
| Sipariş sorgusu | `orderinq`; çekim, iptal ve iadenin sonucu için `orderhistoryinq` | 1a |
| Tarih aralıklı sorgu | `orderlistinq` | 1c |
| Günsonu | `BatchNum` + günsonu dosyası | 1a (batch), 1c (dosya) |
| Valör ödemesi (İK-36) | EFT simülatörüne net tutar | 1b |

**Simülatör iş kuralları:**

- **İK-32:** Simülatör, imzası (hash) yanlış olan isteği reddeder. Böylece PSP'nin imza üretimi gerçekçi biçimde test edilir.
- **İK-33:** Simülatör kendi içinde kart limiti tutar: test kartının limiti provizyon ve satışta azalır, iptal ve iadede artar.
- **İK-34:** Simülatör her gün yapılandırılabilir bir saatte (varsayılan **23:00**, Europe/Istanbul) günsonu alır. Simülatör panelinden elle de tetiklenebilir.
- **İK-35:** 3DS sayfası gerçek banka logosu ve kurumsal tasarımı içermez. Banka adı metin olarak yer alır, sabit "SİMÜLASYON ORTAMI" ibaresi bulunur (ön analiz §7, R3).
- **İK-36:** Simülatör, valör günü (varsayılan T+1 iş günü) PSP'nin EFT simülatöründeki hesabına net tutarı yatırır (K21, K40). Aynı gün valörü gelen günsonları (ör. cuma, cumartesi, pazar) tek ödemede birleşir. İadeler satışları aşarsa net tutar eksi olur: simülatör para yatırmaz, eksi tutarı karşılanana kadar sonraki valör ödemelerinden düşer (D8). PSP'nin eksi tutarı kapatmak için bankaya para göndermesi Faz 1 kapsamı dışındadır. Banka komisyon oranı simülatör ayarıdır (örneklerde **%1,70**).

### 7.4 Simülatör senaryoları (K30)

Her senaryo bir test kartıyla tetiklenir. Ayrıca simülatör panelinden "bir sonraki isteği şu senaryoyla yanıtla" şeklinde zorlanabilir. Test kart numaraları Luhn geçerli olacak şekilde teknik analizde belirlenir.

| # | Senaryo | Nerede oluşur | Simülatör davranışı |
|---|---|---|---|
| SS-01 | Başarılı ödeme | Provizyon | `Code = 00` |
| SS-02 | Genel ret | Provizyon | `05` |
| SS-03 | Yetersiz bakiye | Provizyon | `51` (ya da kart limiti aşıldığında kendiliğinden) |
| SS-04 | Süresi dolmuş kart | Provizyon | `54` |
| SS-05 | İnternete kapalı kart | Provizyon | `57` |
| SS-06 | 3DS şifresi yanlış | 3DS | Garanti'de `mdstatus = 0` → `BAŞARISIZ` |
| SS-07 | Yarım doğrulama | 3DS | Garanti'de `mdstatus = 2` → `YARIM` (PSP reddetmeli, K37) |
| SS-14 | Tanınmayan 3DS değeri | 3DS | Eşleme tablosunda olmayan bir değer → `HATA` (PSP reddetmeli, İK-74) |
| SS-08 | Banka zaman aşımı, işlem bankada **başarılı** | Provizyon | Yanıt vermez; sorguda onaylı döner |
| SS-09 | Banka zaman aşımı, işlem bankada **yok** | Provizyon | Yanıt vermez; sorguda bulunamaz |
| SS-10 | Banka sistem hatası | Provizyon | `91` |
| SS-11 | Geçersiz dönüş imzası | 3DS dönüşü | İmzayı bozarak döner (PSP reddetmeli) |
| SS-12 | İade reddi | İade | Ret kodu döner |
| SS-13 | İade zaman aşımı | İade | Yanıt vermez, sorguda başarılı |

## 8. Para Hareketleri Defteri (Faz 1b)

### 8.1 Neden defter

"Herhangi bir anda PSP'nin elindeki paranın kime ait olduğu kuruşu kuruşuna gösterilebilir" başarı kriteri (ön analiz §12) ancak her para hareketinin **çift taraflı** kaydıyla sağlanabilir. Bakiyeler hiçbir zaman doğrudan güncellenmez; her zaman yevmiye kayıtlarından türetilir.

### 8.2 Hesap planı

| Kod | Hesap | Tür | Alt hesap | Anlamı |
|---|---|---|---|---|
| 100 | PSP banka hesabı (müşteri fonları) | Varlık | — | EFT simülatöründeki gerçek bakiye |
| 110 | Banka alacakları | Varlık | Banka başına | Bankanın tahsil edip PSP'ye henüz yatırmadığı net tutar. İadeler satışları aşarsa eksiye düşebilir (İK-36) |
| 120 | Taraflardan alacaklar | Varlık | Taraf başına | Mahsupla kapanmayıp operasyona düşen PSP alacağı (K23) |
| 200 | Hakediş borçları | Yükümlülük | Taraf başına (işyeri, pazaryeri, alt satıcı) | PSP'nin taraflara olan borcu |
| 210 | Yoldaki ödemeler | Yükümlülük | — | EFT talimatı verildi, sonucu bekleniyor |
| 290 | Mutabakat askı hesabı | Yükümlülük | — | Nedeni araştırılan farklar |
| 400 | PSP komisyon geliri | Gelir | — | |
| 500 | Banka komisyon gideri | Gider | Banka başına | |

**İK-37:** Her yevmiye kaydında borç toplamı alacak toplamına eşittir. Eşit olmayan kayıt reddedilir.
**İK-38:** Yevmiye kayıtları değiştirilemez ve silinemez. Hata, ters kayıt ve yeni kayıtla düzeltilir.
**İK-39:** Her yevmiye kaydı, onu doğuran olaya (ödeme, iade, talimat, mutabakat düzeltmesi) bağlanır.
**İK-40:** 200 numaralı hesapta alt hesap eksi bakiyeye (borç bakiyesi) düşebilir. Bu, tarafın PSP'ye borçlu olduğu anlamına gelir (Bölüm 9.5).

> PSP'nin kendi kâr payının (400 − 500) müşteri fonları hesabından PSP'nin işletme hesabına aktarılması Faz 1 kapsamı dışındadır. Gerçek bir ödeme kuruluşunda müşteri fonlarının kuruluşun kendi parasından ayrı tutulması mevzuat gereğidir (6493).

### 8.3 Olay → yevmiye kaydı

| Olay | Borç | Alacak |
|---|---|---|
| Çekim / satış | 110 Banka alacakları (net), 500 Banka gideri | 200 Hakediş (her taraf), 400 PSP geliri |
| İptal | Çekim kaydının tam tersi | |
| İade | 200 Hakediş (taraflar), 400 PSP geliri (yüzde kısmı) | 110 Banka alacakları, 500 Banka gideri (iade oranında) |
| Bankanın valörde para yatırması | 100 PSP banka hesabı | 110 Banka alacakları |
| EFT talimatı verildi | 200 Hakediş (taraf) | 210 Yoldaki ödemeler |
| EFT başarılı | 210 Yoldaki ödemeler | 100 PSP banka hesabı |
| EFT başarısız | 210 Yoldaki ödemeler | 200 Hakediş (taraf) |
| Pazaryerine aktarım (K23) | 200 Hakediş (pazaryeri) | 200 Hakediş (alt satıcı) |
| Operasyon alacağına aktarım (K23) | 120 Taraftan alacak | 200 Hakediş (taraf) |
| Operasyon alacağının tahsili (İK-59) | 100 PSP banka hesabı | 120 Taraftan alacak |
| Tutar etkili mutabakat farkının askıya alınması (K28) | Farkın yönüne göre 110 Banka alacakları ya da 290 Mutabakat askı hesabı | Farkın yönüne göre 290 Mutabakat askı hesabı ya da 110 Banka alacakları |
| Onaylanmış mutabakat düzeltmesi (K28) | Düzeltmenin türüne göre; askıdaki tutar 290'dan çıkar | Düzeltmenin türüne göre |

### 8.4 Komisyon hesabı

- PSP komisyonu = yuvarla(tutar × yüzde) + sabit ücret.
- **İK-41:** Yuvarlama kuruşa, yarım yukarıdır (K38). Örn. 250,00 TL × %2,49 = 6,225 → 6,23 TL.
- **İK-42:** Tek satıcılı işyerinde komisyon işyerinin hakedişinden, pazaryerinde pazaryerinin payından düşülür (ön analiz §4).
- **İK-43:** İadede geri verilen PSP komisyonu **toplam iade** üzerinden hesaplanır: yuvarla(bu iade dahil toplam iade × yüzde) − daha önce geri verilen. Sabit ücret iade edilmez (K24).
- **İK-44:** Aynı yöntem banka komisyonu için ödeme düzeyinde, satıcı payı için kalem düzeyinde uygulanır: satıcıdan geri alınan = yuvarla(kalemin bu iade dahil toplam iadesi × satıcı payı / kalem tutarı) − daha önce geri alınan. Böylece yuvarlama farkı birikmez: art arda kısmi iadelerde geri verilen toplam, alınanı aşmaz; tutarın tamamı iade edildiğinde alınana eşit olur. Örneğin 1,01 TL'lik 10 kalemde alınan yüzde komisyonu 0,25 TL'dir; dokuz iade ayrı ayrı yuvarlansaydı 0,27 TL geri verilirdi. Oran her zaman ödemede uygulanan orandır.

## 9. Pazaryeri, Alt Satıcı ve Hakediş (Faz 1b)

### 9.1 Alt satıcı kaydı

**Tetikleyen:** Pazaryerinin API istemcisi (ya da işyeri paneli).

| Alan | Bireysel | Şahıs şirketi | Tüzel kişi |
|---|---|---|---|
| Ad soyad / ünvan | Ad soyad | Ünvan + yetkili ad soyad | Ünvan + yetkili ad soyad |
| TCKN | Zorunlu | Zorunlu | — |
| VKN ve vergi dairesi | — | Zorunlu | Zorunlu |
| IBAN | Zorunlu | Zorunlu | Zorunlu |
| E-posta, telefon, adres | Zorunlu | Zorunlu | Zorunlu |
| Pazaryerindeki satıcı numarası | Zorunlu | Zorunlu | Zorunlu |

**Kurallar:**

- **İK-45:** TCKN ve VKN algoritma kontrolünden geçmelidir. IBAN `TR` ile başlamalı, 26 karakter olmalı ve mod-97 kontrolünden geçmelidir.
- **İK-46:** Bireysel satıcıda IBAN sahibinin adı satıcının adıyla eşleşmelidir. Tüzel ve şahıs şirketinde IBAN şirkete ait olmalıdır. Bu eşleşme Faz 1'de operasyonun gözle kontrolüyle yapılır, EFT simülatörü ise isim uyuşmazlığı hatası üretebilir.
- **İK-47:** Aynı pazaryerinde aynı TCKN/VKN ile ikinci bir satıcı açılamaz. `ONAY_BEKLİYOR`, `AKTİF` ve `ASKIDA` satıcılar sayılır; `REDDEDİLDİ` ve `KAPATILDI` olanlar sayılmaz.
- **İK-48:** Gerçek kimlik doğrulama (MERNİS, GİB sorgusu) yapılmaz. Bu, operasyonun onay ekranında "elle doğrulandı" işaretiyle temsil edilir (ön analiz K11).

### 9.2 Alt satıcı durumları

| Durum | Ödeme alabilir mi | Hakediş ödenir mi | Geçebileceği durumlar |
|---|---|---|---|
| `ONAY_BEKLİYOR` | Hayır | — | `AKTİF`, `REDDEDİLDİ` |
| `AKTİF` | Evet | Evet | `ASKIDA`, `KAPATILDI` |
| `ASKIDA` | Hayır | Hayır (bloke) | `AKTİF`, `KAPATILDI` |
| `REDDEDİLDİ` | Hayır | — | — |
| `KAPATILDI` | Hayır | — | — |

- **İK-49:** Onay, red ve askı kararı operasyon uzmanı tarafından gerekçe yazılarak verilir. Askının kaldırılması operasyon yöneticisi onayı ister.
- **İK-50:** Kapatma yalnızca hakediş bakiyesi sıfırken yapılabilir.
- **İK-51:** Pazaryeri, kapatma dahil tüm durum değişikliklerini webhook ile öğrenir (11.1).
- **İK-52:** Satıcı bilgilerinde IBAN ya da kimlik bilgisi değişirse satıcı yeniden onaya düşmez ama değişen IBAN onaylanana kadar İK-03 uygulanır.

### 9.3 Sepetin bölünmesi

Çekim anında her sepet kalemi için:

- Satıcı payı → alt satıcının hakedişi.
- Kalem tutarı − satıcı payı → pazaryerinin kalem payı.
- Pazaryerinin hakedişi = kalem paylarının toplamı − PSP komisyonu.

Bu bölüşümün kalem bazında saklanması zorunludur; kalem bazlı iade ve mahsup buna dayanır.

### 9.4 Hakediş hesaplama ve ödeme

**Hakediş kalemi:** Her çekim, iptal, iade, aktarım ve düzeltme, ilgili taraf için bir hakediş kalemi üretir.

| Alan | Açıklama |
|---|---|
| Taraf | İşyeri, pazaryeri ya da alt satıcı |
| Tutar | Artı (alacak) ya da eksi (borç) |
| Kaynak olay | Çekim, iptal, iade, aktarım, düzeltme |
| Vade tarihi | Çekimde: T + N iş günü. T çekim tarihidir; bankanın günsonu saatinden (İK-34) sonra yapılan çekimde ertesi gündür, çünkü işlem ertesi günün günsonuna girer. İptal, iade, aktarım ve düzeltmede: olayın günü (hemen). İptalde çekim kalemi ile iptal kalemi aynı anda `MAHSUPLAŞTI` olur, ödenebilir bakiyeye girmez (PS-5) |
| Serbest bırakma koşulu | Faz 1'de her zaman "vade". Korumalı alışveriş için ayrılmış (K31) |
| Durum | `BEKLİYOR`, `ÖDENEBİLİR`, `BLOKELİ`, `TALİMATTA`, `ÖDENDİ`, `MAHSUPLAŞTI` |

**Ödenebilir bakiye** = vadesi gelmiş artı kalemler + tüm eksi kalemler.

> Eksi kalemlerin vadesi beklenmez. Satıcıya, gelecekte bir iade borcu varken bugün fazla ödeme yapılmaz.

Toplamı sıfır olan kalemler (ör. K23 aktarımından sonra alt satıcının kalemleri) ödeme yapılmadan `MAHSUPLAŞTI` olarak kapanır.

**Ödeme günü akışı:** Her iş günü **10:00**'da (Europe/Istanbul):

| # | Adım |
|---|---|
| 1 | Vadesi gelen kalemler `ÖDENEBİLİR` olur |
| 2 | Her taraf için ödenebilir bakiye hesaplanır |
| 3 | Bakiyesi > 0, durumu aktif ve onaylı IBAN'ı olan her taraf için bir EFT talimatı oluşturulur, kalemler `TALİMATTA` olur, yevmiye kaydı atılır |
| 4 | Bakiyesi tam sıfır olan tarafın kalemleri `MAHSUPLAŞTI` olur |
| 5 | Talimatlar EFT simülatörüne gönderilir |
| 6 | Sonuç gelince kalemler `ÖDENDİ` olur ya da talimat başarısızsa kalemler `ÖDENEBİLİR`'e döner |

**Kurallar:**

- **İK-53:** İş günü Faz 1'de Pazartesi–Cuma'dır. Resmi tatiller dikkate alınmaz.
- **İK-54:** Bir taraf için günde en fazla bir talimat oluşturulur.
- **İK-55:** Askıdaki satıcının kalemleri `BLOKELİ` olur, ödemeye dahil edilmez (K26).
- **İK-56:** `IBAN_GEÇERSİZ`, `İSİM_UYUŞMAZLIĞI` ya da `HESAP_KAPALI` nedeniyle başarısız olan tarafın ödemeleri, yeni IBAN önerilip operasyon tarafından onaylanana kadar durdurulur. Teknik hatayla (`ZAMAN_AŞIMI`) başarısız olanlar ertesi ödeme gününde tekrar denenir.
- **İK-57:** Talimat oluştururken bakiye ile talimat tutarı arasındaki tutarlılık defterden doğrulanır; tutmazsa o taraf için talimat oluşturulmaz ve operasyona uyarı düşer.

### 9.5 Eksi bakiye ve mahsup (K13, K23)

| # | Durum | Davranış |
|---|---|---|
| 1 | Hakediş ödenmiş bir kaleme iade gelir | Satıcı için eksi kalem oluşur, ödenebilir bakiye eksiye düşer |
| 2 | Sonraki çekimler | Vadesi gelen artı kalemler önce eksiyi kapatır. Bakiye artıya geçene kadar ödeme yapılmaz |
| 3 | 30 gün sonunda hâlâ eksi | Eksi tutar pazaryerinin hakedişine aktarılır (8.3 aktarım kaydı). Pazaryerine webhook gönderilir |
| 4 | Pazaryerinin de bakiyesi eksi kalırsa (30 gün) | Tutar 120 Taraflardan alacaklar hesabına aktarılır, operasyon kuyruğuna düşer |

**İK-58:** Tek satıcılı işyerinde adım 3 atlanır, eksi bakiye 30 gün sonunda doğrudan operasyon alacağına aktarılır.
**İK-59:** Operasyon alacağının tahsil edildiği (ör. işyerinin havale yaptığı) bilgisinin defter kaydı operasyon yöneticisi onayıyla girilir. Bu kayıttan önce aynı tutar, EFT simülatörünün panelinden PSP hesabına gelen havale olarak girilir; böylece 100 hesabı simülatördeki gerçek bakiyeyle tutar. Gerçek tahsilat akışı kapsam dışıdır (ön analiz §5.6).

### 9.6 Ödeme talimatı (EFT) durumları

| Durum | Anlamı |
|---|---|
| `OLUŞTURULDU` | Talimat hazırlandı, yevmiye kaydı atıldı |
| `GÖNDERİLDİ` | EFT simülatörüne iletildi |
| `BAŞARILI` | Simülatör parayı gönderdi |
| `BAŞARISIZ` | Simülatör reddetti. Neden kodu saklanır: `IBAN_GEÇERSİZ`, `İSİM_UYUŞMAZLIĞI`, `HESAP_KAPALI`, `ZAMAN_AŞIMI`, `YETERSİZ_BAKİYE` |

`YETERSİZ_BAKİYE`, PSP'nin hesabında yeterli para olmadığını gösterir; sorun tarafta değil PSP'dedir. Tarafın ödemeleri durdurulmaz, talimat ertesi ödeme gününde yeniden denenir ve operasyona alarm düşer.

## 10. Para Akışı Senaryoları

Tüm senaryolarda PSP komisyonu **%2,49 + 0,25 TL**, banka komisyonu **%1,70**, N = **3 iş günü**dür. Oranlar örnektir. Bu senaryolar teknik analizde birebir otomatik test senaryosuna çevrilmelidir (ön analiz R4).

### PS-1 — Tek satıcı, yuvarlamalı komisyon

Alıcı 250,00 TL öder.

| Hesap | Hesaplama | Tutar |
|---|---|---|
| PSP komisyonu | 250 × %2,49 = 6,225 → 6,23 + 0,25 | 6,48 |
| İşyeri hakedişi | 250,00 − 6,48 | 243,52 |
| Banka komisyonu | 250 × %1,70 | 4,25 |
| Banka alacağı (net) | 250,00 − 4,25 | 245,75 |
| PSP net kazancı | 6,48 − 4,25 | 2,23 |

Yevmiye:

| Hesap | Borç | Alacak |
|---|---|---|
| 110 Banka alacakları | 245,75 | |
| 500 Banka gideri | 4,25 | |
| 200 Hakediş — İşyeri | | 243,52 |
| 400 PSP geliri | | 6,48 |
| **Toplam** | **250,00** | **250,00** |

### PS-2 — Pazaryeri ödemesi (ön analiz §4 örneği)

Alıcı 1.000,00 TL öder. Satıcı A kalemi 600 (satıcı payı 540), Satıcı B kalemi 400 (satıcı payı 360).

| Hesap | Borç | Alacak |
|---|---|---|
| 110 Banka alacakları | 983,00 | |
| 500 Banka gideri | 17,00 | |
| 200 Hakediş — Satıcı A | | 540,00 |
| 200 Hakediş — Satıcı B | | 360,00 |
| 200 Hakediş — Pazaryeri | | 74,85 |
| 400 PSP geliri | | 25,15 |
| **Toplam** | **1.000,00** | **1.000,00** |

PSP net kazancı: 25,15 − 17,00 = **8,15 TL**.

Valör günü (T+1) banka 983,00 TL yatırır: 100 borç / 110 alacak 983,00.
T+3 ödeme gününde: Satıcı A'ya 540,00, Satıcı B'ye 360,00, pazaryerine 74,85 TL talimat.

### PS-3 — Hakediş ödenmeden kısmi iade

PS-2'den sonra, hakedişler ödenmeden, Satıcı A kaleminden 300,00 TL iade edilir.

| Hesaplama | Tutar |
|---|---|
| Satıcı A'dan geri alınan: 300 × 540 / 600 | 270,00 |
| Pazaryeri kalem payından geri alınan: 300 − 270 | 30,00 |
| Pazaryerine iade edilen PSP komisyonu (yüzde kısmı): 300 × %2,49 | 7,47 |
| Pazaryerinin net düşüşü: 30,00 − 7,47 | 22,53 |
| Bankanın geri verdiği komisyon: 300 × %1,70 | 5,10 |
| Banka alacağındaki düşüş: 300,00 − 5,10 | 294,90 |

| Hesap | Borç | Alacak |
|---|---|---|
| 200 Hakediş — Satıcı A | 270,00 | |
| 200 Hakediş — Pazaryeri | 22,53 | |
| 400 PSP geliri | 7,47 | |
| 110 Banka alacakları | | 294,90 |
| 500 Banka gideri | | 5,10 |
| **Toplam** | **300,00** | **300,00** |

Sonuç bakiyeleri: Satıcı A 270,00 · Satıcı B 360,00 · Pazaryeri 52,32 · PSP geliri 17,68. Toplam 700,00 = alıcıdan net tahsil edilen tutar.

Kontrol: 700 × %2,49 = 17,43 + 0,25 = 17,68. Kalan tutar üzerinden hesaplanan komisyonla tutarlı. Bu eşitlik her tutarda kuruşu kuruşuna çıkmayabilir; geçerli kural İK-43'tür.

### PS-4 — Hakediş ödendikten sonra iade ve mahsup

PS-2'deki hakedişler T+3'te ödenmiştir. T+5'te Satıcı A kalemi tamamen (600,00 TL) iade edilir.

| Hesap | Borç | Alacak |
|---|---|---|
| 200 Hakediş — Satıcı A | 540,00 | |
| 200 Hakediş — Pazaryeri | 45,06 | |
| 400 PSP geliri | 14,94 | |
| 110 Banka alacakları | | 589,80 |
| 500 Banka gideri | | 10,20 |
| **Toplam** | **600,00** | **600,00** |

(Pazaryeri: 60,00 kalem payı − 14,94 iade edilen PSP komisyonu = 45,06.)

Sonuç: Satıcı A **−540,00**, pazaryeri **−45,06** bakiyeye düşer. O gün bankada başka işlem yoksa günsonu neti −589,80'dir: banka para yatırmaz, bu tutarı sonraki valör ödemelerinden düşer (İK-36).

T+6'da Satıcı A'nın 200,00 TL satıcı paylı yeni bir satışı olur. T+9'da bu kalemin vadesi gelir: ödenebilir bakiye 200 − 540 = −340,00. Ödeme yapılmaz.

İade tarihinden 30 gün sonra Satıcı A hâlâ −340,00 ise:

| Hesap | Borç | Alacak |
|---|---|---|
| 200 Hakediş — Pazaryeri | 340,00 | |
| 200 Hakediş — Satıcı A | | 340,00 |

Satıcı A sıfırlanır, borç pazaryerine geçer. Pazaryeri ile satıcı arasındaki alacak ilişkisi PSP'nin dışındadır.

### PS-5 — Aynı gün iptal

Tek satıcılı işyerinde 250,00 TL satış, günsonundan önce iptal edilir. PS-1'deki kaydın birebir tersi atılır. Tüm bakiyeler sıfırdır, PSP komisyon almaz, banka gideri oluşmaz. Hakediş kalemi oluşmuşsa iptal kalemiyle kapanır, ödeme talimatına girmez.

### PS-6 — Başarısız EFT

T+3'te Satıcı B'ye 360,00 TL talimat verilir, simülatör `İSİM_UYUŞMAZLIĞI` döner.

| Olay | Borç | Alacak |
|---|---|---|
| Talimat | 200 Satıcı B 360,00 | 210 Yoldaki 360,00 |
| Başarısız | 210 Yoldaki 360,00 | 200 Satıcı B 360,00 |

Satıcı B'nin ödemeleri durdurulur (İK-56), operasyon kuyruğuna düşer, pazaryerine webhook gönderilir.

### PS-7 — Fon sahipliği raporu

PS-2'nin T+1 sonrasındaki (valör alındı, hakediş ödenmedi) anında PSP'nin banka hesabındaki 983,00 TL'nin sahipliği:

| Sahibi | Tutar |
|---|---|
| Satıcı A | 540,00 |
| Satıcı B | 360,00 |
| Pazaryeri | 74,85 |
| PSP (gelir 25,15 − gider 17,00) | 8,15 |
| **Toplam** | **983,00** |

**İK-60:** Fon sahipliği raporunda varlıklar toplamı (100 + 110 + 120) her zaman yükümlülükler (200 + 210 + 290) ile PSP'nin net kazancının (400 − 500) toplamına eşittir. Eşit değilse sistem alarm üretir.

## 11. Webhook Bildirimleri (Faz 1a, olaylar 1b'de genişler)

### 11.1 Olaylar

| Olay | Alıcı | Faz |
|---|---|---|
| `payment.succeeded` | İşyeri | 1a |
| `session.failed` (oturum `BAŞARISIZ` oldu, ödeme oluşmadı) | İşyeri | 1a |
| `payment.captured` | İşyeri | 1a |
| `payment.voided` | İşyeri | 1a |
| `payment.expired` (ön provizyon 6 günde çekilmedi) | İşyeri | 1a |
| `session.expired` (oturum 30 dakikada tamamlanmadı) | İşyeri | 1a |
| `refund.succeeded` / `refund.failed` | İşyeri | 1a |
| `submerchant.approved` / `rejected` / `suspended` / `reactivated` / `closed` | Pazaryeri | 1b |
| `payout.paid` / `payout.failed` | İşyeri, pazaryeri | 1b |
| `balance.transferred` (K23 aktarımı) | Pazaryeri | 1b |

### 11.2 Kurallar (K27)

- **İK-61:** Her olayın tekil bir olay numarası vardır. Aynı olay birden fazla kez teslim edilebilir; işyeri olay numarasıyla tekrarı ayıklamalıdır.
- **İK-62:** İstek gövdesi, işyerine özel gizli anahtarla HMAC-SHA256 ile imzalanır. İmzaya gönderim zamanı da dahil edilir; işyeri 5 dakikadan eski istekleri reddetmelidir (tekrar saldırısına karşı).
- **İK-63:** İşyeri **10 saniye** içinde 2xx dönmezse teslimat başarısızdır.
- **İK-64:** İlk gönderim başarısız olursa **8 kez** tekrarlanır. Aralıklar: 1 dk, 5 dk, 30 dk, 2 sa, 6 sa, 12 sa, 24 sa, 24 sa (toplam yaklaşık 3 gün). Sekizinci tekrar da başarısız olursa olay `BAŞARISIZ` olur.
- **İK-65:** Olayların sırası garanti edilmez. Gövde, olayın oluştuğu andaki nesnenin tam durumunu ve olay zamanını taşır.
- **İK-66:** Gizli anahtar yenilenebilir. Yenilemeden sonra 24 saat boyunca istekler hem eski hem yeni anahtarla imzalanır.
- **İK-67:** Tüm teslimat denemeleri (istek, yanıt kodu, süre) işyeri panelinde görünür; başarısız olaylar elle yeniden gönderilebilir.
- **İK-68:** Webhook, işlemin sonucunu belirlemez. Teslim edilemese bile ödeme geçerlidir; işyeri sorgu API'siyle durumu her zaman öğrenebilir.

## 12. Günsonu ve Mutabakat (Faz 1c)

### 12.1 Günsonu dosyası

Bankaların gerçek dosya formatları kamuya açık değildir (ön analiz A.5). Format projede tasarlanır, tüm simülatörler aynı formatı üretir.

Dosya, her günsonu (batch) için şu bilgileri içerir:

| Alan | Açıklama |
|---|---|
| Batch numarası, günsonu tarihi | |
| Terminal / işyeri numarası | PSP'nin bankadaki terminali |
| Sipariş numarası | PSP'nin bankaya gönderdiği |
| Referans numarası (`RetrefNum`), onay kodu | Banka her işleme ayrı bir referans numarası verir |
| İşlem tipi | Satış, çekim, iade |
| Brüt tutar, banka komisyonu, net tutar | |
| Kart (maskeli) | |
| Valör tarihi | |

Dosyanın sonunda toplam satır: işlem adedi, brüt toplam, komisyon toplamı, net toplam.

### 12.2 Mutabakat seviyeleri

| Seviye | Neyi karşılaştırır | Ne zaman |
|---|---|---|
| **İşlem mutabakatı** | Günsonu dosyasındaki her satır ↔ PSP'nin işlem kaydı | Dosya gelince |
| **Nakit mutabakatı** | Valör günü bankanın yatırdığı tutar ↔ bu ödemenin kapsadığı günsonu dosyalarının net toplamı | Valör günü |
| **Defter mutabakatı** | 110 Banka alacakları bakiyesi ↔ bankanın henüz ödemediği işlemlerin net toplamı | Her gün |

**Eşleşme anahtarı:** Sipariş numarası + referans numarası. İşlem tipi anahtara girmez, eşleşen kayıtta karşılaştırılır; anahtarda olsaydı tip farkı (F5) bulunamazdı.

**Eksi günsonu neti:** Valörü gelen dosyaların net toplamı eksiyse banka para yatırmaz (İK-36). Bu tutar, sonraki valörlerden düşülene kadar nakit farkı sayılmaz.

### 12.3 Fark türleri

| Kod | Fark | Olası neden | Varsayılan çözüm |
|---|---|---|---|
| F1 | PSP'de var, dosyada yok | İşlem bir sonraki günsonuna kaldı (zamanlama) | Ertesi günün dosyasında eşleşirse **otomatik kapanır** |
| F2 | PSP'de var, dosyada 2. gün de yok | PSP işlemi başarılı sanmış, banka almamış | İnceleme |
| F3 | Dosyada var, PSP'de yok | Belirsiz kalmış işlem; PSP'de kaydı oluşmamış | İnceleme. Çoğunlukla alıcıya iade ya da ödemenin geç oluşturulması |
| F4 | Tutar farkı | | İnceleme |
| F5 | Tip/durum farkı | PSP'de iptal, bankada satış | İnceleme |
| F6 | Komisyon farkı | Banka sözleşmeden farklı oran uygulamış | İnceleme, gerekiyorsa düzeltme kaydı |
| F7 | Nakit farkı | Yatan para dosyaların net toplamından farklı ya da beklenen para hiç yatmadı | İnceleme |

### 12.4 Fark çözüm akışı (K28)

| # | Adım | Kim |
|---|---|---|
| 1 | Fark `AÇIK` olarak oluşur. F3, F4, F6 ve F7'de (F5'te fark tipine göre) tutar etkisi 290 askı hesabına alınır. F1 ve F2'de askı kaydı atılmaz, çünkü PSP'nin kaydı zaten defterdedir; F2 onaylı düzeltme kaydıyla kapanır | Sistem |
| 2 | Uzman farkı inceler, `İNCELEMEDE` yapar | Operasyon uzmanı |
| 3 | Uzman çözüm türünü seçer ve gerekçe yazar: bankaya bildirildi / PSP kaydı düzeltilecek / bilgi amaçlı kapat | Operasyon uzmanı |
| 4 | Defter kaydı gerektiren çözüm `ONAY_BEKLİYOR` olur | Sistem |
| 5 | Yönetici onaylar ya da geri gönderir. Onayla düzeltme kaydı atılır, fark `KAPANDI` olur | Operasyon yöneticisi |

**İK-69:** Açık farkı olan bir günün mutabakatı "tamamlandı" sayılmaz. Operasyon paneli her gün için mutabakat durumunu gösterir.
**İK-70:** Farkın ilgili olduğu ödemenin hakedişi, fark kapanana kadar bloke edilmez (Faz 1 kararı). Ancak F3 türü farklarda ödeme henüz yoksa hakediş oluşmaz.

> Gerçek bir PSP'de mutabakatsız işlemin hakedişinin bekletilmesi de bir seçenektir. Faz 1'de basitlik için tercih edilmedi.

### 12.5 Kasıtlı fark üretimi

Başarı kriterini (ön analiz §12) test etmek için simülatör paneli şunları yapabilir:

| # | Enjeksiyon | Beklenen fark |
|---|---|---|
| FE-1 | Bir işlemi dosyadan çıkar | F1, ertesi gün de yoksa F2 |
| FE-2 | Bir işlemi bir sonraki güne kaydır | F1, ertesi gün otomatik kapanır |
| FE-3 | PSP'nin bilmediği bir işlem ekle | F3 |
| FE-4 | Tutarı değiştir | F4 |
| FE-5 | Komisyonu değiştir | F6 |
| FE-6 | Valörde eksik para yatır | F7 |

## 13. NestPay Simülatörü (Faz 1c)

- NestPay simülatörü, Garanti simülatörüyle **aynı banka çekirdeğini** kullanır; yalnızca mesaj formatı, alan adları, imza yöntemi (SHA-512 ver3) ve yanıt kodları farklıdır (ön analiz A.4).
- Bölüm 7.4'teki senaryoların tamamı NestPay için de üretilebilmelidir.
- **İK-71:** NestPay adaptörü, ham `mdStatus` değerini 6.7'deki NestPay satırına göre ortak 3DS sonucuna çevirir. PSP'nin kabul kuralı (K37) değişmez.
- **İK-72:** Bir üye işyerinin işlemlerinin hangi bankadan geçeceği Faz 1c'de operasyon yöneticisinin işyeri bazında yaptığı sabit bir ayardır. Otomatik yönlendirme Faz 2'dir (ön analiz Y16).
- Kaynak: açık kaynak kütüphaneler [OSS]. Halkbank üzerinden edinilen deneyim yalnızca doğrulama için kullanılır; sözleşmeyle alınmış doküman ve kimlik bilgileri repoya girmez (ön analiz R6).

## 14. Ekranlar

### 14.1 Ödeme sayfası (alıcı)

- İşyeri adı, tutar, sepet özeti, kalan süre.
- Kart numarası (4'lü gruplu, marka ikonu), SKT, CVV, kart sahibi adı.
- Alan bazlı anlık doğrulama; hata mesajları bölüm 6.2 ve 6.3.
- "Ödemeyi iptal et" bağlantısı alıcıyı işyerine `İPTAL` sonucuyla döndürür.
- Mobil uyumlu, Türkçe.

### 14.2 Üye işyeri paneli

| Ekran | Faz |
|---|---|
| İşlem listesi ve detayı (denemeler, banka kodları, iadeler, webhook teslimatları) | 1a |
| İptal ve iade başlatma (iadede tek satıcıda tutar, pazaryerinde kalem seçerek) | 1a / 1b |
| Webhook ayarları, gizli anahtar yenileme, teslimat kayıtları | 1a |
| Alt satıcılar: liste, kayıt, durum | 1b |
| Hakediş: bekleyen, ödenecek, ödenen; taraf bazında bakiye | 1b |
| Ödeme talimatları ve sonuçları | 1b |

### 14.3 Operasyon paneli

| Ekran | Faz |
|---|---|
| Üye işyeri ayarları (komisyon, N) | 1b |
| Banka ve terminal ayarları (operasyon yöneticisi) | 1b |
| Üye işyerinin banka ayarı (İK-72) | 1c |
| Alt satıcı onay kuyruğu | 1b |
| İşlem arama (tüm işyerleri) | 1b |
| Belirsiz işlem kuyruğu | 1b |
| Hakediş takvimi, taraf bakiyeleri, bloke yönetimi | 1b |
| Başarısız ödeme talimatları, IBAN onayları | 1b |
| Eksi bakiyeler ve PSP alacakları | 1b |
| Defter: hesap bakiyeleri, yevmiye kayıtları, fon sahipliği raporu | 1b |
| Onay bekleyen işlemler (dört göz) | 1b |
| Günlük mutabakat durumu ve fark listesi | 1c |

### 14.4 Simülatör paneli

- Bir sonraki isteğin senaryosunu zorlama (bölüm 7.4).
- Test kartları ve limitleri.
- Günsonu tetikleme, günsonu dosyası görüntüleme.
- Fark enjeksiyonu (bölüm 12.5).
- Banka komisyon oranı ve valör günü ayarı.
- EFT simülatöründe PSP hesabına gelen havale girişi (İK-59).

## 15. Raporlar

| Rapor | İçerik | Kim | Faz |
|---|---|---|---|
| İşlem raporu | Tarih aralığında ödemeler, iadeler, durumlar | İşyeri, operasyon | 1a (işyeri), 1b (operasyon) |
| Hakediş raporu | Taraf bazında kalemler, vadeler, ödemeler | İşyeri, operasyon | 1b |
| Fon sahipliği raporu | Belirli bir anda paranın kime ait olduğu (PS-7) | Operasyon | 1b |
| Komisyon gelir raporu | PSP brüt geliri, banka gideri, net | Operasyon | 1b |
| Mutabakat raporu | Gün bazında eşleşen, açık ve kapanan farklar | Operasyon | 1c |

## 16. İş Düzeyinde Fonksiyonel Olmayan Gereksinimler

| # | Gereksinim |
|---|---|
| FOG-1 | Tüm tutarlar kuruş cinsinden tam sayıdır, ondalıklı sayı tipi kullanılmaz |
| FOG-2 | Tüm tarih ve saat iş kuralları Europe/Istanbul saat dilimine göre çalışır, kayıtlar UTC saklanabilir |
| FOG-3 | Para hareketi doğuran tüm API istekleri idempotency anahtarı ister |
| FOG-4 | Kullanıcıların yaptığı her değişiklik (kim, ne zaman, eski değer, yeni değer) denetim izine yazılır |
| FOG-5 | Kart numarası, CVV, 3DS şifresi ve API gizli anahtarları hiçbir log ya da hata mesajında yer almaz |
| FOG-6 | Kişisel veriler (TCKN, IBAN, alıcı e-postası) panellerde rol gerektirmeden maskeli gösterilir |
| FOG-7 | Kayıtlar silinmez. Saklama süresi gerçek bir kuruluşta mevzuattan gelir (6493, VUK); Faz 1'de silme özelliği yoktur |
| FOG-8 | Simülatörler PSP'den ayrı çalışır ve PSP'ye yalnızca gerçek bir bankanın sunduğu yollarla (HTTP istek, form POST, dosya) bağlanır |

## 17. Kabul Kriterleri

### 17.1 Faz 1a

| # | Kriter |
|---|---|
| KK-1a-1 | Tek satıcılı işyeri oturum açar, alıcı Garanti simülatöründe 3DS'yi geçer, ödeme `ÇEKİLDİ` olur, `payment.succeeded` teslim edilir |
| KK-1a-2 | SS-02 … SS-07, SS-10 ve SS-14 senaryolarının her biri doğru alıcı mesajını ve doğru oturum durumunu üretir |
| KK-1a-3 | SS-08 ödemeyi sorgu ile başarılıya, SS-09 başarısıza çevirir; hiçbirinde çift çekim olmaz |
| KK-1a-4 | SS-11'de ödeme reddedilir ve güvenlik kaydı oluşur |
| KK-1a-5 | Günsonu öncesi iptal başarılı, günsonu sonrası iptal reddedilir |
| KK-1a-6 | Günsonundan önce kısmi iade yapılır, tam iade reddedilir; günsonundan sonra ikisi de yapılır. İade toplamı tutarı aşamaz, aynı idempotency anahtarıyla ikinci iade oluşmaz; SS-12'de iade `BAŞARISIZ` olur ve bakiye değişmez, SS-13'te iade sorguyla `BAŞARILI` olur |
| KK-1a-7 | Ön provizyon, kısmi çekim ve 6 günlük otomatik iptal çalışır |
| KK-1a-8 | Webhook alıcısı 500 dönerse tekrar takvimine uyulur, panelden elle tekrar gönderilebilir |
| KK-1a-9 | Hiçbir log, veritabanı kaydı ya da webhook gövdesinde açık kart numarası ya da CVV bulunmaz |
| KK-1a-10 | Bankaya hiç bağlanılamadığında (A7) deneme hakkı düşmez, oturum yeniden `AÇIK` olur ve alıcı yeniden deneyebilir |

### 17.2 Faz 1b

| # | Kriter |
|---|---|
| KK-1b-1 | PS-1 … PS-7 senaryolarının tamamı otomatik testlerde kuruşu kuruşuna doğrulanır; art arda kısmi iadelerde geri verilen toplam İK-43 ve İK-44'e uyar |
| KK-1b-2 | Her yevmiye kaydında borç = alacak; İK-60 dengesi her test sonunda sağlanır |
| KK-1b-3 | Onaylanmamış ya da askıdaki satıcıyla oturum açılamaz |
| KK-1b-4 | Hakedişler T+3 iş gününde, hafta sonu atlanarak ödenir; günsonu saatinden sonra yapılan çekimde T ertesi gündür |
| KK-1b-5 | Eksi bakiye mahsup edilir, 30 gün sonunda pazaryerine aktarılır |
| KK-1b-6 | Başarısız EFT'de para tarafın bakiyesine döner, isim uyuşmazlığında ödemeler durur |
| KK-1b-7 | Dört göz gerektiren bir işlemi hazırlayan kullanıcı onaylayamaz |

### 17.3 Faz 1c

| # | Kriter |
|---|---|
| KK-1c-1 | Fark enjeksiyonu yapılmamış bir günde mutabakat farksız tamamlanır; günsonu neti eksi olan gün ve tutarın düşüldüğü gün de buna dahildir |
| KK-1c-2 | FE-1 … FE-6 enjeksiyonlarının her biri doğru fark türünü üretir; FE-2 ertesi gün otomatik kapanır |
| KK-1c-3 | Düzeltme kaydı yalnızca yönetici onayıyla deftere yansır |
| KK-1c-4 | Aynı ödeme senaryoları NestPay simülatörüyle de başarıyla çalışır |

## 18. İzlenebilirlik

| Yetenek (ön analiz §6) | Bölüm | Kurallar |
|---|---|---|
| Y1 Üye işyeri yönetimi | 5.1, 14.2 | İK-02, İK-03 |
| Y2 Ödeme sayfası | 5.2, 5.3, 6.1, 14.1 | İK-04 … İK-16 |
| Y3 Kart işlem yaşam döngüsü | 6.3 … 6.6, 7.1, 7.2 | İK-17 … İK-31 |
| Y4 3D Secure | 6.1, 6.2, 6.7 | İK-14 … İK-16, İK-73 … İK-76, K37 |
| Y5 Banka simülatörleri | 7.3, 7.4, 13 | İK-32 … İK-36, İK-71, İK-72 |
| Y6 Webhook | 11 | İK-61 … İK-68 |
| Y7 Defter | 8, 10 | İK-37 … İK-44, İK-60 |
| Y8 Komisyon | 5.1, 8.4 | İK-02, İK-41 … İK-44 |
| Y9 Pazaryeri, alt satıcı, KYC | 9.1 … 9.3 | İK-45 … İK-52 |
| Y10 Hakediş | 9.4 … 9.6 | İK-53 … İK-59 |
| Y11 Operasyon paneli | 4.1, 14.3 | İK-01 |
| Y12 Mutabakat | 12 | İK-69, İK-70 |

## 19. Teknik Analize Devredilen Konular

> Aşağıdaki konuların tamamı Teknik Analiz v0.2'de karara bağlandı (K42–K70), v0.3'te SQL Server, PSP.CORE ve PSP.POSWS kararlarıyla güncellendi (K71–K80). Konu → karar eşlemesi teknik analizin 1. bölümündedir.

1. Defterin veri modeli: yevmiye tabloları mı, olay kaynaklı (event sourcing) yapı mı? Bakiye nasıl hızlı okunacak?
2. Mevcut kodun yeni kapsamla eşleştirilmesi: durum modeli, kartın doğrudan API'den alınması (ön analiz R5).
3. Simülatörler ayrı servis mi, aynı çözümde ayrı proje mi? Ortak banka çekirdeği ve altyapı kabuklarının yapısı.
4. Zamanlanmış işler (günsonu, ödeme günü, provizyon süre dolumu, webhook tekrarı, eksi bakiye aktarımı) için altyapı.
5. Webhook teslimatının işlemle tutarlı yazılması (outbox).
6. Belirsiz işlemlerin sorgu döngüsü ve çift çekimin teknik olarak engellenmesi (kilitleme, tekil sipariş numarası).
7. Keycloak rol tasarımı (bölüm 4.1) ve dört göz kuralının uygulanması.
8. Garanti 3D dönüş imzası algoritmasındaki çelişkinin (ön analiz A.7) simülatörde nasıl ele alınacağı.
9. Simülatör test kartlarının numaraları ve senaryo eşlemesi.
10. Günsonu dosya formatının ayrıntısı (CSV / sabit uzunluk) ve PSP'ye iletim yolu (SFTP benzeri klasör, HTTP).
11. EFT simülatörünün arayüzü (tekil API / toplu dosya).

## 20. Doğrulanması Gereken Varsayımlar

| # | Varsayım | Nerede kullanıldı |
|---|---|---|
| D1 | Bankalar iade edilen tutarın komisyonunu PSP'ye oransal olarak geri verir | K24, İK-44, PS-3, PS-4 |
| D2 | Banka yanıt kodları (05, 51, 54, 57, 14, 91, 96) Garanti'de aynı anlamdadır | 6.3, 7.4 |
| D3 | 180 günlük iade süresi kart şeması kurallarıyla uyumludur | İK-31 |
| D4 | Bankalar net tutarı T+1 valörle yatırır | K22, İK-36 |
| D5 | Garanti'de ön provizyon blokesi PSP'nin 6 günlük süresinden uzun kalır. Kısmen doğrulandı: resmi genel kavramlar sayfasına göre bloke 7–9 gün, ön provizyon kapama sayfasına göre 15 gün kalır; 6 gün ikisinin de altındadır | K35 |
| D6 | NestPay'de `mdStatus` 2–4 yarım doğrulama, 0 ve 5–9 başarısızlık ya da hata anlamındadır | 6.7, İK-71 |
| D7 | Troy kartlarında 3DS desteklenir. Garanti'nin genel kavramlar sayfası 3DS'i yalnızca Mastercard, Visa ve Amex için tanımlıyor; aynı portalın test kartı listesinde ise 3D destekli Troy kartlar var | K37, 6.7 |
| D8 | Günsonu neti eksi olduğunda banka para yatırmaz, tutarı sonraki valör ödemelerinden düşer | İK-36, 12.2 |

## 21. Değişiklik Geçmişi

| Versiyon | Tarih | Değişiklik |
|---|---|---|
| 0.1 | 17.12.2026 | İlk taslak. Faz 1'in tamamı, 13 açık soru için önerilen kararlar (K21–K33), ek kararlar (K34–K41) |
| 0.2 | 17.12.2026 | K21–K41 gözden geçirildi, tamamı önerildiği gibi onaylandı |
| 0.3 | 17.12.2026 | K37 altyapıdan bağımsız hale getirildi: yeni bölüm 6.7 (ortak 3DS sonucu, ham değer eşlemesi, İK-73 … İK-76). Değişenler: §2 sözlük, §3 K37, §6.1 adım 8, §7.4 SS-06/07 ve yeni SS-14, §13 İK-71, §18, §20 D6 |
| 0.4 | 17.12.2026 | Teknik Analiz v0.2'nin geri bildirimleri (G1–G10) işlendi. Değişenler: §3 K22 (N en az 1) ve K35 (ön provizyon 6 gün), §5.1 N aralığı, §5.2 sipariş numarası tekilliği ve alıcı bilgisi, §5.3 İK-12 (terk edilen deneme, toplam 10 deneme), §6.2 A4, §6.5 İK-21, §8.3 üç yeni kayıt, §9.4 `MAHSUPLAŞTI` durumu ve ödeme günü adım 4, §9.6 `YETERSİZ_BAKİYE`, §11.1 `session.expired`, §17 KK-1a-7, §19 not, §20 D5 ve yeni D7 |
| 0.5 | 25.12.2026 | G11 işlendi: `payment.failed` olayının adı `session.failed` oldu. Teknik analiz, resmi banka sayfaları ve araştırma notuyla karşılaştırılıp tutarsızlıklar düzeltildi; onaylanmış kararların içeriği değişmedi. Değişenler: §1, §2 hakediş kalemi, §3 K35 ve K36'nın dayanağı, §5.3 durum geçişleri, §6.2 A2 ve A4, §6.3, §6.6, §6.7 dört altyapı satırı, §7.2, §7.3, §8.2, §8.4 İK-44, §9.4 kaynak ve vade, İK-56, §12.4 adım 1, §14.3, §15, §17 KK-1a-6, §18, §19 not, §20 D4 ve D5. Onay bekleyen öneriler (G12–G19) teknik analizin 19.1 bölümündedir |
| 0.6 | 26.12.2026 | Teknik analizin G12–G19 önerileri kabul edilip işlendi. G12: kısmi iade günsonundan önce de yapılabilir, tam tutar için iptal kullanılır. G13: iadede komisyon ve satıcı payı toplam iade üzerinden hesaplanır. G14: günsonu saatinden sonraki çekimde T ertesi gündür. G15: webhook'ta ilk gönderim + 8 tekrar. G16: yeni akış A7 (bankaya hiç bağlanılamadı). G17: eksi günsonu neti sonraki valörlerden düşülür. G18: eşleşme anahtarı sipariş no + referans no, nakit mutabakatı dosyaların net toplamıyla. G19: küçük netleştirmeler. Değişenler: §2 iade ve vade, §3 K21, K27 ve K41, §4.1, §5.1 İK-02, §5.2 İK-08, §5.3, §6.2 A5 ve A7, §6.4, §6.5 İK-22, §7.2 İK-27 ve İK-31, §7.3 sipariş sorgusu ve İK-36, §8.2, §8.4 İK-43 ve İK-44, §9.1 İK-47, §9.2 İK-51, §9.4 vade, §9.5 İK-59, §10 PS-3 ve PS-4 notları, §11.1, §11.2 İK-64, §12.1, §12.2, §12.3 F7, §13 İK-72, §14.1, §14.2, §14.3, §14.4, §17 kabul kriterleri (yeni KK-1a-10), §20 D1 ve yeni D8 |
