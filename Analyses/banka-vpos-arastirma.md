# Türkiye Banka Sanal POS Altyapıları — Kamuya Açık Kaynak Araştırması

Tarih: 2026-12-17
Amaç: Eğitim amaçlı PSP simülasyonu için her altyapının API'sini taklit eden simülatörlere temel olacak bilgiler.

## Kaynak güvenilirliği etiketleri

- **[RESMİ]**: Bankanın kendi kamuya açık geliştirici sayfası veya PDF'i.
- **[OSS]**: Açık kaynak kütüphane kodundan çıkarıldı (ağırlıkla `mewebstudio/pos`, `master` dalı, Aralık 2026). Kütüphane gerçek bankalarla çalıştığı için güçlü ikincil kaynak, ama resmi belge değil.
- **[3. TARAF]**: E-ticaret platformu yardım sayfası, eklenti açıklaması vb.
- **[DOĞRULANMADI]**: Hiçbir kamuya açık kaynakta teyit edilemedi.

Genel gözlem: Yalnızca **Garanti BBVA** (dev.garantibbva.com.tr) ve **VakıfBank** (kamuya açık PDF) tam teknik dokümanı herkese açık yayınlıyor. NestPay/Asseco, Posnet, PayFor, InterVPOS, Kuveyt Türk ve Akbank'ın yeni API'sine ait resmi dokümanlar ya üye işyeri sürecinde veriliyor ya da yalnızca JS tabanlı/kapalı portallarda duruyor. Bu altyapılarda ayrıntılar açık kaynak kütüphanelerden çıkarıldı.

---

## (a) Altyapı → Banka eşleme tablosu

| Altyapı | Bankalar / kurumlar | Kaynak ve not |
|---|---|---|
| **Asseco SEE / Payten NestPay (EST, "EstV3")** | İş Bankası, Akbank (eski altyapı), Halkbank, TEB, Şekerbank, QNB Finansbank (NestPay hesabı olanlar), Ziraat (eski/bazı hesaplar), ING, Anadolubank, Alternatif Bank, Türkiye Finans, HSBC, Cardplus | [OSS] mews/pos AssecoPos: Akbank, TEB, İşbank, Şekerbank, Halkbank, Finansbank, Ziraat. [OSS] omnipay-nestpay: ek olarak Denizbank, Kuveyt Türk, Anadolubank, ING, Citibank. [OSS] CP.VPOS: Alternatif Bank, Anadolubank, ING, Türkiye Finans, "Akbank Nestpay", "Finansbank Nestpay". ING, Anadolubank, Alternatif, Türkiye Finans ve HSBC için altyapının hâlâ NestPay olduğu **doğrulanmadı**. |
| **Garanti BBVA Virtual POS (GVPS)** | Garanti BBVA | [RESMİ] dev.garantibbva.com.tr |
| **Yapı Kredi Posnet (XML, OOS/3D)** | Yapı Kredi | [OSS] mews/pos PosNet. omnipay-posnet açıklamasında VakıfBank ve Anadolubank da geçiyor; bu muhtemelen eski bir durum (VakıfBank bugün kendi VPOS 7/24 altyapısını kullanıyor). **Doğrulanmadı.** |
| **Posnet V1 (JSON)** | Albaraka Türk | [OSS] mews/pos PosNetV1 (test uç noktası epostest.albarakaturk.com.tr) |
| **VakıfBank VPOS 7/24 + GET 7/24 MPI (PayFlex MPI VPOS V4)** | VakıfBank; Ziraat Bankası (PayFlex preprod); İş Bankası | [RESMİ] VakıfBank PDF v2.4. [OSS] mews/pos PayFlex V4: Ziraat, VakıfBank, İşbank. İşbank'ın PayFlex hesabı **doğrulanmadı**. Ziraat için 3. taraf (WisecP) modül alanları ("POX Request URL", "3D Enrollment URL", "Merchant Password") PayFlex modeliyle uyuşuyor. |
| **PayFlex Common Payment V4 (ortak ödeme sayfası)** | VakıfBank, Ziraat, İşbank | [OSS] mews/pos PayFlexCPV4 |
| **Akbank yeni sanal POS API (JSON/REST)** | Akbank | [OSS] mews/pos AkbankPos, tcgunel/omnipay-akbank. [RESMİ] Akbank sayfası dokümanın sanalpos.akbank.com adresinde olduğunu söylüyor, ancak sayfa JS ile yüklendiği için içerik okunamadı. |
| **PayFor (Cordis/Provus tabanlı)** | QNB (Finansbank), Enpara, Ziraat Katılım | [OSS] mews/pos PayFor (test: vpostest.qnb.com.tr, payfortestziraatkatilim.cordisnetwork.com) |
| **InterVPOS** | Denizbank | [OSS] mews/pos InterPos (test.inter-vpos.com.tr). Bir 3. taraf Odoo modülü Denizbank için NestPay kullandığını söylüyor; Denizbank'ın hem InterVPOS hem NestPay hesabı verebiliyor olması mümkün, ama **doğrulanmadı**. |
| **Kuveyt Türk "BOA" Sanal POS (TDV2.0.0, XML + SOAP)** | Kuveyt Türk | [OSS] mews/pos KuveytPos. Bir Omnipay paketi v3'te JSON `/KTPay/Payment` uç noktasına geçildiğini belirtiyor (**doğrulanmadı**). |
| **Vakıf Katılım (BOA türevi)** | Vakıf Katılım | [OSS] mews/pos VakifKatilimPos, Kuveyt ile aynı hash sınıfını kullanıyor |
| **Tosla (eski AKÖde)** | Akbank iştiraki elektronik para kuruluşu (banka değil) | [OSS] mews/pos ToslaPos (test: prepentegrasyon.tosla.com) |
| Diğer ödeme kuruluşları (bilgi için) | iyzico, PayTR, Param, Paratika (Asseco), Moka, Sipay, QNBpay, Tami (Garanti iştiraki) vb. | Kapsam dışı ama CP.VPOS ve mews/pos destekliyor. Tami'nin herkese açık PDF dokümanı var: https://tami.com.tr/pdf/TAMI.SANAL.POS.ENTEGRASYON.DOKUMANI.V2.7.pdf |

