// Chia tien nhom: doi cach chia (deu / theo so tien), bao tong phan chia con lech bao nhieu so voi so tien khoan chi.
(function () {
  'use strict';
  var form = document.querySelector('[data-split-form]');
  if (!form) return;
  var even = form.querySelector('[data-split-even]'), custom = form.querySelector('[data-split-custom]');
  var amount = form.querySelector('[data-split-amount]'), left = form.querySelector('[data-split-left]');
  var shares = form.querySelectorAll('[data-split-share]');
  var fmt = function (n) { return n.toLocaleString('vi-VN') + ' ₫'; };
  var mode = function () { var r = form.querySelector('[data-split-mode]:checked'); return r ? r.value : 'Deu'; };
  var sync = function () {
    var byAmount = mode() === 'SoTien';
    even.hidden = byAmount; custom.hidden = !byAmount;
    even.querySelectorAll('input').forEach(function (i) { i.disabled = byAmount; });
    shares.forEach(function (i) { i.disabled = !byAmount; });
    if (!byAmount) return;
    var total = parseInt(amount.value, 10) || 0, sum = 0;
    shares.forEach(function (i) { sum += parseInt(i.value, 10) || 0; });
    var diff = total - sum;
    left.textContent = diff === 0 ? 'Đã chia đủ ' + fmt(total) + '.' : diff > 0 ? 'Còn ' + fmt(diff) + ' chưa chia.' : 'Chia dư ' + fmt(-diff) + '.';
  };
  form.querySelectorAll('[data-split-mode]').forEach(function (r) { r.addEventListener('change', sync); });
  amount.addEventListener('input', sync);
  shares.forEach(function (i) { i.addEventListener('input', sync); });
  form.addEventListener('submit', function (e) {
    if (mode() !== 'SoTien') return;
    var total = parseInt(amount.value, 10) || 0, sum = 0;
    shares.forEach(function (i) { sum += parseInt(i.value, 10) || 0; });
    if (sum !== total) { e.preventDefault(); sync(); left.focus && left.scrollIntoView({ block: 'center' }); }
  });
  sync();
})();

// Nhom tach (su co): chon nhanh nguoi chia theo nhom.
(function () {
  'use strict';
  document.querySelectorAll('[data-split-branch]').forEach(function (b) {
    b.addEventListener('click', function () {
      var ids = (b.getAttribute('data-split-branch') || '').split(',');
      b.closest('fieldset').querySelectorAll('input[name="Participants"]').forEach(function (c) { c.checked = ids.indexOf(c.value) >= 0; c.dispatchEvent(new Event('change', { bubbles: true })); });
    });
  });
})();
