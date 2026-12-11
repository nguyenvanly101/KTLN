// Khung "Duong di hom nay" (cot chinh trang Hom nay). Dang di: mac dinh chi tinh cac diem con lai, bat dau tu vi tri hien tai.
// Theo doi vi tri truc tiep (khi da khoi hanh): cham xanh di chuyen tren ban do, khoang cach den diem tiep theo cap nhat lien tuc,
// di xa hon 400 m thi tinh lai duong (toi da moi 90 giay). Vi tri chi dung trong trinh duyet va de tinh duong, khong luu lai.
// Phan ve dung chung o route-core.js.
(function () {
  'use strict';
  var R = window.htRoute; var box = document.getElementById('today-route'); if (!box || !R) return;
  var out = box.querySelector('.dr-out'), btn = box.querySelector('[data-route]'), modeSel = box.querySelector('[data-mode]'), scopeSel = box.querySelector('[data-scope]');
  var nextId = +box.dataset.next || 0, map = null, shown = false, here = null, last = null;
  var canLive = box.dataset.live === '1', KEY = 'ht-live-' + box.dataset.plan, watchId = null, pos = null, dot = null, ring = null, follow = true, lastFetch = 0, liveBar = null, nextPt = null;
  var dist = function (a, b) { var r = Math.PI / 180, dLat = (b.lat - a.lat) * r, dLng = (b.lng - a.lng) * r, x = Math.pow(Math.sin(dLat / 2), 2) + Math.cos(a.lat * r) * Math.cos(b.lat * r) * Math.pow(Math.sin(dLng / 2), 2); return 12742 * Math.asin(Math.sqrt(x)); };

  var render = function (d, note) {
    if (map) { map.remove(); map = null; }
    var pts = d.points || [];
    if (pts.length < 2) {
      out.innerHTML = '<p class="dr-note">' + (pts.length === 0 ? (d.doneCount ? 'Không còn điểm dừng nào có vị trí cần đi.' : 'Hôm nay chưa có điểm dừng nào có vị trí. Chọn điểm dừng từ danh sách gợi ý trong phần Sửa lịch trình để có vị trí.') : 'Cần thêm ít nhất một điểm nữa để tính đường đi.') + '</p>';
      return;
    }
 out.innerHTML = (note ? '<p class="dr-note">' + R.esc(note) + '</p>' : '') + R.summary(d);
    last = d;
    var nx = pts.find(function (p) { return p.kind === 'item' && !p.done && p.activityId === nextId; }) || pts.find(function (p) { return p.kind === 'item' && !p.done; });
    if (nx) {
      // Dan duong ngay tren trang (navigate.js), tu vi tri hien tai.
      var go = document.createElement('button'); go.type = 'button'; go.className = 'btn btn-lime dr-go';
      go.addEventListener('click', function () { if (window.htNavigate) window.htNavigate({ lat: nx.lat, lng: nx.lng, name: nx.name }); else location.href = R.dirUrl(nx); });
      go.textContent = 'Chỉ đường đến ' + nx.name; out.appendChild(go);
    }
    var sg = R.suggestBox(d, box.dataset.plan); if (sg) out.appendChild(sg);
    var mapEl = document.createElement('div'); mapEl.className = 'dr-map'; out.appendChild(mapEl);
    out.insertAdjacentHTML('beforeend', R.stops(d, { nextId: nx && nx.activityId }));
    var fill = R.fillBox(d, box.dataset.plan); if (fill) out.appendChild(fill);
    nextPt = nx || null;
    if (watchId != null) out.insertBefore(liveStatus(), mapEl);
    R.drawMap(mapEl, d, { hideHere: watchId != null }).then(function (m) {
      map = m; dot = ring = null;
      if (watchId != null) { m.on('dragstart', function () { follow = false; paintLive(); }); placeDot(); }
    }).catch(function () { mapEl.remove(); });
  };
  // ----- theo doi vi tri truc tiep
  var liveStatus = function () {
    liveBar = document.createElement('div'); liveBar.className = 'dr-live'; liveBar.setAttribute('role', 'status');
    liveBar.innerHTML = '<span class="dr-live-dot" aria-hidden="true"></span><span class="dr-live-text">Đang lấy vị trí…</span><button type="button" class="btn btn-small btn-outline" data-follow hidden>Về vị trí của tôi</button>';
    liveBar.querySelector('[data-follow]').addEventListener('click', function () { follow = true; placeDot(); paintLive(); });
    paintLive(); return liveBar;
  };
  var paintLive = function () {
    if (!liveBar) return;
    var t = liveBar.querySelector('.dr-live-text'), b = liveBar.querySelector('[data-follow]');
    if (!pos) { t.textContent = 'Đang lấy vị trí…'; b.hidden = true; return; }
    var at = new Date(pos.at).toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit', second: '2-digit' });
    var k = nextPt ? dist(pos, nextPt) : null;
    t.textContent = 'Vị trí của bạn · cập nhật ' + at + (pos.acc > 150 ? ' · sai số khoảng ' + Math.round(pos.acc) + ' m' : '') +
      (nextPt ? ' · cách “' + nextPt.name + '” ' + (k < 1 ? Math.round(k * 1000) + ' m' : R.fmtKm(k)) + (k < 0.15 ? ', bạn đã tới nơi' : '') : '');
    b.hidden = follow;
  };
  var placeDot = function () {
    if (!map || !pos || !window.L) return;
    var ll = [pos.lat, pos.lng];
    if (!dot) {
      ring = L.circle(ll, { radius: pos.acc, color: '#2563eb', weight: 1, fillColor: '#2563eb', fillOpacity: .12, interactive: false }).addTo(map);
      dot = L.marker(ll, { zIndexOffset: 1000, keyboard: false, title: 'Vị trí của bạn', icon: L.divIcon({ className: 'dr-me', html: '<span></span>', iconSize: [22, 22], iconAnchor: [11, 11] }) }).addTo(map);
    } else { dot.setLatLng(ll); ring.setLatLng(ll); ring.setRadius(pos.acc); }
    if (follow) map.panTo(ll, { animate: true });
  };
  var onPos = function (p) {
    pos = { lat: +p.coords.latitude.toFixed(6), lng: +p.coords.longitude.toFixed(6), acc: p.coords.accuracy || 0, at: p.timestamp || Date.now() };
    var moved = here ? dist(here, pos) : Infinity;
    if (!shown || (moved > 0.4 && Date.now() - lastFetch > 90000)) { here = pos; lastFetch = Date.now(); run(true); }
    else { placeDot(); paintLive(); }
  };
  var onErr = function (e) {
    stopLive(); localStorage.removeItem(KEY);
    out.hidden = false; out.insertAdjacentHTML('afterbegin', '<p class="dr-note">' + (e && e.code === 1 ? 'Trình duyệt đang chặn định vị cho trang này. Cho phép định vị trong cài đặt trình duyệt rồi bấm Theo dõi vị trí lại.' : 'Không lấy được vị trí lúc này. Thử lại sau.') + '</p>');
  };
  var liveBtn = null;
  var startLive = function () {
    if (!navigator.geolocation) return onErr({});
    if (watchId != null) return;
    follow = true; localStorage.setItem(KEY, '1'); box.dataset.tracking = '1';
    watchId = navigator.geolocation.watchPosition(onPos, onErr, { enableHighAccuracy: true, maximumAge: 15000, timeout: 30000 });
    if (scopeSel) scopeSel.value = 'left';
    liveBtn.textContent = 'Dừng theo dõi'; liveBtn.setAttribute('aria-pressed', 'true');
    out.hidden = false; if (!shown) out.innerHTML = '<p class="dr-note" role="status">Đang lấy vị trí của bạn…</p>';
  };
  var stopLive = function () {
    if (watchId != null) navigator.geolocation.clearWatch(watchId); watchId = null; delete box.dataset.tracking;
    if (dot && map) { map.removeLayer(dot); map.removeLayer(ring); } dot = ring = null; pos = null;
    if (liveBar) { liveBar.remove(); liveBar = null; }
    if (liveBtn) { liveBtn.textContent = 'Theo dõi vị trí'; liveBtn.setAttribute('aria-pressed', 'false'); }
  };
  var load = function (opt, note) {
    return R.fetch(box.dataset.plan, box.dataset.day, modeSel.value, opt).then(function (d) { render(d, note); });
  };
  var run = function (quiet) {
    out.hidden = false; if (!quiet || !shown) out.innerHTML = '<p class="dr-note" role="status">Đang tính đường đi…</p>'; btn.disabled = true;
    var left = scopeSel && scopeSel.value === 'left';
    var job = !left ? load({}) : (here ? Promise.resolve(here) : R.locate()).then(function (p) { here = p; return load({ remaining: true, here: p }); },
      function (e) { return load({ remaining: true }, e.message + ' Đường đi tính từ điểm dừng còn lại đầu tiên.'); });
    job.catch(function (e) { out.innerHTML = '<p class="dr-note">' + R.esc(e.message) + '</p>'; })
      .then(function () { btn.disabled = false; shown = true; btn.lastChild.textContent = ' Tính lại'; });
  };
  btn.addEventListener('click', function () { run(); });
  if (canLive) {
    liveBtn = document.createElement('button'); liveBtn.type = 'button'; liveBtn.className = 'btn btn-small btn-lime'; liveBtn.setAttribute('aria-pressed', 'false'); liveBtn.textContent = 'Theo dõi vị trí';
    btn.insertAdjacentElement('afterend', liveBtn);
    liveBtn.addEventListener('click', function () {
      if (watchId != null) { stopLive(); localStorage.removeItem(KEY); return; }
      if (!window.htAskLocation) return startLive();
      liveBtn.disabled = true;
      window.htAskLocation({ why: 'Để hiện chấm vị trí của bạn trên bản đồ và tính đường đến điểm dừng tiếp theo, ứng dụng cần biết bạn đang ở đâu.' })
        .then(function (r) { liveBtn.disabled = false; if (r.ok) startLive(); });
    });
    // Bat tu hop xin quyen o nut Dan duong.
    document.addEventListener('ht:track', function () { startLive(); });
    // Da bat truoc do va trinh duyet van cho phep: tu theo doi lai khi mo trang (khong tu bat hop hoi).
    if (localStorage.getItem(KEY) === '1') {
      if (navigator.permissions && navigator.permissions.query) navigator.permissions.query({ name: 'geolocation' }).then(function (r) { if (r.state === 'granted') startLive(); else localStorage.removeItem(KEY); }, function () { });
      else startLive();
    }
    window.addEventListener('pagehide', function () { if (watchId != null) navigator.geolocation.clearWatch(watchId); });
  }
  modeSel.addEventListener('change', function () { if (shown) run(); });
  if (scopeSel) scopeSel.addEventListener('change', function () { if (shown) run(); });
  // Mo trang la thay ngay lo trinh ca ngay (cac diem danh so, duong noi, khoang cach): biet hom nay se di dau, theo thu tu nao.
  // Chua theo doi vi tri thi tinh theo lich (khong tu hoi quyen vi tri); dang theo doi thi phan theo doi tu tinh lai tu cho dang dung.
  setTimeout(function () { if (shown || watchId != null) return; if (scopeSel) scopeSel.value = 'all'; run(true); }, 0);
})();