Eksik büyük bankalar ve durumları:
- **Ziraat Bankası**: Hem NestPay hem PayFlex listelerinde geçiyor. Güncel ana altyapının PayFlex olduğu izlenimi var, ama **doğrulanmadı**.
- **Odeabank, Fibabanka, Türkiye Emlak Katılım, Ziraat Katılım (PayFor dışında)**: Kamuya açık kaynakta altyapı bilgisi bulunamadı.
- **Halkbank**: Kendi ödeme kuruluşu "HalkÖde" de var (CP.VPOS listesinde). Banka sanal POS'u NestPay.

---

## (b) Altyapı bazında ayrıntılar

Kısaltmalar: **NS** = Non-3D (NonSecure), **3D** = 3D Model (doğrulama sonrası provizyonu işyeri sunucusu ayrı istekle yapar), **3DPay** = doğrulama ile provizyonu banka tek akışta yapar ve sonucu işyerine POST eder, **3DHost** = kart bilgisi bankanın ödeme sayfasında girilir.

### 1. Asseco / Payten NestPay (EST v3)

- **Resmi doküman:** Kamuya açık resmi entegrasyon kılavuzu **bulunamadı**. Doküman bankalar aracılığıyla üye işyerine veriliyor. Ürün sayfası: https://see.asseco.com/payment/e-commerce/virtual-pos-496/
- **Uç noktalar [OSS]:** Test sunucusu `https://entegrasyon.asseco-see.com.tr`. API: `/fim/api` (XML POST). 3D form: `/fim/est3Dgate`. Canlıda her bankanın kendi alan adı var.
- **Mesaj formatı:**
  - API işlemleri (NS, 3D provizyonu, iptal, iade, sorgu) XML gövdeyle gidiyor. Kök `CC5Request`. Alanlar: `Name`, `Password`, `ClientId`, `Type`, `OrderId`, `Total`, `Currency`, `Taksit`, `Number`, `Expires`, `Cvv2Val`, `IPAddress`, `Mode=P`.
  - 3D Model provizyonunda kart yerine şu alanlar gönderiliyor: `Number = md`, `PayerTxnId = xid`, `PayerSecurityLevel = eci`, `PayerAuthenticationCode = cavv`.
  - 3D ödemeler tarayıcıdan `est3Dgate`'e HTML form POST ile başlıyor. Form alanları: `clientid`, `storetype`, `amount`, `oid`, `okUrl`, `failUrl`, `rnd`, `lang`, `currency` (ISO numerik, ör. 949), `taksit`, `TranType`, `hashAlgorithm=ver3`, `hash`. 3D/3DPay modellerinde ek olarak kart alanları: `pan`, `Ecom_Payment_Card_ExpDate_Month`, `Ecom_Payment_Card_ExpDate_Year`, `cv2`.
- **3D modelleri [OSS]:** `storetype` değerleri `3d`, `3d_pay`, `3d_pay_hosting`, `3d_host`, ayrıca `regular` (NS). Tekrarlı ödeme (`PbOrder`) de var.
- **Hash (ver3) [OSS]:**
  - `hash`, `encoding` ve `nationalidno` dışındaki tüm form alanları anahtar adına göre büyük/küçük harf duyarsız, doğal sırayla dizilir.
  - Her değerde önce `\` karakteri `\\`, sonra `|` karakteri `\|` olarak kaçışlanır.
  - Değerler `|` ile birleştirilir, sona storekey eklenir.
  - Sonuç SHA-512 ile özetlenir; ham ikili çıktı Base64 ile kodlanır.
  - Bankanın dönüş POST'unda gelen `HASH` değeri aynı yöntemle doğrulanır.
  - CP.VPOS sürüm notu: bazı NestPay bankaları 15.03.2024'te hash v3'e zorunlu geçti.
- **İşlem tipleri [OSS]:** `Auth` (satış), `PreAuth` (ön provizyon), `PostAuth` (ön provizyon kapama), `Void` (iptal), `Credit` (iade / kısmi iade). Sorgular `Extra` alanı içinde gidiyor: `ORDERSTATUS` (durum) ve `ORDERHISTORY` (sipariş geçmişi). Taksit için `Taksit` alanı kullanılıyor.
- **Yanıt yapısı [OSS]:** `ProcReturnCode` alanında `00` başarı demek; ayrıca `Response` (Approved/Declined/Error), `AuthCode`, `HostRefNum`, `TransId`, `ErrMsg` dönüyor. 3D dönüşünde `mdStatus` var:
  - `1`: tam doğrulama.
  - `2`, `3`, `4`: yarım doğrulama veya deneme.
  - Diğer değerler: başarısız.
- **Test ortamı / kart:** Test sunucusu adresi açık kaynakta geçiyor. Test kart numaraları mews/pos `examples/asseco/_payment_config.php` dosyasında var. Resmi kaynaktan **doğrulanmadı**.
- **Gün sonu:** Kamuya açık bilgi **bulunamadı**.

### 2. Garanti BBVA Virtual POS (GVPS)

- **Resmi doküman [RESMİ]:**
  - https://dev.garantibbva.com.tr/en/virtual-pos-common-payment-term (genel kavramlar, 3D form)
  - https://dev.garantibbva.com.tr/en/virtualpos-refund-refund-non-3ds (iade XML)
  - https://dev.garantibbva.com.tr/en/virtualpos-sales-dcc-3ds (3D akış, callback kontrolleri)
  - https://dev.garantibbva.com.tr/en/virtualpos-closure-pre-authorization-closure-without-3d
  - https://dev.garantibbva.com.tr/en/virtualpos-inquiry-order-inquiry
  - https://dev.garantibbva.com.tr/en/virtualpos-query-with-date-range-query
  - https://dev.garantibbva.com.tr/en/test-cards
- **Uç noktalar [RESMİ]:**
  - Test API: `https://sanalposprovtest.garantibbva.com.tr/VPServlet`
  - Test 3D: `.../servlet/gt3dengine`
  - Canlı: `https://sanalposprov.garanti.com.tr/VPServlet`
