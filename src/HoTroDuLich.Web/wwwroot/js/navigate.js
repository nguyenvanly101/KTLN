// Dan duong trong ung dung (trang Hom nay): mo toan man hinh, ban do di theo vi tri, bang huong dan re tung buoc
// ("Sau 200 m, rẽ trái vào ..."), con bao nhieu km/phut va gio den, doc huong dan bang giong noi, tu tinh lai duong khi di lech,
// bao den noi khi con duoi 40 m. Vi tri chi dung trong trinh duyet va gui kem yeu cau tinh duong, khong luu lai.
// Nut mo: [data-nav="<ma hoat dong>"] trong vung [data-nav-plan="<ma chuyen>"], hoac goi window.htNavigate({lat, lng, name}) (trang /ban-do).
(function () {
  'use strict';
  var scope = document.querySelector('[data-nav-plan]');
  var plan = scope ? scope.dataset.navPlan : null;
  var esc = function (s) { var d = document.createElement('div'); d.textContent = s == null ? '' : s; return d.innerHTML; };
  var R = 6371000, rad = Math.PI / 180;
  // Khoang cach (m) giua hai diem [lat,lng]
  var meters = function (a, b) { var dLat = (b[0] - a[0]) * rad, dLng = (b[1] - a[1]) * rad, x = Math.pow(Math.sin(dLat / 2), 2) + Math.cos(a[0] * rad) * Math.cos(b[0] * rad) * Math.pow(Math.sin(dLng / 2), 2); return 2 * R * Math.asin(Math.sqrt(x)); };
  var bearing = function (a, b) { var y = Math.sin((b[1] - a[1]) * rad) * Math.cos(b[0] * rad), x = Math.cos(a[0] * rad) * Math.sin(b[0] * rad) - Math.sin(a[0] * rad) * Math.cos(b[0] * rad) * Math.cos((b[1] - a[1]) * rad); return (Math.atan2(y, x) / rad + 360) % 360; };
  // Chieu diem p len doan a-b (mat phang xap xi): tra {t (0..1), d (m)}
  var project = function (p, a, b) {
    var k = Math.cos(p[0] * rad), ax = a[1] * k, ay = a[0], bx = b[1] * k, by = b[0], px = p[1] * k, py = p[0];
    var dx = bx - ax, dy = by - ay, l2 = dx * dx + dy * dy, t = l2 ? Math.max(0, Math.min(1, ((px - ax) * dx + (py - ay) * dy) / l2)) : 0;
    var q = [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t];
    return { t: t, d: meters(p, q), q: q };
  };
  var fmtDist = function (m) { return m < 1000 ? (m < 100 ? Math.max(10, Math.round(m / 10) * 10) : Math.round(m / 50) * 50) + ' m' : (Math.round(m / 100) / 10).toLocaleString('vi-VN') + ' km'; };
  var fmtMin = function (m) { m = Math.max(1, Math.round(m)); if (m < 60) return m + ' phút'; return Math.floor(m / 60) + ' giờ' + (m % 60 ? ' ' + m % 60 + ' phút' : ''); };
  var clock = function (d) { return ('0' + d.getHours()).slice(-2) + ':' + ('0' + d.getMinutes()).slice(-2); };
  // Mui ten theo loai re (Goong tra kieu Google: turn-left, slight-right, roundabout-left, uturn-right...); khong co thi doan tu cau huong dan.
  var arrow = function (man, text) {
    var m = (man || '').toLowerCase(), t = (text || '').toLowerCase();
    if (/^bắt đầu/.test(t)) return { c: '↑', k: 'straight' };
    if (!m) m = /quay đầu/.test(t) ? 'uturn' : /vòng xuyến|bùng binh/.test(t) ? 'roundabout' : /chếch.*trái|nhẹ.*trái/.test(t) ? 'slight-left' : /chếch.*phải|nhẹ.*phải/.test(t) ? 'slight-right' : /trái/.test(t) ? 'turn-left' : /phải/.test(t) ? 'turn-right' : 'straight';
    if (/uturn/.test(m)) return { c: '↶', k: 'uturn' };
    if (/roundabout/.test(m)) return { c: '⟲', k: 'round' };
    if (/sharp-left/.test(m)) return { c: '↰', k: 'left' };
    if (/sharp-right/.test(m)) return { c: '↱', k: 'right' };
    if (/(slight|keep|fork|ramp).*left/.test(m)) return { c: '↖', k: 'left' };
    if (/(slight|keep|fork|ramp).*right/.test(m)) return { c: '↗', k: 'right' };
    if (/left/.test(m)) return { c: '↰', k: 'left' };
    if (/right/.test(m)) return { c: '↱', k: 'right' };
    return { c: '↑', k: 'straight' };
  };
  var loadLeaflet = function () {
    if (window.L) return Promise.resolve();
    return new Promise(function (ok, fail) {
      var l = document.createElement('link'); l.rel = 'stylesheet'; l.href = '/lib/leaflet/leaflet.css'; document.head.appendChild(l);
      var s = document.createElement('script'); s.src = '/lib/leaflet/leaflet.js'; s.onload = ok; s.onerror = fail; document.head.appendChild(s);
    });
  };

  var ui = null, map = null, lineDone = null, lineLeft = null, me = null, destMk = null, watchId = null, wake = null;
  var route = null, cum = [], target = null, mode = localStorage.getItem('ht-nav-mode') || 'bike', pos = null, prevPos = null;
  var follow = true, voice = localStorage.getItem('ht-nav-voice') !== '0', said = {}, offCount = 0, lastFetch = 0, fetching = false, arrived = false;

  var speak = function (text) {
    if (!voice || !window.speechSynthesis || !text) return;
    try { var u = new SpeechSynthesisUtterance(text); u.lang = 'vi-VN'; u.rate = 1; window.speechSynthesis.cancel(); window.speechSynthesis.speak(u); } catch (e) { }
  };
  var build = function () {
    ui = document.createElement('div'); ui.className = 'nav-ui'; ui.setAttribute('role', 'dialog'); ui.setAttribute('aria-modal', 'true'); ui.setAttribute('aria-label', 'Dẫn đường');
    ui.innerHTML =
      '<div class="nav-banner" aria-live="polite"><span class="nav-arrow" aria-hidden="true">↑</span><div class="nav-instr"><b class="nav-dist">Đang tìm đường…</b><span class="nav-text"></span></div></div>' +
      '<p class="nav-then" hidden></p>' +
      '<div class="nav-mapwrap"><div class="nav-map"></div>' +
      '<button type="button" class="nav-fab nav-voice" data-voice></button>' +
      '<button type="button" class="nav-recenter" hidden>Về vị trí của tôi</button></div>' +
      '<div class="nav-sheet">' +
      '<p class="nav-note" role="status"></p>' +
      '<div class="nav-row"><button type="button" class="nav-round" data-exit aria-label="Thoát dẫn đường">✕</button>' +
      '<div class="nav-eta"><b class="nav-eta-time">…</b><span class="nav-eta-sub"></span></div>' +
      '<button type="button" class="nav-round" data-more aria-expanded="false" aria-label="Tùy chọn đường đi">⋯</button></div>' +
      '<div class="nav-more" hidden><small class="nav-dest"></small>' +
      '<div class="nav-modes" role="group" aria-label="Đi bằng"><button type="button" data-m="bike">Xe máy</button><button type="button" data-m="car">Ô tô</button><button type="button" data-m="foot">Đi bộ</button></div>' +
      '<ol class="nav-steps" aria-label="Các bước đi"></ol></div></div>' +
      '<div class="nav-arrived" hidden><b>Bạn đã đến nơi</b><span class="nav-arrived-name"></span><div class="nav-acts"><button type="button" class="btn btn-lime" data-done hidden>Đánh dấu đã đến</button><button type="button" class="btn btn-outline" data-exit>Đóng</button></div></div>';
    document.body.appendChild(ui);
    ui.addEventListener('click', function (e) {
      var b = e.target.closest('button'); if (!b) return;
      if (b.hasAttribute('data-exit')) return close();
      if (b.dataset.m) { if (b.dataset.m === mode) return; mode = b.dataset.m; localStorage.setItem('ht-nav-mode', mode); paintModes(); ui.querySelector('.nav-more').hidden = true; ui.querySelector('[data-more]').setAttribute('aria-expanded', 'false'); return reroute(true); }
      if (b.hasAttribute('data-voice')) { voice = !voice; localStorage.setItem('ht-nav-voice', voice ? '1' : '0'); paintVoice(); if (!voice && window.speechSynthesis) speechSynthesis.cancel(); return; }
      if (b.classList.contains('nav-recenter')) { follow = true; b.hidden = true; if (pos && map) map.setView(pos, Math.max(map.getZoom(), 17)); return; }
      if (b.hasAttribute('data-more')) { var mo = ui.querySelector('.nav-more'); mo.hidden = !mo.hidden; b.setAttribute('aria-expanded', String(!mo.hidden)); return; }
      if (b.hasAttribute('data-done')) { var f = doneForm(); if (f) f.click(); return; }
    });
    document.addEventListener('keydown', onKey);
  };
  var onKey = function (e) { if (e.key === 'Escape' && ui) close(); };
  var paintModes = function () { [].forEach.call(ui.querySelectorAll('[data-m]'), function (b) { b.classList.toggle('on', b.dataset.m === mode); b.setAttribute('aria-pressed', String(b.dataset.m === mode)); }); };
  var paintVoice = function () { var v = ui.querySelector('[data-voice]'); v.textContent = voice ? '🔊' : '🔇'; v.setAttribute('aria-label', voice ? 'Tắt giọng nói' : 'Bật giọng nói'); v.setAttribute('aria-pressed', String(voice)); };
  var note = function (m) { ui.querySelector('.nav-note').textContent = m || ''; };
  // Nut "Da den, xong diem nay" cua dung hoat dong tren trang (neu co).
  var doneForm = function () { if (!target.id) return null; var inp = document.querySelector('form[action="/Journey/Complete"] input[name="Id"][value="' + target.id + '"]'); var f = inp && inp.form; return f ? f.querySelector('button[value="Done"]') : null; };

  var open = function (id, name, lat, lng) {
    if (!navigator.geolocation) return alert('Trình duyệt này không hỗ trợ định vị nên chưa dẫn đường được.');
    if (ui) close();
    target = { id: id ? +id : null, name: name, lat: lat, lng: lng }; route = null; arrived = false; said = {}; follow = true; pos = prevPos = null;
    build(); paintModes(); paintVoice(); document.documentElement.classList.add('nav-open');
    ui.querySelector('.nav-dest').textContent = 'Đến ' + name;
    ui.querySelector('.nav-text').textContent = name;
    loadLeaflet().then(function () {
      map = L.map(ui.querySelector('.nav-map'), { zoomControl: false, attributionControl: true }); if (window.htBaseMap) window.htBaseMap(map);
      map.setView([16.1, 106.3], 6);
      var mapEl = ui.querySelector('.nav-map');
      if (window.ResizeObserver) new ResizeObserver(function () { if (map) map.invalidateSize({ pan: false }); }).observe(mapEl);
      setTimeout(function () { if (map) map.invalidateSize({ pan: false }); }, 60);
      map.on('dragstart', function () { follow = false; ui.querySelector('.nav-recenter').hidden = false; });
      lineLeft = L.polyline([], { color: '#1a73e8', weight: 8, opacity: .95 }).addTo(map);
      lineDone = L.polyline([], { color: '#9aa0a6', weight: 7, opacity: .8 }).addTo(map);
      me = L.marker([0, 0], { zIndexOffset: 1000, keyboard: false, icon: L.divIcon({ className: 'nav-me', html: '<span class="nav-me-cone"></span><span class="nav-me-dot"></span>', iconSize: [40, 40], iconAnchor: [20, 20] }) });
    });
    watchId = navigator.geolocation.watchPosition(onPos, onErr, { enableHighAccuracy: true, maximumAge: 3000, timeout: 30000 });
    try { if (navigator.wakeLock) navigator.wakeLock.request('screen').then(function (w) { wake = w; }).catch(function () { }); } catch (e) { }
  };
  var close = function () {
    if (watchId != null) navigator.geolocation.clearWatch(watchId); watchId = null;
    if (wake) { try { wake.release(); } catch (e) { } wake = null; }
    if (window.speechSynthesis) speechSynthesis.cancel();
    if (map) { map.remove(); map = null; } if (ui) { ui.remove(); ui = null; }
    document.documentElement.classList.remove('nav-open'); document.removeEventListener('keydown', onKey);
  };
  var onErr = function (e) { note(e && e.code === 1 ? 'Trình duyệt đang chặn định vị cho trang này. Cho phép định vị rồi mở lại Dẫn đường.' : 'Chưa lấy được vị trí, đang thử lại…'); };

  var reroute = function (force) {
    if (!pos || fetching) return; if (!force && Date.now() - lastFetch < 20000) return;
    fetching = true; lastFetch = Date.now(); note(route ? 'Đang tìm đường mới…' : 'Đang tìm đường…');
    var here = '&lat=' + pos[0].toFixed(6) + '&lng=' + pos[1].toFixed(6) + '&mode=' + mode;
    var url = target.id && plan ? '/api/lapkehoach/' + plan + '/dan-duong?activityId=' + target.id + here
      : '/api/ban-do/dan-duong?toLat=' + target.lat + '&toLng=' + target.lng + '&ten=' + encodeURIComponent(target.name || '') + here;
    fetch(url, { credentials: 'same-origin' })
      .then(function (r) { return r.json().catch(function () { return {}; }).then(function (j) { if (!r.ok) throw new Error(j.message || 'Không tìm được đường.'); return j; }); })
      .then(function (d) {
        if (!ui) return;
        var had = !!route; route = d; offCount = 0; said = {};
        cum = [0]; for (var i = 1; i < d.line.length; i++) cum.push(cum[i - 1] + meters(d.line[i - 1], d.line[i]));
        if (!destMk && map) destMk = L.marker([d.to.lat, d.to.lng], { title: d.to.name, icon: L.divIcon({ className: 'nav-dest-pin', html: '<span></span>', iconSize: [28, 36], iconAnchor: [14, 34] }) }).addTo(map);
        paintSteps(d);
        note(d.estimated ? 'Chưa lấy được đường chi tiết, đang chỉ hướng theo đường thẳng (ước tính).' : had ? 'Đã tìm đường mới.' : '');
        if (!had && map) map.fitBounds(L.latLngBounds(d.line.concat([pos])), { padding: [40, 40], maxZoom: 17 });
        if (had) speak('Đã tìm đường mới.');
        update();
      })
      .catch(function (e) { note(e.message); })
      .then(function () { fetching = false; });
  };

  var onPos = function (p) {
    prevPos = pos; pos = [p.coords.latitude, p.coords.longitude];
    var acc = p.coords.accuracy || 20, head = p.coords.heading;
    if (map && me) {
      if (!map.hasLayer(me)) me.addTo(map); me.setLatLng(pos);
      var h = head != null && !isNaN(head) ? head : prevPos && meters(prevPos, pos) > 3 ? bearing(prevPos, pos) : null;
      var el = me.getElement(); if (el) { var cone = el.querySelector('.nav-me-cone'); cone.style.display = h == null ? 'none' : ''; if (h != null) cone.style.transform = 'rotate(' + h + 'deg)'; }
      if (follow && route) map.setView(pos, Math.max(map.getZoom(), 17), { animate: true });
    }
    if (!route) return reroute(true);
    update(acc);
  };

  // Vi tri tren tuyen: doan gan nhat, quang con lai, buoc re dang den, kiem tra lech tuyen va den noi.
  var update = function (acc) {
    if (!route || !pos || !ui) return;
    var L0 = route.line, best = { i: 0, d: Infinity, t: 0, q: L0[0] };
    for (var i = 0; i + 1 < L0.length; i++) { var pr = project(pos, L0[i], L0[i + 1]); if (pr.d < best.d) best = { i: i, d: pr.d, t: pr.t, q: pr.q }; }
    var along = cum[best.i] + (cum[best.i + 1] - cum[best.i]) * best.t, total = cum[cum.length - 1], left = Math.max(0, total - along);
    var toDest = meters(pos, [route.to.lat, route.to.lng]);
    lineDone.setLatLngs(L0.slice(0, best.i + 1).concat([best.q])); lineLeft.setLatLngs([best.q].concat(L0.slice(best.i + 1)));
    // Den noi
    if (toDest < 40 || (left < 30 && best.d < 40)) return arrive();
    // Lech tuyen: cach tuyen hon max(45 m, sai so) hai lan lien tiep thi tinh lai duong
    if (!route.estimated && best.d > Math.max(45, acc || 0)) { offCount++; if (offCount >= 2) { note('Bạn đã đi lệch đường.'); reroute(false); } } else offCount = 0;
    // Buoc hien tai: buoc dau tien ket thuc phia truoc vi tri; huong dan hien la cach re o cuoi buoc do (cau cua buoc ke tiep).
    var steps = route.steps || [], cur = 0;
    while (cur < steps.length - 1 && steps[cur].lineEnd <= best.i) cur++;
    var endAt = steps.length ? cum[Math.min(steps[cur].lineEnd, cum.length - 1)] : total, toTurn = Math.max(0, endAt - along);
    var nxt = steps[cur + 1], text, man;
    if (!steps.length) { text = route.estimated ? 'Đi về hướng ' + route.to.name : 'Đi theo đường màu xanh'; man = null; toTurn = left; }
    else if (along < 15 && cur === 0) { text = steps[0].text || 'Đi theo đường màu xanh'; man = steps[0].maneuver; }
    else if (nxt) { text = nxt.text; man = nxt.maneuver; }
    else { text = 'Đến ' + route.to.name; man = 'arrive'; toTurn = left; }
    var a = man === 'arrive' ? { c: '⚑', k: 'arrive' } : arrow(man, text);
    var arrowEl = ui.querySelector('.nav-arrow'); arrowEl.textContent = a.c; arrowEl.dataset.k = a.k;
    ui.querySelector('.nav-dist').textContent = fmtDist(toTurn);
    ui.querySelector('.nav-text').textContent = text;
    var then = steps[cur + 2], thenEl = ui.querySelector('.nav-then');
    thenEl.hidden = !then || toTurn > 400; if (then) thenEl.textContent = 'Sau đó: ' + then.text;
    // Gio den: theo ty le quang con lai
    var mins = route.minutes * (total ? left / total : 1), eta = new Date(Date.now() + mins * 60000);
    ui.querySelector('.nav-eta-time').textContent = fmtMin(mins);
    ui.querySelector('.nav-eta-sub').textContent = fmtDist(left) + ' · đến lúc ' + clock(eta);
    // Giong noi: bao truoc khi con ~300 m (xe) / 80 m (di bo), va luc sap re (duoi 40 m)
    var key = route.line.length + ':' + cur, far = mode === 'foot' ? 80 : 300;
    if (!said[key + 'a'] && toTurn <= far && toTurn > 60) { said[key + 'a'] = 1; speak('Sau ' + fmtDist(toTurn) + ', ' + text); }
    if (!said[key + 'b'] && toTurn <= 40) { said[key + 'b'] = 1; speak(text); }
    if (!said.start) { said.start = 1; speak((steps[0] && steps[0].text ? steps[0].text + '. ' : '') + 'Còn ' + fmtDist(left) + ', khoảng ' + fmtMin(mins) + '.'); }
  };
  // Danh sach cac buoc (trong muc ⋯), nhu bang chi duong cua ban do.
  var paintSteps = function (d) {
    var ol = ui.querySelector('.nav-steps'); if (!ol) return;
    ol.innerHTML = (d.steps || []).map(function (st) { var a = arrow(st.maneuver, st.text); return '<li><span class="nav-steps-ic" aria-hidden="true">' + a.c + '</span><span>' + esc(st.text) + '</span><small>' + (st.meters ? fmtDist(st.meters) : '') + '</small></li>'; }).join('');
  };
  var arrive = function () {
    if (arrived || !ui) return; arrived = true;
    if (watchId != null) navigator.geolocation.clearWatch(watchId); watchId = null;
    speak('Bạn đã đến ' + route.to.name + '.');
    ui.classList.add('is-arrived');
    var box = ui.querySelector('.nav-arrived'); box.hidden = false; box.querySelector('.nav-arrived-name').textContent = route.to.name;
    box.querySelector('[data-done]').hidden = !doneForm();
    ui.querySelector('.nav-banner').classList.add('is-done'); ui.querySelector('.nav-arrow').textContent = '⚑'; ui.querySelector('.nav-dist').textContent = 'Đã đến'; ui.querySelector('.nav-text').textContent = route.to.name;
  };

  // Bam Dan duong: hoi quyen vi tri truoc (hop cua ung dung), cho phep roi moi mo ban do dan duong.
  // Tren trang Hom nay con hoi kem "hien vi tri tren ban do suot chuyen" (bat theo doi o ban do Duong di hom nay).
  window.htNavigate = function (t) {
    var go = function () { open(null, t.name || 'Điểm đến', +t.lat, +t.lng); };
    if (!window.htAskLocation) return go();
    window.htAskLocation({ why: 'Để chỉ đường đến ' + (t.name || 'điểm này') + ', ứng dụng cần biết bạn đang ở đâu để tính đường đi và báo từng chỗ rẽ.' }).then(function (r) { if (r.ok) go(); });
  };
  if (scope) scope.addEventListener('click', function (e) {
    var b = e.target.closest('[data-nav]'); if (!b) return; e.preventDefault();
    var go = function () { open(b.dataset.nav, b.dataset.navName || 'điểm dừng'); };
    if (!window.htAskLocation) return go();
    var live = document.querySelector('#today-route[data-live="1"]'), tracking = live && live.dataset.tracking === '1';
    b.disabled = true;
    window.htAskLocation({ track: !!live && !tracking, why: 'Để dẫn đường đến ' + (b.dataset.navName || 'điểm dừng') + ', ứng dụng cần biết bạn đang ở đâu để tính đường đi và báo từng chỗ rẽ.' })
      .then(function (r) { b.disabled = false; if (!r.ok) return; if (r.track) document.dispatchEvent(new CustomEvent('ht:track')); go(); });
  });
})();
