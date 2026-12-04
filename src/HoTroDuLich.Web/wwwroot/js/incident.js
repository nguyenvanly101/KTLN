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
    // Muc khan cap: lay vi tri ngay khi chon, khong bat nguoi dang gap chuyen bam them.
    document.querySelectorAll('input[name="Level"]').forEach(function (r) { r.addEventListener('change', function () { if (r.checked && r.value === 'KhanCap' && !lat.value) get(); }); });
  }
  document.querySelectorAll('[data-ic-share]').forEach(function (b) {
    b.addEventListener('click', function () {
      var url = b.getAttribute('data-ic-share'), text = b.getAttribute('data-ic-text') || '';
      if (navigator.share) { navigator.share({ title: text, text: text, url: url }).catch(function () { }); return; }
      if (navigator.clipboard) navigator.clipboard.writeText(url).then(function () { b.textContent = 'Đã chép đường dẫn vị trí'; });
    });
  });
})();