- **Mesaj formatı:**
  - API: XML. İstekte kök `GVPSRequest`, yanıtta `GVPSResponse`.
  - İstek bölümleri: `Mode` (TEST/PROD), `Version` (SHA-512 için `512`), `Terminal` (`ProvUserID`, `HashData`, `UserID`, `ID`, `MerchantID`), `Customer` (`IPAddress`, `EmailAddress`), `Card`, `Order` (`OrderID`, `GroupID`), `Transaction` (`Type`, `Amount` kuruş cinsinden, `CurrencyCode` 949, `CardholderPresentCode`, `MotoInd`, `InstallmentCnt`).
  - 3D işlem tarayıcıdan form POST ile başlıyor; alan adları küçük harf (`terminalid`, `orderid`, `txnamount`, `secure3dhash` ...).
- **3D modelleri [RESMİ]:**
  - `secure3dsecuritylevel` değerleri: `3D` (3D Model), `3D_PAY`, `3D_FULL`, `3D_HALF`, `CUSTOM_PAY`. Ortak ödeme sayfası için `OOS_PAY` ve `3D_OOS_PAY`.
  - 3D Model provizyonunda `CardholderPresentCode=13` gönderiliyor [OSS].
- **Hash [RESMİ + OSS]:**
  - Adım 1: `HashedPassword = UPPER(SHA1(provisionPassword + terminalId'nin 9 haneye sıfırla doldurulmuş hali))`. Resmi C#/Java örnekleri `"0" + terminalId` şeklinde.
  - Adım 2 (API isteği): `UPPER(SHA512(OrderID + TerminalID + CardNumber + Amount + CurrencyCode + HashedPassword))`.
  - Adım 2 (3D form): `UPPER(SHA512(terminalid + orderid + txnamount + txncurrencycode + successurl + errorurl + txntype + txninstallmentcount + storekey + HashedPassword))`.
  - Kodlama ISO-8859-9.
  - İptal ve iade işlemlerinde ayrı kullanıcı kullanılıyor: PROVRFN.
  - 3D dönüşünde `hashparams` alanında sayılan değerler sırayla birleştirilip sona storekey eklenerek hash doğrulanıyor. Resmi sayfa özeti burada SHA1'den söz ediyor, mews/pos ise SHA-512 kullanıyor. Bu çelişki **doğrulanmadı**.
- **İşlem tipleri:**
  - Resmi: `sales`, `preauth`, `postauth`, `void`, `refund` (kısmi dahil), `orderinq`, `orderhistoryinq`, `orderlistinq`, `bininq`, `dccinq`, `commercialcard`, `extendedcredit`.
  - Ek olarak taksit, puanlı satış ve tekrarlı satış destekleniyor.
- **Yanıt yapısı [RESMİ]:**
  - `Transaction/Response` altında `Source`, `Code`, `ReasonCode`, `Message`, `ErrorMsg`, `SysErrMsg`. Başarıda `Code=00`, `ReasonCode=00`, `Message=Approved`.
  - Ek alanlar: `RetrefNum`, `AuthCode`, `BatchNum`, `SequenceNum`, `ProvDate`.
  - 3D dönüşü: `mdstatus`, `procreturncode`, `response`, `errmsg`. Başarı için `procreturncode=00` kontrol edilmeli.
  - mews/pos `mdstatus` 1–4 değerlerini doğrulama başarısı sayıyor.
  - Hata kodu tablosu ayrı bir sayfada; içeriği incelenmedi.
- **Test ortamı / kart [RESMİ]:**
  - Test terminali sayfada açıkça veriliyor (TerminalID 30691297, MerchantID 7000679, storekey 12345678).
  - Test kartları kamuya açık sayfada listeleniyor: yaklaşık 30 kart; Bonus, Troy, Amex, debit ve "Simülatör" gibi sınıflar var.
- **Gün sonu:** Yanıtta `BatchNum` var. Gün sonu işleyişi incelenen sayfalarda **bulunamadı**.

### 3. Yapı Kredi Posnet (XML)

- **Resmi doküman:** Kamuya açık değil (**bulunamadı**). Yapı Kredi, entegrasyon dokümanını başvuru sürecinde veriyor. Hata kodları için 3. taraf liste: https://www.ideasoft.com.tr/yardim/ykb-sanal-pos-hata-kodlari/
- **Uç noktalar [OSS]:**
  - Test XML: `https://setmpos.ykb.com/PosnetWebService/XML`
  - Test 3D: `https://setmpos.ykb.com/3DSWebService/YKBPaymentService`
  - Canlı XML (3. taraf): `https://www.posnet.ykb.com/PosnetWebService/XML`
