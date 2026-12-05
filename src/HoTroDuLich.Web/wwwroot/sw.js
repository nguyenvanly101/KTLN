// Service worker chi phuc vu trang khan cap: luu ban moi nhat cua /khan-cap/cua-toi va tep tinh cua no, mo duoc khi mat mang.
// Cac trang khac di thang len mang, khong dung bo nho dem nay.
'use strict';
var CACHE = 'ht-khan-cap', PAGE = '/khan-cap/cua-toi', FILES = ['/css/khan-cap.css', '/js/khan-cap.js'];

function refresh() {
  return caches.open(CACHE).then(function (c) {
    return fetch(PAGE, { credentials: 'same-origin', cache: 'no-store' }).then(function (res) {
      // Chua dang nhap (bi chuyen sang trang dang nhap) hoac loi: xoa ban cu, khong luu trang dang nhap thay cho trang khan cap.
      if (!res.ok || res.redirected) return c.delete(PAGE);
      return c.put(PAGE, res);
    }).then(function () { return c.addAll(FILES); });
  }).catch(function () { });
}

self.addEventListener('install', function (e) { e.waitUntil(refresh().then(function () { return self.skipWaiting(); })); });
self.addEventListener('activate', function (e) { e.waitUntil(self.clients.claim()); });
self.addEventListener('message', function (e) { if (e.data === 'refresh') e.waitUntil(refresh()); });

self.addEventListener('fetch', function (e) {
  var url = new URL(e.request.url);
  if (e.request.method !== 'GET' || url.origin !== location.origin) return;
  if (url.pathname === PAGE) {
    // Co mang: lay ban moi va cap nhat; mat mang: dung ban da luu.
    e.respondWith(fetch(e.request).then(function (res) {
      if (res.ok && !res.redirected) { var copy = res.clone(); caches.open(CACHE).then(function (c) { c.put(PAGE, copy); }); }
      else caches.open(CACHE).then(function (c) { c.delete(PAGE); });
      return res;
    }).catch(function () {
      return caches.match(PAGE).then(function (r) { return r || new Response('<!DOCTYPE html><meta charset="utf-8"><title>Khẩn cấp</title><h1>Mất mạng</h1><p>Gọi 115 cấp cứu · 113 công an · 114 cứu hỏa · 112 cứu nạn.</p>', { headers: { 'Content-Type': 'text/html; charset=utf-8' } }); });
    }));
    return;
  }
  if (FILES.indexOf(url.pathname) >= 0)
    e.respondWith(fetch(e.request).then(function (res) { if (res.ok) { var copy = res.clone(); caches.open(CACHE).then(function (c) { c.put(url.pathname, copy); }); } return res; })
      .catch(function () { return caches.match(url.pathname); }));
});
