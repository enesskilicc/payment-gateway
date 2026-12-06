<#--
  EnesPay login teması: bütün login sayfalarının ortak iskeleti.
  Keycloak her sayfayı (giriş, şifremi unuttum, şifre belirleme, OTP, hata...) bu makroyla sarar;
  sayfalar içeriklerini "section" olarak gönderir: header, form, info, socialProviders.
  ASP.NET karşılığı: _Layout.cshtml + RenderBody / RenderSection.
-->
<#macro registrationLayout bodyClass="" displayInfo=false displayMessage=true displayRequiredFields=false others...>
<!DOCTYPE html>
<#-- Dil ayarı kapalıyken Keycloak metinleri İngilizce verir; lang da onunla uyumlu olsun -->
<html lang="${(locale.currentLanguageTag)!'en'}">
<head>
  <meta charset="utf-8">
  <meta name="viewport" content="width=device-width, initial-scale=1">
  <meta name="robots" content="noindex, nofollow">
  <title>${msg("loginTitle", (realm.displayName!''))}</title>
  <link rel="icon" href="${url.resourcesPath}/img/favicon.ico" sizes="any">
  <link rel="icon" href="${url.resourcesPath}/img/enespay-icon.svg" type="image/svg+xml">
  <link rel="preconnect" href="https://fonts.googleapis.com">
  <link rel="preconnect" href="https://fonts.gstatic.com" crossorigin>
  <link href="https://fonts.googleapis.com/css2?family=Plus+Jakarta+Sans:wght@400;500;600;700&display=swap" rel="stylesheet">
  <#-- theme.properties içindeki "styles=" satırındaki CSS dosyaları (Adım 4) -->
  <#if properties.styles?has_content>
    <#list properties.styles?split(' ') as style>
      <link href="${url.resourcesPath}/${style}" rel="stylesheet">
    </#list>
  </#if>
  <#-- theme.properties içindeki "scripts=" satırındaki JS dosyaları (şifre göster/gizle vb.) -->
  <#if properties.scripts?has_content>
    <#list properties.scripts?split(' ') as script>
      <script src="${url.resourcesPath}/${script}" defer></script>
    </#list>
  </#if>
</head>
<body class="${bodyClass}">
  <div class="auth">
    <main class="auth-main">
      <div class="auth-top">
        <img class="brand-logo" src="${url.resourcesPath}/img/enespay-logo.svg" alt="EnesPay" width="229" height="56">

        <#-- Dil seçici: realm'da birden fazla dil açıksa görünür (Adım 5) -->
        <#if realm.internationalizationEnabled && locale.supported?size gt 1>
          <nav class="lang-switch" aria-label="Dil">
            <#list locale.supported as l>
              <a href="${l.url}" <#if l.languageTag == locale.currentLanguageTag>aria-current="true"</#if>>${l.languageTag?upper_case}</a>
            </#list>
          </nav>
        </#if>
      </div>

      <div class="auth-step">
        <div>
          <h1><#nested "header"></h1>

          <#-- OTP gibi ikinci adımlarda: hangi kullanıcıyla devam edildiği + "Baştan başla" -->
          <#if auth?has_content && auth.showUsername() && !auth.showResetCredentials()>
            <p class="lead attempted-user">
              <span>${auth.attemptedUsername}</span>
              <a href="${url.loginRestartFlowUrl}">${msg("restartLoginTooltip")}</a>
            </p>
          </#if>
        </div>

        <#-- Keycloak'ın mesajları: hatalı şifre, hesap kilitlendi, e-posta gönderildi... -->
        <#if displayMessage && message?has_content && (message.type != 'warning' || !isAppInitiatedAction??)>
          <#assign alertClass = { "success": "success", "warning": "warn", "error": "danger", "info": "info" }[message.type]!"info">
          <div class="alert ${alertClass}" role="<#if message.type == 'error'>alert<#else>status</#if>">
            <p>${kcSanitize(message.summary)?no_esc}</p>
          </div>
        </#if>

        <#nested "form">

        <#-- Birden fazla doğrulama yöntemi varsa (ileride MFA) "Başka bir yol dene" -->
        <#if auth?has_content && auth.showTryAnotherWayLink()>
          <form id="kc-select-try-another-way-form" action="${url.loginAction}" method="post">
            <input type="hidden" name="tryAnotherWay" value="on">
            <button type="submit" class="link-btn">${msg("doTryAnotherWay")}</button>
          </form>
        </#if>

        <#nested "socialProviders">

        <#if displayInfo>
          <div class="auth-info">
            <#nested "info">
          </div>
        </#if>
      </div>

      <p class="auth-foot">© ${.now?string('yyyy')} EnesPay · Eğitim amaçlı demo, gerçek ödeme alınmaz</p>
    </main>

    <#-- Sağdaki görsel alan: tamamen dekoratif (ekran okuyucular atlar) -->
    <aside class="auth-art" aria-hidden="true">
      <div class="blob one"></div>
      <div class="blob two"></div>
      <div class="float-stage">
        <div class="float-card a">
          <span>Bugünkü hacim</span>
          <strong class="num">₺128.450</strong>
          <svg width="100%" height="56" viewBox="0 0 260 56" preserveAspectRatio="none"><path class="draw" pathLength="1" d="M0 46 C30 44 40 30 70 32 C100 34 115 20 145 22 C175 24 190 10 220 12 C240 13 250 6 260 4" fill="none" style="stroke:var(--accent)" stroke-width="2.5" stroke-linecap="round" /></svg>
        </div>
        <div class="float-card b">
          <div class="icon-tile success"><svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M5 12l5 5 9-10" /></svg></div>
          <div><strong>Ödeme alındı</strong><small>₺1.249,90 · az önce</small></div>
        </div>
      </div>
      <div class="tagline">
        <h2>Tüm ödemelerin tek bir yerde</h2>
        <p>İşlemleri izle, iadeleri yönet, entegrasyonunu kolayca kur.</p>
      </div>
    </aside>
  </div>
</body>
</html>
</#macro>