- **Mesaj formatı [OSS]:** `application/x-www-form-urlencoded` gövdede `xmldata=<posnetRequest>...` gönderiliyor. Ortak alanlar `mid` ve `tid`. 3D akışı:
  1. `oosRequestData` isteği; banka şifreli `data1`, `data2` ve `sign` döndürüyor.
  2. Tarayıcı bu verilerle YKB 3D sayfasına POST ediliyor.
  3. Dönüşte `MerchantPacket`, `BankPacket` ve `Sign` geliyor.
  4. `oosResolveMerchantData` isteği; yanıtta `mdStatus`, `xid`, `amount`, `currency` ve `mac` var.
  5. `oosTranData` ile provizyon (`bankData`, `merchantData`, `sign`, `wpAmount`, `mac`).
- **3D modelleri [OSS]:** NS ve 3D (OOS) var. 3DPay ve 3DHost mews/pos'ta yok, **doğrulanmadı**.
- **Hash [OSS]:**
  - `firstHash = SHA256(encKey + ";" + terminalId)`, Base64.
  - Provizyon MAC: `SHA256(xid ; amount ; currency ; merchantNo ; firstHash)`, Base64.
  - Dönüş MAC doğrulaması: `SHA256(mdStatus ; xid ; amount ; currency ; merchantNo ; firstHash)`.
  - Sipariş numarası (xid) sabit uzunlukta (20 karakter) olmalı ve sıfırla doldurulmalı [OSS, doğrulanmadı].
- **İşlem tipleri [OSS]:** `sale`, `auth` (ön provizyon), `capt` (kapama), `reverse` (iptal), `return` (iade / kısmi iade), `agreement` (durum sorgu). Taksit için `installment` alanı var. Para birimi kodları harfli: `TL`, `US`, `EU`, `GB`. Puan (WorldPuan) için `wpAmount` kullanılıyor.
- **Yanıt yapısı [OSS]:** `approved` alanında `1` başarı demek (diğer değerlerin anlamı **doğrulanmadı**). Diğer alanlar: `respCode`, `respText`, `authCode`, `hostlogkey`. 3D için mews/pos `mdStatus` 1–4 değerlerini başarı sayıyor.
- **Test kartı:** Kamuya açık resmi kaynak **bulunamadı**.

### 4. Posnet V1 JSON (Albaraka Türk)

- [OSS] Test: `https://epostest.albarakaturk.com.tr/ALBMerchantService/MerchantJSONAPI.svc`. JSON gövde kullanılıyor.
- Hash: alanlar ayraçsız birleştirilip (MerchantNo, TerminalNo, CardNo, Cvv, ExpiredDate, Amount, secret) SHA-256 alınıyor. 3D dönüşü `MacParams` listesiyle doğrulanıyor.
- Başarı kodu `ResponseCode=00`. Bazı sorgularda `0000`. 3D'de `mdStatus=1` başarı.
- Resmi doküman **bulunamadı**.

### 5. VakıfBank VPOS 7/24 / PayFlex MPI V4 (Ziraat ve İşbank PayFlex dahil)

- **Resmi doküman [RESMİ]:** VakıfBank Sanal POS Entegrasyon Dokümanı v2.4 (06.10.2023, 115 sayfa): https://vbassets.vakifbank.com.tr/ticari/pos-uye-is-yeri-hizmetleri/vakifbank-sanal-pos-entegrasyon-dokumani-2.4-versiyon.pdf. Dokümanın çoğaltılması yazılı izne bağlı; burada yalnızca özetlendi.
- **Uç noktalar [RESMİ]:**
  - Test 3D Enrollment: `https://3dsecuretest.vakifbank.com.tr/MPIAPI/MPI_Enrollment.aspx`
  - Test provizyon (POX): `https://onlineodemetest.vakifbank.com.tr:4443/VposService/v3/Vposreq.aspx`
  - Test provizyon (SOAP): `.../VposService/TransactionServices.asmx`
  - Test sorgu: `.../UIService/` (POX) ve `TransactionSearchOperations.asmx` (SOAP)
  - Test yardımcı servisler: `MerchantServices.asmx`
  - Canlı adresler: alan adındaki `test` ekinin kaldırılmış hali.
  - Ziraat PayFlex test [OSS]: `https://preprod.payflex.com.tr/Ziraatbank/...`
- **Mesaj formatı [RESMİ]:**
  - Provizyon XML'i `prmstr` adlı form parametresine konup HTTP POST ediliyor (POX). Alternatif olarak SOAP `ExecuteVposRequest` metodu kullanılabiliyor. Kök `VposRequest`.
  - Başlıca alanlar: `MerchantId`, `Password`, `TerminalNo`, `TransactionType`, `TransactionId`, `CurrencyAmount`, `CurrencyCode`, `Pan`, `Expiry`, `Cvv`, `ECI`, `CAVV`, `MpiTransactionId`, `OrderId`, `ClientIp`, `TransactionDeviceSource`, `NumberOfInstallments`.
  - Yanıt da XML.
- **3D akışı [RESMİ]:**
  1. İşyeri, MPI Enrollment adresine HTTPS POST ile kart ve tutar bilgisini gönderir (`MerchantId`, `MerchantPassword`, `VerifyEnrollmentRequestId`, `Pan`, `ExpiryDate`, `PurchaseAmount`, `Currency`, `BrandName`, `SuccessUrl`, `FailureUrl`).
  2. Gelen VERes `Status` değeri `Y` ise yanıttaki `ACSUrl`, `PaReq`, `TermUrl` ve `MD` ile tarayıcı ACS'ye form POST ediliyor.
  3. ACS sonucu işyerinin `SuccessUrl` veya `FailureUrl` adresine POST ediliyor. Gelen alanlar `Status` (Y/A/N/U/E), `Eci`, `Cavv`, `VerifyEnrollmentRequestId` vb.
  4. İşyeri `Vposreq`'e ECI/CAVV ile `Sale` gönderiyor.
  - ECI kuralları: Visa için Y=05, A=06; Mastercard ve Troy için 02. Half-secure durumunda ECI=07 (Mastercard "A" durumunda 01).
  - PayFlex Common Payment V4 (ortak ödeme sayfası) ayrı bir üründür [OSS].
