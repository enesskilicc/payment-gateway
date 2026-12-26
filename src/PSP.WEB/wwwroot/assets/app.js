/* EnesPay — Yönetim Paneli · küçük etkileşimler (framework yok) */
(function () {
  'use strict';

  /* ---------- Giriş: şifre göster/gizle ---------- */
  document.querySelectorAll('[data-pw-toggle]').forEach(function (btn) {
    btn.addEventListener('click', function () {
      var input = document.getElementById(btn.getAttribute('aria-controls'));
      var show = input.type === 'password';
      input.type = show ? 'text' : 'password';
      btn.setAttribute('aria-label', show ? 'Şifreyi gizle' : 'Şifreyi göster');
      btn.setAttribute('aria-pressed', String(show));
    });
  });

  /* ---------- Giriş: adımlar arası geçiş ---------- */
  function showStep(id) {
    document.querySelectorAll('.auth-step').forEach(function (step) {
      var active = step.id === id;
      step.hidden = !active;
      step.classList.remove('is-entering');
      if (active) {
        void step.offsetWidth; // animasyonu yeniden başlat
        step.classList.add('is-entering');
        var first = step.querySelector('input');
        if (first) first.focus();
      }
    });
  }

  var loginForm = document.getElementById('login-form');
  if (loginForm) {
    loginForm.addEventListener('submit', function (e) {
      e.preventDefault();
      // TODO: burada kendi /auth/login uç noktana istek at
      showStep('step-otp');
      startResendTimer();
    });
  }
  document.querySelectorAll('[data-step]').forEach(function (btn) {
    btn.addEventListener('click', function () { showStep(btn.getAttribute('data-step')); });
  });

  /* ---------- Giriş: OTP kutuları ---------- */
  var otpInputs = Array.prototype.slice.call(document.querySelectorAll('.otp input'));
  otpInputs.forEach(function (input, i) {
    input.addEventListener('input', function () {
      input.value = input.value.replace(/\D/g, '').slice(0, 1);
      if (input.value && otpInputs[i + 1]) otpInputs[i + 1].focus();
    });
    input.addEventListener('keydown', function (e) {
      if (e.key === 'Backspace' && !input.value && otpInputs[i - 1]) otpInputs[i - 1].focus();
    });
    input.addEventListener('paste', function (e) {
      var digits = (e.clipboardData.getData('text') || '').replace(/\D/g, '').slice(0, otpInputs.length);
      if (!digits) return;
      e.preventDefault();
      digits.split('').forEach(function (d, j) { otpInputs[j].value = d; });
      otpInputs[Math.min(digits.length, otpInputs.length - 1)].focus();
    });
  });

  var timer;
  function startResendTimer() {
    var btn = document.getElementById('resend');
    if (!btn) return;
    var left = 60;
    clearInterval(timer);
    btn.disabled = true;
    var tick = function () {
      btn.textContent = left > 0 ? 'Kodu tekrar gönder 0:' + String(left).padStart(2, '0') : 'Kodu tekrar gönder';
      if (left <= 0) { btn.disabled = false; clearInterval(timer); }
      left--;
    };
    tick();
    timer = setInterval(tick, 1000);
  }
  var resend = document.getElementById('resend');
  if (resend) resend.addEventListener('click', startResendTimer);

  /* ---------- İşlemler: durum filtresi ---------- */
  var filterGroup = document.querySelector('[data-filter-group]');
  if (filterGroup) {
    var rows = document.querySelectorAll('[data-status]');
    var shown = document.getElementById('shown-count');
    filterGroup.addEventListener('click', function (e) {
      var btn = e.target.closest('button[data-filter]');
      if (!btn) return;
      filterGroup.querySelectorAll('button').forEach(function (b) { b.setAttribute('aria-pressed', String(b === btn)); });
      var f = btn.getAttribute('data-filter');
      var n = 0;
      rows.forEach(function (row) {
        var match = f === 'all' || row.getAttribute('data-status') === f;
        row.hidden = !match;
        if (match) {
          n++;
          row.style.animation = 'none';
          void row.offsetWidth;
          row.style.animation = 'kIn .35s cubic-bezier(.2,.75,.25,1) both';
        }
      });
      if (shown) shown.textContent = n;
    });
  }

  /* ---------- İşlem detayı: iade paneli ---------- */
  var refundPanel = document.getElementById('refund-panel');
  document.querySelectorAll('[data-refund-toggle]').forEach(function (btn) {
    btn.addEventListener('click', function () {
      var open = refundPanel.hidden;
      refundPanel.hidden = !open;
      document.querySelectorAll('[aria-controls="refund-panel"]').forEach(function (b) { b.setAttribute('aria-expanded', String(open)); });
      if (open) refundPanel.querySelector('input').focus();
    });
  });

  /* ---------- Kopyala butonu ---------- */
  document.querySelectorAll('[data-copy]').forEach(function (btn) {
    btn.addEventListener('click', function () {
      if (navigator.clipboard) navigator.clipboard.writeText(btn.getAttribute('data-copy'));
      var old = btn.getAttribute('aria-label');
      btn.setAttribute('aria-label', 'Kopyalandı');
      btn.style.color = 'var(--success)';
      setTimeout(function () { btn.setAttribute('aria-label', old); btn.style.color = ''; }, 1200);
    });
  });
})();
