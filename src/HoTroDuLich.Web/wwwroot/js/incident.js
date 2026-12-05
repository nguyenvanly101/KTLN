// Su co: gan vi tri hien tai khi bao, gui vi tri qua ung dung chia se cua dien thoai.
(function () {
  'use strict';
  var locate = document.querySelector('[data-ic-locate]');
  if (locate) {
    var lat = document.querySelector('[data-ic-lat]'), lng = document.querySelector('[data-ic-lng]'), status = document.querySelector('[data-ic-locate-status]');
    var get = function () {
      if (!navigator.geolocation) { status.textContent = 'Trình duyệt không hỗ trợ lấy vị trí.'; return; }
      status.textContent = 'Đang lấy vị trí…';
      navigator.geolocation.getCurrentPosition(function (p) {
        lat.value = p.coords.latitude.toFixed(6); lng.value = p.coords.longitude.toFixed(6);
        status.textContent = 'Đã gắn vị trí (sai số khoảng ' + Math.round(p.coords.accuracy) + ' m).';
      }, function () { status.textContent = 'Không lấy được vị trí. Hãy ghi địa điểm vào ô “Ở đâu”.'; }, { enableHighAccuracy: true, timeout: 10000, maximumAge: 60000 });
    };
    locate.addEventListener('click', get);
    // Co nguy hiem den nguoi: lay vi tri ngay khi danh dau, khong bat nguoi dang gap chuyen bam them.
    document.querySelectorAll('input[name="Danger"]').forEach(function (r) { r.addEventListener('change', function () { if (r.checked && !lat.value) get(); }); });
  }
  // Hen gio an toan: gan vi tri luc di (neu duoc cho phep) truoc khi gui.
  document.querySelectorAll('form[data-ic-timer]').forEach(function (f) {
    f.addEventListener('submit', function (e) {
      if (f.dataset.geo || !navigator.geolocation) return;
      e.preventDefault(); f.dataset.geo = '1';
      var go = function () { f.submit(); };
      navigator.geolocation.getCurrentPosition(function (p) { f.Lat.value = p.coords.latitude.toFixed(6); f.Lng.value = p.coords.longitude.toFixed(6); go(); }, go, { enableHighAccuracy: true, timeout: 8000, maximumAge: 120000 });
    });
  });
  // Bao su co: khoa nut sau lan bam dau, tranh tao hai su co khi mang cham hoac bam hai lan.
  document.querySelectorAll('form[data-ic-create]').forEach(function (f) {
    f.addEventListener('submit', function (e) {
      if (f.dataset.sent) { e.preventDefault(); return; }
      f.dataset.sent = '1';
      var b = f.querySelector('button[type="submit"]'); if (b) { b.disabled = true; b.textContent = 'Đang gửi…'; }
    });
  });
  // Yeu cau thay the: khong cho chon qua so co so duoc phep (may chu van kiem tra lai).
  document.querySelectorAll('form[data-ic-max]').forEach(function (f) {
    var max = parseInt(f.getAttribute('data-ic-max'), 10) || 3, boxes = f.querySelectorAll('input[name="picks"]');
    var send = f.querySelector('button[type="submit"]');
    var sync = function () { var n = f.querySelectorAll('input[name="picks"]:checked').length; boxes.forEach(function (b) { b.disabled = !b.checked && n >= max; }); if (send) send.disabled = n === 0; };
    boxes.forEach(function (b) { b.addEventListener('change', sync); });
    sync();
  });
  document.querySelectorAll('[data-ic-share]').forEach(function (b) {
    b.addEventListener('click', function () {
      var url = b.getAttribute('data-ic-share'), text = b.getAttribute('data-ic-text') || '';
      if (navigator.share) { navigator.share({ title: text, text: text, url: url }).catch(function () { }); return; }
      if (navigator.clipboard) navigator.clipboard.writeText(url).then(function () { b.textContent = 'Đã chép đường dẫn vị trí'; });
    });
  });
})();