- **3D modelleri:** 3D (MPI + provizyon ayrı adımlarda), half-secure, NS ve "3DS ürünü" (bölüm 7). Ortak ödeme sayfası için 3DPay ve 3DHost CP V4 üzerinden [OSS].
- **Hash / kimlik:** Klasik VPOS'ta hash yok; kimlik doğrulama `MerchantId` + `Password` (+ `TerminalNo`) ile. PayFlex CP V4'te SHA1 tabanlı hash var (`HostMerchantId`, `AmountCode`, `Amount`, `MerchantPassword`) [OSS].
- **İşlem tipleri [RESMİ]:** `Sale`, `Auth` (ön provizyon), `Capture`, `Cancel`, `Refund` (kısmi dahil), `Reversal` (teknik iptal), `VFTSale` ve `VFTSearch` (vade farklı taksit), `PointSearch` ve puan harcama, `CampaignSearch`, `CardTest`, Surcharge satış, Tarım Kart işlemleri (`TKSale`, `TKFlexSale`, `TKLimitSearch`, `TKPlanSearch`), tekrarlı tahsilat, müşteri ve kart saklama yardımcı servisleri.
- **Yanıt yapısı [RESMİ]:** `ResultCode` alanında `0000` başarı demek; diğer değerler 4 haneli hata kodları (ör. 0051 yetersiz bakiye, 0312 CVV hatalı, 1105 vb.). Ayrıca `ResultDetail`, `AuthCode`, `Rrn`, `TransactionId` dönüyor. Dokümanda uzun bir hata kodu tablosu var. mews/pos 3D başarısı için `Status=Y` kontrol ediyor.
- **İş kuralları [RESMİ]:**
  - Her işlemde farklı bir `TransactionId` kullanılmalı.
  - Aynı `OrderId` ile yalnızca bir başarılı işlem olabilir; başarısız işlemden sonra aynı `OrderId` tekrar kullanılabilir.
  - Yanıtı alınamayan işlem sorgulanmalı ve gerekirse iptal edilmeli.
- **Test kartı:** PDF'te test kart listesi görülmedi (**bulunamadı**). Test ACS olarak `testacs.bkm.com.tr` örnekte geçiyor.
- **Gün sonu / mutabakat [RESMİ]:**
  - Gün sonu otomatik yapılıyor; istenirse manuel kapatma mümkün.
  - Bölüm 11'de mutabakat sorguları var: başarılı işlem sorgulama, `Settlement` (başarılı işlem kırılımı), `Search` (kayıt detayı), `SucceededOpenBatchTransactions` (gün sonu alınmamış kayıtlar), `BatchClosedSuccessSearch`.
  - Gün sonu öncesi iptal yapılabiliyor, sonrası iade gerekiyor. Teknik iptal, gün sonu geçmediyse her zaman olumlu yanıtlanıyor.

### 6. Akbank Yeni Sanal POS API (JSON)

- **Resmi doküman:** https://sanalpos.akbank.com/#entry (Akbank sayfası bunu gösteriyor; içerik JS ile yüklendiği için okunamadı, **doğrulanmadı**). Bilgi sayfası: https://www.akbank.com/kurumsal/uye-isyeri-pos/pos-cozumleri/sanal-pos-ve-e-ticaret
- **Uç noktalar [OSS]:**
  - Test API: `https://apipre.akbank.com/api/v1/payment/virtualpos` (+ `/transaction/process`)
  - Test 3D: `https://virtualpospaymentgatewaypre.akbank.com/securepay`
  - Test 3DHost: `.../payhosting`
  - Canlıda `pre` eki yok.
- **Mesaj formatı [OSS]:** API JSON. Gövde alanları: `version`, `txnCode`, `requestDateTime`, `randomNumber` (128 karakter), `terminal` (`merchantSafeId`, `terminalSafeId`), `order`, `card`, `transaction` (`amount`, `currencyCode`, `motoInd`, `installCount`). İmza `auth-hash` HTTP başlığında gidiyor. 3D akışı form POST ile.
- **3D modelleri [OSS]:** `paymentModel` değerleri `3D`, `3D_PAY`, `3D_PAY_HOSTING`, `PAY_HOSTING`; ayrıca NS ve tekrarlı ödeme.
- **Hash [OSS]:**
  - API: JSON gövdenin HMAC-SHA512'si (anahtar secretKey), Base64 kodlu.
  - 3D form: `paymentModel`, `txnCode`, `merchantSafeId`, `terminalSafeId`, `orderId`, `lang`, `amount`, ödül tutarları, `currencyCode`, `installCount`, `okUrl`, `failUrl`, `emailAddress`, `subMerchantId`, kart alanları, `randomNumber`, `requestDateTime`, `b2bIdentityNumber` ayraçsız birleştirilip HMAC-SHA512 alınıyor, Base64 kodlanıyor.
  - Dönüş doğrulaması `hashParams` (`+` ayraçlı) listesine göre yapılıyor.
- **İşlem tipleri (`txnCode`) [OSS]:**
  - Satış: NS için `1000`, 3D için `3000`.
  - Ön provizyon: NS için `1004`, 3D için `3004`.
  - Diğerleri: kapama `1005`, iade `1002`, iptal `1003`, sipariş geçmişi `1010`, işlem geçmişi `1009`.
- **Yanıt yapısı [OSS]:** `responseCode` alanında `VPS-0000` başarı demek. 3D'de `mdStatus` da `VPS-0000` ise başarılı. Hata kodları için 3. taraf liste: https://www.ideasoft.com.tr/yardim/akbank-sanal-pos-hata-kodlari/
- **Test kartı:** **Bulunamadı.**

