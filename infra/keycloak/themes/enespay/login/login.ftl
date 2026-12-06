<#--
  EnesPay login teması: giriş sayfası (e-posta + şifre).
  Şifreyi kontrol eden, brute force sayan, oturumu açan Keycloak'tır; burası sadece görünüm.
  Form alan adları (username, password, credentialId) Keycloak'ın beklediği adlardır, değiştirme.
-->
<#import "template.ftl" as layout>
<@layout.registrationLayout displayMessage=!messagesPerField.existsError('username','password') displayInfo=realm.password && realm.registrationAllowed && !registrationDisabled??; section>
  <#if section = "header">
    ${msg("enespayLoginTitle")}

  <#elseif section = "form">
    <p class="lead">${msg("enespayLoginLead")}</p>

    <#if realm.password>
      <form id="kc-form-login" class="auth-form" action="${url.loginAction}" method="post" data-submit-once>
        <#assign hasError = messagesPerField.existsError('username','password')>

        <#if !usernameHidden??>
          <label class="field" for="username">
            <#if !realm.loginWithEmailAllowed>${msg("username")}<#elseif !realm.registrationEmailAsUsername>${msg("usernameOrEmail")}<#else>${msg("email")}</#if>
            <input class="input" id="username" name="username" value="${(login.username!'')}"
                   type="<#if realm.registrationEmailAsUsername>email<#else>text</#if>"
                   autocomplete="username" autofocus required
                   <#if hasError>aria-invalid="true" aria-describedby="input-error"</#if>>
          </label>
        </#if>

        <div class="field" style="flex:none">
          <div class="label-row">
            <label for="password">${msg("password")}</label>
            <#if realm.resetPasswordAllowed>
              <a href="${url.loginResetCredentialsUrl}">${msg("doForgotPassword")}</a>
            </#if>
          </div>
          <div class="pw-wrap">
            <input class="input" id="password" name="password" type="password"
                   autocomplete="current-password" required <#if usernameHidden??>autofocus</#if>
                   <#if hasError>aria-invalid="true" aria-describedby="input-error"</#if>>
            <button type="button" class="pw-toggle" data-pw-toggle aria-controls="password" aria-pressed="false"
                    aria-label="${msg("showPassword")}" data-label-show="${msg("showPassword")}" data-label-hide="${msg("hidePassword")}">
              <svg aria-hidden="true" width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M2 12s3.5-7 10-7 10 7 10 7-3.5 7-10 7S2 12 2 12z" /><circle cx="12" cy="12" r="3" /></svg>
            </button>
          </div>
        </div>

        <#-- Hatalı e-posta/şifre: Keycloak hangisinin yanlış olduğunu bilerek söylemez (kullanıcı tahminini zorlaştırır) -->
        <#if hasError>
          <p class="field-error" id="input-error" role="alert">${kcSanitize(messagesPerField.getFirstError('username','password'))?no_esc}</p>
        </#if>

        <#-- "Beni hatırla" realm'da kapalı; açılırsa burada görünür -->
        <#if realm.rememberMe && !usernameHidden??>
          <label class="check"><input type="checkbox" id="rememberMe" name="rememberMe" <#if login.rememberMe??>checked</#if>> ${msg("rememberMe")}</label>
        </#if>

        <input type="hidden" id="id-hidden-input" name="credentialId" <#if auth?? && auth.selectedCredential?has_content>value="${auth.selectedCredential}"</#if>>

        <button type="submit" class="btn btn-primary btn-lg" name="login" id="kc-login">${msg("doLogIn")}</button>
      </form>
    </#if>

  <#elseif section = "info">
    <#-- Kendi kendine kayıt kapalı; açılırsa kayıt linki burada görünür -->
    <#if realm.password && realm.registrationAllowed && !registrationDisabled??>
      <p class="center">${msg("noAccount")} <a href="${url.registrationUrl}">${msg("doRegister")}</a></p>
    </#if>

  <#elseif section = "socialProviders">
    <#if realm.password && social?? && social.providers?has_content>
      <div class="divider">${msg("identity-provider-login-label")}</div>
      <#list social.providers as p>
        <a class="btn" href="${p.loginUrl}" style="height:48px">${p.displayName!}</a>
      </#list>
    </#if>
  </#if>
</@layout.registrationLayout>
