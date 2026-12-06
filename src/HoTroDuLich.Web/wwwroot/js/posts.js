// Bang tin kieu Facebook: dang bai (chu + toi da 4 anh), sua, xoa, thich, binh luan (tra loi, sua, xoa), phan trang.
(function () {
  'use strict';
  if (!window.Soc) return;
  var S = window.Soc, h = S.h, api = S.api, form = S.form, toast = S.toast;
  var VIS = { Public: 'Công khai', Friends: 'Bạn bè', Private: 'Chỉ mình tôi' };
  function two(n) { return n < 10 ? '0' + n : '' + n; }
  function when(iso) {
    var d = new Date(iso), s = (Date.now() - d.getTime()) / 1000;
    if (s < 60) return 'Vừa xong'; if (s < 3600) return Math.floor(s / 60) + ' phút trước'; if (s < 86400) return Math.floor(s / 3600) + ' giờ trước';
    return two(d.getDate()) + '/' + two(d.getMonth() + 1) + '/' + d.getFullYear() + ' ' + two(d.getHours()) + ':' + two(d.getMinutes());
  }
  function person(p) { return { name: p.author, avatar: p.avatar }; }
  // Bieu tuong SVG dung chung cua trang (giong Ui.Icon phia may chu): khong phu thuoc font emoji.
  // Tin tim ban dong hanh: dinh dang ngay, so ngay, ngan sach, trang thai.
  var STYLE_OPTIONS = [['', 'Chưa chọn'], ['TuTuc', 'Tự túc'], ['Phuot', 'Phượt'], ['NghiDuong', 'Nghỉ dưỡng'], ['Khac', 'Khác']];
  function dm(iso) { return iso ? iso.slice(8, 10) + '/' + iso.slice(5, 7) : ''; }
  function tripDays(a, b) { if (!a || !b) return 0; return Math.round((Date.parse(b) - Date.parse(a)) / 86400000) + 1; }
  function money(v) { return Number(v).toLocaleString('vi-VN') + ' đ'; }
  function todayIso() { var d = new Date(); return d.getFullYear() + '-' + ('0' + (d.getMonth() + 1)).slice(-2) + '-' + ('0' + d.getDate()).slice(-2); }
  function tripStatus(p) { if (p.tripEnd && p.tripEnd < todayIso()) return 'past'; return p.full ? 'full' : 'open'; }
  function viewerRole() { var f = document.querySelector('[data-soc-feed]'); return f ? f.dataset.role : 'traveler'; }
  function svgIcon(name) { var ns = 'http://www.w3.org/2000/svg', svg = document.createElementNS(ns, 'svg'), use = document.createElementNS(ns, 'use'); svg.setAttribute('class', 'icon'); svg.setAttribute('aria-hidden', 'true'); use.setAttribute('href', '/images/icons.svg#' + name); svg.appendChild(use); return svg; }


  // ---------------------------------------------------------------- cam xuc, anh lon
  var EMOJI = { like: '👍', love: '❤️', haha: '😆', wow: '😮', sad: '😢', angry: '😡' };
  var EMOJI_NAME = { like: 'Thích', love: 'Yêu thích', haha: 'Haha', wow: 'Wow', sad: 'Buồn', angry: 'Phẫn nộ' };
  var EMOJI_ORDER = ['like', 'love', 'haha', 'wow', 'sad', 'angry'];
  function reactionTotal(map) { var n = 0; for (var k in (map || {})) n += map[k]; return n; }
  function topEmoji(map) { return EMOJI_ORDER.filter(function (k) { return (map || {})[k]; }).sort(function (a, b) { return map[b] - map[a]; }).slice(0, 3); }
  function lightbox(urls, start) {
    var i = start, ov = h('div', 'lb-overlay'); ov.setAttribute('role', 'dialog'); ov.setAttribute('aria-label', 'Xem ảnh');
    var img = h('img', 'lb-img'); var close = h('button', 'lb-close', '×'); close.type = 'button'; close.setAttribute('aria-label', 'Đóng');
    var prev = h('button', 'lb-nav lb-prev', '‹'), next = h('button', 'lb-nav lb-next', '›'); prev.type = next.type = 'button'; prev.setAttribute('aria-label', 'Ảnh trước'); next.setAttribute('aria-label', 'Ảnh sau');
    var count = h('span', 'lb-count');
    function show() { img.src = urls[i]; count.textContent = (i + 1) + ' / ' + urls.length; prev.hidden = next.hidden = urls.length < 2; }
    function go(d) { i = (i + d + urls.length) % urls.length; show(); }
    function stop() { document.removeEventListener('keydown', key); ov.remove(); }
    function key(e) { if (e.key === 'Escape') stop(); else if (e.key === 'ArrowLeft') go(-1); else if (e.key === 'ArrowRight') go(1); }
    close.addEventListener('click', stop); prev.addEventListener('click', function (e) { e.stopPropagation(); go(-1); }); next.addEventListener('click', function (e) { e.stopPropagation(); go(1); });
    ov.addEventListener('click', function (e) { if (e.target === ov) stop(); }); document.addEventListener('keydown', key);
    ov.appendChild(close); ov.appendChild(prev); ov.appendChild(img); ov.appendChild(next); ov.appendChild(count); document.body.appendChild(ov); show(); close.focus();
  }
  function modal(title, body) {
    var ov = h('div', 'lb-overlay'); var box = h('div', 'fb-modal'); var head = h('div', 'fb-modal-head'); head.appendChild(h('strong', null, title));
    var x = h('button', 'lb-close inline', '×'); x.type = 'button'; x.setAttribute('aria-label', 'Đóng'); head.appendChild(x); box.appendChild(head); box.appendChild(body); ov.appendChild(box);
    function stop() { document.removeEventListener('keydown', key); ov.remove(); } function key(e) { if (e.key === 'Escape') stop(); }
    x.addEventListener('click', stop); ov.addEventListener('click', function (e) { if (e.target === ov) stop(); }); document.addEventListener('keydown', key); document.body.appendChild(ov); return stop;
  }

  // ---------------------------------------------------------------- binh luan
  function commentsBox(post, countEl) {
    var box = h('div', 'post-comments'), list = h('div'), loaded = false;
    box.appendChild(list);
    function renderAll(items) {
      list.replaceChildren();
      var tops = items.filter(function (c) { return !c.parentId; });
      tops.forEach(function (c) {
        var node = commentNode(c, post, reload); var replies = items.filter(function (r) { return r.parentId === c.id; });
        var wrap = h('div'); wrap.appendChild(node);
        if (replies.length) { var rb = h('div', 'comment-replies'); replies.forEach(function (r) { rb.appendChild(commentNode(r, post, reload)); }); wrap.appendChild(rb); }
        list.appendChild(wrap);
      });
      var live = items.filter(function (c) { return !c.deleted; }).length;
      if (countEl) countEl.textContent = live + ' bình luận';
    }
    function reload() { return api('/api/mxh/bai-viet/' + post.id + '/binh-luan').then(renderAll).catch(function (e) { toast(e.message); }); }
    box.appendChild(commentForm(post.id, null, function () { reload(); }));
    box.load = function () { if (!loaded) { loaded = true; reload(); } };
    return box;
  }
  function commentForm(postId, parentId, done, placeholder) {
    var f = h('form', 'comment-form'); var input = h('input', 'form-control'); input.type = 'text'; input.maxLength = 1500; input.placeholder = placeholder || 'Viết bình luận…'; input.setAttribute('aria-label', 'Bình luận');
    var b = h('button', 'btn btn-dark', 'Gửi'); b.type = 'submit'; f.appendChild(input); f.appendChild(b);
    f.addEventListener('submit', function (e) {
      e.preventDefault(); var text = input.value.trim(); if (!text) return; b.disabled = true;
      var fd = form({ Content: text }); if (parentId) fd.append('ParentId', parentId);
      api('/api/mxh/bai-viet/' + postId + '/binh-luan', { method: 'POST', body: fd }).then(function () { input.value = ''; done(); }).catch(function (err) { toast(err.message); }).then(function () { b.disabled = false; });
    });
    return f;
  }
  function commentNode(c, post, reload) {
    var row = h('div', 'comment');
    if (c.deleted) { row.appendChild(h('small', 'soc-meta', 'Bình luận đã bị xóa')); return row; }
    row.appendChild(S.avatar({ name: c.author, avatar: c.avatar }, 'small'));
    var col = h('div'); col.style.minWidth = '0';
    var bubble = h('div', 'comment-bubble'); var a = h(c.link === '' ? 'span' : 'a'); if (c.link !== '') a.href = c.link || ('/nguoi/' + c.authorId); a.appendChild(h('strong', null, c.author)); bubble.appendChild(a);
    var text = h('p', null, c.content); bubble.appendChild(text); col.appendChild(bubble);
    var meta = h('div', 'comment-meta'); meta.appendChild(h('span', null, when(c.createdAt) + (c.updatedAt ? ' · đã sửa' : '')));
    var like = h('button', c.liked ? 'on' : '', 'Thích' + (c.likes ? ' (' + c.likes + ')' : '')); like.type = 'button';
    like.addEventListener('click', function () { api('/api/mxh/cam-xuc', { method: 'POST', body: form({ type: 'Comment', target: c.id }) }).then(function (r) { c.liked = !!r.mine; c.likes = r.count; like.className = c.liked ? 'on' : ''; like.textContent = 'Thích' + (c.likes ? ' (' + c.likes + ')' : ''); }).catch(function (e) { toast(e.message); }); });
    meta.appendChild(like);
    if (!c.parentId) { var reply = h('button', null, 'Trả lời'); reply.type = 'button'; reply.addEventListener('click', function () { if (col.querySelector('.reply-form')) return; var f = commentForm(post.id, c.id, reload, 'Trả lời ' + c.author + '…'); f.classList.add('reply-form'); col.appendChild(f); f.querySelector('input').focus(); }); meta.appendChild(reply); }
    if (c.mine) {
      var edit = h('button', null, 'Sửa'); edit.type = 'button';
      edit.addEventListener('click', function () {
        var input = h('input', 'form-control'); input.value = c.content; input.maxLength = 1500; var save = h('button', 'btn btn-dark', 'Lưu'); save.type = 'button'; var cancel = h('button', 'btn btn-outline', 'Hủy'); cancel.type = 'button';
        var f = h('div', 'comment-form'); f.appendChild(input); f.appendChild(save); f.appendChild(cancel); bubble.replaceWith(f); input.focus();
        cancel.addEventListener('click', function () { f.replaceWith(bubble); });
        save.addEventListener('click', function () { api('/api/mxh/binh-luan/' + c.id + '/sua', { method: 'POST', body: form({ Content: input.value }) }).then(reload).catch(function (e) { toast(e.message); }); });
      });
      meta.appendChild(edit);
    }
    if (c.canDelete) { var del = h('button', null, 'Xóa'); del.type = 'button'; del.addEventListener('click', function () { window.htConfirm('Xóa bình luận này? Mọi người sẽ không thấy bình luận này nữa.', { ok: 'Xóa bình luận' }).then(function (ok) { if (ok) api('/api/mxh/binh-luan/' + c.id + '/xoa', { method: 'POST' }).then(reload).catch(function (e) { toast(e.message); }); }); }); meta.appendChild(del); }
    col.appendChild(meta); row.appendChild(col); return row;
  }

  // ---------------------------------------------------------------- bai viet
  // The chuyen di cua tin tim ban dong hanh: diem den, ngay, ngan sach, hinh thuc, so nguoi, trang thai va nut hanh dong.
  function tripCard(p, onChange) {
    var st = tripStatus(p), wrap = h('div', 'trip-card is-' + st);
    var head = h('div', 'trip-card-head'); head.appendChild(h('strong', 'trip-card-dest', '📍 ' + (p.destination || 'Chưa rõ điểm đến')));
    head.appendChild(h('span', 'trip-card-status', st === 'past' ? 'Chuyến đã qua' : st === 'full' ? 'Đã đủ người' : 'Đang tìm bạn')); wrap.appendChild(head);
    var facts = h('div', 'trip-card-facts'); var n = tripDays(p.tripStart, p.tripEnd);
    if (p.tripStart) facts.appendChild(h('span', null, '🗓 ' + dm(p.tripStart) + ' → ' + dm(p.tripEnd) + (n > 0 ? ' · ' + n + ' ngày' : '')));
    if (p.budget != null) facts.appendChild(h('span', null, '💰 Khoảng ' + money(p.budget) + '/người'));
    if (p.styleName) facts.appendChild(h('span', null, '🎒 ' + p.styleName));
    if (p.seats) facts.appendChild(h('span', null, '👥 Cần thêm ' + p.seats + ' người'));
    wrap.appendChild(facts);
    var acts = h('div', 'trip-card-actions');
    if (p.mine) {
      var who = h('button', 'btn btn-outline', '👥 ' + p.interested + ' người muốn đi cùng'); who.type = 'button'; who.disabled = !p.interested;
      var list = h('div', 'trip-interested'); list.hidden = true;
      who.addEventListener('click', function () {
        if (!list.hidden) { list.hidden = true; return; }
        list.replaceChildren(h('small', 'soc-meta', 'Đang tải…')); list.hidden = false;
        api('/api/mxh/bai-viet/' + p.id + '/muon-di-cung').then(function (rows) {
          list.replaceChildren();
          if (!rows.length) { list.appendChild(h('small', 'soc-meta', 'Chưa có ai.')); return; }
          rows.forEach(function (r) { var row = h('div', 'trip-interested-row'); var a = h('a', null, r.name); a.href = '/nguoi/' + r.id; row.appendChild(a); row.appendChild(h('small', 'soc-meta', when(r.at))); var c = h('a', 'btn btn-dark', 'Nhắn tin'); c.href = r.chatUrl; row.appendChild(c); list.appendChild(row); });
        }).catch(function (e) { list.replaceChildren(h('small', 'soc-meta', e.message)); });
      });
      acts.appendChild(who);
      if (st !== 'past') {
        var tg = h('button', 'btn ' + (p.full ? 'btn-dark' : 'btn-outline'), p.full ? 'Mở lại tìm người' : '✓ Đã đủ người'); tg.type = 'button';
        tg.addEventListener('click', function () { tg.disabled = true; api('/api/mxh/bai-viet/' + p.id + '/du-nguoi', { method: 'POST', body: form({ full: !p.full }) }).then(function (np) { toast(np.full ? 'Đã đóng tin: đủ người.' : 'Đã mở lại tin tìm bạn.'); onChange(np); }).catch(function (e) { tg.disabled = false; toast(e.message); }); });
        acts.appendChild(tg);
      }
      wrap.appendChild(acts); wrap.appendChild(list);
    } else if (viewerRole() !== 'provider' && st !== 'past') {
      if (st === 'open' || p.meInterested) {
        var want = h('button', 'btn ' + (p.meInterested ? 'btn-outline' : 'btn-dark'), p.meInterested ? '✓ Đã báo muốn đi cùng' : '🙋 Muốn đi cùng'); want.type = 'button';
        want.title = p.meInterested ? 'Bấm để rút lại' : 'Người đăng sẽ nhận được thông báo';
        want.addEventListener('click', function () {
          want.disabled = true; var on = !p.meInterested;
          api('/api/mxh/bai-viet/' + p.id + '/muon-di-cung', { method: 'POST', body: form({ on: on }) }).then(function (r) {
            p.meInterested = r.interested; p.interested = r.count; toast(r.interested ? 'Đã báo cho người đăng. Hãy nhắn tin để trao đổi thêm.' : 'Đã rút lại.'); onChange(p);
          }).catch(function (e) { want.disabled = false; toast(e.message); });
        });
        acts.appendChild(want);
      }
      var msg = h('a', 'btn btn-outline', 'Nhắn tin');
      msg.href = '/tin-nhan/nguoi/' + p.authorId + '?loi-nhan=' + encodeURIComponent('Chào bạn, mình thấy tin tìm bạn đồng hành đi ' + (p.destination || '') + (p.tripStart ? ' (' + dm(p.tripStart) + ' → ' + dm(p.tripEnd) + ')' : '') + '. Mình muốn đi cùng, bạn cho mình hỏi thêm về chuyến đi nhé!');
      acts.appendChild(msg);
      if (p.interested) acts.appendChild(h('small', 'soc-meta', p.interested + ' người đã quan tâm'));
      wrap.appendChild(acts);
    }
    return wrap;
  }
  function renderPost(p, opts) {
    opts = opts || {};
    var card = h('article', 'post panel'); card.dataset.id = p.id;
    var head = h('div', 'post-head'); head.appendChild(S.avatar(person(p)));
    var main = h('div', 'post-head-main'); var name = h('a'); name.href = p.kind === 'Branch' && p.branchId ? '/co-so/' + p.branchId : '/nguoi/' + p.authorId; name.textContent = p.author; main.appendChild(name);
    var sub = h('small'); var link = h('a'); link.href = '/bai-viet/' + p.id; link.textContent = when(p.createdAt); sub.appendChild(link); sub.appendChild(document.createTextNode(' · ' + VIS[p.visibility] + (p.updatedAt ? ' · đã chỉnh sửa' : ''))); main.appendChild(sub); head.appendChild(main);
    var body = h('p', 'post-body', p.content);
    var embed = null;
    if (p.shared) {
      embed = h('div', 'post-embed');
      if (p.shared.gone) embed.appendChild(h('small', 'soc-meta', 'Bài viết gốc không còn hiển thị.'));
      else {
        var ea = h('a'); ea.href = p.shared.kind === 'Branch' && p.shared.branchId ? '/co-so/' + p.shared.branchId : '/bai-viet/' + p.shared.id; ea.appendChild(h('strong', null, p.shared.author)); embed.appendChild(ea);
        embed.appendChild(h('small', 'soc-meta', ' · ' + when(p.shared.createdAt)));
        embed.appendChild(h('p', null, p.shared.content));
        if (p.shared.photos) { var el = h('a', 'text-link', p.shared.photos + ' ảnh trong bài gốc'); el.href = '/bai-viet/' + p.shared.id; embed.appendChild(el); }
      }
    }
    var extra = null;
    if (p.kind === 'Branch') {
      var offerPast = p.newsType === 'UuDai' && p.offerUntil && p.offerUntil < todayIso();
      var bd = h('span', 'post-badge' + (p.newsType ? ' news-' + p.newsType : '') + (offerPast ? ' is-expired' : ''), (p.newsTypeName || 'Giới thiệu cơ sở') + (p.newsType === 'UuDai' && p.offerUntil ? (offerPast ? ' · đã hết hạn' : ' · đến ' + dm(p.offerUntil)) : ''));
      main.appendChild(bd);
    }
    if (p.kind === 'Companion') {
      var bd2 = h('span', 'post-badge', 'Tìm bạn đồng hành'); main.appendChild(bd2);
      extra = tripCard(p, function (np) { var fresh = renderPost(np, opts); card.replaceWith(fresh); });
    }
    if (p.kind === 'Branch' && p.branchId && !p.mine && document.querySelector('[data-soc-feed]') && document.querySelector('[data-soc-feed]').dataset.role === 'traveler') {
      var fol = h('button', 'btn btn-outline post-follow', p.following ? 'Đang theo dõi' : '+ Theo dõi'); fol.type = 'button';
      fol.addEventListener('click', function () { api('/api/mxh/co-so/' + p.branchId + '/theo-doi', { method: 'POST', body: form({ follow: !p.following }) }).then(function (r) { p.following = r.following; fol.textContent = p.following ? 'Đang theo dõi' : '+ Theo dõi'; toast(p.following ? 'Bài viết của cơ sở này sẽ hiện ở Dành cho bạn.' : 'Đã bỏ theo dõi.'); }).catch(function (e) { toast(e.message); }); });
      var followBtn = fol; // dua xuong hang nut cua bai (dau bai chi giu ten, gio)
    }
    if (p.kind === 'Branch' && p.branchId) { var go2 = h('a', 'text-link', 'Xem cơ sở'); go2.href = '/co-so/' + p.branchId; var msg2 = h('a', 'btn btn-outline', 'Nhắn tin cơ sở'); msg2.href = '/tin-nhan/co-so/' + p.branchId; var wrapB = h('div', 'post-trip-info'); wrapB.appendChild(go2); if (typeof followBtn !== 'undefined' && followBtn) wrapB.appendChild(followBtn); wrapB.appendChild(msg2); extra = wrapB; }
    var photos = h('div', 'post-photos n' + Math.min(p.photos, 4) + (p.photos === 1 ? ' one' : ''));
    var urls = []; for (var i = 0; i < p.photos; i++) urls.push('/mxh/bai-viet/' + p.id + '/anh/' + i + (p.updatedAt ? '?v=' + encodeURIComponent(p.updatedAt) : ''));
    urls.slice(0, 4).forEach(function (u, idx) {
      var img = h('img'); img.src = u; img.alt = 'Ảnh ' + (idx + 1) + ' trong bài viết'; img.loading = 'lazy'; img.tabIndex = 0;
      var cell = h('div', 'photo-cell'); cell.appendChild(img);
      if (idx === 3 && p.photos > 4) cell.appendChild(h('span', 'photo-more', '+' + (p.photos - 4)));
      cell.addEventListener('click', function () { lightbox(urls, idx); }); img.addEventListener('keydown', function (e) { if (e.key === 'Enter') lightbox(urls, idx); });
      photos.appendChild(cell);
    });
    var tagList = (p.tags && p.tags.length) ? p.tags : [].concat(p.placeId && p.placeName ? [{ type: 'place', id: p.placeId, name: p.placeName }] : [], p.serviceId && p.serviceName ? [{ type: 'service', id: p.serviceId, name: p.serviceName }] : []);
    if (tagList.length) {
      var tagRow = h('div', 'post-tags');
      tagList.forEach(function (t) { var a = h('a', 'post-tag' + (t.type === 'service' ? ' post-tag-service' : '')); if (t.type === 'service') { a.appendChild(svgIcon('ticket')); a.appendChild(document.createTextNode(' ' + t.name)); a.href = '/Explore/Detail/' + t.id; } else { a.textContent = '📍 ' + t.name; a.href = '/Explore/Place/' + t.id; } if (t.note) a.title = t.note; tagRow.appendChild(a); });
    }
    if (!p.mine) {
      var rmenu = h('div', 'post-menu'); var rt = h('button', 'post-menu-btn', '⋯'); rt.type = 'button'; rt.setAttribute('aria-label', 'Tùy chọn bài viết'); var rl = h('div', 'post-menu-list'); rl.hidden = true;
      var rep = h('button', null, 'Báo cáo bài viết'); rep.type = 'button'; rl.appendChild(rep); rmenu.appendChild(rt); rmenu.appendChild(rl); head.appendChild(rmenu);
      rt.addEventListener('click', function () { rl.hidden = !rl.hidden; });
      document.addEventListener('click', function (e) { if (!rmenu.contains(e.target)) rl.hidden = true; });
      rep.addEventListener('click', function () {
        rl.hidden = true;
        window.htAsk({ title: 'Báo cáo bài viết này?', message: 'Đội ngũ quản trị sẽ xem và xử lý. Người đăng sẽ không biết bạn là người báo cáo.', choices: [{ value: 'Spam', label: 'Spam, quảng cáo' }, { value: 'QuayRoi', label: 'Quấy rối' }, { value: 'LuaDao', label: 'Lừa đảo' }, { value: 'NoiDungXau', label: 'Nội dung xấu' }, { value: 'Khac', label: 'Lý do khác' }], ok: 'Gửi báo cáo', danger: true }).then(function (r) {
          if (!r) return;
          api('/api/mxh/bao-cao', { method: 'POST', body: form({ postId: p.id, reason: r.choice, submissionId: (window.crypto && crypto.randomUUID ? crypto.randomUUID() : '') }) }).then(function () { toast('Đã gửi báo cáo. Cảm ơn bạn.'); }).catch(function (e) { toast(e.message); });
        });
      });
    }
    if (p.mine) {
      var menu = h('div', 'post-menu'); var t = h('button', 'post-menu-btn', '⋯'); t.type = 'button'; t.setAttribute('aria-label', 'Tùy chọn bài viết'); var ml = h('div', 'post-menu-list'); ml.hidden = true;
      var edit = h('button', null, 'Sửa bài viết'); edit.type = 'button'; var del = h('button', null, 'Xóa bài viết'); del.type = 'button'; ml.appendChild(edit); ml.appendChild(del); menu.appendChild(t); menu.appendChild(ml); head.appendChild(menu);
      t.addEventListener('click', function () { ml.hidden = !ml.hidden; });
      document.addEventListener('click', function (e) { if (!menu.contains(e.target)) ml.hidden = true; });
      del.addEventListener('click', function () { ml.hidden = true; window.htConfirm('Xóa bài viết này? Bài viết sẽ không còn hiện với ai nữa, kể cả ảnh và bình luận.', { ok: 'Xóa bài viết' }).then(function (ok) { if (ok) api('/api/mxh/bai-viet/' + p.id + '/xoa', { method: 'POST' }).then(function () { card.remove(); if (opts.onDelete) opts.onDelete(); }).catch(function (e) { toast(e.message); }); }); });
      edit.addEventListener('click', function () {
        ml.hidden = true;
        var editor = composer(function (np) { var fresh = renderPost(np, opts); editor.replaceWith(fresh); }, person(p), { edit: p, onCancel: function () { editor.replaceWith(card); } });
        card.replaceWith(editor); var t0 = editor.querySelector('textarea'); t0.focus(); t0.setSelectionRange(t0.value.length, t0.value.length);
      });
    }
    card.appendChild(head); if (extra) card.appendChild(extra); if (tagList.length) card.appendChild(tagRow); if (p.content) card.appendChild(body); if (p.photos) card.appendChild(photos);
    var stats = h('div', 'post-stats');
    var reactBtn = h('button', 'post-react-sum'); reactBtn.type = 'button';
    function renderReactSum() {
      reactBtn.replaceChildren(); var tot = reactionTotal(p.reactions);
      if (!tot) { reactBtn.hidden = true; return; } reactBtn.hidden = false;
      var ic = h('span', 'react-icons'); topEmoji(p.reactions).forEach(function (k) { ic.appendChild(h('span', null, EMOJI[k])); }); reactBtn.appendChild(ic); reactBtn.appendChild(h('span', null, ' ' + tot));
    }
    renderReactSum();
    reactBtn.addEventListener('click', function () {
      var body = h('div', 'fb-reactors'); body.appendChild(h('small', 'soc-meta', 'Đang tải…'));
      api('/api/mxh/cam-xuc/danh-sach?type=Post&target=' + p.id).then(function (rows) { body.replaceChildren(); if (!rows.length) body.appendChild(h('small', 'soc-meta', 'Chưa có ai.')); rows.forEach(function (r) { var row = h('div', 'fb-person'); row.appendChild(h('span', null, EMOJI[r.emoji] || '👍')); row.appendChild(h('span', null, r.name)); body.appendChild(row); }); }).catch(function (e) { body.textContent = e.message; });
      modal('Cảm xúc', body);
    });
    var cmtCount = h('span', null, ''); var shareCount = h('span', null, '');
    function renderCounts() { cmtCount.textContent = p.comments ? p.comments + ' bình luận' : ''; shareCount.textContent = p.shares ? p.shares + ' lượt chia sẻ' : ''; }
    renderCounts();
    var right = h('span', 'post-stats-right'); right.appendChild(cmtCount); right.appendChild(shareCount);
    stats.appendChild(reactBtn); stats.appendChild(right); card.appendChild(stats);
    var actions = h('div', 'post-actions');
    var reactWrap = h('div', 'react-wrap'); var like = h('button', '', ''); like.type = 'button';
    function renderLike() { var k = p.myReaction; like.className = k ? 'on' : ''; like.textContent = k ? (EMOJI[k] + ' ' + EMOJI_NAME[k]) : '👍 Thích'; }
    renderLike();
    var picker = h('div', 'react-picker'); picker.setAttribute('role', 'menu'); picker.hidden = true;
    function react(k) {
      api('/api/mxh/cam-xuc', { method: 'POST', body: form({ type: 'Post', target: p.id, emoji: k }) }).then(function (r) { p.myReaction = r.mine; p.reactions = r.reactions || {}; p.likes = r.count; renderLike(); renderReactSum(); }).catch(function (e) { toast(e.message); });
    }
    EMOJI_ORDER.forEach(function (k) { var b = h('button', 'react-opt', EMOJI[k]); b.type = 'button'; b.title = EMOJI_NAME[k]; b.setAttribute('aria-label', EMOJI_NAME[k]); b.setAttribute('role', 'menuitem'); b.addEventListener('click', function (e) { e.stopPropagation(); picker.hidden = true; react(k); }); picker.appendChild(b); });
    var hideTimer = null;
    function showPicker() { clearTimeout(hideTimer); picker.hidden = false; } function hidePicker() { hideTimer = setTimeout(function () { picker.hidden = true; }, 250); }
    reactWrap.addEventListener('mouseenter', showPicker); reactWrap.addEventListener('mouseleave', hidePicker); picker.addEventListener('mouseenter', showPicker);
    var pressTimer = null; like.addEventListener('touchstart', function () { pressTimer = setTimeout(showPicker, 450); }, { passive: true }); like.addEventListener('touchend', function () { clearTimeout(pressTimer); });
    like.addEventListener('click', function () { if (!picker.hidden && window.matchMedia('(hover:none)').matches) { picker.hidden = true; return; } react(p.myReaction || 'like'); });
    reactWrap.appendChild(like); reactWrap.appendChild(picker);
    var cm = h('button', null, '💬 Bình luận'); cm.type = 'button';
    actions.appendChild(reactWrap); actions.appendChild(cm);
    var canShare = p.visibility === 'Public' && document.querySelector('[data-soc-feed]') && document.querySelector('[data-soc-feed]').dataset.role !== 'provider';
    if (canShare) {
      var sh = h('button', null, '↗ Chia sẻ'); sh.type = 'button'; actions.appendChild(sh);
      sh.addEventListener('click', function () {
        var body = h('div', 'fb-share'); var ta2 = h('textarea', 'form-control'); ta2.rows = 3; ta2.maxLength = 2000; ta2.placeholder = 'Nói gì đó về bài viết này…';
        var sel2 = h('select', 'form-select'); Object.keys(VIS).forEach(function (k) { var o = h('option', null, VIS[k]); o.value = k; if (k === 'Public') o.selected = true; sel2.appendChild(o); });
        var go = h('button', 'btn btn-dark', 'Chia sẻ ngay'); go.type = 'button'; var row = h('div', 'post-composer-bar'); row.appendChild(sel2); row.appendChild(go);
        body.appendChild(ta2); body.appendChild(row); var stop = modal('Chia sẻ bài viết', body); ta2.focus();
        go.addEventListener('click', function () { go.disabled = true; api('/api/mxh/bai-viet/' + p.id + '/chia-se', { method: 'POST', body: form({ content: ta2.value, visibility: sel2.value }) }).then(function (np) { stop(); toast('Đã chia sẻ lên trang của bạn.'); p.shares = (p.shares || 0) + 1; renderCounts(); if (opts.onShared) opts.onShared(np); }).catch(function (e) { go.disabled = false; toast(e.message); }); });
      });
    }
    var sv = h('button', p.saved ? 'on' : '', p.saved ? '🔖 Đã lưu' : '🔖 Lưu'); sv.type = 'button'; actions.appendChild(sv);
    sv.addEventListener('click', function () { api('/api/mxh/bai-viet/' + p.id + '/luu', { method: 'POST', body: form({ saved: !p.saved }) }).then(function (r) { p.saved = r.saved; sv.className = p.saved ? 'on' : ''; sv.textContent = p.saved ? '🔖 Đã lưu' : '🔖 Lưu'; if (!p.saved && opts.onUnsave) { card.remove(); opts.onUnsave(); } }).catch(function (e) { toast(e.message); }); });
    card.appendChild(actions);
    var cbox = commentsBox(p, cmtCount); cbox.hidden = true; card.appendChild(cbox);
    if (embed) card.insertBefore(embed, stats);
    function openComments() { cbox.hidden = false; cbox.load(); }
    cm.addEventListener('click', function () { if (cbox.hidden) openComments(); else cbox.hidden = true; });
    cmtCount.style.cursor = 'pointer'; cmtCount.addEventListener('click', openComments);
    if (opts.openComments) openComments();
    return card;
  }

  // ---------------------------------------------------------------- soan bai
  // Khung dang bai: chu (tu gian theo noi dung, dem ky tu), toi da 4 anh (chon, keo tha, dan), luu nhap trong trinh duyet,
  // Ctrl+Enter de dang; moi lan dang co ma luot gui nen bam lai/mang cham khong tao bai trung.
  var MAX_PHOTOS = 4, MAX_BYTES = 5 * 1024 * 1024, MAX_CHARS = 4000;
  function uuid() { return window.crypto && crypto.randomUUID ? crypto.randomUUID() : 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, function (c) { var r = Math.random() * 16 | 0; return (c === 'x' ? r : (r & 3 | 8)).toString(16); }); }
  function store(key, val) { try { if (val === undefined) return localStorage.getItem(key); if (val === null) localStorage.removeItem(key); else localStorage.setItem(key, val); } catch (e) { return null; } }
  function isoToday() { var d = new Date(); return d.getFullYear() + '-' + two(d.getMonth() + 1) + '-' + two(d.getDate()); }
  var MAX_TAGS = 5;
  // O gan the bai viet (nhieu the): go de tim dia diem du lich / dich vu (khong dau), o trong thi goi y muc da luu.
  // Chon bang chuot hoac phim mui ten + Enter; moi muc da chon la mot nhan co nut bo; toi da MAX_TAGS the.
  function foldText(t) { return (t || '').normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/đ/g, 'd').replace(/Đ/g, 'D').toLowerCase(); }
  function tagPicker(saved, onChange, opts) {
    opts = opts || {};
    var wrap = h('div', 'post-tag-picker'), chosen = [], items = [], active = -1, seq = 0, timer = null;
    var chips = h('div', 'post-tag-chips');
    var input = h('input', 'form-control'); input.type = 'search'; input.maxLength = 100; input.autocomplete = 'off';
    input.setAttribute('role', 'combobox'); input.setAttribute('aria-autocomplete', 'list'); input.setAttribute('aria-expanded', 'false'); input.setAttribute('aria-label', 'Tìm địa điểm hoặc dịch vụ để gắn vào bài');
    var listId = 'tag-list-' + Math.random().toString(36).slice(2); var list = h('ul', 'post-tag-results'); list.id = listId; list.setAttribute('role', 'listbox'); list.hidden = true; input.setAttribute('aria-controls', listId);
    var field = h('div', 'post-tag-field'); field.appendChild(input); field.appendChild(list);
    wrap.appendChild(chips); wrap.appendChild(field);
    function key(r) { return r.type + ':' + r.id; }
    function isChosen(r) { return chosen.some(function (c) { return key(c) === key(r); }); }
    function iconEl(t) { var sp = h('span', 'post-tag-icon' + (t === 'place' ? '' : ' service')); if (t === 'place') sp.textContent = '📍'; else sp.appendChild(svgIcon('ticket')); return sp; }
    function close() { list.hidden = true; active = -1; input.setAttribute('aria-expanded', 'false'); input.removeAttribute('aria-activedescendant'); }
    function render(rows, emptyText, heading) {
      items = rows.filter(function (r) { return !isChosen(r); }); active = -1; list.replaceChildren();
      if (!items.length) { if (emptyText) { list.appendChild(h('li', 'post-tag-empty', emptyText)); list.hidden = false; input.setAttribute('aria-expanded', 'true'); } else close(); return; }
      var lastGroup = null;
      items.forEach(function (r, i) {
        var group = heading || (r.type === 'place' ? 'Địa điểm du lịch' : 'Dịch vụ');
        if (group !== lastGroup) { var gh = h('li', 'post-tag-group', group); gh.setAttribute('role', 'presentation'); list.appendChild(gh); lastGroup = group; }
        var li = h('li', 'post-tag-option'); li.id = listId + '-' + i; li.setAttribute('role', 'option');
        li.appendChild(iconEl(r.type)); var txt = h('span'); txt.appendChild(h('strong', null, r.name)); if (r.note) txt.appendChild(h('small', null, r.note)); li.appendChild(txt);
        li.addEventListener('mousedown', function (e) { e.preventDefault(); pick(r); });
        li.addEventListener('mousemove', function () { highlight(i); });
        list.appendChild(li);
      });
      list.hidden = false; input.setAttribute('aria-expanded', 'true');
    }
    function highlight(i) {
      active = i; list.querySelectorAll('.post-tag-option').forEach(function (li, n) { var on = n === i; li.classList.toggle('active', on); li.setAttribute('aria-selected', String(on)); if (on) { input.setAttribute('aria-activedescendant', li.id); li.scrollIntoView({ block: 'nearest' }); } });
    }
    function showSaved() {
      var rows = (saved || []).filter(function (r) { return !isChosen(r); }).slice(0, opts.local ? 50 : 8);
      if (opts.local) { render(rows, (saved || []).length ? 'Đã gắn hết dịch vụ của cơ sở.' : 'Cơ sở chưa có dịch vụ đang công bố.', 'Dịch vụ của cơ sở'); return; }
      render(rows, rows.length ? null : 'Gõ ít nhất 2 chữ để tìm, ví dụ: Bà Nà, Hội An, Phú Quốc', rows.length ? 'Đã lưu' : null);
    }
    function search() {
      var q = input.value.trim(); clearTimeout(timer);
      if (opts.local) {
        if (!q) { showSaved(); return; }
        var f = foldText(q); render((saved || []).filter(function (r) { return foldText(r.name + ' ' + (r.note || '')).indexOf(f) >= 0; }), 'Không có dịch vụ khớp “' + q + '”.', 'Dịch vụ của cơ sở'); return;
      }
      if (q.length < 2) { showSaved(); return; }
      timer = setTimeout(function () {
        var mine = ++seq; list.classList.add('loading');
        api('/api/mxh/gan-the?q=' + encodeURIComponent(q)).then(function (rows) { if (mine !== seq) return; render(rows || [], 'Không tìm thấy “' + q + '”. Thử tên khác hoặc tên tỉnh/thành.'); })
          .catch(function (e) { if (mine === seq) render([], e.message || 'Chưa tìm được, hãy thử lại.'); })
          .then(function () { if (mine === seq) list.classList.remove('loading'); });
      }, 250);
    }
    function draw() {
      chips.replaceChildren();
      chosen.forEach(function (c, n) {
        var chip = h('div', 'post-tag-chosen'); chip.appendChild(iconEl(c.type)); var t = h('span'); t.appendChild(h('strong', null, c.name)); if (c.note) t.appendChild(h('small', null, c.note)); chip.appendChild(t);
        var rm = h('button', 'post-tag-remove', '×'); rm.type = 'button'; rm.setAttribute('aria-label', 'Bỏ gắn ' + c.name); rm.addEventListener('click', function () { chosen.splice(n, 1); draw(); onChange(); input.focus(); }); chip.appendChild(rm);
        chips.appendChild(chip);
      });
      chips.hidden = !chosen.length; var full = chosen.length >= MAX_TAGS; field.hidden = full;
      input.placeholder = opts.local ? (chosen.length ? '+ Gắn thêm dịch vụ (' + chosen.length + '/' + MAX_TAGS + ')' : 'Gắn dịch vụ của cơ sở (không bắt buộc)') : (chosen.length ? '+ Gắn thêm địa điểm hoặc dịch vụ (' + chosen.length + '/' + MAX_TAGS + ')' : '📍 Gắn địa điểm, khu du lịch hoặc dịch vụ (không bắt buộc)');
    }
    function set(arr) { chosen = (arr || []).filter(function (c) { return c && (c.type === 'place' || c.type === 'service') && c.id; }).slice(0, MAX_TAGS).map(function (c) { return { type: c.type, id: c.id, name: c.name, note: c.note || '' }; }); input.value = ''; close(); draw(); }
    function pick(r) { if (isChosen(r) || chosen.length >= MAX_TAGS) return; chosen.push({ type: r.type, id: r.id, name: r.name, note: r.note || '' }); input.value = ''; close(); draw(); onChange(); if (chosen.length < MAX_TAGS) input.focus(); }
    input.addEventListener('focus', search);
    input.addEventListener('input', search);
    input.addEventListener('blur', function () { setTimeout(close, 120); });
    input.addEventListener('keydown', function (e) {
      if (e.key === 'ArrowDown' || e.key === 'ArrowUp') { if (list.hidden) search(); if (!items.length) return; e.preventDefault(); highlight((active + (e.key === 'ArrowDown' ? 1 : items.length - 1)) % items.length); }
      else if (e.key === 'Enter') { e.preventDefault(); if (active >= 0 && items[active]) pick(items[active]); }
      else if (e.key === 'Escape') { if (!list.hidden) { e.preventDefault(); close(); } }
      else if (e.key === 'Backspace' && !input.value && chosen.length) { chosen.pop(); draw(); onChange(); }
    });
    draw();
    return { el: wrap, get: function () { return chosen.slice(); }, set: set };
  }
  var NEWS_TYPES = [['UuDai', 'Ưu đãi'], ['MoiCo', 'Mới có'], ['SuKien', 'Sự kiện'], ['HinhAnh', 'Hình ảnh thực tế']];
  function branchServices() { var f = document.querySelector('[data-soc-feed]'); try { return JSON.parse((f && f.dataset.services) || '[]'); } catch (e) { return []; } }
  function savedTags() { var f = document.querySelector('[data-soc-feed]'); try { return JSON.parse((f && f.dataset.saved) || '[]'); } catch (e) { return []; } }

  // Khung soan bai dung cho ca dang moi va sua bai (cfg.edit = bai can sua):
  // chu tu gian + dem ky tu, toi da 4 anh (chon, keo tha, dan; khi sua giu/bo tung anh cu), gan nhieu the,
  // ban nhap (chi khi dang moi), Ctrl+Enter de dang/luu; dang moi co ma luot gui nen bam lai khong tao bai trung.
  function composer(onDone, me, cfg) {
    cfg = cfg || {};
    var post = cfg.edit || null, isEdit = !!post;
    var branchMode = cfg.provider || (isEdit && post.kind === 'Branch'), sharedMode = isEdit && !!post.shared;
    var canTag = !sharedMode, canPhoto = !sharedMode;
    var asName = isEdit ? (post.branchName || post.author) : ((cfg.branches || [])[0] || {}).name;
    // Nha cung cap: moi co so mot ban nhap (doi co so khong mang ban nhap sang co so khac).
    var draftKey = 'hanhtrinh.postDraft.' + (cfg.provider ? 'p' : 't') + '.' + (cfg.userId || 'me') + (cfg.provider ? '.' + (((cfg.branches || [])[0] || {}).id || 'none') : ''), visKey = 'hanhtrinh.postVis.' + (cfg.userId || 'me');
    var box = h('form', 'post-composer panel' + (isEdit ? ' post-editor' : '')); box.noValidate = true;
    if (isEdit) box.appendChild(h('div', 'post-editor-head', sharedMode ? 'Sửa lời giới thiệu bài chia sẻ' : 'Sửa bài viết'));
    // Nha cung cap: noi ro tin dang cho co so nao
    if (branchMode && asName) { var asLine = h('div', 'post-as'); asLine.appendChild(svgIcon('pin')); asLine.appendChild(document.createTextNode(' Đăng với tư cách ')); asLine.appendChild(h('strong', null, asName)); box.appendChild(asLine); }
    var top = h('div', 'post-composer-top');
    top.appendChild(S.avatar(me || { name: 'Tôi' })); var ta = h('textarea', 'form-control'); ta.placeholder = branchMode ? 'Đăng tin mới cho cơ sở…' : 'Bạn đang nghĩ gì?'; ta.maxLength = MAX_CHARS; ta.rows = isEdit ? 3 : 1; ta.setAttribute('aria-label', 'Nội dung bài viết'); top.appendChild(ta); box.appendChild(top);
    var meta = h('div', 'post-composer-meta'); var draftNote = h('small', 'post-draft-note'); var count = h('small', 'post-count'); count.setAttribute('aria-live', 'polite'); meta.appendChild(draftNote); meta.appendChild(count); box.appendChild(meta);
    var previews = h('div', 'post-previews'); box.appendChild(previews);
    var bar = h('div', 'post-composer-bar'); var left = h('div', 'soc-card-actions');
    var lab = h('label', 'post-tool'); lab.innerHTML = '<svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="1.8" aria-hidden="true"><rect x="3" y="4" width="18" height="16" rx="3"/><circle cx="9" cy="10" r="2"/><path d="m21 16-5-5-9 9"/></svg>'; lab.title = 'Thêm ảnh (tối đa ' + MAX_PHOTOS + ' ảnh JPG/PNG; kéo thả hoặc dán cũng được)'; lab.setAttribute('aria-label', 'Thêm ảnh'); var file = h('input'); file.type = 'file'; file.accept = 'image/jpeg,image/png'; file.multiple = true; file.hidden = true; lab.appendChild(file); lab.hidden = !canPhoto;
    var kindSel = h('select', 'form-select'); kindSel.setAttribute('aria-label', 'Loại bài viết'); (branchMode ? [['Branch', 'Giới thiệu cơ sở']] : [['Share', 'Chia sẻ'], ['Companion', 'Tìm bạn đồng hành']]).forEach(function (k) { var o = h('option', null, k[1]); o.value = k[0]; kindSel.appendChild(o); });
    var branchSel = null;
    if (cfg.provider && !isEdit) { branchSel = h('select', 'form-select'); branchSel.setAttribute('aria-label', 'Cơ sở'); (cfg.branches || []).forEach(function (b) { var o = h('option', null, b.name); o.value = b.id; branchSel.appendChild(o); }); if (!(cfg.branches || []).length) branchSel = null; }
    // Tim ban dong hanh: diem den + ngay di/ve co nhan; ngay di tu hom nay (khi sua: duoc giu ngay di cu), ngay ve khong truoc ngay di.
    var trip = h('div', 'post-trip'); trip.hidden = true;
    function field(label, input) { var w = h('label', 'post-trip-field'); w.appendChild(h('span', null, label)); w.appendChild(input); return w; }
    var minStart = isoToday(); if (isEdit && post.tripStart && post.tripStart < minStart) minStart = post.tripStart;
    var dest = h('input', 'form-control'); dest.type = 'text'; dest.maxLength = 200; dest.placeholder = 'Ví dụ: Đà Nẵng';
    var d1 = h('input', 'form-control'); d1.type = 'date'; d1.min = minStart; var d2 = h('input', 'form-control'); d2.type = 'date'; d2.min = minStart;
    d1.addEventListener('change', function () { d2.min = d1.value || minStart; if (d2.value && d1.value && d2.value < d1.value) d2.value = d1.value; });
    var budget = h('input', 'form-control'); budget.type = 'number'; budget.min = '0'; budget.max = '1000000000'; budget.step = '100000'; budget.inputMode = 'numeric'; budget.placeholder = 'Ví dụ: 3000000';
    var style = h('select', 'form-select'); STYLE_OPTIONS.forEach(function (o) { var x = h('option', null, o[1]); x.value = o[0]; style.appendChild(x); });
    var seats = h('select', 'form-select'); var s0 = h('option', null, 'Chưa rõ'); s0.value = ''; seats.appendChild(s0); for (var sn = 1; sn <= 10; sn++) { var so = h('option', null, sn + ' người'); so.value = String(sn); seats.appendChild(so); }
    // Goi y diem den: tinh/thanh, quan/huyen, dia diem du lich (datalist cua trinh duyet).
    var destList = h('datalist'); destList.id = 'dest-' + Math.random().toString(36).slice(2); dest.setAttribute('list', destList.id); dest.autocomplete = 'off'; var destTimer = null, destSeq = 0;
    dest.addEventListener('input', function () {
      clearTimeout(destTimer); var q = dest.value.trim(); if (q.length < 2) return;
      destTimer = setTimeout(function () { var mine = ++destSeq; api('/api/mxh/diem-den?q=' + encodeURIComponent(q)).then(function (rows) { if (mine !== destSeq) return; destList.replaceChildren(); (rows || []).forEach(function (r) { var o = h('option'); o.value = r.name; if (r.note) o.label = r.note; destList.appendChild(o); }); }).catch(function () { }); }, 250);
    });
    trip.appendChild(field('Điểm đến', dest)); trip.appendChild(field('Ngày đi', d1)); trip.appendChild(field('Ngày về', d2));
    trip.appendChild(field('Ngân sách dự kiến (đ/người)', budget)); trip.appendChild(field('Hình thức đi', style)); trip.appendChild(field('Cần tìm thêm', seats)); trip.appendChild(destList); box.appendChild(trip);
    // Loai tin cua co so (mot lua chon, bam lai de bo) va han uu dai
    var newsType = '', newsRow = null, offerWrap = null, offer = h('input', 'form-control'); offer.type = 'date'; offer.min = isoToday(); offer.setAttribute('aria-label', 'Ưu đãi đến ngày');
    function setNews(t) { newsType = t || ''; if (newsRow) newsRow.querySelectorAll('button').forEach(function (b) { var on = b.dataset.news === newsType; b.classList.toggle('on', on); b.setAttribute('aria-pressed', String(on)); }); if (offerWrap) offerWrap.hidden = newsType !== 'UuDai'; refresh(); }
    if (branchMode && !sharedMode) {
      newsRow = h('div', 'post-news'); newsRow.setAttribute('role', 'group'); newsRow.setAttribute('aria-label', 'Loại tin');
      newsRow.appendChild(h('span', 'post-news-label', 'Loại tin'));
      NEWS_TYPES.forEach(function (n) { var b = h('button', null, n[1]); b.type = 'button'; b.dataset.news = n[0]; b.setAttribute('aria-pressed', 'false'); b.addEventListener('click', function () { setNews(newsType === n[0] ? '' : n[0]); saveDraft(); box.classList.add('open'); if (newsType === 'UuDai') offer.focus(); }); newsRow.appendChild(b); });
      offerWrap = h('label', 'post-offer'); offerWrap.appendChild(h('span', null, 'Ưu đãi đến ngày')); offerWrap.appendChild(offer); offerWrap.hidden = true; newsRow.appendChild(offerWrap);
      box.appendChild(newsRow);
      offer.addEventListener('change', function () { refresh(); saveDraft(); });
    }
    var tagger = canTag ? tagPicker(branchMode ? (cfg.services || branchServices()) : (cfg.saved || savedTags()), function () { saveDraft(); }, { local: branchMode }) : null; if (tagger) box.appendChild(tagger.el);
    var kinds = h('div', 'post-kinds');
    function setKind(k) { kindSel.value = k; trip.hidden = k !== 'Companion'; ta.placeholder = k === 'Companion' ? 'Bạn muốn đi cùng ai, kiểu chuyến đi thế nào?' : (branchMode ? 'Đăng tin mới cho cơ sở…' : 'Bạn đang nghĩ gì?'); kinds.querySelectorAll('button').forEach(function (x) { x.classList.toggle('on', x.dataset.kind === k); }); refresh(); }
    kindSel.addEventListener('change', function () { setKind(kindSel.value); saveDraft(); });
    var sel = h('select', 'form-select'); sel.setAttribute('aria-label', 'Ai được xem'); var lastVis = isEdit ? post.visibility : store(visKey); Object.keys(VIS).forEach(function (k) { var o = h('option', null, VIS[k]); o.value = k; if (k === (VIS[lastVis] ? lastVis : 'Friends')) o.selected = true; sel.appendChild(o); });
    sel.addEventListener('change', function () { if (!isEdit) store(visKey, sel.value); });
    // Loai bai: hai nut khi dang moi; khi sua giu nguyen loai bai.
    if (!branchMode && !isEdit) { kindSel.hidden = true; [['Share', 'Chia sẻ'], ['Companion', 'Tìm bạn đồng hành']].forEach(function (k, n) { var b = h('button', n === 0 ? 'on' : '', k[1]); b.type = 'button'; b.dataset.kind = k[0]; b.addEventListener('click', function () { setKind(k[0]); saveDraft(); box.classList.add('open'); if (k[0] === 'Companion') dest.focus(); }); kinds.appendChild(b); }); }
    sel.classList.add('post-vis'); Array.prototype.forEach.call(sel.options, function (o) { o.textContent = (o.value === 'Public' ? '🌐 ' : o.value === 'Friends' ? '👥 ' : '🔒 ') + o.textContent; });
    // Co so dang chon chua duoc duyet: noi ro va dan toi trang co so, khong de o chon rong.
    var blocked = cfg.provider && !isEdit && !(cfg.branches || []).length;
    if (blocked) { var note = h('p', 'post-blocked'); note.appendChild(document.createTextNode('Cơ sở đang chọn chưa được duyệt nên chưa đăng tin được. ')); var ln = h('a', null, 'Xem cơ sở của tôi'); ln.href = '/nha-cung-cap/co-so'; note.appendChild(ln); box.insertBefore(note, box.firstChild); ta.disabled = true; ta.placeholder = 'Chưa đăng tin được'; lab.hidden = true; }
    left.appendChild(lab); if (!branchMode && !isEdit) { left.appendChild(kinds); left.appendChild(kindSel); } if (branchSel && (cfg.branches || []).length !== 1) left.appendChild(branchSel);
    var right = h('div', 'post-composer-right'); if (!branchMode) right.appendChild(sel);
    var cancel = null; if (isEdit) { cancel = h('button', 'btn btn-outline', 'Hủy'); cancel.type = 'button'; right.appendChild(cancel); }
    var go = h('button', 'btn btn-dark', isEdit ? 'Lưu' : 'Đăng'); go.type = 'submit'; go.title = (isEdit ? 'Lưu' : 'Đăng') + ' (Ctrl + Enter)'; right.appendChild(go); bar.appendChild(left); bar.appendChild(right); box.appendChild(bar);
    // Gon khi chua soan (chi dang moi cua khach): mot dong; bam vao (hoac chon anh) thi mo rong.
    if (!isEdit && !blocked) { box.classList.add('post-composer-compact'); ['focus', 'click', 'input'].forEach(function (ev) { ta.addEventListener(ev, function () { box.classList.add('open'); }); }); }

    // photos: anh cu {old:true,index,url} (chi khi sua) va anh moi {file,url}
    var photos = [], sending = false, submission = uuid(), draftTimer = null;
    var initial = '';

    // ---- noi dung: tu gian, dem ky tu, trang thai nut
    function grow() { ta.style.height = 'auto'; ta.style.height = Math.min(ta.scrollHeight + 2, 420) + 'px'; }
    function snapshot() { return JSON.stringify([ta.value, sel.value, newsType, offer.value, dest.value, d1.value, d2.value, budget.value, style.value, seats.value, tagger ? tagger.get().map(function (t) { return t.type + ':' + t.id; }) : [], photos.map(function (x) { return x.old ? 'o' + x.index : 'n' + x.file.name + x.file.size; })]); }
    function refresh() {
      var n = ta.value.length; count.textContent = n >= MAX_CHARS - 500 ? n + ' / ' + MAX_CHARS + ' ký tự' : ''; count.classList.toggle('warn', n >= MAX_CHARS - 100);
      var comp = kindSel.value === 'Companion';
      var empty = !ta.value.trim() && !photos.length && !comp && !sharedMode;
      go.disabled = sending || blocked || empty || (isEdit && snapshot() === initial);
    }
    ta.addEventListener('input', function () { grow(); refresh(); saveDraft(); });
    ta.addEventListener('keydown', function (e) { if (e.key === 'Enter' && (e.ctrlKey || e.metaKey)) { e.preventDefault(); if (!go.disabled) { if (box.requestSubmit) box.requestSubmit(); else box.dispatchEvent(new Event('submit', { cancelable: true })); } } });
    [sel, dest, d1, d2, budget, style, seats].forEach(function (el) { el.addEventListener('input', refresh); el.addEventListener('change', refresh); });

    // ---- anh: chon, keo tha, dan; xem truoc co nut bo; bao ro khi vuot gioi han
    function addFiles(list) {
      var skipped = { type: 0, size: 0, more: 0 };
      Array.prototype.forEach.call(list, function (f) {
        if (!/^image\/(jpeg|png)$/.test(f.type) && !/\.(jpe?g|png)$/i.test(f.name || '')) skipped.type++;
        else if (f.size > MAX_BYTES) skipped.size++;
        else if (photos.length >= MAX_PHOTOS) skipped.more++;
        else photos.push({ file: f, url: URL.createObjectURL(f) });
      });
      var msg = [];
      if (skipped.type) msg.push(skipped.type + ' tệp không phải ảnh JPG/PNG');
      if (skipped.size) msg.push(skipped.size + ' ảnh lớn hơn 5 MB');
      if (skipped.more) msg.push('mỗi bài tối đa ' + MAX_PHOTOS + ' ảnh');
      if (msg.length) toast('Đã bỏ qua: ' + msg.join(', ') + '.');
      if (list.length) box.classList.add('open');
      renderPreviews();
    }
    function renderPreviews() {
      previews.replaceChildren();
      photos.forEach(function (x, i) {
        var wrap = h('span', 'post-preview'); var img = h('img'); img.src = x.url; img.alt = 'Ảnh ' + (i + 1) + (x.old ? ' đang có trong bài' : ' sẽ đăng');
        var rm = h('button', 'post-preview-remove', '×'); rm.type = 'button'; rm.title = 'Bỏ ảnh này'; rm.setAttribute('aria-label', 'Bỏ ảnh ' + (i + 1));
        rm.addEventListener('click', function () { var gone = photos.splice(i, 1)[0]; if (gone && gone.file) URL.revokeObjectURL(gone.url); renderPreviews(); });
        wrap.appendChild(img); wrap.appendChild(rm); if (!x.old && isEdit) wrap.appendChild(h('span', 'post-preview-new', 'Mới')); previews.appendChild(wrap);
      });
      if (photos.length) previews.appendChild(h('small', 'post-preview-count', photos.length + '/' + MAX_PHOTOS + ' ảnh'));
      lab.classList.toggle('disabled', photos.length >= MAX_PHOTOS); refresh();
    }
    file.addEventListener('change', function () { addFiles(file.files); file.value = ''; });
    ta.addEventListener('paste', function (e) { var pasted = (e.clipboardData && e.clipboardData.files) || []; if (pasted.length && !blocked && canPhoto) { e.preventDefault(); addFiles(pasted); } });
    function hasFiles(e) { return e.dataTransfer && Array.prototype.indexOf.call(e.dataTransfer.types || [], 'Files') >= 0; }
    ['dragenter', 'dragover'].forEach(function (ev) { box.addEventListener(ev, function (e) { if (blocked || !canPhoto || !hasFiles(e)) return; e.preventDefault(); box.classList.add('dragging'); }); });
    box.addEventListener('dragleave', function (e) { if (!box.contains(e.relatedTarget)) box.classList.remove('dragging'); });
    box.addEventListener('drop', function (e) { box.classList.remove('dragging'); if (blocked || !canPhoto || !hasFiles(e)) return; e.preventDefault(); addFiles(e.dataTransfer.files); });

    // ---- nhap (chi khi dang moi): luu noi dung dang soan (khong luu anh) de mo lai trang van con
    function saveDraft() {
      refresh(); if (isEdit) return;
      clearTimeout(draftTimer);
      draftTimer = setTimeout(function () {
        var d = { text: ta.value, kind: kindSel.value, news: newsType, offer: offer.value, dest: dest.value, d1: d1.value, d2: d2.value, budget: budget.value, style: style.value, seats: seats.value, tags: tagger ? tagger.get() : [] };
        var empty = !d.text.trim() && !d.news && !d.dest.trim() && !d.d1 && !d.d2 && !d.budget && !d.style && !d.seats && !d.tags.length;
        store(draftKey, empty ? null : JSON.stringify(d)); draftNote.textContent = empty ? '' : 'Đã lưu nháp';
      }, 400);
    }
    [dest, d1, d2, budget, style, seats].forEach(function (el) { el.addEventListener('input', saveDraft); el.addEventListener('change', saveDraft); });
    if (isEdit) {
      // dien san noi dung bai can sua
      ta.value = post.content || ''; if (post.kind === 'Companion') { dest.value = post.destination || ''; d1.value = post.tripStart || ''; d2.value = post.tripEnd || ''; d2.min = d1.value || minStart; budget.value = post.budget != null ? String(post.budget) : ''; style.value = post.style || ''; seats.value = post.seats ? String(post.seats) : ''; setKind('Companion'); } else kindSel.value = branchMode ? 'Branch' : 'Share';
      if (newsRow) { setNews(post.newsType || ''); offer.value = post.offerUntil || ''; if (post.offerUntil && post.offerUntil < isoToday()) offer.min = post.offerUntil; }
      if (tagger) tagger.set((post.tags && post.tags.length) ? post.tags : [].concat(post.placeId ? [{ type: 'place', id: post.placeId, name: post.placeName }] : [], post.serviceId ? [{ type: 'service', id: post.serviceId, name: post.serviceName }] : []));
      for (var pi = 0; pi < (post.photos || 0); pi++) photos.push({ old: true, index: pi, url: '/mxh/bai-viet/' + post.id + '/anh/' + pi + '?v=' + encodeURIComponent(post.updatedAt || '') });
      renderPreviews(); initial = snapshot(); setTimeout(grow, 0);
      cancel.addEventListener('click', function () { (snapshot() === initial ? Promise.resolve(true) : window.htConfirm('Bỏ những gì bạn vừa sửa? Các thay đổi chưa lưu sẽ mất.', { ok: 'Bỏ thay đổi', cancel: 'Sửa tiếp' })).then(function (ok) { if (!ok) return; photos.forEach(function (x) { if (x.file) URL.revokeObjectURL(x.url); }); if (cfg.onCancel) cfg.onCancel(); }); });
    } else (function restore() {
      var raw = store(draftKey); if (!raw || blocked) return; var d; try { d = JSON.parse(raw); } catch (e) { return; }
      ta.value = d.text || ''; dest.value = d.dest || ''; if (d.d1 && d.d1 >= isoToday()) d1.value = d.d1; d2.min = d1.value || isoToday(); if (d.d2 && d.d2 >= d2.min) d2.value = d.d2;
      budget.value = d.budget || ''; style.value = d.style || ''; seats.value = d.seats || '';
      if (newsRow) { setNews(d.news || ''); if (d.offer && d.offer >= isoToday()) offer.value = d.offer; }
      if (tagger) tagger.set(d.tags || (d.tag ? [d.tag] : []));
      if (!branchMode && d.kind === 'Companion') setKind('Companion');
      if (ta.value || dest.value || (tagger && tagger.get().length)) { box.classList.add('open'); draftNote.textContent = 'Đã khôi phục bản nháp'; setTimeout(grow, 0); }
    })();

    // ---- dang / luu
    function reset() {
      clearTimeout(draftTimer); ta.value = ''; if (newsRow) { setNews(''); offer.value = ''; } dest.value = ''; d1.value = ''; d2.value = ''; d2.min = isoToday(); budget.value = ''; style.value = ''; seats.value = ''; if (tagger) tagger.set([]);
      photos.forEach(function (x) { if (x.file) URL.revokeObjectURL(x.url); }); photos = []; renderPreviews();
      if (!branchMode) { setKind('Share'); box.classList.remove('open'); } ta.style.height = ''; store(draftKey, null); draftNote.textContent = ''; submission = uuid(); refresh();
    }
    box.addEventListener('submit', function (e) {
      e.preventDefault(); if (sending || go.disabled) return; var text = ta.value.trim(); var comp = kindSel.value === 'Companion';
      if (!text && !photos.length && !comp && !sharedMode) { toast('Hãy viết nội dung hoặc chọn ảnh.'); ta.focus(); return; }
      if (comp && !dest.value.trim()) { toast('Nhập điểm đến để tìm bạn đồng hành.'); dest.focus(); return; }
      if (comp && (!d1.value || !d2.value)) { toast('Chọn ngày đi và ngày về.'); (d1.value ? d2 : d1).focus(); return; }
      if (comp && d2.value < d1.value) { toast('Ngày về không được trước ngày đi.'); d2.focus(); return; }
      if (comp && budget.value && !(Number(budget.value) >= 0 && Number(budget.value) <= 1000000000)) { toast('Ngân sách dự kiến từ 0 đến 1 tỷ đồng.'); budget.focus(); return; }
      if (cfg.provider && !isEdit && (!branchSel || !branchSel.value)) { toast('Chọn cơ sở để đăng tin.'); return; }
      var fd = form({ Content: text, Visibility: sel.value });
      if (!isEdit) { fd.append('Kind', kindSel.value); fd.append('SubmissionId', submission); if (cfg.provider) fd.append('BranchId', branchSel.value); }
      if (tagger) fd.append('Tags', tagger.get().map(function (t) { return t.type + ':' + t.id; }).join(','));
      if (newsRow) { fd.append('NewsType', newsType); if (newsType === 'UuDai' && offer.value) fd.append('OfferUntil', offer.value); }
      if (comp) { fd.append('Destination', dest.value.trim()); fd.append('TripStart', d1.value); fd.append('TripEnd', d2.value); if (budget.value) fd.append('Budget', String(Math.round(Number(budget.value)))); if (style.value) fd.append('Style', style.value); if (seats.value) fd.append('Seats', seats.value); }
      if (isEdit) fd.append('KeepPhotos', photos.filter(function (x) { return x.old; }).map(function (x) { return x.index; }).join(','));
      photos.forEach(function (x) { if (x.file) fd.append('Photos', x.file); });
      sending = true; go.textContent = isEdit ? 'Đang lưu…' : 'Đang đăng…'; box.classList.add('sending'); refresh();
      api(isEdit ? '/api/mxh/bai-viet/' + post.id + '/sua' : '/api/mxh/bai-viet', { method: 'POST', body: fd })
        .then(function (p) {
          if (isEdit) { photos.forEach(function (x) { if (x.file) URL.revokeObjectURL(x.url); }); onDone(p); toast('Đã lưu thay đổi.'); return; }
          reset(); onDone(p); toast(p.visibility === 'Private' ? 'Đã đăng bài (chỉ mình bạn xem được).' : 'Đã đăng bài.');
        })
        .catch(function (err) { toast((err && err.message ? err.message + ' ' : (isEdit ? 'Chưa lưu được. ' : 'Chưa đăng được bài. ')) + 'Nội dung vẫn được giữ, hãy thử lại.'); })
        .then(function () { sending = false; go.textContent = isEdit ? 'Lưu' : 'Đăng'; box.classList.remove('sending'); refresh(); });
    });
    // Co so chua duoc duyet: chi giu loi nhac, an cac cong cu dang tin
    if (blocked) [newsRow, tagger && tagger.el, bar, meta].forEach(function (e) { if (e) e.hidden = true; });
    refresh();
    return box;
  }

  // ---------------------------------------------------------------- danh sach co phan trang
  function list(root, urlFor, opts) {
    opts = opts || {};
    var banner = h('button', 'btn btn-dark post-new-banner'); banner.type = 'button'; banner.hidden = true;
    var items = h('div'), more = h('button', 'btn btn-outline post-more', 'Xem thêm bài viết'); more.type = 'button'; more.hidden = true; var empty = h('p', 'soc-empty', ''); empty.hidden = true;
    var sentinel = h('div', 'post-sentinel'); sentinel.setAttribute('aria-hidden', 'true');
    root.appendChild(banner); root.appendChild(items); root.appendChild(empty); root.appendChild(more); root.appendChild(sentinel);
    var last = null, newest = 0, loading = false, done = false, timer = null, alive = true;
    function checkEmpty() { empty.hidden = items.children.length > 0; empty.textContent = opts.emptyText || 'Chưa có bài viết nào.'; }
    function card(p) { return renderPost(p, { onDelete: checkEmpty, onUnsave: opts.unsaveRemoves ? checkEmpty : null, onShared: opts.onShared }); }
    function load(reset) {
      if (loading) return; loading = true;
      if (reset) { items.replaceChildren(); last = null; done = false; newest = 0; banner.hidden = true; }
      api(urlFor(last)).then(function (page) {
        page.forEach(function (p) { items.appendChild(card(p)); last = p.id; if (p.id > newest) newest = p.id; });
        done = page.length < 10; more.hidden = done; checkEmpty();
      }).catch(function (e) { toast(e.message); }).then(function () { loading = false; });
    }
    more.addEventListener('click', function () { load(false); });
    if ('IntersectionObserver' in window) {
      var io = new IntersectionObserver(function (es) { if (es[0].isIntersecting && !done && !loading && last) load(false); }, { rootMargin: '400px' });
      io.observe(sentinel);
    }
    banner.addEventListener('click', function () { load(true); window.scrollTo({ top: 0, behavior: 'smooth' }); });
    function poll() {
      if (!alive || !opts.pollUrl) return;
      if (!root.isConnected) { alive = false; return; }
      if (document.hidden || !newest) { timer = setTimeout(poll, 45000); return; }
      api(opts.pollUrl(newest)).then(function (r) { if (r && r.count > 0) { banner.textContent = 'Có ' + r.count + ' bài viết mới — bấm để xem'; banner.hidden = false; } }).catch(function () { }).then(function () { timer = setTimeout(poll, 45000); });
    }
    if (opts.pollUrl) timer = setTimeout(poll, 45000);
    load(true);
    return { prepend: function (p) { items.insertBefore(card(p), items.firstChild); if (p.id > newest) newest = p.id; checkEmpty(); }, reload: function () { load(true); }, stop: function () { alive = false; clearTimeout(timer); } };
  }

  // ---------------------------------------------------------------- trang Bang tin
  var feed = document.querySelector('[data-soc-feed]');
  if (feed) {
    var isProv = feed.dataset.role === 'provider';
    var branches0 = JSON.parse(feed.dataset.branches || '[]');
    var scope = 'all', area = h('div'), tabs = h('div', 'soc-tabs');
    // Bang tin chung cho moi vai tro. Khach co them nut "Tim ban dong hanh": chi bai tim ban con han, loc theo diem den va ngay,
    // xep theo ngay khoi hanh (bai dang lan trong bang tin chung thi khong tim lai duoc).
    var filters = isProv ? [] : [['all', 'Tất cả'], ['companion', 'Tìm bạn đồng hành']];
    var btns = {}; filters.forEach(function (f) { var bt = h('button', null, f[1]); bt.type = 'button'; bt.setAttribute('aria-pressed', 'false'); bt.addEventListener('click', function () { open(f[0]); }); btns[f[0]] = bt; tabs.appendChild(bt); });
    tabs.setAttribute('role', 'group'); tabs.setAttribute('aria-label', 'Lọc bài viết');
    var savedHead = h('div', 'soc-saved-head'); savedHead.hidden = true; savedHead.appendChild(h('strong', null, 'Bài đã lưu')); var back = h('a', null, '← Về bảng tin'); back.href = '/bang-tin'; savedHead.appendChild(back);
    var searchBox = h('input', 'form-control'); searchBox.type = 'search'; searchBox.placeholder = 'Lọc theo điểm đến, ví dụ: Đà Lạt'; searchBox.maxLength = 100; searchBox.setAttribute('aria-label', 'Lọc theo điểm đến'); var searchTimer = null;
    // Loc theo thoi gian: lay bai co chuyen di giao voi khoang ngay ban chon (bo trong mot dau = khong gioi han dau do).
    var fromBox = h('input', 'form-control'); fromBox.type = 'date'; fromBox.setAttribute('aria-label', 'Đi từ ngày');
    var toBox = h('input', 'form-control'); toBox.type = 'date'; toBox.setAttribute('aria-label', 'Đến ngày');
    var clearDays = h('button', 'soc-filter-clear', 'Bỏ lọc ngày'); clearDays.type = 'button'; clearDays.hidden = true;
    var filterBar = h('div', 'soc-companion-filter'); filterBar.hidden = true;
    var fDest = h('label', null); fDest.appendChild(h('span', null, 'Điểm đến')); fDest.appendChild(searchBox);
    var fFrom = h('label', null); fFrom.appendChild(h('span', null, 'Đi từ ngày')); fFrom.appendChild(fromBox);
    var fTo = h('label', null); fTo.appendChild(h('span', null, 'Đến ngày')); fTo.appendChild(toBox);
    filterBar.appendChild(fDest); filterBar.appendChild(fFrom); filterBar.appendChild(fTo); filterBar.appendChild(clearDays); filterBar.appendChild(h('small', 'soc-meta', 'Chỉ hiện bài tìm bạn còn hạn có ngày đi trùng khoảng bạn chọn, xếp theo ngày đi.'));
    var handle;
    var comp = composer(function (p) { if (handle) handle.prepend(p); }, { name: feed.dataset.name || 'Tôi', avatar: feed.dataset.avatar || null }, { provider: isProv, branches: JSON.parse(feed.dataset.branches || '[]'), saved: JSON.parse(feed.dataset.saved || '[]'), userId: feed.dataset.userId });
    feed.appendChild(comp); if (filters.length) { feed.appendChild(tabs); feed.appendChild(filterBar); } feed.appendChild(savedHead); feed.appendChild(area);
    function open(s) { scope = s; Object.keys(btns).forEach(function (k) { btns[k].classList.toggle('active', k === s); btns[k].setAttribute('aria-pressed', String(k === s)); }); var saved = s === 'saved'; tabs.hidden = saved; savedHead.hidden = !saved; comp.hidden = saved; filterBar.hidden = s !== 'companion'; area.replaceChildren(); if (handle && handle.stop) handle.stop(); handle = list(area, function (before) { return '/api/mxh/bai-viet?scope=' + scope + (scope === 'branch' ? '&branchId=' + branches0[0].id : '') + (scope === 'companion' && searchBox.value.trim() ? '&q=' + encodeURIComponent(searchBox.value.trim()) : '') + (scope === 'companion' && fromBox.value ? '&tuNgay=' + fromBox.value : '') + (scope === 'companion' && toBox.value ? '&denNgay=' + toBox.value : '') + (before ? '&before=' + before : ''); }, {
      emptyText: s === 'home' ? 'Chưa có bài của bạn bè. Kết bạn hoặc theo dõi cơ sở để thấy thêm bài viết.' : s === 'saved' ? 'Bạn chưa lưu bài viết nào. Bấm 🔖 Lưu dưới một bài để xem lại ở đây.' : s === 'companion' ? 'Chưa có bài tìm bạn đồng hành phù hợp.' : 'Chưa có bài viết nào.',
      unsaveRemoves: s === 'saved',
      onShared: function (np) { if ((scope === 'home' || scope === 'all') && handle) handle.prepend(np); },
      pollUrl: s === 'saved' ? null : function (since) { return '/api/mxh/bai-viet-moi?scope=' + scope + '&since=' + since + (scope === 'branch' ? '&branchId=' + branches0[0].id : ''); }
    }); }
    searchBox.addEventListener('input', function () { clearTimeout(searchTimer); searchTimer = setTimeout(function () { open('companion'); }, 350); });
    var today0 = new Date(Date.now() - new Date().getTimezoneOffset() * 60000).toISOString().slice(0, 10); fromBox.min = today0; toBox.min = today0;
    var onDays = function () { if (fromBox.value && toBox.value && toBox.value < fromBox.value) toBox.value = fromBox.value; toBox.min = fromBox.value || today0; clearDays.hidden = !fromBox.value && !toBox.value; open('companion'); };
    fromBox.addEventListener('change', onDays); toBox.addEventListener('change', onDays);
    clearDays.addEventListener('click', function () { fromBox.value = ''; toBox.value = ''; onDays(); });
    var q0 = location.search;
    var p0 = new URLSearchParams(q0), dest0 = p0.get('noiDen'); if (dest0) searchBox.value = dest0.slice(0, 100);
    var isDay = function (v) { return /^\d{4}-\d{2}-\d{2}$/.test(v || ''); };
    if (isDay(p0.get('tuNgay'))) { fromBox.value = p0.get('tuNgay'); dest0 = dest0 || fromBox.value; } if (isDay(p0.get('denNgay'))) { toBox.value = p0.get('denNgay'); dest0 = dest0 || toBox.value; } clearDays.hidden = !fromBox.value && !toBox.value;
    open(feed.dataset.scope === 'branch' && branches0.length ? 'branch' : (!isProv && /[?&]tab=da-luu(&|$)/.test(q0) ? 'saved' : (!isProv && (/[?&]tab=dong-hanh(&|$)/.test(q0) || dest0) ? 'companion' : 'all')));
  }

  // ---------------------------------------------------------------- cot phai kieu Facebook
  var contacts = document.querySelector('[data-soc-contacts]');
  if (contacts) {
    api('/api/mxh/ban-be').then(function (rows) {
      contacts.replaceChildren(); if (!rows.length) { contacts.appendChild(h('small', 'soc-meta', 'Chưa có bạn bè. Kết bạn để nhắn tin nhanh.')); return; }
      rows.slice(0, 8).forEach(function (p) {
        var row = h('div', 'fb-contact'); row.appendChild(S.avatar({ name: p.name, avatar: p.avatar }, 'small'));
        var a = h('a', null, p.name); a.href = '/nguoi/' + p.id; row.appendChild(a);
        var m = h('a', 'btn btn-outline', 'Nhắn'); m.href = '/tin-nhan/nguoi/' + p.id; row.appendChild(m); contacts.appendChild(row);
      });
    }).catch(function () { contacts.replaceChildren(); });
  }
  var sug = document.querySelector('[data-soc-suggest]');
  if (sug) {
    api('/api/mxh/goi-y').then(function (list) {
      sug.replaceChildren(); if (!list.length) { sug.appendChild(h('small', 'soc-meta', 'Chưa có gợi ý.')); return; }
      list.slice(0, 5).forEach(function (p) {
        var row = h('div', 'fb-person'); row.appendChild(S.avatar({ name: p.name, avatar: p.avatar }, 'small'));
        var a = h('a', null, p.name); a.href = '/nguoi/' + p.id; row.appendChild(a);
        var add = h('button', 'btn btn-outline', 'Kết bạn'); add.type = 'button';
        add.addEventListener('click', function () { add.disabled = true; api('/api/mxh/ban-be/gui', { method: 'POST', body: form({ accountId: p.id }) }).then(function (r) { if (r && r.relation === 'friends') { add.textContent = 'Đã là bạn bè'; toast(p.name + ' đã gửi lời mời cho bạn từ trước, nên hai bạn đã thành bạn bè.'); } else add.textContent = 'Đã gửi'; }).catch(function (e) { add.disabled = false; toast(e.message); }); });
        row.appendChild(add); sug.appendChild(row);
      });
    }).catch(function () { sug.replaceChildren(); });
    var reqBox = document.querySelector('[data-soc-requests]');
    api('/api/mxh/loi-moi').then(function (r) {
      var inc = (r && r.incoming) || []; if (!inc.length || !reqBox) return; reqBox.hidden = false; var host = reqBox.querySelector('[data-soc-requests-list]');
      inc.slice(0, 3).forEach(function (q) {
        var row = h('div', 'fb-person'); var a = h('a', null, q.name || q.requesterName || 'Người dùng'); a.href = '/nguoi/' + q.id; row.appendChild(a);
        var ok = h('button', 'btn btn-dark', 'Chấp nhận'); ok.type = 'button'; ok.addEventListener('click', function () { api('/api/mxh/ban-be/' + (q.requestId || q.id) + '/chap-nhan', { method: 'POST' }).then(function () { row.remove(); toast('Bạn và ' + (q.name || q.requesterName || 'người này') + ' đã là bạn bè.'); }).catch(function (e) { toast(e.message); }); });
        row.appendChild(ok); host.appendChild(row);
      });
    }).catch(function () { });
  }

  // ---------------------------------------------------------------- ho so
  var prof = document.querySelector('[data-soc-posts]');
  if (prof) {
    var author = Number(prof.dataset.author), self = !!document.querySelector('[data-soc-profile][data-self="1"]');
    var area2 = h('div'), handle2;
    if (self) prof.appendChild(composer(function (p) { if (handle2) handle2.prepend(p); }, { name: document.querySelector('h1').textContent }, { userId: String(author) }));
    prof.appendChild(area2); prof.insertBefore(h('h2', 'soc-h2', 'Bài viết'), area2);
    handle2 = list(area2, function (before) { return '/api/mxh/nguoi/' + author + '/bai-viet' + (before ? '?before=' + before : ''); }, { emptyText: 'Chưa có bài viết nào bạn xem được.' });
  }

  // ---------------------------------------------------------------- tab trang ca nhan
  var tabsNav = document.querySelector('.fb-profile-tabs');
  if (tabsNav) {
    var pid = Number(document.querySelector('[data-soc-profile]').dataset.id), loadedTab = {};
    function fillFriends(host) {
      api('/api/mxh/nguoi/' + pid + '/ban-be').then(function (rows) {
        host.replaceChildren(); if (!rows.length) { host.appendChild(h('p', 'soc-empty', 'Chưa có bạn bè nào hiển thị.')); return; }
        var grid = h('div', 'fb-friend-grid');
        rows.forEach(function (p) { var a = h('a', 'fb-friend-card'); a.href = '/nguoi/' + p.id; a.appendChild(S.avatar({ name: p.name, avatar: p.avatar })); a.appendChild(h('strong', null, p.name)); grid.appendChild(a); });
        host.appendChild(grid);
      }).catch(function (e) { host.replaceChildren(); host.appendChild(h('p', 'soc-empty', e.message)); });
    }
    function fillPhotos(host) {
      api('/api/mxh/nguoi/' + pid + '/anh').then(function (urls) {
        host.replaceChildren(); if (!urls.length) { host.appendChild(h('p', 'soc-empty', 'Chưa có ảnh nào bạn xem được.')); return; }
        urls.forEach(function (u, i) { var cell = h('button', 'fb-photo-cell'); cell.type = 'button'; var img = h('img'); img.src = u; img.alt = 'Ảnh ' + (i + 1); img.loading = 'lazy'; cell.appendChild(img); cell.addEventListener('click', function () { lightbox(urls, i); }); host.appendChild(cell); });
      }).catch(function (e) { host.replaceChildren(); host.appendChild(h('p', 'soc-empty', e.message)); });
    }
    tabsNav.addEventListener('click', function (e) {
      var b = e.target.closest('button[data-tab]'); if (!b) return; var t = b.dataset.tab;
      tabsNav.querySelectorAll('button').forEach(function (x) { x.classList.toggle('active', x === b); });
      document.querySelectorAll('[data-tabpane]').forEach(function (p) { p.hidden = p.dataset.tabpane !== t; });
      if (!loadedTab[t]) { loadedTab[t] = true; if (t === 'friends') fillFriends(document.querySelector('[data-profile-friends]')); if (t === 'photos') fillPhotos(document.querySelector('[data-profile-photos]')); }
    });
  }

  // ---------------------------------------------------------------- mot bai viet
  var single = document.querySelector('[data-soc-single]');
  if (single) {
    api('/api/mxh/bai-viet/' + single.dataset.post).then(function (p) { single.appendChild(renderPost(p, { openComments: true, onDelete: function () { location.href = '/bang-tin'; } })); }).catch(function (e) { single.appendChild(h('p', 'soc-empty', e.message)); });
  }
})();
