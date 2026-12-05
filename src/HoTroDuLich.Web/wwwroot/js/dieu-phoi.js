// Trung tam dieu phoi su co: ban do su co dang mo theo muc do, dem nguoc han chot; trinh sua kich ban (them/bot buoc);
// khong lien quan toi chia tien (nut chon nhom nam trong trip-split.js).
(function () {
  'use strict';
  var colors = { KhanCap: '#d92d20', Gap: '#f79009', Thuong: '#2e90fa' };
  var el = document.querySelector('[data-dp-map]');
  if (el && window.L) {
    try {
      var markers = JSON.parse(el.getAttribute('data-markers') || '[]');
      var map = L.map(el, { scrollWheelZoom: false }).setView([16.2, 107.6], 5);
      if (window.htBaseMap) window.htBaseMap(map);
      var pts = [];
      markers.forEach(function (m) {
        var c = L.circleMarker([m.lat, m.lng], { radius: m.level === 'KhanCap' ? 10 : 8, color: '#fff', weight: 2, fillColor: colors[m.level] || '#667085', fillOpacity: 0.95 }).addTo(map);
        var box = document.createElement('div');
        var a = document.createElement('a'); a.href = '/Support/Detail/' + m.id; a.textContent = m.title; box.appendChild(a);
        var s = document.createElement('small'); s.textContent = ' · ' + m.plan + ' · ' + m.stage; box.appendChild(s);
        c.bindPopup(box);
        pts.push([m.lat, m.lng]);
      });
      if (pts.length === 1) map.setView(pts[0], 11); else if (pts.length > 1) map.fitBounds(pts, { padding: [30, 30], maxZoom: 12 });
    } catch (e) { el.textContent = 'Chưa tải được bản đồ. Danh sách sự cố vẫn dùng được.'; }
  }

  var dues = document.querySelectorAll('[data-due]');
  var pad = function (n) { return (n < 10 ? '0' : '') + n; };
  var tick = function () {
    var now = Date.now();
    dues.forEach(function (d) {
      var ms = Date.parse(d.getAttribute('data-due')) - now, late = ms < 0, s = Math.floor(Math.abs(ms) / 1000);
      var h = Math.floor(s / 3600), m = Math.floor(s % 3600 / 60), sec = s % 60;
      var text = (h > 47 ? Math.floor(h / 24) + ' ngày' : (h > 0 ? h + ':' : '') + pad(m) + ':' + pad(sec));
      d.textContent = late ? 'quá ' + text : 'còn ' + text;
      d.classList.toggle('is-late', late); d.classList.toggle('is-soon', !late && ms < 15 * 60000);
    });
  };
  if (dues.length) { tick(); setInterval(tick, 1000); }

  var steps = document.querySelector('[data-dp-steps]'), tpl = document.querySelector('[data-dp-step-template]');
  var renumber = function () {
    if (!steps) return;
    steps.querySelectorAll('[data-dp-step]').forEach(function (row, i) {
      row.querySelectorAll('[data-name]').forEach(function (f) { f.name = 'Steps[' + i + '].' + f.getAttribute('data-name'); });
    });
  };
  if (steps && tpl) {
    document.querySelector('[data-dp-add]').addEventListener('click', function () {
      if (steps.querySelectorAll('[data-dp-step]').length >= 10) return;
      steps.appendChild(tpl.content.cloneNode(true)); renumber();
    });
    steps.addEventListener('click', function (e) {
      var b = e.target.closest('[data-dp-remove]');
      if (b && steps.querySelectorAll('[data-dp-step]').length > 1) { b.closest('[data-dp-step]').remove(); renumber(); }
    });
    renumber();
  }

})();