### 7. PayFor (QNB, Enpara, Ziraat Katılım)

- **Resmi doküman:** Kamuya açık **bulunamadı**.
- **Uç noktalar [OSS]:**
  - QNB test: `https://vpostest.qnb.com.tr/Gateway/XMLGate.aspx` (API), `/Gateway/Default.aspx` (3D), `/Gateway/3DHost.aspx` (3DHost).
  - Ziraat Katılım test: `payfortestziraatkatilim.cordisnetwork.com/Mpi/...`
- **Mesaj formatı [OSS]:** API'ye `PayforRequest` XML'i `text/xml` olarak gidiyor. Alanlar: `MbrId`, `MerchantId`, `UserCode`, `UserPass`, `TxnType`, `SecureType`, `OrderId`, `OrgOrderId`, `PurchAmount`, `Currency`, `InstallmentCount`, `Pan`, `Expiry`, `Cvv2`, `Lang`, `MOTO`. 3D akışı tarayıcıdan form POST ile; 3D Model sonrası provizyonda `RequestGuid` ve `SecureType=3DModelPayment` kullanılıyor.
- **3D modelleri [OSS]:** `SecureType` değerleri `3DModel`, `3DPay`, `3DHost`, `NonSecure`. Sorgular için `Inquiry` ve `Report`.
- **Hash [OSS]:**
  - 3D form: `MbrId + OrderId + PurchAmount + OkUrl + FailUrl + TxnType + InstallmentCount + Rnd + MerchantPass` ayraçsız birleştiriliyor; SHA1, Base64.
  - Dönüş doğrulaması: `MerchantId + MerchantPass + OrderId + AuthCode + ProcReturnCode + 3DStatus + ResponseRnd + UserCode` üzerinden hesaplanıp `ResponseHash` ile karşılaştırılıyor.
- **İşlem tipleri [OSS]:** `Auth`, `PreAuth`, `PostAuth`, `Void`, `Refund`, `OrderInquiry`, `TxnHistory`. Taksit `InstallmentCount` alanıyla gönderiliyor. QR ödeme de var.
- **Yanıt yapısı [OSS]:** `ProcReturnCode` alanında `00` başarı demek. 3D'de `3DStatus=1` başarı.
- **Test kartı:** **Bulunamadı.**

### 8. Denizbank InterVPOS

- **Resmi doküman:** Kamuya açık **bulunamadı**.
- **Uç noktalar [OSS]:** Test `https://test.inter-vpos.com.tr/mpi/Default.aspx` (API ve 3D), `/mpi/3DHost.aspx`.
- **Mesaj formatı [OSS]:** Tüm istekler `application/x-www-form-urlencoded`, yani XML değil, form alanları kullanılıyor. Alanlar: `ShopCode`, `UserCode`, `UserPass`, `TxnType`, `SecureType`, `OrderId`, `PurchAmount`, `Currency`, `InstallmentCount`, `Pan`, `Expiry`, `Cvv2`, `CardType` (0 Visa, 1 MC, 2 Amex, 3 Troy), `MOTO`, `Lang`. 3D sonrası provizyonda `MD`, `PayerTxnId`, `Eci`, `PayerAuthenticationCode` gönderiliyor. Yanıtlar `;;` ve `=` ayraçlı düz metin olarak geliyor [OSS, ayrıntı **doğrulanmadı**].
- **3D modelleri [OSS]:** `3DModel`, `3DPay`, `3DHost`, `NonSecure`.
- **Hash [OSS]:** `ShopCode + OrderId + PurchAmount + OkUrl + FailUrl + TxnType + InstallmentCount + Rnd + MerchantPass` ayraçsız birleştirilip SHA1 alınıyor, Base64 kodlanıyor. Dönüş `HASHPARAMS` listesine göre doğrulanıyor.
- **İşlem tipleri [OSS]:** `Auth`, `PreAuth`, `PostAuth`, `Void`, `Refund`, `StatusHistory`.
- **Yanıt yapısı [OSS]:** `ProcReturnCode` alanında `00` başarı demek. `mdStatus` 1–4 doğrulama başarısı sayılıyor.
- Node.js örneği (Apache-2.0): https://github.com/mobilistlabs/DenizbankSanalPos-node.js

### 9. Kuveyt Türk (BOA, TDV2.0.0) ve Vakıf Katılım

