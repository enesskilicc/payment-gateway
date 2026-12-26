/* EnesPay — Test Ödemesi sayfası (framework yok)
   Formdan API'nin beklediği JSON'u kurar, WEB'deki Payment/Create adresine yollar, dönen cevabı gösterir. */
(function () {
  'use strict';

  var form = document.getElementById('payment-form');
  if (!form) return;

  var $ = function (id) { return document.getElementById(id); };
  var basket = $('basket');
  var orderInput = $('merchantOrderId');
  var lastSent = null; // { key, body, scenario, paymentId, uncertain }
  var orderPaid = false; // bu sipariş için ödeme oluştu; yenisi için "Yeni sipariş"

  /* ---------- Senaryolar ----------
     apply: geçerli isteği bilerek bozar. field: API'nin hatayı göstermesi gereken alan. */
  var SCENARIOS = [
    { id: 'valid', label: 'Geçerli ödeme', status: 201,
      info: 'Form olduğu gibi gider. Beklenen: 201 ve Pending durumunda yeni ödeme.' },
    { id: 'sum', label: 'Sepet toplamı tutmuyor', status: 400, field: 'Amount',
      info: 'amount 1 kuruş fazla gider. Beklenen: 400, Amount alanı.',
      apply: function (b) { b.amount += 1; } },
    { id: 'shipping', label: 'Fiziksel ürün, teslimat adresi yok', status: 400, field: 'ShippingAddress',
      info: 'İlk ürün fiziksel yapılır, teslimat adresi silinir. Beklenen: 400, ShippingAddress alanı.',
      apply: function (b) { if (b.basketItems[0]) b.basketItems[0].itemType = 'Physical'; b.shippingAddress = null; } },
    { id: 'card', label: 'Kart bilgisi yok', status: 400, field: 'PaymentMethod.Card',
      info: 'type Card kalır ama kart gitmez. Beklenen: 400, PaymentMethod.Card alanı.',
      apply: function (b) { b.paymentMethod.card = null; } },
    { id: 'customer', label: 'Müşteri bilgisi yok', status: 400, field: 'Customer',
      info: 'customer hiç gitmez. Beklenen: 400, Customer alanı.',
      apply: function (b) { delete b.customer; } },
    { id: 'email', label: 'Geçersiz e-posta', status: 400, field: 'Customer.Email',
      info: 'E-posta @ işareti olmadan gider. Beklenen: 400, Customer.Email alanı.',
      apply: function (b) { b.customer.email = 'elif.kaya'; } },
    { id: 'installment', label: 'Desteklenmeyen taksit (4)', status: 400, field: 'InstallmentCount',
      info: 'installmentCount 4 gider. Beklenen: 400, InstallmentCount alanı.',
      apply: function (b) { b.installmentCount = 4; } },
    { id: 'threeds', label: '3DS isteği (henüz yok)', status: 400, field: '$.authentication',
      info: 'API\'nin tanımadığı authentication alanı gider. Beklenen: 400; API bilmediği alanı sessizce yutmamalı.',
      apply: function (b) { b.authentication = { preference: 'Require3DS' }; } }
  ];

  var scenarioSelect = $('scenario');
  SCENARIOS.forEach(function (s) {
    var option = document.createElement('option');
    option.value = s.id;
    option.textContent = s.status + ' · ' + s.label;
    scenarioSelect.appendChild(option);
  });

  function currentScenario() {
    return SCENARIOS.filter(function (s) { return s.id === scenarioSelect.value; })[0];
  }

  /* ---------- Yardımcılar ---------- */
  var tl = new Intl.NumberFormat('tr-TR', { style: 'currency', currency: 'TRY' });

  function toMinor(value) {
    var n = parseFloat(value);
    return isNaN(n) ? 0 : Math.round(n * 100); // para kuruş olarak, tam sayı gider
  }

  function toInt(value) {
    var n = parseInt(value, 10);
    return isNaN(n) ? 0 : n;
  }

  function textOrNull(value) {
    var t = value.trim();
    return t === '' ? null : t;
  }

  function newKey() {
    return 'panel-' + crypto.randomUUID();
  }

  function newOrderId() {
    var d = new Date();
    var pad = function (n) { return String(n).padStart(2, '0'); };
    return 'TEST-' + d.getFullYear() + pad(d.getMonth() + 1) + pad(d.getDate()) +
      '-' + pad(d.getHours()) + pad(d.getMinutes()) + pad(d.getSeconds());
  }

  /* ---------- Sepet ---------- */
  function addItem(item) {
    var row = $('basket-row').content.firstElementChild.cloneNode(true);
    row.querySelector('[data-item-field="name"]').value = item.name;
    row.querySelector('[data-item-field="itemType"]').value = item.itemType;
    row.querySelector('[data-item-field="quantity"]').value = item.quantity;
    row.querySelector('[data-item-field="unitPrice"]').value = item.unitPrice;
    basket.appendChild(row);
  }

  function readItems() {
    return Array.prototype.map.call(basket.querySelectorAll('[data-item]'), function (row, i) {
      var get = function (name) { return row.querySelector('[data-item-field="' + name + '"]').value; };
      return {
        itemId: 'URUN-' + (i + 1),
        name: textOrNull(get('name')),
        itemType: get('itemType'),
        quantity: toInt(get('quantity')),
        unitPrice: toMinor(get('unitPrice'))
      };
    });
  }

  /* ---------- İstek gövdesi ---------- */
  function setPath(target, path, value) {
    var parts = path.split('.');
    var last = parts.pop();
    var node = parts.reduce(function (obj, key) { return obj[key] || (obj[key] = {}); }, target);
    node[last] = value;
  }

  function buildBody() {
    var items = readItems();
    var fields = {};
    form.querySelectorAll('[data-field]').forEach(function (el) {
      var value = el.getAttribute('data-type') === 'int' ? toInt(el.value) : textOrNull(el.value);
      setPath(fields, el.getAttribute('data-field'), value);
    });

    var card = form.querySelector('input[name="testCard"]:checked');
    var holder = [fields.customer.firstName, fields.customer.lastName].filter(Boolean).join(' ');

    return {
      merchantOrderId: fields.merchantOrderId,
      amount: items.reduce(function (sum, x) { return sum + x.quantity * x.unitPrice; }, 0),
      currency: 'TRY',
      description: fields.description,
      installmentCount: fields.installmentCount,
      captureMethod: fields.captureMethod,
      paymentChannel: fields.paymentChannel,
      paymentMethod: {
        type: 'Card',
        card: {
          cardHolderName: holder || 'Test Kart',
          cardNumber: card.value,
          expiryMonth: 12,
          expiryYear: 2030,
          cvv: '123'
        }
      },
      customer: fields.customer,
      billingAddress: fields.billingAddress,
      shippingAddress: $('send-shipping').checked ? Object.assign({}, fields.billingAddress) : null,
      basketItems: items
    };
  }

  function buildScenarioBody() {
    var body = buildBody();
    var scenario = currentScenario();
    if (scenario.apply) scenario.apply(body);
    return body;
  }

  function refresh() {
    var total = readItems().reduce(function (sum, x) { return sum + x.quantity * x.unitPrice; }, 0);
    $('basket-total').textContent = tl.format(total / 100);
    $('basket-total-minor').textContent = 'amount: ' + total;
    $('scenario-info').textContent = currentScenario().info;
    $('request-json').textContent = JSON.stringify(buildScenarioBody(), null, 2);
    basket.querySelectorAll('[data-remove-item]').forEach(function (btn, _, all) { btn.disabled = all.length === 1; });
  }

  /* ---------- Cevabı göster ---------- */
  function setStatus(text, kind) {
    var badge = $('result-status');
    badge.textContent = text;
    badge.className = 'badge ' + kind;
  }

  function setVerdict(text, ok) {
    var el = $('result-verdict');
    el.textContent = text;
    el.className = 'inline-result ' + (ok ? 'ok' : 'bad');
  }

  function showErrors(errors) {
    var list = $('result-errors');
    list.textContent = '';
    Object.keys(errors).forEach(function (field) {
      [].concat(errors[field]).forEach(function (message) {
        var li = document.createElement('li');
        var name = document.createElement('strong');
        name.className = 'mono';
        name.textContent = field;
        li.appendChild(name);
        li.appendChild(document.createTextNode(message));
        list.appendChild(li);
      });
    });
    list.hidden = list.children.length === 0;
  }

  function showResult(result, sent, isResend) {
    var data = result.data;
    var scenario = sent.scenario;
    var errors = (data && data.errors) || {};
    var success = result.status >= 200 && result.status < 300;

    $('result-empty').hidden = true;
    $('result-body').hidden = false;
    $('result-link').hidden = !success;
    $('result-json').textContent = JSON.stringify(data, null, 2);
    setStatus(result.status + ' · ' + result.ms + ' ms', success ? 'success' : 'danger');
    showErrors(errors);

    if (isResend && success && sent.paymentId) {
      var same = sent.paymentId === data.id;
      setVerdict(same
        ? 'Aynı ödeme numarası döndü: idempotency çalıştı, ikinci ödeme oluşmadı.'
        : 'Farklı ödeme numarası döndü: Idempotency-Key API\'ye ulaşmıyor olabilir.', same);
    } else if (result.status !== scenario.status) {
      setVerdict('Beklenen ' + scenario.status + ', gelen ' + result.status + '.' +
        (data && data.detail ? ' ' + data.detail : ''), false);
    } else if (scenario.field && !(scenario.field in errors)) {
      setVerdict('Durum kodu doğru ama hata ' + scenario.field + ' alanında beklenirdi.', false);
    } else {
      setVerdict('Beklendiği gibi: ' + scenario.status + (scenario.field ? ' · ' + scenario.field : ''), true);
    }

    // 409 ve 5xx: ödemenin oluşup oluşmadığı kesin değil, yeniden denerken aynı anahtar gitmeli
    sent.uncertain = result.status === 409 || result.status >= 500;

    if (success && !sent.paymentId) sent.paymentId = data.id;
    if (success) orderPaid = true;
  }

  function updateButtons() {
    $('send').disabled = orderPaid;
    $('send').textContent = orderPaid ? 'Bu siparişin ödemesi oluştu' : 'Ödemeyi Başlat';
    $('resend-payment').disabled = !lastSent;
    $('new-order').hidden = !orderPaid;
  }

  function startNewOrder() {
    orderPaid = false;
    lastSent = null;
    orderInput.value = newOrderId();
    $('idempotency-key').textContent = '—';
    updateButtons();
    refresh();
  }

  function showFailure(message) {
    $('result-empty').hidden = true;
    $('result-body').hidden = false;
    $('result-link').hidden = true;
    $('result-json').textContent = '';
    showErrors({});
    setStatus('Cevap yok', 'danger');
    setVerdict(message, false);
  }

  /* ---------- Gönder ---------- */
  function send(sent, isResend) {
    var started = performance.now();
    $('send').disabled = true;
    $('resend-payment').disabled = true;
    $('new-order').hidden = true;
    sent.uncertain = true;
    $('idempotency-key').textContent = sent.key;
    setStatus('Gönderiliyor…', 'neutral');

    return fetch(form.getAttribute('data-submit-url'), {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        'Idempotency-Key': sent.key,
        'RequestVerificationToken': form.querySelector('input[name="__RequestVerificationToken"]').value
      },
      body: sent.body
    }).then(function (res) {
      var ms = Math.round(performance.now() - started);
      return res.text().then(function (text) {
        var data;
        try { data = JSON.parse(text); } catch (e) { data = undefined; }
        if (data === undefined) {
          showFailure(res.status === 401
            ? 'API 401 döndü: oturumunun süresi dolmuş. Çıkış yapıp tekrar giriş yap.'
            : 'Panel ' + res.status + ' döndü ve API\'nin cevabını alamadı. API çalışıyor mu kontrol et.');
          return;
        }
        showResult({ status: res.status, data: data, ms: ms }, sent, isResend);
      });
    }).catch(function () {
      showFailure('İstek tamamlanamadı. Oturumun düşmüş olabilir, sayfayı yenileyip tekrar dene.');
    }).then(function () {
      updateButtons();
      $('result').scrollIntoView({ block: 'nearest', behavior: 'smooth' });
    });
  }

  form.addEventListener('submit', function (e) {
    e.preventDefault();
    if ($('send').disabled) return;
    refresh();
    var body = JSON.stringify(buildScenarioBody());
    // Cevabı kesin olmayan istek aynı anahtarla yeniden gider; yoksa aynı sipariş iki kez ödenebilir
    if (!(lastSent && lastSent.uncertain && lastSent.body === body)) {
      lastSent = { key: newKey(), body: body, scenario: currentScenario(), paymentId: null, uncertain: false };
    }
    send(lastSent, false);
  });

  $('resend-payment').addEventListener('click', function () {
    if (lastSent) send(lastSent, true);
  });

  $('new-order').addEventListener('click', startNewOrder);
  scenarioSelect.addEventListener('change', function () { if (orderPaid) startNewOrder(); });

  /* ---------- Form olayları ---------- */
  $('add-item').addEventListener('click', function () {
    addItem({ name: 'Yeni ürün', itemType: 'Digital', quantity: 1, unitPrice: '100.00' });
    refresh();
  });

  basket.addEventListener('click', function (e) {
    var btn = e.target.closest('[data-remove-item]');
    if (!btn) return;
    btn.closest('[data-item]').remove();
    refresh();
  });

  form.addEventListener('input', refresh);
  form.addEventListener('change', refresh);

  $('copy-json').addEventListener('click', function () {
    var btn = this;
    if (navigator.clipboard) navigator.clipboard.writeText($('request-json').textContent);
    btn.textContent = 'Kopyalandı ✓';
    setTimeout(function () { btn.textContent = 'Kopyala'; }, 1400);
  });

  orderInput.value = newOrderId();
  addItem({ name: 'Kablosuz Kulaklık', itemType: 'Physical', quantity: 1, unitPrice: '1250.00' });
  addItem({ name: 'Uzatılmış Garanti', itemType: 'Service', quantity: 1, unitPrice: '250.00' });
  refresh();
})();
