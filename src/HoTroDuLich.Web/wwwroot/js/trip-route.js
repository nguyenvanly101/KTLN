// "Duong di" trong tung ngay tren trang Chi tiet chuyen di: xuat phat -> cac diem dung -> ket thuc.
// Chi goi API khi khach bam "Xem duong di". Phan ve dung chung o route-core.js.
(function () {
  'use strict';
  var R = window.htRoute; if (!R) return;
  var root = document.querySelector('[data-trip-plan]'); if (!root) return;
  var planId = root.dataset.tripPlan;

  document.querySelectorAll('.timeline-day').forEach(function (sec) {
    var marker = sec.querySelector('.day-marker b'); if (!marker) return;
    var day = +marker.textContent, body = sec.querySelector('.day-activities'); if (!body || !body.querySelector('.timeline-item')) return;
    var panel = document.createElement('div'); panel.className = 'dr-panel';
    panel.innerHTML = '<div class="dr-bar"><button type="button" class="btn btn-small btn-outline" data-route aria-expanded="false">' +
      '<svg class="icon" aria-hidden="true"><use href="/images/icons.svg#pin"></use></svg> Xem đường đi ngày ' + day + '</button>' +
      '<label class="dr-mode">Đi bằng <select data-mode><option value="bike">Xe máy</option><option value="car">Ô tô</option><option value="foot">Đi bộ</option></select></label></div>' +
      '<div class="dr-out" hidden></div>';
    body.insertBefore(panel, body.firstChild);
    var btn = panel.querySelector('[data-route]'), modeSel = panel.querySelector('[data-mode]'), out = panel.querySelector('.dr-out');
    var map = null, open = false;

    var close = function () { if (map) { map.remove(); map = null; } out.hidden = true; out.innerHTML = ''; open = false; btn.setAttribute('aria-expanded', 'false'); btn.lastChild.textContent = ' Xem đường đi ngày ' + day; };
    var run = function () {
      if (map) { map.remove(); map = null; }
      out.hidden = false; out.innerHTML = '<p class="dr-note" role="status">Đang tính đường đi…</p>'; btn.disabled = true;
      R.fetch(planId, day, modeSel.value).then(function (d) {
        var pts = d.points || [];
        if (pts.length < 2) { out.innerHTML = '<p class="dr-note">' + (pts.length === 0 ? 'Ngày này chưa có điểm dừng nào có vị trí trên bản đồ. Bấm Sửa lịch trình để thêm điểm xuất phát và chọn điểm dừng từ danh sách gợi ý.' : 'Cần thêm ít nhất một điểm nữa để tính đường đi.') + '</p>'; return; }
        out.innerHTML = R.summary(d);
        var sg = R.suggestBox(d, planId); if (sg) out.appendChild(sg);
        var mapEl = document.createElement('div'); mapEl.className = 'dr-map'; out.appendChild(mapEl);
        out.insertAdjacentHTML('beforeend', R.stops(d));
        var fill = R.fillBox(d, planId); if (fill) out.appendChild(fill);
        R.drawMap(mapEl, d).then(function (m) { map = m; }).catch(function () { mapEl.remove(); });
        open = true; btn.setAttribute('aria-expanded', 'true'); btn.lastChild.textContent = ' Ẩn đường đi ngày ' + day;
      }).catch(function (e) { out.innerHTML = '<p class="dr-note">' + R.esc(e.message) + '</p>'; })
        .then(function () { btn.disabled = false; });
    };
    btn.addEventListener('click', function () { if (open) close(); else run(); });
    modeSel.addEventListener('change', function () { if (open) run(); });
  });
})();
