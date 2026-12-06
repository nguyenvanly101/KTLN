// Canh bao thoi tiet tren trang chuyen: tai khoi du bao sau khi trang hien (du bao lay tu Open-Meteo, co the cham), loi thi bo qua im lang.
(function () {
  'use strict';
  document.querySelectorAll('[data-weather]').forEach(function (box) {
    fetch(box.getAttribute('data-weather'), { credentials: 'same-origin', headers: { Accept: 'text/html' } })
      .then(function (r) { return r.ok ? r.text() : ''; })
      .catch(function () { return ''; })
      .then(function (html) {
        if (!html || !html.replace(/<[^>]*>/g, '').trim()) { box.remove(); return; }
        box.innerHTML = html;
        if (location.hash === '#thoi-tiet') box.scrollIntoView({ block: 'start' });
      });
  });
})();
