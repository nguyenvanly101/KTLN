// Trang khan cap dung khi mat mang: dang ky service worker luu trang /khan-cap, hang doi bao su co luc mat mang (gui lai khi co song),
// xoa ban luu khi dang xuat. Nap tren moi trang cua khach du lich.
(function () {
  'use strict';
  var KEY = 'ht-khan-cap-queue', CACHE = 'ht-khan-cap';
  var read = function () { try { return JSON.parse(localStorage.getItem(KEY) || '[]'); } catch (e) { return []; } };
  var write = function (q) { if (q.length) localStorage.setItem(KEY, JSON.stringify(q)); else localStorage.removeItem(KEY); };
  var pad = function (n) { return (n < 10 ? '0' : '') + n; };
  var localStamp = function (d) { return d.getFullYear() + '-' + pad(d.getMonth() + 1) + '-' + pad(d.getDate()) + 'T' + pad(d.getHours()) + ':' + pad(d.getMinutes()); };
  var status = document.querySelector('[data-kc-status]');
  var say = function (t) { if (status) status.textContent = t; };

  if ('serviceWorker' in navigator && window.isSecureContext) {
    navigator.serviceWorker.register('/sw.js').then(function (r) {
      // Lam moi ban luu moi lan vao trang khi co mang de so dien thoai, cho o luon moi.
      if (navigator.onLine && r.active) r.active.postMessage('refresh');
    }).catch(function () { });
  }

  // Dang xuat: xoa ban luu trang khan cap va hang doi (thong tin y te, so dien thoai la du lieu rieng).
  document.querySelectorAll('form[action="/Account/Logout"]').forEach(function (f) {
    f.addEventListener('submit', function () { localStorage.removeItem(KEY); if (window.caches) caches.delete(CACHE); });
  });

  document.querySelectorAll('[data-print]').forEach(function (b) { b.addEventListener('click', function () { window.print(); }); });

  var sending = false;
  var flush = function () {
    var q = read();
    if (!q.length || sending || !navigator.onLine) return;
    sending = true;
    var item = q[0], fd = new FormData();
    Object.keys(item.fields).forEach(function (k) { fd.append(k, item.fields[k]); });
    fetch('/Support/Create', { method: 'POST', body: fd, credentials: 'same-origin' }).then(function (res) {
      sending = false;
      var created = res.ok && /\/Support\/Detail\/\d+/.test(res.url);
      var rest = read().filter(function (x) { return x.id !== item.id; });
      if (created) { write(rest); say('Đã gửi báo sự cố lúc mất mạng.'); if (rest.length) flush(); else if (document.querySelector('[data-kc-report]')) location.href = res.url; return; }
      // Bi chuyen ve trang dang nhap: giu lai, gui khi dang nhap lai. Loi du lieu: bo, bao nguoi dung.
      if (res.ok && /Login/i.test(res.url)) { say('Báo sự cố đang chờ: hãy đăng nhập lại để gửi.'); return; }
      write(rest); say('Không gửi được báo sự cố đã lưu (dữ liệu không hợp lệ). Hãy báo lại tại trang Sự cố.');
    }).catch(function () { sending = false; });
  };
  window.addEventListener('online', flush);
  flush();

  var net = document.querySelector('[data-kc-net]');
  var showNet = function () {
    if (net) net.textContent = navigator.onLine ? '' : ' · đang mất mạng';
    var n = read().length; if (n) say(n + ' báo sự cố đang chờ gửi' + (navigator.onLine ? '…' : ' khi có mạng.'));
  };
  window.addEventListener('online', showNet); window.addEventListener('offline', showNet); showNet();

  // Nhan tin nguoi than kem vi tri (SMS khong can Internet; vi tri GPS van lay duoc khi mat mang).
  document.querySelectorAll('[data-kc-sms]').forEach(function (a) {
    var base = a.getAttribute('href');
    if (!navigator.geolocation) return;
    navigator.geolocation.getCurrentPosition(function (p) {
      var body = 'Mình đang gặp sự cố. Vị trí: ' + location.origin + '/ban-do?lat=' + p.coords.latitude.toFixed(6) + '&lng=' + p.coords.longitude.toFixed(6);
      a.setAttribute('href', base + '?&body=' + encodeURIComponent(body));
    }, function () { }, { enableHighAccuracy: true, timeout: 15000, maximumAge: 120000 });
  });

  var form = document.querySelector('form[data-kc-report]');
  if (!form) return;
  form.addEventListener('submit', function (e) {
    e.preventDefault();
    if (form.dataset.sent) return;
    form.dataset.sent = '1';
    form.HappenedAt.value = localStamp(new Date());
    var queue = function () {
      var fields = {};
      new FormData(form).forEach(function (v, k) { fields[k] = v; });
      var q = read(); q.push({ id: Date.now() + '-' + Math.random().toString(36).slice(2, 7), fields: fields }); write(q);
      say(navigator.onLine ? 'Đang gửi…' : 'Đã lưu trên máy. Tự gửi khi có mạng lại; trong lúc chờ hãy gọi các số ở trên nếu cần.');
      form.reset(); delete form.dataset.sent;
      flush();
    };
    if (!navigator.geolocation) { queue(); return; }
    navigator.geolocation.getCurrentPosition(function (p) {
      form.Lat.value = p.coords.latitude.toFixed(6); form.Lng.value = p.coords.longitude.toFixed(6); queue();
    }, queue, { enableHighAccuracy: true, timeout: 6000, maximumAge: 120000 });
  });
})();
