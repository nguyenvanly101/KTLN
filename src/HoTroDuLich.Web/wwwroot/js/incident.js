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
  // Chon tinh huong mot cham: lay vi tri ngay khi mo trang; bam o nao gui o do (cho vi tri toi da 4 giay).
  document.querySelectorAll('[data-ic-pick]').forEach(function (f) {
    var lat = f.querySelector('[data-ic-lat]'), lng = f.querySelector('[data-ic-lng]'), geo = document.querySelector('[data-ic-geo]');
    var pending = false, waiters = [];
    var done = function () { pending = false; waiters.splice(0).forEach(function (w) { w(); }); };
    var say = function (t, on) { if (!geo) return; geo.textContent = t; geo.classList.toggle('is-on', !!on); };
    if (navigator.geolocation) {
      pending = true;
      navigator.geolocation.getCurrentPosition(function (p) {
        lat.value = p.coords.latitude.toFixed(6); lng.value = p.coords.longitude.toFixed(6);
        say('Đã có vị trí, sai số ' + Math.round(p.coords.accuracy) + ' m', true); done();
      }, function () { say('Chưa có vị trí, sẽ tìm theo điểm đến'); done(); },
      { enableHighAccuracy: true, timeout: 8000, maximumAge: 120000 });
    } else say('Chưa có vị trí, sẽ tìm theo điểm đến');
    f.addEventListener('submit', function (e) {
      var b = e.submitter; if (!b) return;
      e.preventDefault();
      if (f.dataset.sent) return;
      // f.submit() khong gui nut da bam: chep tinh huong, so phut tre vao o an.
      var sit = f.querySelector('[data-ic-sit]'); sit.disabled = false; sit.value = b.getAttribute('data-sit') || '';
      f.querySelector('[data-ic-delay]').value = b.getAttribute('data-delay') || '';
      f.querySelector('textarea[name="Description"]').disabled = !!b.getAttribute('data-sit');
      f.dataset.sent = '1'; f.classList.add('is-sending'); f.setAttribute('aria-busy', 'true');
      var tile = b.closest('.icx-tile') || b; tile.classList.add('is-busy'); if (b.matches('.icx-seg button')) b.setAttribute('aria-pressed', 'true');
      var fired = false, go = function () { if (fired) return; fired = true; f.submit(); };
      if (pending) { waiters.push(go); setTimeout(go, 4000); } else go();
    });
  });
  // Noi giup gan ban: tim tren ban do that (Goong) quanh vi tri su co hoac vi tri hien tai; khong phu thuoc co so tren website.
  document.querySelectorAll('[data-ic-near]').forEach(function (box) {
    var list = box.querySelector('[data-ic-near-list]'), status = box.querySelector('[data-ic-near-status]'), maps = box.querySelector('[data-ic-near-maps]');
    var tabs = box.querySelectorAll('[data-kind]'), dest = box.getAttribute('data-dest') || '';
    var esc = function (s) { return String(s == null ? '' : s).replace(/[&<>"']/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]; }); };
    var geo = null, lat = parseFloat(box.getAttribute('data-lat')), lng = parseFloat(box.getAttribute('data-lng'));
    if (!isNaN(lat) && !isNaN(lng)) geo = { lat: lat, lng: lng };
    var km = function (a, b, c, d) { var r = Math.PI / 180, x = (c - a) * r, y = (d - b) * r, h = Math.sin(x / 2) * Math.sin(x / 2) + Math.cos(a * r) * Math.cos(c * r) * Math.sin(y / 2) * Math.sin(y / 2); return 12742 * Math.asin(Math.sqrt(h)); };
    var skel = function () { list.innerHTML = '<li class="icx-skel" aria-hidden="true"></li><li class="icx-skel" aria-hidden="true"></li><li class="icx-skel" aria-hidden="true"></li>'; };
    var load = function (tab) {
      tabs.forEach(function (t) { t.setAttribute('aria-pressed', t === tab ? 'true' : 'false'); });
      var kind = tab.getAttribute('data-kind'), q = tab.getAttribute('data-q'), name = tab.textContent.trim().toLowerCase();
      maps.href = '/ban-do?tim=' + encodeURIComponent(q) + '&gan=' + encodeURIComponent(geo ? geo.lat + ',' + geo.lng : dest);
      status.textContent = geo ? 'Gần bạn nhất trước.' : 'Chưa có vị trí của bạn: đang tìm ở ' + dest + '.';
      skel();
      var url = '/api/lapkehoach/' + (geo ? 'gan-day?kind=' + kind + '&lat=' + geo.lat + '&lng=' + geo.lng : 'goong-goi-y?kind=' + kind + '&destination=' + encodeURIComponent(dest));
      fetch(url, { headers: { Accept: 'application/json' } }).then(function (r) { return r.ok ? r.json() : []; }).catch(function () { return []; }).then(function (rows) {
        if (tab.getAttribute('aria-pressed') !== 'true') return;
        rows = (rows || []).filter(function (r) { return r && r.name; });
        if (!rows.length) { list.innerHTML = ''; status.textContent = 'Bản đồ chưa trả về ' + name + ' nào. Mở bản đồ bên dưới để tìm tiếp.'; return; }
        rows.forEach(function (r) { r.d = geo && r.lat ? km(geo.lat, geo.lng, r.lat, r.lng) : null; });
        if (geo) rows.sort(function (a, b) { return a.d - b.d; });
        list.innerHTML = rows.slice(0, 5).map(function (r) {
          var ten = '&ten=' + encodeURIComponent(r.name);
          var dir = r.lat ? '/ban-do?lat=' + r.lat + '&lng=' + r.lng + ten + '&danDuong=true' : '/ban-do?den=' + encodeURIComponent(r.name + ' ' + (r.address || '')) + '&danDuong=true';
          var see = r.lat ? '/ban-do?lat=' + r.lat + '&lng=' + r.lng + ten : '/ban-do?tim=' + encodeURIComponent(r.name + ' ' + (r.address || ''));
          var addr = String(r.address || '').indexOf(r.name + ', ') === 0 ? r.address.slice(r.name.length + 2) : r.address;
          var dist = r.d != null ? '<span class="icx-dist">' + (r.d < 1 ? Math.round(r.d * 1000) + ' m' : r.d.toFixed(1).replace('.', ',') + ' km') + '</span>' : '';
          return '<li class="icx-place"><span class="icx-place__main"><span class="icx-place__name">' + esc(r.name) + '</span><span class="icx-place__addr">' + dist + esc(addr) + '</span></span>'
            + '<span class="icx-place__do"><a class="btn btn-dark" href="' + dir + '">Chỉ đường</a><a class="btn btn-outline" href="' + see + '">Xem trên bản đồ</a></span></li>';
        }).join('');
      });
    };
    tabs.forEach(function (t) { t.addEventListener('click', function () { load(t); }); });
    var start = function () { if (tabs.length) load(tabs[0]); };
    // Su co khong co vi tri luc bao: hoi vi tri hien tai, tu choi thi tim theo diem den.
    if (!geo && navigator.geolocation) {
      status.textContent = 'Đang lấy vị trí của bạn…'; skel();
      var went = false, go = function () { if (!went) { went = true; start(); } };
      navigator.geolocation.getCurrentPosition(function (p) { geo = { lat: +p.coords.latitude.toFixed(6), lng: +p.coords.longitude.toFixed(6) }; go(); }, go, { enableHighAccuracy: true, timeout: 8000, maximumAge: 120000 });
      setTimeout(go, 5000);
    } else start();
  });
})();

// Ho so bao hiem: chon anh hoac PDF la tu gui (khong can nut Tai len); nut In mo hop thoai in de luu PDF.
(function () {
  'use strict';
  document.querySelectorAll('input[data-ic-autosubmit]').forEach(function (input) {
    input.addEventListener('change', function () {
      if (!input.files || !input.files.length) return;
      var form = input.form, label = input.closest('label');
      if (label) { label.classList.add('is-busy'); var t = label.querySelector('span'); if (t) t.textContent = 'Đang tải ' + input.files.length + ' tệp…'; }
      form.setAttribute('aria-busy', 'true');
      if (form.requestSubmit) form.requestSubmit(); else form.submit();
    });
  });
  document.querySelectorAll('[data-ic-print]').forEach(function (b) { b.addEventListener('click', function () { window.print(); }); });
})();
