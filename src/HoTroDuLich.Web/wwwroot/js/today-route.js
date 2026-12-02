// Khung "San sang khoi hanh?": dat diem xuat phat bang vi tri hien tai ngay truoc khi di.
(function () {
  'use strict';
  var box = document.querySelector('.depart-origin'); if (!box) return;
  var btn = box.querySelector('[data-origin-here]'), status = box.querySelector('[data-origin-status]');
  var tokenEl = document.querySelector('#depart input[name="__RequestVerificationToken"]');
  var say = function (m) { status.textContent = m; };
  btn.addEventListener('click', function () {
    if (!navigator.geolocation) return say('Trình duyệt này không hỗ trợ định vị. Hãy bấm Chọn nơi khác.');
    btn.disabled = true; say('Đang lấy vị trí…');
    navigator.geolocation.getCurrentPosition(function (p) {
      var lat = +p.coords.latitude.toFixed(6), lng = +p.coords.longitude.toFixed(6);
      fetch('/api/lapkehoach/dia-chi?lat=' + lat + '&lng=' + lng, { credentials: 'same-origin' }).then(function (r) { return r.ok ? r.json() : {}; }).catch(function () { return {}; }).then(function (a) {
        var name = ((a && (a.address || [a.commune, a.province].filter(Boolean).join(', '))) || 'Vị trí của tôi').slice(0, 300);
        return fetch('/api/lapkehoach/' + box.dataset.plan + '/xuat-phat', { method: 'POST', credentials: 'same-origin', headers: { 'Content-Type': 'application/json', RequestVerificationToken: tokenEl ? tokenEl.value : '' }, body: JSON.stringify({ name: name, lat: lat, lng: lng }) });
      }).then(function (r) { return r.json().catch(function () { return {}; }).then(function (j) { if (!r.ok) throw new Error(j.message || 'Không lưu được điểm xuất phát.'); }); })
        .then(function () { location.reload(); })
        .catch(function (e) { btn.disabled = false; say(e.message); });
    }, function (er) { btn.disabled = false; say(er && er.code === 1 ? 'Trình duyệt đang chặn định vị cho trang này. Hãy cho phép định vị hoặc bấm Chọn nơi khác.' : 'Không lấy được vị trí lúc này. Hãy bấm Chọn nơi khác.'); }, { enableHighAccuracy: false, timeout: 10000, maximumAge: 60000 });
  });
})();
// Khung "Duong di hom nay" (cot chinh trang Hom nay). Dang di: mac dinh chi tinh cac diem con lai, xuat phat tu vi tri hien tai;
// khong lay duoc vi tri thi tinh tu diem xuat phat da luu. Phan ve dung chung o route-core.js.
(function () {
  'use strict';
  var R = window.htRoute; var box = document.getElementById('today-route'); if (!box || !R) return;
  var out = box.querySelector('.dr-out'), btn = box.querySelector('[data-route]'), modeSel = box.querySelector('[data-mode]'), scopeSel = box.querySelector('[data-scope]');
  var nextId = +box.dataset.next || 0, map = null, shown = false, here = null;

  var render = function (d, note) {
    if (map) { map.remove(); map = null; }
    var pts = d.points || [];
    if (pts.length < 2) {
      out.innerHTML = '<p class="dr-note">' + (pts.length === 0 ? (d.doneCount ? 'Không còn điểm dừng nào có vị trí cần đi.' : 'Hôm nay chưa có điểm dừng nào có vị trí. Thêm điểm xuất phát và chọn điểm dừng từ danh sách gợi ý trong phần Sửa lịch trình.') : 'Cần thêm ít nhất một điểm nữa để tính đường đi.') + '</p>';
      return;
    }
    out.innerHTML = (note ? '<p class="dr-note">' + R.esc(note) + '</p>' : '') + R.summary(d);
    var nx = pts.find(function (p) { return p.kind === 'item' && !p.done && p.activityId === nextId; }) || pts.find(function (p) { return p.kind === 'item' && !p.done; });
    if (nx) {
      var go = document.createElement('a'); go.className = 'btn btn-lime dr-go'; go.target = '_blank'; go.rel = 'noopener noreferrer';
      go.href = R.dirUrl(nx, null, d.mode); // khong truyen diem di: Google Maps tu dung vi tri hien tai
      go.textContent = 'Chỉ đường đến ' + nx.name; out.appendChild(go);
    }
    var sg = R.suggestBox(d, box.dataset.plan); if (sg) out.appendChild(sg);
    var mapEl = document.createElement('div'); mapEl.className = 'dr-map'; out.appendChild(mapEl);
    out.insertAdjacentHTML('beforeend', R.stops(d, { nextId: nx && nx.activityId }));
    var fill = R.fillBox(d, box.dataset.plan); if (fill) out.appendChild(fill);
    R.drawMap(mapEl, d).then(function (m) { map = m; }).catch(function () { mapEl.remove(); });
  };
  var load = function (opt, note) {
    return R.fetch(box.dataset.plan, box.dataset.day, modeSel.value, opt).then(function (d) { render(d, note); });
  };
  var run = function () {
    out.hidden = false; out.innerHTML = '<p class="dr-note" role="status">Đang tính đường đi…</p>'; btn.disabled = true;
    var left = scopeSel && scopeSel.value === 'left';
    var job = !left ? load({}) : (here ? Promise.resolve(here) : R.locate()).then(function (pos) { here = pos; return load({ remaining: true, here: pos }); },
      function (e) { return load({ remaining: true }, e.message + ' Đang tính từ điểm xuất phát đã lưu.'); });
    job.catch(function (e) { out.innerHTML = '<p class="dr-note">' + R.esc(e.message) + '</p>'; })
      .then(function () { btn.disabled = false; shown = true; btn.lastChild.textContent = ' Tính lại'; });
  };
  btn.addEventListener('click', run);
  modeSel.addEventListener('change', function () { if (shown) run(); });
  if (scopeSel) scopeSel.addEventListener('change', function () { if (shown) run(); });
})();
