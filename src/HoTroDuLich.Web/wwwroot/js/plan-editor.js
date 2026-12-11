(function () {
  'use strict';
  var root = document.getElementById('pe'); if (!root) return;
  var $ = function (id) { return document.getElementById(id); };
  var esc = function (s) { var d = document.createElement('div'); d.textContent = s == null ? '' : s; return d.innerHTML; };
  var ic = function (n) { return '<svg class="icon" aria-hidden="true"><use href="/images/icons.svg?v=3#' + n + '"></use></svg>'; };
  var GROUP_IC = { Stay: 'bed', Eat: 'food', Place: 'l-mountain', Move: 'car', Experience: 'leaf', Info: 'help', Local: 'users', Health: 'l-heart-pulse', Utility: 'wallet', Other: 'grid' };
  var money = function (n) { return (Math.round(n || 0)).toLocaleString('vi-VN') + ' ₫'; };
  var token = function () { var i = root.querySelector('input[name="__RequestVerificationToken"]'); return i ? i.value : ''; };
  var isOwner = root.dataset.owner === '1', today = root.dataset.today;
  var st = JSON.parse(root.dataset.draft); st.items = (st.items || []).map(function (i, n) { i.k = 'k' + n; return i; });
  var noteMap = {}; (st.notes || []).forEach(function (n) { noteMap[n.day] = n.text; }); st.notes = noteMap;
  st.dests = (st.destination || '').split(' · ').map(function (x) { return x.trim(); }).filter(Boolean).map(function (n) { return { name: n, areaId: null }; });
  var seq = st.items.length, cur = 1, dirty = false, mode = 'add', swapKey = null, picked = null, pickTimer = null, pickGroup = '', pickKind = '', pickPage = 1, pickTotal = 0;
  var SLOTS = [['Sáng', '08:00'], ['Trưa', '12:00'], ['Chiều', '15:00'], ['Tối', '19:00']];
  var GROUPS = { Stay: 'Lưu trú', Eat: 'Ăn uống', Place: 'Tham quan', Move: 'Di chuyển', Experience: 'Trải nghiệm', Info: 'Thông tin', Local: 'Dịch vụ địa phương', Health: 'Y tế và an toàn', Utility: 'Tiện ích và mua sắm', Other: 'Khác' };
  // ---------- thoi luong, gio mo cua, don da dat
  st.bookings = st.bookings || []; st.hours = st.hours || {};
  var st0 = st.start || '';
  var hm = function (t) { return t ? (+t.slice(0, 2)) * 60 + (+t.slice(3, 5)) : null; };
  var clock = function (m) { m = ((m % 1440) + 1440) % 1440; return ('0' + Math.floor(m / 60)).slice(-2) + ':' + ('0' + (m % 60)).slice(-2); };
  var DURS = [['', 'Chưa rõ'], [30, '30 phút'], [60, '1 giờ'], [90, '1 giờ 30'], [120, '2 giờ'], [180, '3 giờ'], [240, '4 giờ'], [300, '5 giờ'], [480, 'Cả ngày (8 giờ)']];
  var DEF_DUR = { Eat: 60, Place: 120, Experience: 120, Local: 60, Utility: 60, Health: 60 };
  var durOptions = function (sel, v) { var h = '', found = v == null; DURS.forEach(function (d) { if (d[0] === v) found = true; h += '<option value="' + d[0] + '">' + d[1] + '</option>'; }); if (!found) h += '<option value="' + v + '">' + v + ' phút</option>'; sel.innerHTML = h; sel.value = v == null ? '' : String(v); };
  var readDur = function (sel) { return sel.value === '' ? null : +sel.value; };
  var normHours = function (h) { if (!h) return null; var o = { days: h.days || h.openDays || null, open: (h.open || '').slice(0, 5) || null, close: (h.close || '').slice(0, 5) || null }; return o.days || o.open ? o : null; };
  var hoursOf = function (i) { return i.hours || normHours((i.serviceId && st.hours['s' + i.serviceId]) || (i.placeId && st.hours['p' + i.placeId]) || null); };
  var DAYN = ['', 'Thứ Hai', 'Thứ Ba', 'Thứ Tư', 'Thứ Năm', 'Thứ Sáu', 'Thứ Bảy', 'Chủ nhật'];
  // Cung quy tac voi may chu (PlanRules.HoursProblem): ngay dong cua, ngoai gio mo, dong cua truoc khi xong.
  var hoursProblem = function (i) {
    var h = hoursOf(i), s0 = $('pe-start').value; if (!h || !s0) return null;
    var wd = (new Date(shift(s0, i.day - 1) + 'T00:00:00').getDay() + 6) % 7 + 1;
    if (h.days && h.days.indexOf(String(wd)) < 0) return 'đóng cửa vào ' + DAYN[wd];
    if (!i.time || !h.open || !h.close || h.open === h.close) return null;
    var t = hm(i.time), o = hm(h.open), c = hm(h.close);
    if (o < c) { if (t < o || t >= c) return 'chỉ mở ' + h.open + '–' + h.close; if (i.duration && t + i.duration > c) return 'đóng cửa lúc ' + h.close + ', trước khi kết thúc'; return null; }
    return t >= o || t < c ? null : 'chỉ mở ' + h.open + '–' + h.close;
  };
  // Don da dat: ngay tuyet doi (theo ngay di luc tai trang), doi ra "Ngay thu may" theo ngay di dang chon.
  var rel = function (iso) { var s0 = $('pe-start').value || st0; return Math.round((new Date(iso + 'T00:00:00') - new Date(s0 + 'T00:00:00')) / 864e5) + 1; };
  var covered = function (i) { return !!i.serviceId && st.bookings.some(function (b) { return b.serviceId === i.serviceId && i.day >= rel(b.from) && i.day <= rel(b.to); }); };
  var bookedRow = function (b) { return !st.items.some(function (i) { return i.serviceId === b.serviceId && i.day >= rel(b.from) && i.day <= rel(b.to); }); };
  var isStay = function (i) { return i.kind === 'Stay'; };
  // So dem cua cho o: tu ngay nhan den ngay co cho o tiep theo (hoac het chuyen), khong tinh trung dem.
  var nightsAt = function (day, exceptKey) {
    var next = days();
    st.items.forEach(function (i) { if (i.k !== exceptKey && isStay(i) && i.day > day && i.day < next) next = i.day; });
    st.bookings.forEach(function (b) { var d = rel(b.from); if (b.group === 'Stay' && d > day && d < next) next = d; });
    return Math.max(next - day, 1);
  };
  // Khoang cach duong chim bay (km) giua hai hang muc co toa do; uoc tinh phut di duong: duong thuc ~1,3 lan, 30 km/h trung binh.
  var km = function (a, b) { if (!a || !b || a.lat == null || b.lat == null) return null; var r = Math.PI / 180, dLat = (b.lat - a.lat) * r, dLng = (b.lng - a.lng) * r, x = Math.pow(Math.sin(dLat / 2), 2) + Math.cos(a.lat * r) * Math.cos(b.lat * r) * Math.pow(Math.sin(dLng / 2), 2); return 12742 * Math.asin(Math.sqrt(x)); };
  var estTravel = function (k) { return k == null ? null : Math.round(k * 1.3 / 30 * 60); };
  var restay = function () { st.items.forEach(function (i) { if (isStay(i) && i.nightly != null) i.cost = Math.round(i.nightly * nightsAt(i.day, i.k)); }); };
  var local = function (d) { var m = d.getMonth() + 1, dd = d.getDate(); return d.getFullYear() + '-' + (m < 10 ? '0' : '') + m + '-' + (dd < 10 ? '0' : '') + dd; };
  var shift = function (iso, n) { var d = new Date(iso + 'T00:00:00'); d.setDate(d.getDate() + n); return local(d); };
  var fmt = function (iso) { return new Date(iso + 'T00:00:00').toLocaleDateString('vi-VN', { weekday: 'short', day: '2-digit', month: '2-digit' }); };
  var api = function (path, method, body) {
    var o = { method: method || 'GET', headers: { 'RequestVerificationToken': token() } };
    if (body !== undefined) { o.headers['Content-Type'] = 'application/json'; o.body = JSON.stringify(body); }
    return fetch(path, o).then(function (r) { return r.json().catch(function () { return {}; }).then(function (j) { if (!r.ok) throw new Error(j.message || 'Có lỗi xảy ra, hãy thử lại.'); return j; }); });
  };
  var plain = function (path) { return fetch(path, { credentials: 'same-origin' }).then(function (r) { return r.json().then(function (j) { if (!r.ok) throw new Error(j.message || 'Không tải được dữ liệu.'); return j; }); }); };
  var showError = function (m) { var e = $('pe-error'); e.textContent = m; e.hidden = !m; if (m) window.scrollTo({ top: 0, behavior: 'smooth' }); };
  var touch = function () { dirty = true; };
  // Hop thoai dang mo (showModal) nam tren cung: gan thong bao vao chinh hop thoai, neu khong se bi che mat.
  var toastHost = function () { return document.querySelector('dialog[open]') || document.body; };
  var toast = function (m) { var t = document.createElement('div'); t.className = 'pe-toast'; t.setAttribute('role', 'status'); t.textContent = m; toastHost().appendChild(t); setTimeout(function () { t.remove(); }, 2600); };
  var undoBar = function (msg, fn) { var t = document.createElement('div'); t.className = 'pe-toast'; t.innerHTML = esc(msg) + ' <button type="button">Hoàn tác</button>'; document.body.appendChild(t); t.querySelector('button').onclick = function () { fn(); t.remove(); }; setTimeout(function () { t.remove(); }, 6500); };
  var VN_BOUNDS = L.latLngBounds(window.htVnBounds || [[7.5, 101.5], [24.0, 110.5]]);
  var limitToVn = function (m) { try { m.setMinZoom(Math.max(window.htMapMinZoom || 0, 5, Math.min(7, m.getBoundsZoom(VN_BOUNDS, false)))); } catch (e) { } };
  var addTiles = function (m) { return window.htBaseMap ? window.htBaseMap(m) : null; };

  // ---------- gio
  var timeOptions = function (sel, value) {
    var h = '<option value="">Không đặt giờ</option>', found = !value;
    for (var m = 300; m <= 1410; m += 30) { var t = ('0' + Math.floor(m / 60)).slice(-2) + ':' + ('0' + (m % 60)).slice(-2); if (t === value) found = true; h += '<option value="' + t + '">' + t + '</option>'; }
    if (!found) h += '<option value="' + value + '">' + value + '</option>';
    sel.innerHTML = h; sel.value = value || '';
  };
  var slotChips = function (box, sel) {
    box.innerHTML = SLOTS.map(function (s) { return '<button type="button" class="pe-chip" data-t="' + s[1] + '">' + s[0] + '</button>'; }).join('');
    box.onclick = function (e) { var b = e.target.closest('[data-t]'); if (b) sel.value = b.dataset.t; };
  };

  // ---------- diem den: nhieu diem, nhieu cap
  var destText = function () { return st.dests.map(function (d) { return d.name; }).join(' · '); };
  var renderDests = function () {
    $('pe-destchips').innerHTML = st.dests.map(function (d, i) { return '<span class="pe-destchip" title="' + esc(d.path || '') + '"><b>' + esc(d.name) + '</b>' + (d.path ? '<small>' + esc(d.path) + '</small>' : '') + (isOwner ? '<button type="button" data-rm="' + i + '" aria-label="Bỏ ' + esc(d.name) + '">✕</button>' : '') + '</span>'; }).join('');
    refreshInfo(); fillPickDest();
  };
  var addDest = function (d) {
    if (!isOwner) return; var name = (d.name || '').trim(); if (!name) return;
    if (st.dests.some(function (x) { return x.name.toLowerCase() === name.toLowerCase(); })) return toast('Điểm đến này đã có trong danh sách.');
    if (st.dests.length >= 5) return toast('Tối đa 5 điểm đến cho một chuyến đi.');
    if ((destText() + ' · ' + name).length > 200) return toast('Danh sách điểm đến quá dài.');
    st.dests.push({ name: name, areaId: d.areaId || null, path: d.path || null }); touch(); renderDests(); renderDay();
  };
  $('pe-destchips').addEventListener('click', function (e) { var b = e.target.closest('[data-rm]'); if (!b) return; st.dests.splice(+b.dataset.rm, 1); touch(); renderDests(); });
  // goi y khi go
  var sugTimer = null, sugData = [];
  var LEVEL = { 1: 'Tỉnh / Thành phố', 2: 'Quận / Huyện / Thị xã', 3: 'Phường / Xã' };
  var levelLabel = function (r) { return r.source === 'goong' ? 'Địa điểm khác' : r.source === 'area' ? (LEVEL[r.level] || 'Khu vực') : r.source === 'destination' ? 'Điểm đến du lịch' : 'Khu du lịch / địa điểm'; };
  var hideSug = function () { $('pe-dest-sug').hidden = true; $('pe-dest').setAttribute('aria-expanded', 'false'); };
  $('pe-dest').addEventListener('input', function () {
    clearTimeout(sugTimer); var q = this.value.trim(); if (q.length < 1) return hideSug();
    sugTimer = setTimeout(function () {
      Promise.all([plain('/api/lapkehoach/diem-den?q=' + encodeURIComponent(q)), plain('/api/lapkehoach/dia-diem?q=' + encodeURIComponent(q)).catch(function () { return []; })]).then(function (both) {
        var rows = both[0].slice(0, 8).concat((both[1] || []).slice(0, 5).map(function (g) { return { name: g.name, path: g.secondary || g.description, source: 'goong', level: 0 }; }));
        sugData = rows;
        $('pe-dest-sug').innerHTML = sugData.length ? sugData.map(function (r, n) { return '<li role="option" data-n="' + n + '"><b>' + esc(r.name) + '</b><small>' + esc(levelLabel(r)) + ' · ' + esc(r.path || '') + '</small></li>'; }).join('') : '<li class="none">Không có gợi ý. Bấm Enter để dùng nguyên chữ vừa gõ.</li>';
        $('pe-dest-sug').hidden = false; $('pe-dest').setAttribute('aria-expanded', 'true');
      }).catch(hideSug);
    }, 250);
  });
  $('pe-dest').addEventListener('keydown', function (e) { if (e.key === 'Enter') { e.preventDefault(); var v = this.value.trim(); if (v) { addDest({ name: v }); this.value = ''; hideSug(); } } if (e.key === 'Escape') hideSug(); });
  $('pe-dest-sug').addEventListener('mousedown', function (e) { var li = e.target.closest('[data-n]'); if (!li) return; e.preventDefault(); var r = sugData[+li.dataset.n]; addDest({ name: r.name, areaId: r.areaId, path: r.path }); $('pe-dest').value = ''; hideSug(); });
  $('pe-dest').addEventListener('blur', function () { setTimeout(hideSug, 150); });

  // hop thoai chon diem den chi tiet
  var provLoaded = false;
  var fillSel = function (sel, items, ph) { sel.innerHTML = '<option value="">' + ph + '</option>' + items.map(function (x) { return '<option value="' + x.id + '" data-n="' + esc(x.name || x.fullName) + '">' + esc(x.name || x.fullName) + '</option>'; }).join(''); sel.disabled = items.length === 0; };
  var adminPick = function () { var w = $('pe-d-ward'), d = $('pe-d-dist'), p = $('pe-d-prov'); var s = w.value ? w : d.value ? d : p.value ? p : null; return s ? { id: +s.value, name: s.options[s.selectedIndex].dataset.n, path: [p, d, w].filter(function (x) { return x.value; }).map(function (x) { return x.options[x.selectedIndex].dataset.n; }).reverse().join(', ') } : null; };
  var refreshAdmin = function () { var a = adminPick(); $('pe-d-picked').textContent = a ? 'Đã chọn: ' + a.path : ''; $('pe-d-add').disabled = !a; };
  var children = function (id, sel, ph) { return plain('/api/dia-gioi/' + id + '/con').then(function (r) { fillSel(sel, r.items || [], ph); }); };
  $('pe-open-dest').addEventListener('click', function () {
    $('pe-destdlg').showModal();
    if (!provLoaded) plain('/api/dia-gioi/tinh').then(function (r) { fillSel($('pe-d-prov'), r.items || [], 'Chọn…'); provLoaded = true; }).catch(function (e) { toast(e.message); });
  });
  $('pe-d-prov').addEventListener('change', function () { fillSel($('pe-d-dist'), [], 'Chọn…'); fillSel($('pe-d-ward'), [], 'Chọn…'); if (this.value) children(this.value, $('pe-d-dist'), 'Tất cả quận/huyện'); refreshAdmin(); });
  $('pe-d-dist').addEventListener('change', function () { fillSel($('pe-d-ward'), [], 'Chọn…'); if (this.value) children(this.value, $('pe-d-ward'), 'Tất cả phường/xã'); refreshAdmin(); });
  $('pe-d-ward').addEventListener('change', refreshAdmin);
  $('pe-d-add').addEventListener('click', function () { var a = adminPick(); if (!a) return; addDest({ name: a.name, areaId: a.id, path: a.path }); toast('Đã thêm “' + a.name + '”.'); });
  $('pe-dest-tabs').addEventListener('click', function (e) {
    var b = e.target.closest('[data-dtab]'); if (!b) return;
    [].forEach.call($('pe-dest-tabs').children, function (c) { c.classList.toggle('on', c === b); });
    $('pe-dtab-admin').hidden = b.dataset.dtab !== 'admin'; $('pe-dtab-places').hidden = b.dataset.dtab !== 'places';
    if (b.dataset.dtab === 'places') loadPlaces();
  });
  var placeTimer = null;
  var loadPlaces = function () {
    var q = $('pe-places-q').value.trim(), g = $('pe-places-grid'); g.innerHTML = '<p class="help">Đang tải…</p>';
    plain('/api/lapkehoach/diem-den?q=' + encodeURIComponent(q)).then(function (rows) {
      rows = rows.filter(function (r) { return r.source !== 'area'; });
      g.innerHTML = rows.length ? rows.map(function (r, n) { return '<button type="button" class="pe-place" data-pn="' + n + '">' + (r.photo ? '<img src="' + esc(r.photo) + '" alt="" loading="lazy"/>' : '') + '<strong>' + esc(r.name) + '</strong><small>' + esc(r.path || '') + '</small>' + (r.summary ? '<span>' + esc(r.summary) + '</span>' : '') + '</button>'; }).join('') : '<p class="help">Không tìm thấy khu du lịch phù hợp.</p>';
      g._rows = rows;
    }).catch(function (e) { g.innerHTML = '<p class="help">' + esc(e.message) + '</p>'; });
  };
  $('pe-places-q').addEventListener('input', function () { clearTimeout(placeTimer); placeTimer = setTimeout(loadPlaces, 300); });
  $('pe-places-grid').addEventListener('click', function (e) { var b = e.target.closest('[data-pn]'); if (!b) return; var r = this._rows[+b.dataset.pn]; addDest({ name: r.name, areaId: r.areaId, path: r.path }); toast('Đã thêm “' + r.name + '”.'); });
  var dmap = null;
  $('pe-open-map').addEventListener('click', function () {
    $('pe-map').showModal();
    plain('/api/lapkehoach/ban-do').then(function (pts) {
      if (!window.L) { $('pe-map-canvas').textContent = 'Không tải được bản đồ.'; return; }
      if (dmap) { dmap.remove(); dmap = null; }
      dmap = L.map('pe-map-canvas', { maxBounds: VN_BOUNDS, maxBoundsViscosity: 1 }).setView([16.1, 106.3], 5); addTiles(dmap); limitToVn(dmap);
      var b = [];
      // Hon nghin diem: ve cham tren canvas thay vi ghim HTML de ban do khong bi treo va khong bi che kin
      var dots = L.canvas({ padding: 0.3 });
      pts.forEach(function (p) { var m = L.circleMarker([p.lat, p.lng], { renderer: dots, radius: 5, color: '#fff', weight: 1.5, fillColor: '#2563eb', fillOpacity: .9 }).addTo(dmap); m.bindTooltip(p.name + ' · ' + p.title); m.on('click', function () { addDest({ name: p.name }); toast('Đã thêm “' + p.name + '”.'); }); b.push([p.lat, p.lng]); });
      if (b.length) dmap.fitBounds(b, { padding: [30, 30], maxZoom: 9 });
      dmap.on('click', function (ev) {
        var pop = L.popup({ minWidth: 200 }).setLatLng(ev.latlng).setContent('<div class="pe-pop">Đang tìm tên khu vực…</div>').openOn(dmap);
        plain('/api/lapkehoach/dia-chi?lat=' + ev.latlng.lat.toFixed(5) + '&lng=' + ev.latlng.lng.toFixed(5)).then(function (r) {
          var name = (r && (r.commune || r.province)) || '', path = r && r.province && r.commune ? r.province : '';
          if (!name) { pop.setContent('<div class="pe-pop">Không tìm được tên khu vực ở đây.</div>'); return; }
          var box = document.createElement('div'); box.className = 'pe-pop';
          box.innerHTML = '<b>' + esc(name) + '</b>' + (path ? '<br><small>' + esc(path) + '</small>' : '') + '<br><button type="button" class="btn btn-dark pe-pop-add">Thêm điểm đến này</button>';
          box.querySelector('button').onclick = function () { addDest({ name: name, path: path }); dmap.closePopup(); toast('Đã thêm “' + name + '”.'); };
          pop.setContent(box);
        }).catch(function (e) { pop.setContent('<div class="pe-pop">' + esc(e.message) + '</div>'); });
      });
      setTimeout(function () { dmap.invalidateSize(); limitToVn(dmap); }, 80);
    }).catch(function (e) { $('pe-map-canvas').textContent = e.message; });
  });
  [].forEach.call(document.querySelectorAll('dialog [data-close]'), function (b) { b.addEventListener('click', function () { b.closest('dialog').close(); }); });

  // ---------- thong tin chung
  var days = function () { return Math.max(1, Math.min(30, parseInt($('pe-days').value, 10) || 1)); };
  var refreshInfo = function () {
    var n = days(), s = $('pe-start').value;
    $('pe-range').textContent = s ? 'Đi ' + fmt(s) + ' → về ' + fmt(shift(s, n - 1)) + ' · ' + (n - 1) + ' đêm' : '';
    var dest = st.dests.length ? st.dests[0].name + (st.dests.length > 1 ? ' và ' + (st.dests.length - 1) + ' nơi khác' : '') : '', sug = $('pe-name-suggest');
    infoSum();
    if (!$('pe-name').value.trim() && st.dests.length) { var label = (st.dests.length > 1 ? st.dests.map(function (d) { return d.name; }).slice(0, 3).join(' – ') : st.dests[0].name) + ' ' + n + ' ngày'; $('pe-name-chip').textContent = 'Dùng tên: ' + label; $('pe-name-chip').dataset.v = label; sug.hidden = false; } else sug.hidden = true;
  };
  // Thong tin chuyen thu gon: tom tat mot dong moi muc, bam Sua thong tin de mo form.
  var infoSum = function () {
    var box = $('pe-info-sum'); if (!box) return;
    var n = days(), s = $('pe-start').value, b = st.budget;
    var rows = [
      ['pin', 'Điểm đến', st.dests.length ? st.dests.map(function (d) { return d.name; }).join(', ') : '<em>Chưa chọn</em>', !st.dests.length],
      ['calendar', 'Ngày đi', s ? fmt(s) + ' → ' + fmt(shift(s, n - 1)) + ' · ' + n + ' ngày ' + (n - 1) + ' đêm' : '<em>Chưa chọn</em>', !s],
      ['wallet', 'Ngân sách', b ? money(b) : 'Chưa đặt', false]
    ];
    box.innerHTML = rows.map(function (r) { return '<div' + (r[3] ? ' class="is-missing"' : '') + '><dt>' + ic(r[0]) + r[1] + '</dt><dd>' + (r[0] === 'pin' && st.dests.length ? esc(r[2]) : r[2]) + '</dd></div>'; }).join('');
    var t = $('pe-title'); if (t && root.dataset.new !== '1') t.textContent = $('pe-name').value.trim() || 'Sửa kế hoạch';
  };
  var openInfo = function (open) {
    var c = $('pe-info'), btn = $('pe-info-toggle'); if (!c) return;
    c.classList.toggle('is-collapsed', !open); btn.setAttribute('aria-expanded', String(open));
    btn.querySelector('span').textContent = open ? 'Thu gọn' : (isOwner ? 'Sửa thông tin' : 'Xem chi tiết');
    if (!open) infoSum();
  };
  $('pe-info-toggle').addEventListener('click', function () { var open = $('pe-info').classList.contains('is-collapsed'); openInfo(open); if (open) { var f = $('pe-name'); if (!f.disabled) f.focus(); } });
  var budgetChips = function () {
    var opts = [['Chưa đặt', ''], ['2 triệu', 2000000], ['5 triệu', 5000000], ['10 triệu', 10000000], ['Khác', 'x']], other = $('pe-budget');
    var b = st.budget, preset = opts.some(function (o) { return o[1] === b; });
    $('pe-budget-chips').innerHTML = opts.map(function (o) { var on = o[1] === 'x' ? (b != null && !preset) : (b == null ? o[1] === '' : o[1] === b); return '<button type="button" class="pe-chip' + (on ? ' on' : '') + '" data-b="' + o[1] + '"' + (isOwner ? '' : ' disabled') + '>' + o[0] + '</button>'; }).join('');
    other.hidden = !(b != null && !preset); if (!other.hidden) other.value = b;
  };
  var startChips = function () {
    var t = new Date(today + 'T00:00:00'), toSat = (6 - t.getDay() + 7) % 7 || 7, first = new Date(t.getFullYear(), t.getMonth() + 1, 1);
    var opts = [['Ngày mai', shift(today, 1), 0], ['Cuối tuần này', shift(today, toSat), 2], ['Tuần sau', shift(today, 7), 0], ['Đầu tháng sau', local(first), 0]];
    $('pe-start-chips').innerHTML = opts.map(function (o) { return '<button type="button" class="pe-chip" data-s="' + o[1] + '" data-d="' + o[2] + '"' + (isOwner ? '' : ' disabled') + '>' + o[0] + '</button>'; }).join('');
  };
  $('pe-start-chips').addEventListener('click', function (e) { var b = e.target.closest('[data-s]'); if (!b) return; $('pe-start').value = b.dataset.s; if (+b.dataset.d && st.items.length === 0) $('pe-days').value = b.dataset.d; touch(); syncDays(); });
  $('pe-budget-chips').addEventListener('click', function (e) {
    var b = e.target.closest('[data-b]'); if (!b) return; var v = b.dataset.b;
    if (v === 'x') { st.budget = st.budget == null ? 0 : st.budget; } else st.budget = v === '' ? null : +v;
    touch(); budgetChips(); if (v === 'x') { $('pe-budget').hidden = false; $('pe-budget').focus(); } summary();
  });
  $('pe-budget').addEventListener('input', function () { st.budget = this.value === '' ? null : Math.max(0, +this.value); touch(); summary(); });
  $('pe-name-chip').addEventListener('click', function () { $('pe-name').value = this.dataset.v; touch(); refreshInfo(); });
  $('pe-name').addEventListener('input', function () { touch(); refreshInfo(); });
  var syncDays = function () {
    var n = days(), over = st.items.filter(function (i) { return i.day > n; });
    if (over.length) { showError('Ngày ' + (n + 1) + ' trở đi còn ' + over.length + ' hạng mục. Hãy chuyển hoặc xóa chúng trước khi giảm số ngày.'); $('pe-days').value = st.days; return; }
    var cut = st.bookings.filter(function (b) { return rel(b.to) > n; });
    if (cut.length) { showError('“' + cut[0].name + '” đã đặt đến ' + fmt(cut[0].to) + '. Gửi đề nghị đổi ngày hoặc hủy yêu cầu đó trước khi rút ngắn chuyến đi.'); $('pe-days').value = st.days; return; }
    showError(''); $('pe-days').value = n; st.days = n; touch(); refreshInfo(); refresh();
  };
  $('pe-days').addEventListener('change', syncDays);
  $('pe-start').addEventListener('change', function () { touch(); refreshInfo(); refresh(); });
  $('pe-days-minus').addEventListener('click', function () { $('pe-days').value = Math.max(1, days() - 1); syncDays(); });
  $('pe-days-plus').addEventListener('click', function () { $('pe-days').value = Math.min(30, days() + 1); syncDays(); });

  // ---------- cac ngay
  var sorted = function (d) { return st.items.filter(function (i) { return i.day === d; }).sort(function (a, b) { var x = a.time || '99:99', y = b.time || '99:99'; return x < y ? -1 : x > y ? 1 : 0; }); };
  var find = function (k) { return st.items.filter(function (i) { return i.k === k; })[0]; };
  var itemIcon = function (i) { return i.kind && GROUP_IC[i.kind] ? GROUP_IC[i.kind] : i.placeId ? 'pin' : 'l-pen-line'; };
  var renderDay = function () {
    var n = days(), s0 = $('pe-start').value, h = '', nav = '', marks = warnings().marks;
    for (var d = 1; d <= n; d++) {
      var items = sorted(d), booked = st.bookings.filter(function (b) { return rel(b.from) === d && bookedRow(b); }), note = st.notes[d] || '';
      var total = items.reduce(function (s, i) { return s + (covered(i) ? 0 : (i.cost || 0)); }, 0) + st.bookings.reduce(function (s, b) { return s + (rel(b.from) === d ? (b.cost || 0) : 0); }, 0), count = items.length + booked.length, dist = dayKm(d);
      var others = []; for (var o = 1; o <= n; o++) if (o !== d) others.push(o);
      var date = s0 ? fmt(shift(s0, d - 1)) : '';
      var warnN = items.filter(function (i) { return marks[i.k]; }).length;
      nav += '<a href="#pe-day-' + d + '"' + (count ? '' : ' class="is-empty"') + '><b>Ngày ' + d + '</b><span>' + date + '</span><small>' + (count ? count + ' mục' : 'Trống') + (warnN ? ' · ' + ic('l-triangle-alert') : '') + '</small></a>';
      h += '<article class="pe-daycard" data-day="' + d + '" id="pe-day-' + d + '"><header class="pe-dayhead"><h3><span class="pe-dayno">' + d + '</span><span>Ngày ' + d + (date ? '<small>' + date + '</small>' : '') + '</span></h3><span class="pe-daytotal">' + (count ? count + ' mục' + (dist >= 1 ? ' · ≈ ' + Math.round(dist) + ' km' : '') + ' · <b>' + money(total) + '</b>' : 'Chưa có gì') + '</span></header>';
      if (count) h += '<ol class="pe-items">' + booked.map(function (b) { return { t: b.time || (b.group === 'Stay' ? '99:98' : '99:99'), h: (function () {
        var until = b.time && b.duration ? '<small>đến ' + clock(hm(b.time) + b.duration) + '</small>' : (rel(b.to) > d ? '<small>đến ' + fmt(b.to) + '</small>' : '');
        return '<li class="pe-it pe-booked"><time>' + (b.time || '<span class="pe-notime">Đã đặt</span>') + until + '</time><span class="pe-dot">' + ic('ticket') + '</span><div class="pe-c"><b>' + esc(b.name) + '</b><span class="pe-meta">' + (GROUPS[b.group] || 'Dịch vụ') + ' · ' + b.people + ' người' + (b.startText ? ' · ' + esc(b.startText) : '') + (b.endText ? ' · ' + esc(b.endText) : '') + '</span></div><span class="pe-cost">' + (b.cost != null ? money(b.cost) : '') + '</span><span class="pe-acts"><span class="pe-tag">' + esc(b.status) + '</span><a class="pe-view" href="/Bookings/Detail/' + b.id + '">Xem đơn</a></span></li>';
      })() }; }).concat(items.map(function (i) { return { t: i.time || '99:99', h: (function () {
        var end = isStay(i) ? (i.time ? '<small>nhận phòng</small>' : '') : i.time && i.duration ? '<small>đến ' + clock(hm(i.time) + i.duration) + '</small>' : (!i.time && i.duration ? '<small>' + i.duration + ' phút</small>' : '');
        var meta = [i.kind && GROUPS[i.kind] ? GROUPS[i.kind] + (isStay(i) ? ' · ' + nightsAt(i.day, i.k) + ' đêm' : '') : (i.placeId ? 'Địa điểm' : 'Tự nhập')];
        if (covered(i)) meta.push('đã đặt, tính theo giá đơn');
        var mark = marks[i.k] ? '<span class="pe-flag">' + ic('l-triangle-alert') + esc(marks[i.k]) + '</span>' : '';
        return '<li class="pe-it' + (marks[i.k] ? ' is-warn' : '') + '" data-k="' + i.k + '" draggable="true"><time>' + (i.time || '<span class="pe-notime">Chưa giờ</span>') + end + '</time><span class="pe-dot pe-dot--' + (i.kind || (i.placeId ? 'Place' : 'Manual')) + '">' + ic(itemIcon(i)) + '</span><div class="pe-c"><b>' + esc(i.content) + '</b><span class="pe-meta">' + meta.join(' · ') + '</span>' + mark + '</div><span class="pe-cost">' + (i.cost ? money(i.cost) : '') + '</span><span class="pe-acts"><button type="button" class="pe-ib" data-edit title="Sửa" aria-label="Sửa ' + esc(i.content) + '">' + ic('l-pencil') + '</button><button type="button" class="pe-ib pe-del" data-del title="Xóa" aria-label="Xóa ' + esc(i.content) + '">' + ic('l-trash-2') + '</button></span></li>';
      })() }; })).sort(function (a, b) { return a.t < b.t ? -1 : a.t > b.t ? 1 : 0; }).map(function (x) { return x.h; }).join('') + '</ol>';
      else h += '<div class="pe-dayempty"><p>Ngày này còn trống. Thêm chỗ ở, nơi tham quan, quán ăn hoặc để ngày nghỉ.</p>' + (st.dests.length ? '<button type="button" class="pe-add" data-act="suggest">' + ic('l-list-checks') + 'Gợi ý lịch cho ngày này</button><small>Chọn nơi được đánh giá cao và ở gần nhau trong ' + esc(destFor(d).name) + ', giờ đã tính đường đi và giờ mở cửa.</small>' : '') + '</div>';
      h += '<div class="pe-note-wrap"' + (note ? '' : ' hidden') + '><label class="visually-hidden" for="pe-note-' + d + '">Ghi chú ngày ' + d + '</label><textarea class="form-control pe-note" id="pe-note-' + d + '" data-note maxlength="1000" rows="2" placeholder="Ghi chú cho ngày này: lưu ý, việc cần nhớ…">' + esc(note) + '</textarea></div>';
      var more = '';
      if (items.length) more = '<details class="pe-more"><summary aria-label="Thêm thao tác cho Ngày ' + d + '">' + ic('l-ellipsis') + '</summary><div class="pe-more-body">' +
        (others.length ? '<label>Chép sang <select data-copyto>' + others.map(function (x) { return '<option value="' + x + '">Ngày ' + x + '</option>'; }).join('') + '</select></label><button type="button" class="btn btn-outline" data-act="copy">Chép</button>' : '') +
        (items.filter(function (i) { return !isStay(i); }).length ? '<button type="button" class="btn btn-outline" data-act="autotime">Tự xếp giờ theo thứ tự</button>' : '') + (st.dests.length ? '<button type="button" class="btn btn-outline" data-act="resuggest">Gợi ý lại lịch ngày này</button>' : '') + '<button type="button" class="btn btn-outline pe-danger" data-act="clear">Xóa hết ngày này</button></div></details>';
      h += '<div class="pe-dayacts"><button type="button" class="pe-add pe-add--main" data-act="service">' + ic('plus') + 'Thêm dịch vụ</button><button type="button" class="pe-add" data-act="manual">' + ic('l-pen-line') + 'Hoạt động tự nhập</button><button type="button" class="pe-add" data-act="note">' + ic('l-sticky-note') + (note ? 'Ghi chú' : 'Thêm ghi chú') + '</button>' + more + '</div></article>';
    }
    $('pe-days-list').innerHTML = h;
    var dn = $('pe-daynav'); if (dn) dn.innerHTML = '<p class="pe-side-h">Các ngày</p>' + nav;
  };
  $('pe-days-list').addEventListener('input', function (e) { var t = e.target.closest('[data-note]'); if (!t) return; st.notes[+t.closest('.pe-daycard').dataset.day] = t.value; touch(); });
  $('pe-days-list').addEventListener('click', function (e) {
    var t = e.target.closest('button'); if (!t) return; var card = t.closest('.pe-daycard'); if (!card) return; var d = +card.dataset.day; cur = d;
    var act = t.dataset.act;
    if (act === 'service') return openPicker('add');
    if (act === 'manual') return openPicker('manual');
    if (act === 'note') { var w = card.querySelector('.pe-note-wrap'); w.hidden = !w.hidden; if (!w.hidden) w.querySelector('textarea').focus(); return; }
    if (act === 'autotime') { var snap = snapshot(), moved = autoTime(d); card.querySelector('details.pe-more').open = false; touch(); refresh(); if (moved) undoBar('Đã xếp lại giờ ' + moved + ' hạng mục của Ngày ' + d + '.', function () { restore(snap); }); else toast('Giờ trong ngày đã hợp lý, không cần đổi.'); return; }
    if (act === 'suggest') return suggestDay(d, t);
    if (act === 'resuggest') { card.querySelector('details.pe-more').open = false; return suggestDay(d, null); }
    if (act === 'copy') { var to = +card.querySelector('[data-copyto]').value; sorted(d).forEach(function (i) { st.items.push({ k: 'k' + (++seq), id: 0, day: to, time: i.time, content: i.content, cost: i.cost, serviceId: i.serviceId, placeId: i.placeId, kind: i.kind, duration: i.duration, hours: i.hours, nightly: i.nightly, lat: i.lat, lng: i.lng }); }); touch(); toast('Đã chép sang Ngày ' + to + '.'); return refresh(); }
    if (act === 'clear') { window.htConfirm('Xóa hết các điểm trong Ngày ' + d + '? Lịch của ngày này sẽ trống. Nếu chưa bấm Lưu, bạn vẫn có thể bấm Hủy để giữ lịch cũ.', { ok: 'Xóa hết' }).then(function (ok) { if (!ok) return; st.items = st.items.filter(function (i) { return i.day !== d; }); touch(); refresh(); }); return; }
    var li = t.closest('li'); if (!li) return; var it = find(li.dataset.k); if (!it) return;
    if (t.hasAttribute('data-del')) { var idx = st.items.indexOf(it); st.items.splice(idx, 1); touch(); refresh(); undoBar('Đã xóa “' + it.content + '”.', function () { st.items.splice(idx, 0, it); refresh(); }); }
    if (t.hasAttribute('data-edit')) openEdit(it);
  });

  // ---------- them dich vu: day du bo loc cua Kham pha, tren ban do
  var nightsFrom = function (day) { return nightsAt(day, mode === 'swap' ? swapKey : null); };
  var pmap = null, pLayer = null, pMarkers = [], pickData = [];
  var COL_SAVED = '#e67e22', COL_EXPLORE = '#0b5fd1', COL_GOONG = '#2b8a3e', COL_SEL = '#c0392b';
  var fillPickDest = function () {
    var sel = $('pe-pick-dest'), cur0 = sel.value;
    sel.innerHTML = st.dests.length ? st.dests.map(function (d, i) { return '<option value="' + i + '">' + esc(d.name) + '</option>'; }).join('') : '<option value="">Chưa chọn điểm đến (tìm toàn quốc)</option>';
    if (cur0 && sel.querySelector('option[value="' + cur0 + '"]')) sel.value = cur0;
  };
  var openPicker = function (m, key) {
    mode = m; swapKey = key || null; var dlg = $('pe-picker'); picked = null;
    $('pe-picker-title').textContent = m === 'swap' ? 'Đổi dịch vụ khác' : m === 'manual' ? 'Thêm hoạt động vào Ngày ' + cur : 'Thêm dịch vụ vào Ngày ' + cur;
    var manual = m === 'manual';
    $('pe-pick-grid').hidden = manual; $('pe-manual').hidden = !manual; dlg.classList.toggle('pe-narrow', manual);
    $('pe-confirm').hidden = true; $('pe-pick-list-wrap').hidden = false;
    if (!dlg.open) dlg.showModal();
    if (manual) { timeOptions($('pe-m-time'), nextFree(cur)); durOptions($('pe-m-dur'), null); $('pe-m-name').value = ''; $('pe-m-cost').value = ''; slotChips($('pe-m-costchips'), $('pe-m-time')); $('pe-m-name').focus(); return; }
    fillPickDest(); $('pe-pick-q').value = ''; initPickMap(); loadPick(true); $('pe-pick-q').focus();
  };
  var initPickMap = function () {
    if (!window.L) return;
    if (!pmap) { pmap = L.map('pe-pick-map', { maxBounds: VN_BOUNDS, maxBoundsViscosity: 1 }).setView([16.1, 106.3], 5); addTiles(pmap); pLayer = L.layerGroup().addTo(pmap); }
    setTimeout(function () { pmap.invalidateSize(); limitToVn(pmap); }, 80);
  };
  // Khung ban do doi kich thuoc (hop thoai vua mo, xoay man hinh, bat/tat ban do tren man hep) thi ve lai cho vua khung.
  // Neu ghim duoc ve luc khung con chua co kich thuoc (ban do bi thu nho het co), ve lai va canh ghim khi khung vua co kich thuoc that.
  var pSize = [0, 0];
  if (window.ResizeObserver) new ResizeObserver(function () {
    if (!pmap) return;
    var box = $('pe-pick-map'), was = pSize; pSize = [box.clientWidth, box.clientHeight];
    pmap.invalidateSize();
    if ((was[0] < 50 || was[1] < 50) && pSize[0] >= 50 && pSize[1] >= 50 && pickData.length) drawPins();
  }).observe($('pe-pick-map'));
  // Man hep: ban do an sau nut "Xem ban do" de danh cho cho danh sach ket qua.
  $('pe-pick-maptoggle').addEventListener('click', function () {
    var dlg = $('pe-picker'), on = !dlg.classList.contains('pe-map-on');
    dlg.classList.toggle('pe-map-on', on); this.setAttribute('aria-expanded', on ? 'true' : 'false'); this.textContent = on ? 'Ẩn bản đồ' : 'Xem bản đồ';
    if (on && pmap) setTimeout(function () { pmap.invalidateSize(); drawPins(); }, 30);
  });
  var styleMarker = function (mk, on) { mk.setStyle({ color: on ? COL_SEL : '#fff', fillColor: on ? COL_SEL : mk.baseColor, fillOpacity: .95, weight: on ? 3 : 2, radius: on ? 12 : 9 }); };
  var buildQuery = function (page) {
    var p = new URLSearchParams(); var q = $('pe-pick-q').value.trim(); if (q) p.set('Q', q);
    if (pickKind) p.set('Type', pickKind); else if (pickGroup) p.set('Group', pickGroup);
    var di = $('pe-pick-dest').value; if (di !== '' && st.dests[+di]) { var d = st.dests[+di]; if (d.areaId) p.set('Area', d.areaId); else p.set('Region', d.name); }
    if ($('pe-f-min').value) p.set('Min', $('pe-f-min').value); if ($('pe-f-max').value) p.set('Max', $('pe-f-max').value);
    var sort = $('pe-f-sort').value; if (sort && sort !== 'relevance') p.set('Sort', sort);
    if ($('pe-f-view').checked && pmap) { var b = pmap.getBounds(); p.set('South', b.getSouth()); p.set('West', b.getWest()); p.set('North', b.getNorth()); p.set('East', b.getEast()); }
    if ($('pe-f-saved').checked) p.set('daLuu', 'true');
    p.set('Page', page); return p.toString();
  };
  $('pe-groups').addEventListener('click', function (e) { var b = e.target.closest('[data-group]'); if (!b) return; pickGroup = b.dataset.group; pickKind = ''; [].forEach.call($('pe-groups').children, function (c) { c.classList.toggle('on', c === b); }); renderKinds(); loadPick(true); });
  var allKinds = []; try { allKinds = JSON.parse($('pe-kinds').dataset.kinds || '[]'); } catch (x) { allKinds = []; }
  var renderKinds = function () {
    var box = $('pe-kinds'), list = pickGroup ? allKinds.filter(function (k) { return k.group === pickGroup; }) : [];
    box.hidden = list.length < 2; if (box.hidden) { box.innerHTML = ''; return; }
    box.innerHTML = '<button type="button" class="pe-chip on" data-kind="">Tất cả loại</button>' + list.map(function (k) { return '<button type="button" class="pe-chip" data-kind="' + esc(k.code) + '">' + esc(k.label) + '</button>'; }).join('');
  };
  $('pe-kinds').addEventListener('click', function (e) { var b = e.target.closest('[data-kind]'); if (!b) return; pickKind = b.dataset.kind; [].forEach.call($('pe-kinds').children, function (c) { c.classList.toggle('on', c === b); }); loadPick(true); });
  $('pe-pick-q').addEventListener('input', function () { clearTimeout(pickTimer); pickTimer = setTimeout(function () { loadPick(true); }, 350); });
  ['pe-pick-dest', 'pe-f-min', 'pe-f-max', 'pe-f-sort', 'pe-f-saved'].forEach(function (id) { $(id).addEventListener('change', function () { loadPick(true); }); });
  $('pe-f-view').addEventListener('change', function () {
    // Loc theo vung ban do can thay ban do: tren man hep thi bat ban do truoc.
    var t = $('pe-pick-maptoggle');
    if (this.checked && t.offsetParent && !$('pe-picker').classList.contains('pe-map-on')) { t.click(); setTimeout(function () { loadPick(true, true); }, 60); return; }
    loadPick(true, true);
  });
  $('pe-pick-more').addEventListener('click', function () { loadPick(false); });
  // Mo ta tu Kham pha hay chep lai dia chi o cuoi: bo phan do vi the da co dong "Dia chi" rieng.
  var summaryOf = function (s) { var t = s.summary || ''; if (s.address) t = t.replace(/\s*Địa chỉ:[\s\S]*$/, '').trim(); return t; };
  var card = function (s, n) {
    var price = s.priceFrom != null ? money(s.priceFrom) + (s.priceTo != null && s.priceTo > s.priceFrom ? ' – ' + money(s.priceTo) : '') + (s.unit ? '/' + esc(s.unit) : '') : 'Liên hệ';
    return '<article class="pe-card-sm' + (s.saved ? ' saved' : '') + '" data-n="' + n + '">' + (s.photo ? '<img class="pe-thumb" src="' + esc(s.photo) + '" alt="" loading="lazy"/>' : '') +
      '<div class="pe-card-body"><strong>' + esc(s.name) + '</strong><small>' + esc(s.kindLabel) + (GROUPS[s.group] && (s.kindLabel || '').indexOf(GROUPS[s.group]) < 0 ? ' · ' + GROUPS[s.group] : '') + ' · ' + esc(s.region) + (s.rating ? ' · ★ ' + s.rating.toFixed(1) + ' (' + s.reviews + ')' : '') + (s.lat == null ? ' · chưa có vị trí trên bản đồ' : '') + '</small>' +
      (summaryOf(s) ? '<p>' + esc(summaryOf(s)) + '</p>' : '') + (s.hours ? '<small>Giờ: ' + esc(s.hours) + '</small>' : '') + (s.address ? '<small>Địa chỉ: ' + esc(s.address) + '</small>' : '') + (s.contact ? '<small>Liên hệ: ' + esc(s.contact) + '</small>' : '') + '<b>' + price + '</b>' +
      '<div class="pe-detail" hidden></div></div><div class="pe-card-act"><button type="button" class="btn btn-dark" data-pick="' + n + '">Chọn</button><button type="button" class="btn btn-outline" data-detail="' + n + '">Chi tiết</button></div></article>';
  };
  var loadOther = function () {
    if ($('pe-f-saved').checked) return;
    var q = $('pe-pick-q').value.trim(), di = $('pe-pick-dest').value, dest = di !== '' && st.dests[+di] ? st.dests[+di].name : '';
    if (q.length < 2 && !pickGroup) return;
    plain('/api/lapkehoach/goong-goi-y?group=' + encodeURIComponent(pickGroup) + '&kind=' + encodeURIComponent(pickKind) + '&destination=' + encodeURIComponent(dest) + '&q=' + encodeURIComponent(q)).then(function (rows) {
      if (!rows || !rows.length || $('pe-pick-q').value.trim() !== q) return;
      var box = $('pe-pick-list'), h = '<h4 class="pe-pick-sec goong" data-sec="goong">Gợi ý từ bản đồ Goong (chưa có trong dữ liệu website, thêm như hoạt động tự nhập)</h4>';
      rows.forEach(function (g) {
        var item = { entryId: null, serviceId: null, placeId: null, name: g.name, kind: 'Place', kindLabel: 'Địa điểm', group: pickGroup && pickGroup !== 'Info' ? pickGroup : 'Place', region: g.address || '', summary: null, address: g.address || null, hours: null, contact: null, priceFrom: null, priceTo: null, unit: null, photo: null, lat: g.lat, lng: g.lng, rating: null, reviews: 0, saved: false, goong: true, url: null };
        pickData.push(item); var n = pickData.length - 1;
        h += '<article class="pe-card-sm goong" data-n="' + n + '"><div class="pe-card-body"><strong>' + esc(g.name) + '</strong><small>' + esc(g.address || '') + '</small></div><div class="pe-card-act"><button type="button" class="btn btn-outline" data-pick="' + n + '">Chọn</button></div></article>';
      });
      box.insertAdjacentHTML('beforeend', h + '<p class="help pe-credit">Dữ liệu địa điểm từ Goong. Giờ mở cửa và giá chưa được xác nhận.</p>');
      drawPins(true);
    }).catch(function () { });
  };
  var loadPick = function (reset, keepView) {
    var box = $('pe-pick-list'); var page = reset ? 1 : pickPage + 1;
    if (reset) { box.innerHTML = '<p class="help">Đang tải…</p>'; pickData = []; }
    plain('/api/lapkehoach/goi-y?' + buildQuery(page)).then(function (res) {
      pickPage = res.page; pickTotal = res.total; var start = pickData.length; pickData = pickData.concat(res.items);
      var h = '', sec = '';
      if (reset) box.innerHTML = '';
      res.items.forEach(function (s, i) {
        var n = start + i, want = s.saved ? 'Đã lưu của bạn' : 'Khám phá';
        var last = box.querySelector('.pe-pick-sec:last-of-type'); var lastSec = last ? last.dataset.sec : '';
        if (want !== lastSec && want !== sec) { sec = want; h += '<h4 class="pe-pick-sec' + (s.saved ? ' saved' : '') + '" data-sec="' + want + '">' + want + '</h4>'; }
        h += card(s, n);
      });
      box.insertAdjacentHTML('beforeend', h);
      if (!pickData.length) box.innerHTML = '<p class="help">Chưa có kết quả phù hợp. Thử bỏ bớt từ khóa hoặc bộ lọc, đổi nhóm, hoặc đóng lại và chọn “Thêm hoạt động” để tự nhập.</p>';
      $('pe-pick-count').textContent = pickData.length ? pickData.length + ' kết quả' + (res.hasMore ? '+' : '') : '';
      $('pe-pick-more').hidden = !res.hasMore;
      drawPins(keepView);
      if (reset) loadOther();
    }).catch(function (e) { box.innerHTML = '<p class="help">' + esc(e.message) + '</p>'; });
  };
  var drawPins = function (keepView) {
    if (!pmap) return; pLayer.clearLayers(); pMarkers = []; var b = [];
    pickData.forEach(function (s, n) {
      if (s.lat == null) return;
      var mk = L.circleMarker([s.lat, s.lng], { radius: 9 }); mk.baseColor = s.saved ? COL_SAVED : s.goong ? COL_GOONG : COL_EXPLORE; styleMarker(mk, false);
      mk.bindTooltip(s.name + (s.priceFrom != null ? ' · ' + money(s.priceFrom) : '')); mk.on('click', function () { selectItem(n); }); mk.addTo(pLayer); pMarkers[n] = mk; b.push([s.lat, s.lng]);
    });
    if (b.length && !keepView) { pmap.invalidateSize(); pmap.fitBounds(b, { padding: [30, 30], maxZoom: 14 }); }
    $('pe-pick-nomap').hidden = b.length > 0 || pickData.length === 0;
  };
  $('pe-pick-list').addEventListener('mouseover', function (e) { var c = e.target.closest('[data-n]'); if (!c) return; var mk = pMarkers[+c.dataset.n]; if (mk) { styleMarker(mk, true); mk.bringToFront(); } });
  $('pe-pick-list').addEventListener('mouseout', function (e) { var c = e.target.closest('[data-n]'); if (!c) return; var mk = pMarkers[+c.dataset.n]; if (mk && (!picked || pickData[+c.dataset.n] !== picked)) styleMarker(mk, false); });
  var selectItem = function (n) {
    picked = pickData[n]; if (!picked) return;
    pMarkers.forEach(function (mk, i) { if (mk) styleMarker(mk, i === n); });
    if (pMarkers[n] && pmap) pmap.panTo(pMarkers[n].getLatLng());
    var day = mode === 'swap' ? find(swapKey).day : cur, stay = picked.group === 'Stay';
    $('pe-c-name').textContent = picked.name; $('pe-c-meta').textContent = (picked.saved ? 'Đã lưu · ' : '') + picked.kindLabel + (picked.priceFrom != null ? ' · ' + money(picked.priceFrom) + (picked.unit ? '/' + picked.unit : '') : '') + (stay ? ' · tính ' + nightsFrom(day) + ' đêm' : '');
    var dsel = $('pe-c-day'); dsel.innerHTML = ''; for (var d = 1; d <= days(); d++) dsel.innerHTML += '<option value="' + d + '">Ngày ' + d + '</option>'; dsel.value = day; dsel.disabled = mode === 'swap';
    timeOptions($('pe-c-time'), mode === 'swap' ? (find(swapKey).time || '') : (stay ? '14:00' : nextFree(day))); slotChips($('pe-c-slots'), $('pe-c-time'));
    $('pe-c-dur').closest('.field').hidden = !!stay;
    durOptions($('pe-c-dur'), stay ? null : (picked.duration || DEF_DUR[picked.group] || (mode === 'swap' ? find(swapKey).duration : null) || null));
    var ph = normHours(picked); if (ph) $('pe-c-meta').textContent += ' · ' + (ph.open ? 'Mở ' + ph.open + '–' + ph.close : '') + (ph.days && ph.days.length < 7 ? ' (' + ph.days.split('').map(function (x) { return x === '7' ? 'CN' : 'T' + (+x + 1); }).join(', ') + ')' : '');
    $('pe-c-cost').value = picked.priceFrom != null ? (stay ? picked.priceFrom * nightsFrom(day) : picked.priceFrom) : '';
    $('pe-c-day').onchange = function () { if (stay && picked.priceFrom != null) $('pe-c-cost').value = picked.priceFrom * nightsFrom(+this.value); if (!stay && mode !== 'swap') timeOptions($('pe-c-time'), nextFree(+this.value)); };
    $('pe-confirm').hidden = false; setTimeout(function () { $('pe-confirm').scrollIntoView({ block: 'nearest', behavior: 'smooth' }); }, 30); [].forEach.call($('pe-pick-list').querySelectorAll('.pe-card-sm'), function (c) { c.classList.toggle('picked', +c.dataset.n === n); });
  };
  $('pe-pick-list').addEventListener('click', function (e) {
    var b = e.target.closest('[data-pick]'); if (b) return selectItem(+b.dataset.pick);
    var dtl = e.target.closest('[data-detail]'); if (!dtl) return;
    var n = +dtl.dataset.detail, s = pickData[n], panel = dtl.closest('.pe-card-sm').querySelector('.pe-detail');
    if (!panel.hidden) { panel.hidden = true; dtl.textContent = 'Chi tiết'; return; }
    panel.hidden = false; dtl.textContent = 'Thu gọn';
    if (panel.dataset.loaded) return;
    var basic = function () { panel.innerHTML = '<p>' + esc(s.summary || 'Chưa có mô tả chi tiết.') + '</p>' + (s.url ? '<a href="' + esc(s.url) + '" target="_blank" rel="noopener">Mở trang đầy đủ</a>' : ''); panel.dataset.loaded = '1'; };
    if (!s.entryId) return basic();
    panel.innerHTML = '<p class="help">Đang tải…</p>';
    plain('/api/lapkehoach/chi-tiet/' + s.entryId).then(function (d) {
      var rows = [['Giới thiệu', d.body || d.summary], ['Giờ mở cửa', [d.hours, d.openDays].filter(Boolean).join(' · ')], ['Thời lượng gợi ý', d.duration ? d.duration + ' phút' : ''], ['Địa chỉ', d.address], ['Liên hệ', d.contact], ['Đã gồm', d.includes], ['Chưa gồm', d.excludes], ['Nguồn', d.source ? d.source + (d.checkedOn ? ' · kiểm tra ' + d.checkedOn : '') : '']];
      var h = rows.filter(function (r) { return r[1]; }).map(function (r) { return '<p><b>' + r[0] + ':</b> ' + esc(r[1]) + '</p>'; }).join('');
      if (d.prices && d.prices.length) h += '<p><b>Bảng giá:</b></p><ul>' + d.prices.map(function (p) { return '<li>' + esc(p.label) + (p.amount != null ? ': ' + money(p.amount) + (p.unit ? '/' + esc(p.unit) : '') : '') + (p.conditions ? ' (' + esc(p.conditions) + ')' : '') + '</li>'; }).join('') + '</ul>';
      if (d.url) h += '<a href="' + esc(d.url) + '" target="_blank" rel="noopener">Mở trang đầy đủ</a>';
      panel.innerHTML = h || '<p class="help">Chưa có thêm thông tin.</p>'; panel.dataset.loaded = '1';
    }).catch(basic);
  });
  $('pe-c-back').addEventListener('click', function () { picked = null; $('pe-confirm').hidden = true; [].forEach.call($('pe-pick-list').querySelectorAll('.picked'), function (c) { c.classList.remove('picked'); }); pMarkers.forEach(function (mk) { if (mk) styleMarker(mk, false); }); });
  $('pe-c-add').addEventListener('click', function () {
    var cost = $('pe-c-cost').value === '' ? null : Math.max(0, +$('pe-c-cost').value), time = $('pe-c-time').value || null, day = +$('pe-c-day').value, dur = readDur($('pe-c-dur')), hrs = normHours(picked);
    var kind = picked.group === 'Other' ? null : picked.group, nightly = kind === 'Stay' && cost != null ? cost / nightsFrom(day) : null;
    if (mode === 'swap') { var it = find(swapKey); it.content = picked.name; it.serviceId = picked.serviceId || null; it.placeId = picked.placeId || null; it.kind = kind; it.cost = cost; it.time = time; it.duration = dur; it.hours = hrs; it.nightly = nightly; it.lat = picked.lat; it.lng = picked.lng; $('pe-picker').close(); toast('Đã đổi dịch vụ.'); }
    else { st.items.push({ k: 'k' + (++seq), id: 0, day: day, time: time, content: picked.name, cost: cost, serviceId: picked.serviceId || null, placeId: picked.placeId || null, kind: kind, duration: dur, hours: hrs, nightly: nightly, lat: picked.lat, lng: picked.lng }); toast('Đã thêm “' + picked.name + '” vào Ngày ' + day + '.'); var addedCard = $('pe-pick-list').querySelector('article[data-n="' + pickData.indexOf(picked) + '"]'); if (addedCard) { addedCard.classList.add('is-added'); var ab = addedCard.querySelector('[data-pick]'); if (ab) { ab.textContent = 'Đã thêm ✓'; ab.classList.remove('btn-dark'); ab.classList.add('btn-outline'); ab.title = 'Bấm để thêm lần nữa'; } } cur = day; picked = null; $('pe-confirm').hidden = true; [].forEach.call($('pe-pick-list').querySelectorAll('.picked'), function (c) { c.classList.remove('picked'); }); pMarkers.forEach(function (mk) { if (mk) styleMarker(mk, false); }); }
    touch(); refresh();
  });
  $('pe-manual').addEventListener('submit', function (e) {
    e.preventDefault(); var name = $('pe-m-name').value.trim(); if (!name) { $('pe-m-name').focus(); return toast('Nhập tên hoạt động.'); }
    st.items.push({ k: 'k' + (++seq), id: 0, day: cur, time: $('pe-m-time').value || null, content: name, cost: $('pe-m-cost').value === '' ? null : Math.max(0, +$('pe-m-cost').value), serviceId: null, placeId: null, kind: null, duration: readDur($('pe-m-dur')) });
    touch(); toast('Đã thêm “' + name + '” vào Ngày ' + cur + '.'); $('pe-picker').close(); refresh();
  });

  // ---------- sua hang muc
  var editing = null;
  var openEdit = function (it) {
    editing = it; var dsel = $('pe-e-day'); dsel.innerHTML = ''; for (var d = 1; d <= days(); d++) dsel.innerHTML += '<option value="' + d + '">Ngày ' + d + '</option>';
    dsel.value = it.day; timeOptions($('pe-e-time'), it.time || ''); durOptions($('pe-e-dur'), it.duration == null || isStay(it) ? null : it.duration); $('pe-e-dur').closest('.field').hidden = isStay(it); $('pe-e-order').hidden = isStay(it) || dayOrder(it.day).length < 2; $('pe-e-name').value = it.content; $('pe-e-cost').value = it.cost == null ? '' : it.cost;
    var linked = !!(it.serviceId || it.placeId); $('pe-e-name').disabled = linked; $('pe-e-note').textContent = linked ? 'Hạng mục lấy từ dịch vụ/địa điểm. Muốn đổi, bấm “Đổi dịch vụ khác”.' : '';
    $('pe-edit').showModal();
  };
  $('pe-edit-form').addEventListener('submit', function (e) {
    e.preventDefault(); var name = $('pe-e-name').value.trim(); if (!name) return toast('Tên hạng mục không được trống.');
    editing.content = name; editing.day = +$('pe-e-day').value; editing.time = $('pe-e-time').value || null; editing.cost = $('pe-e-cost').value === '' ? null : Math.max(0, +$('pe-e-cost').value); editing.duration = isStay(editing) ? null : readDur($('pe-e-dur'));
    if (isStay(editing)) editing.nightly = editing.cost == null ? null : editing.cost / nightsAt(editing.day, editing.k);
    cur = editing.day; $('pe-edit').close(); touch(); refresh();
  });
  $('pe-e-order').addEventListener('click', function (e) {
    var b = e.target.closest('[data-move]'); if (!b || !editing) return;
    var list = dayOrder(editing.day), at = list.indexOf(editing), to = at + (+b.dataset.move);
    if (to < 0 || to >= list.length) return toast(+b.dataset.move < 0 ? 'Hạng mục đã ở đầu ngày.' : 'Hạng mục đã ở cuối ngày.');
    var snap = snapshot(); list.splice(at, 1); list.splice(to, 0, editing); applyOrder(editing.day, list);
    $('pe-edit').close(); touch(); refresh(); undoBar('Đã đổi thứ tự trong Ngày ' + editing.day + '.', function () { restore(snap); });
  });
  $('pe-e-swap').addEventListener('click', function () { $('pe-edit').close(); openPicker('swap', editing.k); });

  // ---------- sap xep trong ngay
  // Thu tu hien thi cua cac hang muc (khong gom cho o: gio cua cho o la gio nhan phong, giu nguyen).
  var dayOrder = function (d) { return sorted(d).filter(function (i) { return !isStay(i); }); };
  var snapshot = function () { return st.items.map(function (i) { return { i: i, day: i.day, time: i.time }; }); };
  var restore = function (snap) { st.items = snap.map(function (x) { x.i.day = x.day; x.i.time = x.time; return x.i; }); touch(); refresh(); };
  // Ap thu tu moi: giu cac khung gio san co cua ngay, xep hang muc vao tung khung theo thu tu moi; thua khung thi de "chua gio".
  var applyOrder = function (d, list) {
    var slots = list.filter(function (i) { return i.time; }).map(function (i) { return i.time; }).sort();
    list.forEach(function (i, n) { i.day = d; i.time = slots[n] || null; });
    // Hang muc cung gio hien theo thu tu trong mang: dua cac hang muc cua ngay ve dung thu tu moi.
    var rest = st.items.filter(function (i) { return list.indexOf(i) < 0; }); st.items = rest.concat(list);
  };
  var lockedTime = function (i) { if (!i.serviceId) return null; var b = st.bookings.filter(function (x) { return x.time && x.serviceId === i.serviceId && i.day >= rel(x.from) && i.day <= rel(x.to); })[0]; return b ? b.time : null; };
  var DEF_MIN = 60, GAP = 15;
  // Gio trong tiep theo trong ngay: sau hang muc cuoi cung (theo thoi luong) 15 phut, lam tron 30 phut; ngay trong thi 08:00.
  var nextFree = function (d) {
    var end = null, put = function (t, dur) { var e = hm(t) + (dur || DEF_MIN); if (end == null || e > end) end = e; };
    st.items.forEach(function (i) { if (i.day === d && i.time && !isStay(i)) put(i.time, i.duration); });
    st.bookings.forEach(function (b) { if (b.time && rel(b.from) === d) put(b.time, b.duration); });
    if (end == null) return '08:00';
    end = Math.ceil((end + GAP) / 30) * 30; return end > 22 * 60 ? '' : clock(end);
  };
  // Tu xep gio theo thu tu dang co: moi hang muc bat dau sau hang muc truoc (thoi luong + di chuyen + 15 phut), khong som hon gio mo cua,
  // tranh khung gio cua don da dat; hang muc co don co gio thi giu nguyen gio don.
  var autoTime = function (d) {
    var list = dayOrder(d); if (!list.length) return 0;
    var fixed = st.bookings.filter(function (b) { return b.time && rel(b.from) === d && bookedRow(b); }).map(function (b) { return [hm(b.time), hm(b.time) + (b.duration || DEF_MIN)]; });
    var t = list[0].time ? hm(list[0].time) : 480, prev = null, geo = null, changed = 0;
    list.forEach(function (i) {
      var lock = lockedTime(i), dur = i.duration || DEF_MIN, start;
      if (lock) start = hm(lock);
      else {
        start = prev ? t + GAP + (i.travel != null ? i.travel : (estTravel(km(geo, i)) || 0)) : t;
        var h = hoursOf(i); if (h && h.open && h.close && hm(h.open) < hm(h.close) && start < hm(h.open)) start = hm(h.open);
        start = Math.ceil(start / 15) * 15;
        for (var guard = 0; guard < 10; guard++) { var hit = fixed.filter(function (f) { return start < f[1] && start + dur > f[0]; })[0]; if (!hit) break; start = Math.ceil((hit[1] + GAP) / 15) * 15; }
      }
      var nt = start + dur > 1439 ? null : clock(start);
      if (nt !== i.time) { i.time = nt; changed++; }
      t = start + dur; prev = i; if (i.lat != null) geo = i;
    });
    return changed;
  };
  // Cac chang trong ngay theo thu tu gio (gom cho o), chi tinh hang muc co toa do.
  var dayLegs = function (d) {
    var pts = sorted(d).filter(function (i) { return i.lat != null; }), legs = [], total = 0;
    for (var x = 1; x < pts.length; x++) { var k = km(pts[x - 1], pts[x]); legs.push({ a: pts[x - 1], b: pts[x], km: k }); total += k; }
    return { legs: legs, total: total };
  };
  var dayKm = function (d) { return dayLegs(d).total; };

  // Keo tha: tha len hang muc khac de dat truoc no, tha vao vung trong cua ngay de dua xuong cuoi ngay do (doi ngay neu khac ngay).
  var dragKey = null;
  var clearDrop = function () { [].forEach.call(document.querySelectorAll('.is-drop-before,.is-drop-day,.is-dragging'), function (x) { x.classList.remove('is-drop-before', 'is-drop-day', 'is-dragging'); }); };
  $('pe-days-list').addEventListener('dragstart', function (e) { var li = e.target.closest && e.target.closest('li.pe-it[data-k]'); if (!li) return; dragKey = li.dataset.k; li.classList.add('is-dragging'); e.dataTransfer.effectAllowed = 'move'; try { e.dataTransfer.setData('text/plain', dragKey); } catch (x) { } });
  $('pe-days-list').addEventListener('dragover', function (e) {
    if (!dragKey) return; var card = e.target.closest('.pe-daycard'); if (!card) return; e.preventDefault();
    [].forEach.call(document.querySelectorAll('.is-drop-before,.is-drop-day'), function (x) { x.classList.remove('is-drop-before', 'is-drop-day'); });
    var li = e.target.closest('li.pe-it[data-k]'); if (li && li.dataset.k !== dragKey && !isStay(find(li.dataset.k))) li.classList.add('is-drop-before'); else card.classList.add('is-drop-day');
  });
  $('pe-days-list').addEventListener('dragend', function () { dragKey = null; clearDrop(); });
  $('pe-days-list').addEventListener('drop', function (e) {
    if (!dragKey) return; e.preventDefault(); var it = find(dragKey), card = e.target.closest('.pe-daycard'); dragKey = null; clearDrop(); if (!it || !card) return;
    var d = +card.dataset.day, li = e.target.closest('li.pe-it[data-k]'), target = li ? find(li.dataset.k) : null, snap = snapshot(), from = it.day;
    if (isStay(it) || !target || target === it || isStay(target)) {
      if (d === from && !target) return;
      if (isStay(it) || d !== from) { it.day = d; if (!isStay(it) && it.time && st.items.some(function (x) { return x !== it && x.day === d && x.time === it.time && !isStay(x); })) it.time = nextFree(d) || null; }
      else return;
    } else {
      var list = dayOrder(d).filter(function (x) { return x !== it; }); list.splice(list.indexOf(target), 0, it);
      applyOrder(d, list);
    }
    touch(); refresh(); undoBar(from !== d ? 'Đã chuyển “' + it.content + '” sang Ngày ' + d + '.' : 'Đã đổi thứ tự trong Ngày ' + d + '.', function () { restore(snap); });
  });

  // ---------- goi y lich cho ngay trong
  // Diem den cua ngay: chia deu cac ngay cho cac diem den theo thu tu (chuyen nhieu diem den).
  var destFor = function (d) { return st.dests[Math.min(st.dests.length - 1, Math.floor((d - 1) * st.dests.length / days()))] || { name: '' }; };
  // Goi y: chon noi danh gia cao VA gan nhau (quanh cho o dem truoc, hoac cum diem tot nhat cua diem den),
  // xep gio noi tiep co tinh thoi gian di duong va gio mo cua, nen khong sinh ra "khong kip di"; dem chua co cho o thi goi y luon cho o gan do.
  var SUG_NEAR = [3, 5, 8]; // km toi da giua hai cho lien tiep, noi dan khi thieu lua chon
  var SUG_R = 8; // ban kinh lay ung vien quanh moc
  var sugGet = function (dest, group, n, box) {
    var p = new URLSearchParams(); if (dest.areaId) p.set('Area', dest.areaId); else p.set('Region', dest.name);
    if (group) p.set('Group', group); p.set('Page', n);
    if (box) { p.set('South', box[0]); p.set('West', box[1]); p.set('North', box[2]); p.set('East', box[3]); }
    return plain('/api/lapkehoach/goi-y?' + p.toString()).then(function (r) { return r.items || []; }).catch(function () { return []; });
  };
  var sugGoong = function (dest, group) { return plain('/api/lapkehoach/goong-goi-y?group=' + group + '&kind=&q=&destination=' + encodeURIComponent(dest.name)).then(function (rows) { return (rows || []).filter(sugNamed).map(function (g) { return { name: g.name, group: group, serviceId: null, placeId: null, priceFrom: null, lat: g.lat, lng: g.lng, rating: null, reviews: 0, saved: false, goong: true }; }); }).catch(function () { return []; }); };
  // Quan an / cho o that tu ban do Goong quanh mot toa do (ban kinh 10 km): bu khi du lieu website thieu.
  // Ten chi la nhan chung ("nha hang", "Khách sạn") hoac qua ngan: khong phai mot noi cu the.
  var sugNamed = function (g) { var n = (g.name || '').normalize('NFD').replace(/[̀-ͯ]/g, '').replace(/đ/gi, 'd').toLowerCase().trim(); return n.length >= 6 && !/^(nha hang|quan an|quan|khach san|hotel|nha nghi|homestay|restaurant|cafe|ca phe)$/.test(n); };
  var sugAround = function (kind, group, c) { return plain('/api/lapkehoach/gan-day?kind=' + kind + '&lat=' + c.lat + '&lng=' + c.lng).then(function (rows) { return (rows || []).filter(sugNamed).map(function (g) { return { name: g.name, group: group, serviceId: null, placeId: null, priceFrom: null, lat: g.lat, lng: g.lng, rating: null, reviews: 0, saved: false, goong: true }; }); }).catch(function () { return []; }); };
  var sugBox = function (c) { var dLat = SUG_R / 110.5, dLng = SUG_R / (111.32 * Math.cos(c.lat * Math.PI / 180)); return [c.lat - dLat, c.lng - dLng, c.lat + dLat, c.lng + dLng]; };
  var sugCat = function (lists) { var all = [].concat.apply([], lists), seen = {}; return all.filter(function (s) { var key = (s.serviceId || '') + '|' + (s.placeId || '') + '|' + s.name.trim().toLowerCase(); if (seen[key]) return false; seen[key] = 1; return true; }); };
  // Diem chat luong: da luu > dich vu dat duoc > diem danh gia (co so luot) > thu tu may chu (da xep nguon bien soan, anh, mo ta).
  var sugQuality = function (list) { list.forEach(function (s, n) { s.q = (s.saved ? 1.2 : 0) + (s.serviceId ? .8 : 0) + (s.rating ? (s.rating - 3) * .6 + Math.min(s.reviews || 0, 30) / 40 : 0) + (s.goong ? 0 : .6 * (1 - n / Math.max(1, list.length))); }); return list; };
  var sugUsed = function (s, skip) { var nm = s.name.trim().toLowerCase(); return st.items.some(function (i) { return skip.indexOf(i) < 0 && ((s.serviceId && i.serviceId === s.serviceId) || (s.placeId && !s.serviceId && i.placeId === s.placeId) || (i.content || '').trim().toLowerCase() === nm); }); };
  var nightOpen = function (night) { return !st.items.some(function (i) { return isStay(i) && i.day <= night; }) && !st.bookings.some(function (b) { var f = rel(b.from), e = rel(b.to); return b.group === 'Stay' && f <= night && (e > night || (f === e && f === night)); }); };
  var centreOf = function (list) { var g = list.filter(function (i) { return i.lat != null; }); if (!g.length) return null; return { lat: g.reduce(function (t, i) { return t + i.lat; }, 0) / g.length, lng: g.reduce(function (t, i) { return t + i.lng; }, 0) / g.length }; };
  // Moc cua diem den khi chua co cho o: diem tot co nhieu diem tot va quan an khac trong ban kinh 3 km nhat.
  var findAnchor = function (dest) {
    return Promise.all([sugGet(dest, 'Place', 1), sugGet(dest, 'Place', 2), sugGet(dest, 'Experience', 1), sugGet(dest, 'Eat', 1), sugGet(dest, 'Eat', 2)]).then(function (r) {
      var sights = sugQuality(sugCat([r[0], r[1], r[2]])).filter(function (s) { return s.lat != null; }), eats = sugQuality(sugCat([r[3], r[4]])).filter(function (s) { return s.lat != null; });
      var best = null, bestScore = -1e9;
      sights.slice(0, 40).forEach(function (s) {
        var ns = sights.filter(function (o) { return o !== s && km(s, o) <= 3; }), ne = eats.filter(function (o) { return km(s, o) <= 3; });
        var score = s.q * 2 + Math.min(ns.length, 4) * 1.2 + Math.min(ne.length, 3) * .8 + ns.slice(0).sort(function (a, b) { return b.q - a.q; }).slice(0, 2).reduce(function (t, o) { return t + o.q; }, 0);
        if (score > bestScore) { bestScore = score; best = s; }
      });
      return best;
    });
  };
  // Chon cho o cho dem `night` gan `centre`; tra ve hang muc da them (hoac null).
  var pickStay = function (night, centre, skip) {
    var dest = destFor(night);
    return Promise.all([sugGet(dest, 'Stay', 1, sugBox(centre)), sugGet(dest, 'Stay', 2, sugBox(centre)), sugAround('LuuTru', 'Stay', centre), sugGoong(dest, 'Stay')]).then(function (r) {
      var list = sugCat([sugQuality(sugCat([r[0], r[1]])), sugQuality(sugCat([r[2], r[3]]))]).filter(function (s) { return s.lat != null && !sugUsed(s, skip || []); }), choice = null;
      for (var k = 0; k < SUG_NEAR.length && !choice; k++) { var bestV = -1e9; list.forEach(function (s) { var dist = km(centre, s); if (dist > SUG_NEAR[k]) return; var v = s.q - dist * .35; if (v > bestV) { bestV = v; choice = { s: s, dist: dist }; } }); }
      if (!choice) return null;
      var s = choice.s, it = { k: 'k' + (++seq), id: 0, day: night, time: null, content: s.name, cost: null, serviceId: s.serviceId || null, placeId: s.placeId || null, kind: 'Stay', duration: null, hours: null, nightly: s.priceFrom != null ? s.priceFrom : null, lat: s.lat, lng: s.lng };
      st.items.push(it); it.dist = choice.dist; return it;
    });
  };
  // Goi y mot ngay. Ngay da co hang muc (goi y lai): thay cac hang muc khong phai cho o cua ngay do, Hoan tac tra lai nhu cu.
  var suggestDay = function (d, btn) {
    var dest = destFor(d); if (!dest.name) return toast('Chọn điểm đến trước.');
    var label = btn ? btn.lastChild.textContent : '', done = function () { if (btn) { btn.disabled = false; btn.lastChild.textContent = label; } };
    var snap = snapshot(), old = st.items.filter(function (i) { return i.day === d && !isStay(i); });
    var isSight = function (s) { return s.group === 'Place' || s.group === 'Experience'; };
    var home = st.items.filter(function (i) { return isStay(i) && i.day <= d && i.lat != null; }).sort(function (a, b) { return b.day - a.day; })[0] || null;
    if (btn) { btn.disabled = true; btn.lastChild.textContent = 'Đang tìm gợi ý…'; }
    (home ? Promise.resolve(home) : findAnchor(dest)).then(function (anchor) {
      if (!anchor) { done(); return toast('Chưa có đủ địa điểm có vị trí trên bản đồ ở ' + dest.name + ' để gợi ý. Hãy thêm thủ công.'); }
      var box = sugBox(anchor);
      return Promise.all([sugGet(dest, 'Place', 1, box), sugGet(dest, 'Place', 2, box), sugGet(dest, 'Experience', 1, box), sugGet(dest, 'Eat', 1, box), sugGet(dest, 'Eat', 2, box), sugAround('AnUong', 'Eat', anchor), sugGoong(dest, 'Eat')]).then(function (r) {
        var sights = sugQuality(sugCat([r[0], r[1], r[2]])).filter(function (s) { return s.lat != null && !sugUsed(s, old); });
        var eats = sugQuality(sugCat([r[3], r[4]])).filter(function (s) { return s.lat != null && !sugUsed(s, old); });
        if (eats.length < 4) eats = sugCat([eats, sugQuality(sugCat([r[5], r[6]])).filter(function (s) { return s.lat != null && km(anchor, s) <= SUG_R && !sugUsed(s, old); })]);
        // Xep lich noi tiep. Moi cho: bat dau = max(gio du kien, xong cho truoc + duong di), lam tron 15 phut;
        // phai mo cua dung luc do va xong truoc gio dong; bua an phai roi vao khung gio an.
        var slots = [{ sight: true, at: 8 * 60 + 30, last: 11 * 60 }, { sight: false, at: 11 * 60 + 30, last: 13 * 60 + 30 }, { sight: true, at: 13 * 60 + 30, last: 16 * 60 + 30 }, { sight: false, at: 18 * 60, last: 20 * 60 + 30 }];
        var cur = home || anchor, free = null, picked = [], maxLeg = 0;
        slots.forEach(function (slot) {
          var pool = (slot.sight ? sights : eats).filter(function (s) { var nm = s.name.trim().toLowerCase(); return picked.every(function (p) { return p.s !== s && p.s.name.trim().toLowerCase() !== nm; }); }), choice = null;
          for (var k = 0; k < SUG_NEAR.length && !choice; k++) {
            var lim = SUG_NEAR[k], bestV = -1e9;
            pool.forEach(function (s) {
              var dist = km(cur, s); if (dist == null || dist > lim) return;
              var dur = s.duration || DEF_DUR[slot.sight ? s.group : 'Eat'] || 60, travel = Math.max(dist > .3 ? 10 : 0, estTravel(dist) || 0);
              var start = Math.ceil(Math.max(slot.at, free == null ? 0 : free + travel) / 15) * 15, h = normHours(s);
              if (h && h.open && h.close && h.open !== h.close && hm(h.open) < hm(h.close) && start < hm(h.open)) start = Math.ceil(hm(h.open) / 15) * 15;
              if (start > slot.last) return;
              if (hoursProblem({ day: d, time: clock(start), duration: dur, hours: h })) return;
              var v = s.q - dist * .35; if (v > bestV) { bestV = v; choice = { s: s, start: start, dur: dur, dist: picked.length || home ? dist : 0 }; }
            });
          }
          if (!choice) return;
          picked.push(choice); maxLeg = Math.max(maxLeg, choice.dist); cur = choice.s; free = choice.start + choice.dur;
        });
        if (!picked.length) { done(); return toast('Chưa tìm được nơi đang mở cửa và gần nhau ở ' + dest.name + '. Hãy thêm thủ công.'); }
        st.items = st.items.filter(function (i) { return old.indexOf(i) < 0; });
        picked.forEach(function (c) { var s = c.s; st.items.push({ k: 'k' + (++seq), id: 0, day: d, time: clock(c.start), content: s.name, cost: s.priceFrom != null ? s.priceFrom : null, serviceId: s.serviceId || null, placeId: s.placeId || null, kind: s.group === 'Other' ? null : s.group, duration: c.dur, hours: normHours(s), lat: s.lat, lng: s.lng }); });
        var nS = picked.filter(function (c) { return isSight(c.s); }).length, nE = picked.length - nS;
        var msg = 'Ngày ' + d + ': ' + (nS ? nS + ' nơi tham quan' : '') + (nS && nE ? ' và ' : '') + (nE ? nE + ' bữa ăn' : '') + ' gần nhau, chặng xa nhất khoảng ' + (maxLeg < 1 ? 'dưới 1' : Math.round(maxLeg * 10) / 10) + ' km.' + (picked.length < 4 ? ' Quanh đây không đủ nơi phù hợp nên chỉ gợi ý chừng này.' : '');
        // Dem nay chua co cho o: chon cho o tot gan cac diem vua xep (it phai di lai nhat).
        var needStay = d < days() && nightOpen(d);
        return (needStay ? pickStay(d, centreOf(picked.map(function (c) { return c.s; })) || anchor, old) : Promise.resolve(null)).then(function (stay) {
          done(); touch(); refresh();
          if (stay) msg += ' Thêm chỗ ở “' + stay.content + '” cách các điểm khoảng ' + (stay.dist < 1 ? 'dưới 1' : Math.round(stay.dist * 10) / 10) + ' km.';
          else if (needStay) msg += ' Chưa tìm được chỗ ở gần đây, hãy thêm thủ công.';
          undoBar(msg, function () { restore(snap); });
        });
      });
    }).catch(function () { done(); toast('Không tải được gợi ý. Thử lại sau.'); });
  };
  // Goi y rieng cho o cho mot dem (tu canh bao "Dem N chua co cho o"): gan cac hang muc cua ngay do / ngay sau.
  var suggestStay = function (night, btn) {
    var dest = destFor(night); if (!dest.name) return toast('Chọn điểm đến trước.');
    var snap = snapshot(), label = btn ? btn.textContent : '';
    var c = centreOf(st.items.filter(function (i) { return i.day === night && !isStay(i); })) || centreOf(st.items.filter(function (i) { return i.day === night + 1 && !isStay(i); }));
    if (btn) { btn.disabled = true; btn.textContent = 'Đang tìm…'; }
    (c ? Promise.resolve(c) : findAnchor(dest)).then(function (centre) {
      if (!centre) return null;
      return pickStay(night, centre, []);
    }).then(function (stay) {
      if (btn) { btn.disabled = false; btn.textContent = label; }
      if (!stay) return toast('Chưa tìm được chỗ ở có vị trí trên bản đồ ở ' + dest.name + '. Hãy thêm thủ công.');
      touch(); refresh();
      undoBar('Đêm ' + night + ': thêm chỗ ở “' + stay.content + '”, cách các điểm trong ngày khoảng ' + (stay.dist < 1 ? 'dưới 1' : Math.round(stay.dist * 10) / 10) + ' km.', function () { restore(snap); });
    }).catch(function () { if (btn) { btn.disabled = false; btn.textContent = label; } toast('Không tải được gợi ý. Thử lại sau.'); });
  };

  // ---------- tam tinh + canh bao
  var warnings = function () {
    var w = [], marks = {}, n = days(), s0 = $('pe-start').value;
    var total = st.items.reduce(function (s, i) { return s + (covered(i) ? 0 : (i.cost || 0)); }, 0) + st.bookings.reduce(function (s, b) { return s + (b.cost || 0); }, 0);
    st.bookings.forEach(function (b) { if (rel(b.from) < 1 || rel(b.to) > n) w.push({ t: '“' + b.name + '” đã đặt cho ' + fmt(b.from) + (b.to !== b.from ? '–' + fmt(b.to) : '') + ', nằm ngoài ngày đi. Lưu sẽ bị chặn: đổi ngày yêu cầu trước.', d: 0 }); });
    if (st.items.length === 0 && st.bookings.length === 0) return { list: w, total: total, marks: marks };
    if (st.budget != null && st.budget > 0 && total > st.budget) w.push({ t: 'Tạm tính vượt ngân sách ' + money(total - st.budget) + '.', d: 0 });
    for (var d = 1; d <= n; d++) if (!st.items.some(function (i) { return i.day === d; }) && !st.bookings.some(function (b) { return rel(b.from) <= d && rel(b.to) >= d; })) w.push({ t: 'Ngày ' + d + ' chưa có hạng mục nào.', d: d, fix: 'day', n: d });
    // Chong gio: bat dau truoc khi hang muc truoc xong (theo thoi luong) cong thoi gian di chuyen, hoac trung dung mot gio.
    for (var d2 = 1; d2 <= n; d2++) {
      var prev = null, prevEnd = null, blocker = null, lastGeo = null;
      // Don da dat co gio (chua co hang muc tuong ung) cung chiem cho trong ngay.
      st.items.filter(function (i) { return i.day === d2 && i.time && !isStay(i); }).concat(st.bookings.filter(function (b) { return b.time && rel(b.from) === d2 && bookedRow(b); }).map(function (b) { return { k: 'b' + b.id, time: b.time, duration: b.duration, content: b.name + ' (đã đặt)' }; })).sort(function (a, b) { return hm(a.time) - hm(b.time); }).forEach(function (i) {
        var t = hm(i.time), est = i.travel == null ? estTravel(km(lastGeo, i)) : null, travel = i.travel != null ? i.travel : (est >= 15 ? est : 0);
        if (i.lat != null) lastGeo = i;
        if (prev && prev.time === i.time) { w.push({ t: 'Ngày ' + d2 + ': “' + prev.content + '” và “' + i.content + '” cùng lúc ' + i.time + '.', d: d2 }); marks[i.k] = 'Trùng giờ'; }
        else if (prevEnd != null && t < prevEnd) { w.push({ t: 'Ngày ' + d2 + ': “' + i.content + '” lúc ' + i.time + ' bắt đầu khi “' + blocker.content + '” chưa xong (' + clock(prevEnd) + ').', d: d2 }); marks[i.k] = 'Chồng giờ'; }
        else if (prevEnd != null && travel && t < prevEnd + travel) { w.push({ t: 'Ngày ' + d2 + ': từ “' + blocker.content + '” (xong ' + clock(prevEnd) + ') đến “' + i.content + '” cần ' + (i.travel != null ? i.travel + ' phút' : 'khoảng ' + travel + ' phút (ước tính)') + ' đi đường, không kịp ' + i.time + '.', d: d2 }); marks[i.k] = 'Không kịp đi'; }
        if (i.duration && (prevEnd == null || t + i.duration > prevEnd)) { prevEnd = t + i.duration; blocker = i; }
        prev = i;
      });
    }
    // Gio trong lich lech gio cua don da dat cung dich vu.
    st.items.forEach(function (i) { if (!i.serviceId || !i.time) return; st.bookings.forEach(function (b) { if (b.time && b.serviceId === i.serviceId && i.day >= rel(b.from) && i.day <= rel(b.to) && b.time !== i.time) { w.push({ t: 'Ngày ' + i.day + ': lịch ghi “' + i.content + '” lúc ' + i.time + ' nhưng đơn đã đặt lúc ' + b.time + '.', d: i.day }); marks[i.k] = 'Lệch giờ đơn'; } }); });
    // Hang muc gan dich vu da co don, nhung don dat cho ngay khac: lich va don lech ngay.
    st.items.forEach(function (i) { if (!i.serviceId || covered(i)) return; var b = st.bookings.filter(function (x) { return x.serviceId === i.serviceId; })[0]; if (b) { w.push({ t: 'Ngày ' + i.day + ': “' + i.content + '” nhưng đơn đã đặt cho ' + fmt(b.from) + (b.to !== b.from ? '–' + fmt(b.to) : '') + '. Chuyển hạng mục về đúng ngày hoặc gửi đề nghị đổi ngày đơn.', d: i.day }); marks[i.k] = 'Lệch ngày đơn'; } });
    // Di xa trong ngay: mot chang tren 60 km hoac ca ngay tren 150 km (duong chim bay).
    for (var d3 = 1; d3 <= n; d3++) { var g = dayLegs(d3), far = g.legs.filter(function (l) { return l.km > 60; })[0]; if (far) w.push({ t: 'Ngày ' + d3 + ': từ “' + far.a.content + '” đến “' + far.b.content + '” khoảng ' + Math.round(far.km) + ' km đường chim bay, mất nhiều giờ đi đường. Cân nhắc chuyển sang ngày khác.', d: d3 }); else if (g.total > 150) w.push({ t: 'Ngày ' + d3 + ': tổng quãng đường khoảng ' + Math.round(g.total) + ' km, khá dày cho một ngày.', d: d3 }); }
    st.bookings.forEach(function (b) { if (!b.time && b.group !== 'Stay') w.push({ t: '“' + b.name + '” đã đặt nhưng chưa có giờ — hỏi cơ sở.', d: Math.max(1, rel(b.from)) }); });
    st.items.forEach(function (i) { var p = hoursProblem(i); if (p) { w.push({ t: 'Ngày ' + i.day + ': “' + i.content + '” — nơi này ' + p + '.', d: i.day }); marks[i.k] = marks[i.k] || 'Giờ đóng cửa'; } });
    if (n >= 2) for (var night = 1; night < n; night++) if (!st.items.some(function (i) { return isStay(i) && i.day <= night; }) && !st.bookings.some(function (b) { var f = rel(b.from), e = rel(b.to); return b.group === 'Stay' && f <= night && (e > night || (f === e && f === night)); })) w.push({ t: 'Đêm ' + night + ' (Ngày ' + night + ' sang Ngày ' + (night + 1) + ') chưa có chỗ ở.', d: night, fix: 'stay', n: night });
    return { list: w, total: total, marks: marks };
  };
  var summary = function () {
    var r = warnings(), b = st.budget;
    $('pe-total').textContent = money(r.total);
    var bk = st.bookings.reduce(function (s, b) { return s + (b.cost || 0); }, 0); $('pe-booked').hidden = !st.bookings.length; $('pe-booked').textContent = 'gồm ' + money(bk) + ' của ' + st.bookings.length + ' dịch vụ đã đặt'; $('pe-of').textContent = b ? 'trên ' + money(b) : 'chưa đặt ngân sách';
    var f = $('pe-meter-fill'); f.style.width = b ? Math.min(100, r.total / b * 100) + '%' : '0%'; f.className = b && r.total > b ? 'over' : '';
    var wb = $('pe-warnbtn'); wb.hidden = r.list.length === 0; wb.innerHTML = ic('l-triangle-alert') + r.list.length + ' cảnh báo';
    $('pe-warnwrap').hidden = r.list.length === 0; $('pe-warnhead').innerHTML = ic('l-triangle-alert') + 'Cần xem lại (' + r.list.length + ')';
    $('pe-warnside').innerHTML = r.list.map(function (x) { return '<li>' + (x.d ? '<a href="#pe-day-' + x.d + '">' + esc(x.t) + '</a>' : esc(x.t)) + (x.fix && st.dests.length ? ' <button type="button" class="pe-warnfix" data-fix="' + x.fix + '" data-n="' + x.n + '">' + (x.fix === 'stay' ? 'Gợi ý chỗ ở' : 'Gợi ý lịch') + '</button>' : '') + '</li>'; }).join('');
    infoSum();
    $('pe-warnlist').innerHTML = r.list.map(function (x) { return '<li' + (x.d && !x.fix ? ' data-d="' + x.d + '" tabindex="0" role="button"' : '') + '>' + esc(x.t) + (x.fix && st.dests.length ? ' <button type="button" class="pe-warnfix" data-fix="' + x.fix + '" data-n="' + x.n + '">' + (x.fix === 'stay' ? 'Gợi ý chỗ ở' : 'Gợi ý lịch') + '</button>' : '') + '</li>'; }).join('');
    if (!r.list.length) $('pe-warnlist').hidden = true;
  };
  $('pe-warnbtn').addEventListener('click', function () { var l = $('pe-warnlist'); l.hidden = !l.hidden; this.setAttribute('aria-expanded', String(!l.hidden)); });
  var warnFix = function (e) { var b = e.target.closest('[data-fix]'); if (!b) return false; e.preventDefault(); e.stopPropagation(); var n = +b.dataset.n; if (b.dataset.fix === 'stay') suggestStay(n, b); else { var c = $('pe-day-' + n); if (c) c.scrollIntoView({ behavior: 'smooth', block: 'center' }); suggestDay(n, null); } return true; };
  $('pe-warnside').addEventListener('click', function (e) { warnFix(e); });
  $('pe-warnlist').addEventListener('click', function (e) { if (warnFix(e)) return; var li = e.target.closest('li[data-d]'); if (!li) return; var c = $('pe-day-' + li.dataset.d); if (c) c.scrollIntoView({ behavior: 'smooth', block: 'center' }); $('pe-warnlist').hidden = true; });
  $('pe-warnlist').addEventListener('keydown', function (e) { if ((e.key === 'Enter' || e.key === ' ') && e.target.closest('li[data-d]')) { e.preventDefault(); e.target.click(); } });
  var refresh = function () { restay(); renderDay(); summary(); };

  // ---------- luu
  $('pe-save').addEventListener('click', function () {
    var btn = this; showError('');
    var pending = $('pe-dest').value.trim(); if (pending) { addDest({ name: pending }); $('pe-dest').value = ''; }
    var name = $('pe-name').value.trim(), dest = destText(), start = $('pe-start').value;
    // Bao mot lan tat ca muc con thieu (khong bat nguoi dung bam Luu nhieu lan moi biet het), danh dau tung o.
    var missing = [['pe-name', !name, 'tên chuyến đi'], ['pe-dest', !dest, 'điểm đến'], ['pe-start', !start, 'ngày đi']];
    missing.forEach(function (m) { var f = shown(m[0]); if (m[1]) f.setAttribute('aria-invalid', 'true'); else f.removeAttribute('aria-invalid'); });
    var lack = missing.filter(function (m) { return m[1]; });
    if (lack.length) { openInfo(true); shown(lack[0][0]).focus(); return showError('Còn thiếu ' + lack.map(function (m) { return m[2]; }).join(', ') + '. Điền đủ các ô có dấu * rồi lưu lại.'); }
    var body = { id: st.id, name: name, destination: dest, start: start, days: days(), budget: st.budget > 0 ? st.budget : null, notes: Object.keys(st.notes).filter(function (k) { return +k <= days() && (st.notes[k] || '').trim(); }).map(function (k) { return { day: +k, text: st.notes[k] }; }), items: st.items.map(function (i) { return { id: i.id || 0, day: i.day, time: i.time || null, content: i.content, cost: i.cost == null ? null : i.cost, serviceId: i.serviceId || null, placeId: i.placeId || null, duration: i.duration || null, kind: !i.serviceId && !i.placeId ? (i.kind || null) : null, lat: !i.serviceId && !i.placeId && i.lat != null ? i.lat : null, lng: !i.serviceId && !i.placeId && i.lng != null ? i.lng : null }; }) };
    btn.disabled = true; btn.textContent = 'Đang lưu…';
    api('/api/lapkehoach', 'POST', body).then(function (r) { dirty = false; location.href = '/Plans/Detail/' + r.id; }).catch(function (e) { btn.disabled = false; btn.textContent = 'Lưu kế hoạch'; showError(e.message); });
  });
  // O ngay hien thi la o chu dd/mm/yyyy (pe-start-vn) dat canh o date an.
  function shown(id) { return $(id + '-vn') || $(id); }
  var clearMark = function (id) {
    shown(id).removeAttribute('aria-invalid');
    if (/^Còn thiếu/.test($('pe-error').textContent) && !document.querySelector('#pe [aria-invalid="true"]')) showError('');
  };
  ['pe-name', 'pe-dest', 'pe-start', 'pe-start-vn'].forEach(function (id) { var f = $(id); if (!f) return; var base = id.replace(/-vn$/, ''); f.addEventListener('input', function () { clearMark(base); }); f.addEventListener('change', function () { clearMark(base); }); });
  window.addEventListener('beforeunload', function (e) { if (dirty) { e.preventDefault(); e.returnValue = ''; } });
  $('pe-cancel').addEventListener('click', function (e) {
    if (!dirty) return;
    e.preventDefault(); var href = this.href;
    window.htConfirm('Bỏ những gì bạn vừa sửa? Các thay đổi chưa lưu sẽ mất.', { ok: 'Bỏ thay đổi', cancel: 'Sửa tiếp' }).then(function (ok) { if (!ok) return; dirty = false; location.href = href; });
  });

  // ---------- khoi tao
  $('pe-name').value = st.name || ''; $('pe-start').value = st.start || ''; $('pe-days').value = st.days || 3; st.days = days();
  if (st.budget === undefined) st.budget = null;
  st.bookings.forEach(function (b) { b.from = shift(st0, b.day - 1); b.to = shift(st0, b.endDay - 1); });
  st.items.forEach(function (i) { if (isStay(i) && i.cost != null) i.nightly = i.cost / nightsAt(i.day, i.k); });
  budgetChips(); startChips(); renderDests(); refresh();
})();
