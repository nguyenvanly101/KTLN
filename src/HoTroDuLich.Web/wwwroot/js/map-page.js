// Trang ban do cua website (/ban-do): tim dia diem (khap noi hoac quanh mot noi), xem mot vi tri, chi duong tung buoc.
// Ban do nen Goong (htBaseMap); chi duong mo man hinh dan duong cua navigate.js (window.htNavigate). Khong mo ban do ben ngoai.
(function () {
  'use strict';
  var root = document.getElementById('bd'); if (!root) return;
  var q = JSON.parse(root.dataset.query || '{}');
  var $ = function (s) { return root.querySelector(s); };
  var esc = function (s) { var d = document.createElement('div'); d.textContent = s == null ? '' : s; return d.innerHTML; };
  var R = 6371, rad = Math.PI / 180;
  var km = function (a, b) { var dLa = (b.lat - a.lat) * rad, dLo = (b.lng - a.lng) * rad, x = Math.pow(Math.sin(dLa / 2), 2) + Math.cos(a.lat * rad) * Math.cos(b.lat * rad) * Math.pow(Math.sin(dLo / 2), 2); return 2 * R * Math.asin(Math.sqrt(x)); };
  var fmtKm = function (v) { return v < 1 ? Math.round(v * 1000 / 10) * 10 + ' m' : (Math.round(v * 10) / 10).toLocaleString('vi-VN') + ' km'; };
  var json = function (url) { return fetch(url, { credentials: 'same-origin' }).then(function (r) { return r.ok ? r.json() : r.json().catch(function () { return {}; }).then(function (j) { throw new Error(j.message || 'Bản đồ chưa trả lời, thử lại sau.'); }); }); };

  var anchorMk = null;
  var map = null, layer = null, meMk = null, me = null, results = [], picked = null, pickMk = null;
  var form = $('.bd-search'), input = $('.bd-search input'), list = $('.bd-list'), status = $('.bd-status'), card = $('.bd-card');

  var loadLeaflet = function () {
    if (window.L) return Promise.resolve();
    return new Promise(function (ok, fail) {
      var l = document.createElement('link'); l.rel = 'stylesheet'; l.href = '/lib/leaflet/leaflet.css'; document.head.appendChild(l);
      var s = document.createElement('script'); s.src = '/lib/leaflet/leaflet.js'; s.onload = ok; s.onerror = fail; document.head.appendChild(s);
    });
  };
  // Khung tim (trai tren may tinh, duoi tren dien thoai) che mot phan ban do: chua le de ghim khong bi che.
  var wide = function () { return window.innerWidth > 700; };
  var pad = function () { var p = $('.bd-panel'); return wide() ? { paddingTopLeft: [p.offsetWidth + 40, 40], paddingBottomRight: [60, 40] } : { paddingTopLeft: [30, 80], paddingBottomRight: [30, Math.min(window.innerHeight * 0.5, 360)] }; };
  var focus = function (lat, lng, z) {
    map.setView([lat, lng], z, { animate: false });
    if (wide()) map.panBy([-($('.bd-panel').offsetWidth + 16) / 2, 0], { animate: false });
    else map.panBy([0, Math.min(window.innerHeight * 0.22, 180)], { animate: false });
  };
  var pin = function (cls, html) { return L.divIcon({ className: 'bd-pin ' + cls, html: html || '<span></span>', iconSize: [30, 38], iconAnchor: [15, 36] }); };

  var say = function (t) { status.textContent = t || ''; };
  var setUrl = function (params) {
    var u = new URL(location.href); u.search = '';
    Object.keys(params).forEach(function (k) { if (params[k] != null && params[k] !== '') u.searchParams.set(k, params[k]); });
    history.replaceState(null, '', u.pathname + u.search);
  };

  // --- Ket qua tim ---
  var paintList = function () {
    list.innerHTML = results.map(function (r, i) {
      var d = me ? '<small class="bd-dist">' + fmtKm(km(me, r)) + '</small>' : '';
      return '<li><button type="button" class="bd-row' + (picked === r ? ' is-on' : '') + '" data-i="' + i + '"><span class="bd-row-n">' + (i + 1) + '</span><span class="bd-row-t"><strong>' + esc(r.name) + '</strong><small>' + esc(r.address || '') + '</small></span>' + d + '</button></li>';
    }).join('');
    list.hidden = !results.length;
  };
  var drawResults = function () {
    layer.clearLayers();
    results.forEach(function (r, i) {
      L.marker([r.lat, r.lng], { icon: pin('is-result', '<span><b>' + (i + 1) + '</b></span>'), title: r.name }).on('click', function () { pick(r); }).addTo(layer);
    });
    if (results.length) map.fitBounds(L.latLngBounds(results.map(function (r) { return [r.lat, r.lng]; })), Object.assign({ maxZoom: 16 }, pad()));
  };
  var search = function (text, near) {
    text = (text || '').trim(); if (text.length < 2) { say('Nhập ít nhất 2 chữ.'); return; }
    picked = null; card.hidden = true; if (pickMk) { map.removeLayer(pickMk); pickMk = null; }
    say('Đang tìm…');
    var c = map.getCenter(), useView = !near && map.getZoom() >= 11;
    var nearPt = near && /^-?\d+(\.\d+)?,-?\d+(\.\d+)?$/.test(near) ? near.split(',').map(Number) : null;
    if (anchorMk) { map.removeLayer(anchorMk); anchorMk = null; }
    if (nearPt) anchorMk = L.marker(nearPt, { icon: L.divIcon({ className: 'bd-anchor', html: '<span></span>', iconSize: [18, 18], iconAnchor: [9, 9] }), title: 'Điểm đang tìm quanh', zIndexOffset: 800 }).addTo(map);
    var url = '/api/ban-do/tim?q=' + encodeURIComponent(text) + (near ? '&gan=' + encodeURIComponent(near) : useView ? '&lat=' + c.lat.toFixed(5) + '&lng=' + c.lng.toFixed(5) : '');
    setUrl({ tim: text, gan: near });
    json(url).then(function (rows) {
      results = rows || []; paintList(); drawResults();
      say(results.length ? 'Tìm thấy ' + results.length + ' nơi' + (nearPt ? ' quanh điểm đã chọn' : near ? ' quanh ' + near : useView ? ' quanh khu vực đang xem' : '') + '.' : 'Không tìm thấy nơi nào. Thử từ khóa khác hoặc kéo bản đồ tới khu vực khác.');
      if (results.length === 1) pick(results[0]);
    }).catch(function (e) { say(e.message); });
  };

  // --- Chon mot noi: the thong tin + chi duong ---
  var pick = function (r, keepView) {
    picked = r; paintList();
    if (pickMk) map.removeLayer(pickMk);
    if (results.indexOf(r) < 0) pickMk = L.marker([r.lat, r.lng], { icon: pin('is-picked'), title: r.name, zIndexOffset: 900 }).addTo(map);
    if (!keepView) focus(r.lat, r.lng, Math.max(map.getZoom(), 16));
    card.querySelector('.bd-card-name').textContent = r.name;
    card.querySelector('.bd-card-addr').textContent = r.address || '';
    card.querySelector('.bd-card-dist').textContent = me ? 'Cách bạn khoảng ' + fmtKm(km(me, r)) + ' (đường chim bay)' : '';
    card.hidden = false;
  };
  card.addEventListener('click', function (e) {
    var b = e.target.closest('button'); if (!b || !picked) return;
    if (b.hasAttribute('data-go')) { if (window.htNavigate) window.htNavigate({ lat: picked.lat, lng: picked.lng, name: picked.name }); return; }
    if (b.hasAttribute('data-share')) {
      var url = location.origin + '/ban-do?lat=' + picked.lat.toFixed(6) + '&lng=' + picked.lng.toFixed(6) + '&ten=' + encodeURIComponent(picked.name);
      var done = function () { b.textContent = 'Đã sao chép liên kết'; setTimeout(function () { b.textContent = 'Chia sẻ vị trí'; }, 2500); };
      if (navigator.share) navigator.share({ title: picked.name, url: url }).catch(function () { });
      else if (navigator.clipboard) navigator.clipboard.writeText(url).then(done, function () { prompt('Sao chép liên kết:', url); });
      else prompt('Sao chép liên kết:', url);
      return;
    }
    if (b.hasAttribute('data-close')) { card.hidden = true; picked = null; paintList(); }
  });
  list.addEventListener('click', function (e) { var b = e.target.closest('[data-i]'); if (b) pick(results[+b.dataset.i]); });
  form.addEventListener('submit', function (e) { e.preventDefault(); search(input.value, null); });

  // --- Vi tri cua toi ---
  var showMe = function (p, fly) {
    me = { lat: p.lat, lng: p.lng };
    if (!meMk) meMk = L.marker([me.lat, me.lng], { icon: L.divIcon({ className: 'dr-me', html: '<span></span>', iconSize: [22, 22], iconAnchor: [11, 11] }), zIndexOffset: 1000, title: 'Vị trí của bạn' }).addTo(map);
    else meMk.setLatLng([me.lat, me.lng]);
    if (fly) map.setView([me.lat, me.lng], Math.max(map.getZoom(), 15));
    paintList(); if (picked) pick(picked, true);
  };
  $('.bd-me').addEventListener('click', function () {
    if (!window.htAskLocation) return;
    window.htAskLocation({ why: 'Để hiện vị trí của bạn trên bản đồ và tìm những nơi gần bạn, ứng dụng cần biết bạn đang ở đâu.' }).then(function (r) {
      if (!r.ok) return;
      (r.pos ? Promise.resolve(r.pos) : window.htRoute.locate()).then(function (p) { showMe(p, true); }, function (e) { say(e.message); });
    });
  });
  // Da cho phep tu truoc: hien luon vi tri (khong hoi).
  var quietMe = function () {
    if (!navigator.permissions || !navigator.geolocation) return;
    navigator.permissions.query({ name: 'geolocation' }).then(function (s) {
      if (s.state === 'granted') navigator.geolocation.getCurrentPosition(function (p) { showMe({ lat: p.coords.latitude, lng: p.coords.longitude }, false); }, function () { }, { maximumAge: 60000, timeout: 10000 });
    }, function () { });
  };

  // --- Khoi dong theo dia chi trang ---
  loadLeaflet().then(function () {
    map = L.map($('.bd-map'), { zoomControl: false, maxBounds: window.htVnBounds, maxBoundsViscosity: 1 });
    if (window.htBaseMap) window.htBaseMap(map);
    L.control.zoom({ position: 'bottomright' }).addTo(map);
    map.setView([16.1, 106.3], 6);
    layer = L.layerGroup().addTo(map);
    if (window.ResizeObserver) new ResizeObserver(function () { map.invalidateSize({ pan: false }); }).observe($('.bd-map'));
    quietMe();
    if (q.lat != null && q.lng != null) {
      var p = { name: q.ten || 'Vị trí được chia sẻ', address: '', lat: q.lat, lng: q.lng };
      focus(p.lat, p.lng, 16); pick(p, true);
      if (q.danDuong && window.htNavigate) window.htNavigate(p);
    } else if (q.den) {
      say('Đang tìm vị trí…'); input.value = q.den;
      json('/api/ban-do/tim?q=' + encodeURIComponent(q.den)).then(function (rows) {
        var r = rows && rows[0];
        if (r) return r;
        return json('/api/ban-do/dia-chi?q=' + encodeURIComponent(q.den)).then(function (c) { return c && c.lat ? { name: q.ten || q.den, address: q.den, lat: c.lat, lng: c.lng } : null; });
      }).then(function (r) {
        if (!r) { say('Chưa tìm thấy "' + q.den + '" trên bản đồ. Thử gõ tên ngắn hơn.'); return; }
        say(''); focus(r.lat, r.lng, 16); pick(r, true);
        if (q.danDuong && window.htNavigate) window.htNavigate(r);
      }).catch(function (e) { say(e.message); });
    } else if (q.tim) {
      input.value = q.tim; search(q.tim, q.gan);
    }
  }).catch(function () { say('Chưa tải được bản đồ. Kiểm tra kết nối rồi tải lại trang.'); });
})();
