/* Nen ban do dung chung: chi dung ban do vector Goong. Khong con nen anh OpenStreetMap; khi Goong khong tai duoc thi hien thong bao tren khung ban do. */
(function () {
  'use strict';
  var meta = function (n) { return (document.querySelector('meta[name="' + n + '"]') || {}).content || ''; };
  var styleUrl = meta('ds-map-style-url');
  window.htVnBounds = (function () { var v = (meta('ds-map-bounds') || '7.5,101.5,24.0,110.5').split(',').map(Number); return v.length === 4 && v.every(isFinite) ? [[v[0], v[1]], [v[2], v[3]]] : [[7.5, 101.5], [24.0, 110.5]]; })();
  window.htMapMinZoom = styleUrl ? (parseInt(meta('ds-map-minzoom'), 10) || 0) : 0;
  var libs = null;
  var hasWebGL = function () { try { var c = document.createElement('canvas'); return !!(window.WebGLRenderingContext && (c.getContext('webgl') || c.getContext('experimental-webgl'))); } catch (e) { return false; } };
  var script = function (src) { return new Promise(function (ok, fail) { var s = document.createElement('script'); s.src = src; s.async = false; s.onload = ok; s.onerror = function () { fail(new Error('Không tải được ' + src)); }; document.head.appendChild(s); }); };
  var loadLibs = function () {
    if (libs) return libs;
    libs = new Promise(function (ok, fail) {
      var l = document.createElement('link'); l.rel = 'stylesheet'; l.href = '/lib/vietmap/vietmap-gl.css'; document.head.appendChild(l);
      script('/lib/vietmap/vietmap-gl-csp.js').then(function () {
        if (!window.vietmapgl) throw new Error('Thiếu thư viện VietMap.');
        if (window.vietmapgl.setWorkerUrl) window.vietmapgl.setWorkerUrl('/lib/vietmap/vietmap-gl-csp-worker.js?v=20261113'); else window.vietmapgl.workerUrl = '/lib/vietmap/vietmap-gl-csp-worker.js?v=20261113';
        return script('/lib/vietmap/leaflet-vietmap-gl.js');
      }).then(function () { return window.L && window.L.vietmapGL ? ok() : fail(new Error('Thiếu lớp VietMap cho Leaflet.')); }).catch(fail);
    });
    return libs;
  };
  var notice = function (map, text) {
    var box = map.getContainer(); if (box.querySelector('.ht-map-notice')) return;
    var n = document.createElement('div'); n.className = 'ht-map-notice'; n.setAttribute('role', 'status'); n.textContent = text; box.appendChild(n);
  };
  /** Tra ve mot nhom lop (L.LayerGroup) da gan vao ban do; goi group.whenReady(function (ok) {...}) de biet khi nen san sang. */
  window.htBaseMap = function (map) {
    var group = L.layerGroup().addTo(map), waiting = [], done = null;
    var finish = function (ok) { if (done !== null) return; done = ok; waiting.forEach(function (f) { try { f(ok); } catch (e) { } }); waiting = []; };
    group.whenReady = function (cb) { if (done !== null) cb(done); else waiting.push(cb); };
    var unavailable = function (text) { notice(map, text || 'Chưa tải được bản đồ Goong. Kiểm tra kết nối mạng hoặc khóa Goong (Discovery:Goong:MapKey).'); finish(false); };
    if (!styleUrl) { unavailable('Chưa cấu hình khóa bản đồ Goong (Discovery:Goong:MapKey).'); return group; }
    if (!hasWebGL()) { unavailable('Trình duyệt chưa bật WebGL nên không hiển thị được bản đồ Goong.'); return group; }
    loadLibs().then(function () {
      var gl = L.vietmapGL({ style: styleUrl, padding: 0.1 });
      gl.addTo(group);
      var m = gl.getVietmapMap && gl.getVietmapMap(), gotTile = false, bad = 0, fellBack = false;
      var fallback = function () { if (fellBack || gotTile) return; fellBack = true; if (done === null) unavailable(); };
      if (!m || !m.on) { finish(true); return; }
      // chi coi la thanh cong khi da co it nhat mot o ban do (tile) tai duoc; neu khoa bi gioi han (loi 401/403/423/429) thi bao cho nguoi dung
      m.on('data', function (e) { if (e && e.dataType === 'source' && e.tile && !gotTile) { gotTile = true; finish(true); } });
      m.on('error', function (e) { if (!gotTile && ++bad >= 2) fallback(); });
      setTimeout(fallback, 12000);
    }).catch(function () { unavailable(); });
    return group;
  };
})();