- **Resmi doküman:** Kamuya açık **bulunamadı**. Destek adresi: sanalposdestek@kuveytturk.com.tr (https://www.kuveytturk.com.tr/en/business/commercial-cards-and-pos/pos-services/virtual-pos)
- **Uç noktalar [OSS]:**
  - Test: `https://boatest.kuveytturk.com.tr/boa.virtualpos.services/Home` (`ThreeDModelPayGate`, `ThreeDModelProvisionGate`)
  - SOAP sorgu, iptal ve iade: `.../BOA.Integration.VirtualPos/VirtualPosService.svc/Basic`
  - Vakıf Katılım: `https://boa.vakifkatilim.com.tr/VirtualPOS.Gateway/Home`
- **Mesaj formatı [OSS]:** Ödeme için `KuveytTurkVPosMessage` XML'i `text/xml` olarak gidiyor. Alanlar: `APIVersion` (TDV2.0.0), `HashData`, `MerchantId`, `CustomerId`, `UserName`, `TransactionType`, `TransactionSecurity`, `InstallmentCount`, `Amount` ve `DisplayAmount` (kuruş), `CurrencyCode` (0949), `MerchantOrderId`, `OkUrl`, `FailUrl`, 3DS2 için `DeviceData` ve `CardHolderData`. İptal, iade ve sorgu işlemleri SOAP üzerinden.
- **3D modelleri [OSS]:** Kuveyt'te yalnızca 3D Model (`TransactionSecurity=3`) ve NS (`0`). Vakıf Katılım'da 3DHost (ortak ödeme sayfası) da var.
- **Hash [OSS]:**
  - `hashedPassword = Base64(SHA1(password))`.
  - `HashData = Base64(SHA1(MerchantId + MerchantOrderId + Amount + OkUrl + FailUrl + UserName + hashedPassword))`.
- **İşlem tipleri [OSS]:** `Sale`, `SaleReversal` (iptal), `DrawBack` (iade), `PartialDrawback` (kısmi iade), `GetMerchantOrderDetail` (sorgu). Ön provizyon mews/pos'ta Kuveyt için yok; Vakıf Katılım'da var.
- **Yanıt yapısı [OSS]:** `ResponseCode` alanında `00` başarı demek. 3D doğrulama sonrası gelen `AuthenticationResponse` da `ResponseCode=00` olmalı.
- **Test kartı:** **Bulunamadı.**

### 10. Tosla (Akbank iştiraki ödeme kuruluşu)

- **Resmi doküman:** Kamuya açık **bulunamadı**.
- **Uç noktalar [OSS]:** Test `https://prepentegrasyon.tosla.com/api/Payment` (+ `/ProcessCardForm` 3DPay, `/threeDSecure` 3DHost).
- **Mesaj formatı [OSS]:** JSON. Alanlar: `clientId`, `apiUser`, `rnd`, `timeSpan`, `hash`, `orderId`, `amount`, `currency`, `installmentCount`, `callbackUrl`, kart alanları.
- **3D modelleri:** NS, 3DPay, 3DHost.
- **Hash [OSS]:** `apiPass + clientId + apiUser + rnd + timeSpan` birleştirilip SHA512 alınıyor, Base64 kodlanıyor. Dönüş `HashParameters` (virgül ayraçlı) listesine göre doğrulanıyor.
- **İşlem tipleri [OSS]:** Satış 1, ön provizyon 2, kapama 3, iptal 4, iade 5. Ayrıca durum ve geçmiş sorgusu, taksit oranları sorgusu.
- **Yanıt yapısı [OSS]:** `BankResponseCode` alanında `00` başarı demek. `MdStatus=1` doğrulama başarısı.

---

## (c) Açık kaynak kütüphaneler

| Kütüphane | Dil | Lisans | Kapsam | URL |
|---|---|---|---|---|
| mewebstudio/pos (mews/pos) | PHP | MIT (composer.json; GitHub API "NOASSERTION" diyor) | En kapsamlısı: Asseco/NestPay, Garanti, Posnet, PosnetV1, PayFlex V4/CP V4, PayFor, InterPos, Kuveyt, Vakıf Katılım, Akbank, Tosla, iyzico, PayTR, Param. Test uç noktaları `config/pos_test.php` dosyasında, test kartları `examples/` altında. ~347 yıldız, Aralık 2026'da güncel. | https://github.com/mewebstudio/pos |
| mewebstudio/laravel-pos | PHP | MIT | mews/pos'un Laravel sarmalayıcısı | https://github.com/mewebstudio/laravel-pos |
| cempehlivan/CP.VPOS | C# (.NET) | MIT | 17 banka ve ~20 ödeme kuruluşu. Garanti, YKB, Kuveyt ve Vakıf Katılım için yalnızca satış ve 3D satış var. | https://github.com/cempehlivan/CP.VPOS · NuGet: https://www.nuget.org/packages/CP.VPOS |
| sefacan/3DPayment | C# (.NET Core 3.1/5) | Apache-2.0 | NestPay bankaları, Garanti, Kuveyt, YKB, VakıfBank, Denizbank, QNB | https://github.com/sefacan/3DPayment |
| c1982/GarantiVp | C# | MIT | Garanti istemcisi (2023) | https://github.com/c1982/GarantiVp |
| Voxyfy/anadolupay-node | TypeScript/Node | MIT | Garanti, NestPay, PayFor, PayFlex, PosNet, BOA, iyzico, Tosla, Moka, PayTR... | https://github.com/Voxyfy/anadolupay-node |
| Voxyfy/anadolupay | PHP (Laravel) | MIT | Yukarıdakinin PHP sürümü | https://github.com/Voxyfy/anadolupay |
| eraycetinay/node-nestpay | JavaScript | MIT | NestPay | https://github.com/eraycetinay/node-nestpay |
| yasinkuyu/omnipay-nestpay | PHP (Omnipay) | MIT | NestPay | https://github.com/yasinkuyu/omnipay-nestpay |
| yasinkuyu/omnipay-posnet | PHP (Omnipay) | MIT | Posnet | https://github.com/yasinkuyu/omnipay-posnet |
| tcgunel/omnipay-akbank | PHP (Omnipay) | doğrulanmadı | Akbank yeni JSON API | https://packagist.org/packages/tcgunel/omnipay-akbank |
| tcgunel/omnipay-kuveytturk | PHP (Omnipay) | MIT | Kuveyt Türk | https://github.com/tcgunel/omnipay-kuveytturk |
| paranoiaproject/paranoia | PHP | MIT | Genel istemci (eski, 2020) | https://github.com/paranoiaproject/paranoia |
| payconn/nestpay, payconn/vakif | PHP | belirsiz (NOASSERTION) | NestPay, VakıfBank | https://github.com/payconn |
| mehmetcantas/gopos | Go | MIT | Garanti, YKB, NestPay (2021, eski) | https://github.com/mehmetcantas/gopos |
| mobilistlabs/DenizbankSanalPos-node.js | JavaScript | Apache-2.0 | Denizbank InterVPOS | https://github.com/mobilistlabs/DenizbankSanalPos-node.js |
| Nestpay (NuGet) | .NET | doğrulanmadı | NestPay | https://www.nuget.org/packages/nestpay |

Simülatör için öneri: Alan adları, hash dizilimleri ve başarı kodları için en güvenilir referans mews/pos'un `src/Crypt/*`, `src/DataMapper/Request/*` ve `src/DataMapper/Response/*` dosyaları. Bu dosyaların birim testlerinde (`tests/`) örnek istek ve yanıt fikstürleri de bulunuyor.

---

## Gün sonu / mutabakat özeti

| Altyapı | Kamuya açık bilgi |
|---|---|
| VakıfBank VPOS 7/24 | [RESMİ] Gün sonu otomatik, manuel kapatma isteğe bağlı. Mutabakat sorguları: `Settlement`, `Search`, `SucceededOpenBatchTransactions`, `BatchClosedSuccessSearch`. Gün sonundan önce iptal, sonra iade yapılıyor. |
| Garanti | Yanıtta `BatchNum` var. Gün sonu süreci **bulunamadı**. Tarih aralıklı sorgu: `orderlistinq` (https://dev.garantibbva.com.tr/en/virtualpos-query-with-date-range-query). |
| NestPay, Posnet, PayFor, InterVPOS, Kuveyt, Akbank, Tosla | **Bulunamadı.** İptal/iade ayrımı genel sektör pratiğine göre gün sonuna bağlı (iptal = aynı gün, iade = gün sonu sonrası). Bu, VakıfBank dokümanı dışında **doğrulanmadı**. |
| Akbank | [RESMİ] Ürün sayfasında "Ertesi Gün Ödeme" ve "Blokeli Çalışma" (30 gün) ödeme modelleri geçiyor; teknik gün sonu API'si **bulunamadı**. |

---

## (d) Bulunamayan / doğrulanamayan bilgiler

1. Asseco/Payten NestPay'in resmi, kamuya açık entegrasyon kılavuzu yok. Hash ver3 kuralları ve alan listesi yalnızca açık kaynak koddan çıkarıldı.
2. Hangi bankanın bugün hâlâ NestPay kullandığı: ING, Anadolubank, Alternatif, Türkiye Finans, HSBC, Odeabank ve Fibabanka için güncel teyit yok.
3. Ziraat Bankası'nın ana altyapısı: NestPay mı PayFlex mi, yoksa ikisi birden mi? Kaynaklar çelişkili.
4. İş Bankası'nın PayFlex hesabı yalnızca mews/pos'ta geçiyor.
5. Denizbank: InterVPOS mu, NestPay mı? Bir 3. taraf modül NestPay diyor.
6. Akbank yeni API'nin resmi dokümanı (sanalpos.akbank.com) JS ile yüklendiği için içeriği okunamadı; tüm ayrıntılar açık kaynak kaynaklı.
7. Yapı Kredi Posnet, QNB PayFor, Denizbank InterVPOS, Kuveyt Türk ve Tosla için resmi doküman, test kartı ve tam hata kodu listesi kamuya açık değil.
8. Garanti 3D dönüş hash'inin algoritması: resmi sayfa özeti SHA1 diyor, mews/pos SHA-512 kullanıyor. Çelişki çözülemedi.
9. Garanti hata kodu tablosu sayfası incelenmedi.
10. VakıfBank PDF'inde test kartı listesi görülmedi.
11. Kuveyt Türk'ün JSON tabanlı yeni (`/KTPay/Payment`) API'si yalnızca bir Omnipay paketinde geçiyor.
12. Posnet'te 3DPay/3DHost desteği ve xid biçimi kuralları doğrulanmadı.
13. NestPay, Posnet, PayFor, InterVPOS, Kuveyt ve Tosla için gün sonu ve batch kapama API'leri hakkında kamuya açık bilgi yok.
14. NestPay mdStatus değerlerinin (0, 5–9) tam anlamları resmi kaynaktan doğrulanmadı.
15. tcgunel/omnipay-akbank ve Nestpay (NuGet) paketlerinin lisansı doğrulanmadı.

## Kaynaklar (başlıcaları)

- Garanti BBVA geliştirici portalı: https://dev.garantibbva.com.tr/en/virtual-pos-common-payment-term · https://dev.garantibbva.com.tr/en/virtualpos-refund-refund-non-3ds · https://dev.garantibbva.com.tr/en/virtualpos-sales-dcc-3ds · https://dev.garantibbva.com.tr/en/test-cards
- VakıfBank Sanal POS Entegrasyon Dokümanı v2.4: https://vbassets.vakifbank.com.tr/ticari/pos-uye-is-yeri-hizmetleri/vakifbank-sanal-pos-entegrasyon-dokumani-2.4-versiyon.pdf
- Akbank sanal POS sayfası: https://www.akbank.com/kurumsal/uye-isyeri-pos/pos-cozumleri/sanal-pos-ve-e-ticaret
- Kuveyt Türk sanal POS sayfası: https://www.kuveytturk.com.tr/en/business/commercial-cards-and-pos/pos-services/virtual-pos
- Asseco SEE sanal POS ürün sayfası: https://see.asseco.com/payment/e-commerce/virtual-pos-496/
- mews/pos: https://github.com/mewebstudio/pos (README, `config/pos_test.php`, `src/Crypt`, `src/DataMapper`)
- CP.VPOS: https://github.com/cempehlivan/CP.VPOS
- WisecP banka modülleri (3. taraf, kimlik alanları): https://docs.wisecp.com/en/turkish-bank-virtual-pos-modules
- Tami sanal POS PDF (Garanti iştiraki ödeme kuruluşu, karşılaştırma için): https://tami.com.tr/pdf/TAMI.SANAL.POS.ENTEGRASYON.DOKUMANI.V2.7.pdf
