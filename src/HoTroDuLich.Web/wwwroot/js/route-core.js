// Phan dung chung cho "Duong di trong ngay" (trang Chi tiet chuyen di va trang Hom nay):
// goi API tinh tuyen, ve ban do (moi chang mot mau, mui ten chieu di, ghim danh so), danh sach chang va goi y thu tu ngan hon.
(function () {
  'use strict';
  var COLORS = ['#2563eb', '#db2777', '#059669', '#d97706', '#7c3aed', '#0891b2', '#dc2626', '#4d7c0f'];
  var esc = function (s) { var d = document.createElement('div'); d.textContent = s == null ? '' : s; return d.innerHTML; };
  var fmtKm = function (v) { return (Math.round(v * 10) / 10).toLocaleString('vi-VN') + ' km'; };
  var fmtMin = function (m) { m = Math.round(m); if (m < 60) return m + ' phút'; var h = Math.floor(m / 60), r = m % 60; return h + ' giờ' + (r ? ' ' + r + ' phút' : ''); };
  // Chi duong tren ban do cua website (/ban-do, dan duong tu vi tri hien tai), khong mo ban do ben ngoai.
  var dirUrl = function (to) { return '/ban-do?lat=' + to.lat + '&lng=' + to.lng + '&ten=' + encodeURIComponent(to.name || '') + '&danDuong=true'; };
  var near = function (a, b) { return a && b && Math.abs(a.lat - b.lat) < 0.0003 && Math.abs(a.lng - b.lng) < 0.0003; };
  var token = function () { var i = document.querySelector('input[name="__RequestVerificationToken"]'); return i ? i.value : ''; };

  var loadLeaflet = function () {
    if (window.L) return Promise.resolve();
    return new Promise(function (ok, fail) {
      var l = document.createElement('link'); l.rel = 'stylesheet'; l.href = '/lib/leaflet/leaflet.css'; document.head.appendChild(l);
      var s = document.createElement('script'); s.src = '/lib/leaflet/leaflet.js'; s.onload = ok; s.onerror = fail; document.head.appendChild(s);
    });
  };
  var json = function (r) { return r.json().catch(function () { return {}; }).then(function (j) { if (!r.ok) throw new Error(j.message || 'Không tính được đường đi.'); return j; }); };

  // Nhan cua tung diem: A = xuat phat, "Bạn" = vi tri hien tai, B = ket thuc, 1..n = diem dung theo thu tu
  var labels = function (pts) {
    var n = 0, round = pts.length > 1 && pts[pts.length - 1].kind === 'end' && near(pts[0], pts[pts.length - 1]) && pts[0].kind === 'origin';
    return pts.map(function (p, i) {
      if (p.kind === 'origin') return round ? 'A·B' : 'A';
      if (p.kind === 'here') return 'Bạn';
      if (p.kind === 'end') return round ? null : 'B';
      n++; return String(n);
    });
  };
  var kindText = function (p) { return p.kind === 'origin' ? 'Xuất phát' : p.kind === 'here' ? 'Vị trí hiện tại' : p.kind === 'end' ? 'Kết thúc' : (p.done ? 'Đã đi' : 'Điểm dừng'); };

  function fetchRoute(plan, day, mode, opt) {
    opt = opt || {};
    var q = '/api/lapkehoach/' + plan + '/tuyen?day=' + day + '&mode=' + mode + (opt.remaining ? '&remaining=true' : '') + (opt.here ? '&lat=' + opt.here.lat + '&lng=' + opt.here.lng : '');
    return fetch(q, { credentials: 'same-origin' }).then(json);
  }

  // Xin quyen dung vi tri: hop giai thich cua ung dung truoc, roi moi de trinh duyet hoi.
  // Da cho phep thi khong hoi lai. Bi chan thi chi cach mo lai. Tra ve Promise<{ok, track, pos}>.
  // opt.track: hien o "Theo doi vi tri cua toi tren ban do" (mac dinh bat); opt.why: cau giai thich rieng.
  var state = function () {
    if (!navigator.permissions || !navigator.permissions.query) return Promise.resolve('prompt');
    return navigator.permissions.query({ name: 'geolocation' }).then(function (r) { return r.state; }, function () { return 'prompt'; });
  };
  var getPos = function () {
    return new Promise(function (ok, fail) {
      navigator.geolocation.getCurrentPosition(function (p) { ok({ lat: +p.coords.latitude.toFixed(6), lng: +p.coords.longitude.toFixed(6), acc: p.coords.accuracy || 0 }); },
        fail, { enableHighAccuracy: true, timeout: 15000, maximumAge: 60000 });
    });
  };
  var BLOCKED = '<p>Trình duyệt đang chặn vị trí cho trang này nên chưa vẽ được đường đi từ chỗ bạn.</p>' +
    '<ol class="loc-steps"><li>Bấm biểu tượng ổ khóa (hoặc ⓘ) cạnh địa chỉ trang.</li><li>Ở mục <b>Vị trí</b>, chọn <b>Cho phép</b>.</li><li>Quay lại đây và bấm <b>Thử lại</b>.</li></ol>';
  function askLocation(opt) {
    opt = opt || {};
    if (!navigator.geolocation) return dialog('<p>Thiết bị hoặc trình duyệt này không hỗ trợ định vị.</p>', null).then(function () { return { ok: false }; });
    return state().then(function (st) {
      if (st === 'granted') return { ok: true, track: !!opt.track, quiet: true };
      return new Promise(function (done) {
        var d = document.createElement('dialog'); d.className = 'loc-ask'; d.setAttribute('aria-labelledby', 'loc-ask-title');
        var paint = function (blocked, msg) {
          d.innerHTML = '<div class="loc-ask-icon" aria-hidden="true">' + (blocked ? '⊘' : '➤') + '</div>' +
            '<h2 id="loc-ask-title">' + (blocked ? 'Vị trí đang bị chặn' : 'Cho phép Hành Trình dùng vị trí của bạn?') + '</h2>' +
            (blocked ? BLOCKED : '<p>' + esc(opt.why || 'Ứng dụng cần vị trí hiện tại để vẽ đường đi từ chỗ bạn đứng và dẫn đường từng bước.') + '</p>' +
              (opt.track ? '<label class="loc-track"><input type="checkbox" checked> Hiện vị trí của tôi trên bản đồ trong suốt chuyến đi</label>' : '') +
              '<p class="loc-small">Vị trí chỉ dùng trên máy của bạn để tính đường, không lưu lại. Bạn có thể tắt bất cứ lúc nào.</p>') +
            (msg ? '<p class="loc-msg" role="alert">' + esc(msg) + '</p>' : '') +
            '<div class="loc-acts"><button type="button" class="btn btn-outline" data-no>' + (blocked ? 'Đóng' : 'Để sau') + '</button>' +
            '<button type="button" class="btn btn-dark" data-yes>' + (blocked ? 'Thử lại' : 'Cho phép') + '</button></div>';
        };
        var finish = function (r) { if (d.open) d.close(); d.remove(); done(r); };
        paint(st === 'denied');
        d.addEventListener('cancel', function (e) { e.preventDefault(); finish({ ok: false }); });
        d.addEventListener('click', function (e) {
          var b = e.target.closest('button'); if (!b) return;
          if (b.hasAttribute('data-no')) return finish({ ok: false });
          var track = !!(d.querySelector('.loc-track input') || {}).checked;
          b.disabled = true; b.textContent = 'Đang lấy vị trí…';
          getPos().then(function (p) { finish({ ok: true, track: opt.track ? track : false, pos: p }); }, function (e) {
            if (e && e.code === 1) paint(true); else paint(false, 'Chưa lấy được vị trí. Ra chỗ thoáng hoặc bật GPS rồi thử lại.');
          });
        });
        document.body.appendChild(d); d.showModal(); d.querySelector('[data-yes]').focus();
      });
    });
  }
  function dialog(html) {
    return new Promise(function (done) {
      var d = document.createElement('dialog'); d.className = 'loc-ask';
      d.innerHTML = html + '<div class="loc-acts"><button type="button" class="btn btn-dark">Đóng</button></div>';
      d.addEventListener('close', function () { d.remove(); done(); });
      d.querySelector('button').addEventListener('click', function () { d.close(); });
      document.body.appendChild(d); d.showModal();
    });
  }
  window.htAskLocation = askLocation;

  function locate() {
    return askLocation().then(function (r) {
      if (!r.ok) throw new Error('Chưa có vị trí của bạn.');
      return r.pos || getPos().catch(function () { throw new Error('Không lấy được vị trí lúc này.'); });
    }).then(function (p) { return { lat: p.lat, lng: p.lng }; });
  }

  // Tong quan: tong km/thoi gian + ghi chu
  function summary(d) {
    var h = '<p class="dr-total"><strong>' + fmtKm(d.totalKm) + '</strong><span>khoảng ' + esc(fmtMin(d.totalMinutes)) + ' di chuyển · ' + ({ bike: 'xe máy', car: 'ô tô', foot: 'đi bộ' }[d.mode] || '') + '</span></p>';
    var notes = [];
    var pts = d.points || [];
    if (d.skipped) notes.push(d.skipped + ' điểm dừng chưa có vị trí trên bản đồ nên chưa được tính.');
    if (d.anyEstimated) notes.push('Có chặng là ước tính theo đường chim bay.');
    if (d.mode === 'bike') notes.push('Xe máy: đi theo đường không vào cao tốc; thời gian là ước tính.');
    if (notes.length) h += '<p class="dr-note">' + esc(notes.join(' ')) + '</p>';
    return h;
  }

  // Danh sach diem va chang (mau chang trung voi mau tren ban do)
  function stops(d, opt) {
    opt = opt || {};
    var pts = d.points, lab = labels(pts), h = '<ol class="dr-stops">';
    pts.forEach(function (p, i) {
      if (lab[i] === null) { h += '<li class="dr-stop is-end"><span class="dr-dot">A·B</span><div><small>Kết thúc</small><b>Về ' + esc(p.name) + '</b></div></li>'; return; }
      var isNext = opt.nextId && p.activityId === opt.nextId;
      h += '<li class="dr-stop dr-' + p.kind + (p.done ? ' is-done' : '') + (isNext ? ' is-next' : '') + '"><span class="dr-dot">' + (p.done ? '✓' : esc(lab[i])) + '</span><div><small>' + kindText(p) + (p.time ? ' · ' + p.time : '') + (isNext ? ' · tiếp theo' : '') + '</small><b>' + esc(p.name) + '</b></div></li>';
      var leg = d.legs[i];
      if (leg) {
        var to = pts[i + 1], c = COLORS[i % COLORS.length];
        h += '<li class="dr-leg' + (to.done ? ' is-done' : '') + '"><span class="dr-leg-bar" data-c="' + (i % COLORS.length) + '"></span><span>' + fmtKm(leg.km) + ' · ' + fmtMin(leg.minutes) + (leg.estimated ? ' (ước tính)' : '') + '</span><a href="' + dirUrl(to) + '">Chỉ đường<span class="sr-only"> đến ' + esc(to.name) + '</span></a></li>';
      }
    });
    return h + '</ol>';
  }

  // Goi y thu tu ngan hon; bam "Doi" thi luu thu tu moi roi tai lai trang
  function suggestBox(d, plan) {
    var s = d.suggest; if (!s) return null;
    var box = document.createElement('div'); box.className = 'dr-suggest';
    box.innerHTML = '<div><strong>Đi theo thứ tự này nhanh hơn khoảng ' + esc(fmtMin(s.savedMinutes)) + (s.savedKm > 0.5 ? ' (bớt ' + esc(fmtKm(s.savedKm)) + ')' : '') + '</strong>' +
      '<ol>' + s.names.map(function (n) { return '<li>' + esc(n) + '</li>'; }).join('') + '</ol>' +
      '<small>Các khung giờ trong ngày giữ nguyên; điểm dừng được đổi chỗ vào các khung giờ đó.' + (s.estimated ? ' Khoảng cách là ước tính.' : '') + '</small></div>' +
      '<div class="dr-suggest-actions"><button type="button" class="btn btn-small btn-lime">Đổi sang thứ tự này</button><span role="status"></span></div>';
    var b = box.querySelector('button'), st = box.querySelector('[role=status]');
    b.addEventListener('click', function () {
      b.disabled = true; st.textContent = 'Đang lưu…';
      fetch('/api/lapkehoach/' + plan + '/tuyen/sap-xep', { method: 'POST', credentials: 'same-origin', headers: { 'Content-Type': 'application/json', RequestVerificationToken: token() }, body: JSON.stringify({ day: d.day, order: s.order }) })
        .then(json).then(function () { st.textContent = 'Đã đổi thứ tự. Đang tải lại…'; location.reload(); })
        .catch(function (e) { st.textContent = e.message; b.disabled = false; });
    });
    return box;
  }

  // Nut dien thoi gian di chuyen vao lich (chi khi tinh tu diem xuat phat da luu, khong tu vi tri hien tai)
  function fillBox(d, plan) {
    if (d.fromHere || !d.legs.some(function (l) { return d.points[l.to].kind === 'item'; })) return null;
    var box = document.createElement('div'); box.className = 'dr-fill';
    box.innerHTML = '<button type="button" class="btn btn-small btn-outline">Điền thời gian di chuyển vào lịch</button><span role="status"></span>';
    var b = box.querySelector('button'), st = box.querySelector('span');
    b.addEventListener('click', function () {
      b.disabled = true; st.textContent = 'Đang lưu…';
      fetch('/api/lapkehoach/' + plan + '/tuyen/ap-dung?day=' + d.day + '&mode=' + d.mode, { method: 'POST', credentials: 'same-origin', headers: { RequestVerificationToken: token() } })
        .then(json).then(function (j) { st.textContent = 'Đã điền ' + j.filled + ' điểm dừng' + (j.kept ? ', giữ nguyên ' + j.kept + ' điểm bạn đã tự nhập' : '') + '.'; })
        .catch(function (e) { st.textContent = e.message; b.disabled = false; });
    });
    return box;
  }

  // Ban do: moi chang mot mau (vien trang), mui ten chieu di o giua chang, chang da di to xam
  // opt.hideHere: khong ve ghim "Bạn" (trang dang theo doi vi tri truc tiep tu ve cham vi tri rieng).
  function drawMap(el, d, opt) {
    opt = opt || {};
    return loadLeaflet().then(function () {
      var map = L.map(el, { scrollWheelZoom: false, zoomControl: true }); if (window.htBaseMap) window.htBaseMap(map);
      var pts = d.points, lab = labels(pts), all = [];
      d.legs.forEach(function (leg, i) {
        var seg = (d.line || []).slice(leg.lineFrom, leg.lineTo);
        if (seg.length < 2) seg = [[pts[leg.from].lat, pts[leg.from].lng], [pts[leg.to].lat, pts[leg.to].lng]];
        all = all.concat(seg);
        var done = pts[leg.to].done, color = done ? '#94a3b8' : COLORS[i % COLORS.length];
        L.polyline(seg, { color: '#fff', weight: 9, opacity: .9, interactive: false }).addTo(map);
        L.polyline(seg, { color: color, weight: 5, opacity: .95, dashArray: done || leg.estimated ? '6 8' : null }).addTo(map)
          .bindTooltip(esc(pts[leg.from].name) + ' → ' + esc(pts[leg.to].name) + ': ' + fmtKm(leg.km) + ', ' + fmtMin(leg.minutes), { sticky: true });
        // mui ten o giua chang, xoay theo huong di
        var mid = Math.floor(seg.length / 2), a = seg[Math.max(0, mid - 1)], b = seg[Math.min(seg.length - 1, mid + 1)];
        if (a && b && (a[0] !== b[0] || a[1] !== b[1])) {
          var ang = Math.atan2(b[1] - a[1], b[0] - a[0]) * 180 / Math.PI; // 0 = len bac
          var m = L.marker(seg[mid], { interactive: false, keyboard: false, icon: L.divIcon({ className: 'dr-arrow', html: '<span data-c="' + (done ? 'x' : i % COLORS.length) + '">▲</span>', iconSize: [18, 18], iconAnchor: [9, 9] }) }).addTo(map);
          var sp = m.getElement() && m.getElement().firstChild; if (sp) sp.style.transform = 'rotate(' + ang + 'deg)';
        }
      });
      pts.forEach(function (p, i) {
        all.push([p.lat, p.lng]);
        if (lab[i] === null || (opt.hideHere && p.kind === 'here')) return;
        L.marker([p.lat, p.lng], { title: p.name, zIndexOffset: p.kind === 'item' ? 100 : 200, icon: L.divIcon({ className: 'dr-pin dr-pin-' + p.kind + (p.done ? ' is-done' : ''), html: '<span>' + (p.done ? '✓' : esc(lab[i])) + '</span>', iconSize: [30, 30], iconAnchor: [15, 15] }) })
          .addTo(map).bindPopup('<b>' + esc(p.name) + '</b><br><small>' + kindText(p) + (p.time ? ' · ' + p.time : '') + '</small>');
      });
      map.fitBounds(L.latLngBounds(all), { padding: [28, 28], maxZoom: 15 });
      return map;
    });
  }

  window.htRoute = { fetch: fetchRoute, locate: locate, summary: summary, stops: stops, suggestBox: suggestBox, fillBox: fillBox, drawMap: drawMap, fmtKm: fmtKm, fmtMin: fmtMin, esc: esc, dirUrl: dirUrl };
})();
