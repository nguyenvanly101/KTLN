// O ngay hien thi theo kieu Viet Nam (ngay/thang/nam) cho moi input type=date, datetime-local, month tren trang;
// o gio (type=time) hien 24 gio (14:30) thay cho SA/CH theo ngon ngu trinh duyet.
// O goc van giu nguyen (id, name, gia tri yyyy-mm-dd, min/max, su kien) de form va cac script khac chay nhu cu;
// nguoi dung go vao o chu dd/mm/yyyy hoac bam bieu tuong lich de mo lich cua trinh duyet.
// Bo qua o co data-native-date.
(function () {
  'use strict';
  var KINDS = { date: 1, 'datetime-local': 1, month: 1, time: 1 };
  var desc = Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value');
  var pad = function (n) { return (n < 10 ? '0' : '') + n; };
  var hint = { date: 'ngày/tháng/năm, ví dụ 25/12/2026', 'datetime-local': 'ngày/tháng/năm giờ:phút, ví dụ 25/12/2026 08:30', month: 'tháng/năm, ví dụ 12/2026', time: 'giờ:phút theo 24 giờ, ví dụ 14:30' };
  var ph = { date: 'dd/mm/yyyy', 'datetime-local': 'dd/mm/yyyy hh:mm', month: 'mm/yyyy', time: 'hh:mm' };

  var fmt = function (v, kind) {
    if (!v) return '';
    var m;
    if (kind === 'month') { m = /^(\d{4})-(\d{2})$/.exec(v); return m ? m[2] + '/' + m[1] : v; }
    if (kind === 'time') { m = /^(\d{2}):(\d{2})/.exec(v); return m ? m[1] + ':' + m[2] : v; }
    m = /^(\d{4})-(\d{2})-(\d{2})(?:T(\d{2}):(\d{2}))?/.exec(v); if (!m) return v;
    return m[3] + '/' + m[2] + '/' + m[1] + (kind === 'datetime-local' && m[4] ? ' ' + m[4] + ':' + m[5] : '');
  };
  var valid = function (y, mo, d) { var t = new Date(y, mo - 1, d); return y >= 1900 && y <= 2200 && t.getFullYear() === y && t.getMonth() === mo - 1 && t.getDate() === d; };
  // Tra ve gia tri chuan cho o goc, '' khi trong, null khi go sai.
  var parse = function (t, kind) {
    t = (t || '').trim(); if (!t) return '';
    var m;
    if (kind === 'time') {
      m = /^(\d{1,2})(?:\s*[:hg.]\s*(\d{1,2})?)?$/i.exec(t) || /^(\d{2})(\d{2})$/.exec(t); if (!m) return null;
      var h = +m[1], mi = m[2] ? +m[2] : 0; return h <= 23 && mi <= 59 ? pad(h) + ':' + pad(mi) : null;
    }
    if (kind === 'month') {
      m = /^(\d{1,2})\s*[\/.\-]\s*(\d{4})$/.exec(t); if (!m) return null;
      var mm = +m[1]; return mm >= 1 && mm <= 12 ? m[2] + '-' + pad(mm) : null;
    }
    m = /^(\d{1,2})\s*[\/.\-]\s*(\d{1,2})\s*[\/.\-]\s*(\d{2}|\d{4})(?:\s+(\d{1,2})[:hg.](\d{2}))?$/i.exec(t);
    if (!m) { m = /^(\d{2})(\d{2})(\d{4})$/.exec(t.replace(/\s/g, '')); if (!m) return null; }
    var d = +m[1], mo = +m[2], y = +m[3]; if (y < 100) y += 2000;
    if (!valid(y, mo, d)) return null;
    var out = y + '-' + pad(mo) + '-' + pad(d);
    if (kind === 'datetime-local') {
      var hh = m[4] != null ? +m[4] : 0, mi = m[5] != null ? +m[5] : 0;
      if (hh > 23 || mi > 59) return null;
      out += 'T' + pad(hh) + ':' + pad(mi);
    }
    return out;
  };
  var fire = function (el, type) { el.dispatchEvent(new Event(type, { bubbles: true })); };

  var enhance = function (inp) {
    var kind = inp.type;
    if (!KINDS[kind] || inp.dataset.htDate || inp.hasAttribute('data-native-date') || !inp.parentNode) return;
    inp.dataset.htDate = '1';
    var shown = getComputedStyle(inp).display;
    var wrap = document.createElement('span'); wrap.className = 'ht-date' + (shown === 'block' || inp.classList.contains('form-control') ? ' is-block' : '');
    var text = document.createElement('input'); text.type = 'text'; text.className = inp.className + ' ht-date-text';
    text.inputMode = 'numeric'; text.autocomplete = 'off'; text.placeholder = ph[kind]; text.spellcheck = false;
    text.maxLength = kind === 'datetime-local' ? 16 : kind === 'month' ? 7 : kind === 'time' ? 5 : 10;
    if (inp.id) text.id = inp.id + '-vn';
    var label = inp.getAttribute('aria-label'); if (label) text.setAttribute('aria-label', label);
    var desc2 = inp.getAttribute('aria-describedby'); if (desc2) text.setAttribute('aria-describedby', desc2);
    text.title = 'Nhập theo dạng ' + hint[kind];
    var btn = document.createElement('button'); btn.type = 'button'; btn.className = 'ht-date-btn'; btn.tabIndex = -1;
    btn.setAttribute('aria-label', kind === 'time' ? 'Chọn giờ' : 'Mở lịch');
    btn.innerHTML = kind === 'time' ? '<svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="12" r="8.5"/><path d="M12 7.5V12l3 2"/></svg>' : '<svg viewBox="0 0 24 24" aria-hidden="true"><rect x="3.5" y="5" width="17" height="15" rx="2"/><path d="M3.5 10h17M8 3v4M16 3v4"/></svg>';
    if (kind === 'time') wrap.classList.add('is-time');
    inp.parentNode.insertBefore(wrap, inp);
    wrap.appendChild(text); wrap.appendChild(btn); wrap.appendChild(inp);
    inp.classList.add('ht-date-native'); inp.tabIndex = -1; inp.setAttribute('aria-hidden', 'true');
    if (inp.id) document.querySelectorAll('label[for="' + CSS.escape(inp.id) + '"]').forEach(function (l) { l.htmlFor = text.id; });

    var mirror = function () {
      text.disabled = inp.disabled; text.readOnly = inp.readOnly; text.required = inp.required;
      wrap.hidden = inp.hidden; btn.disabled = inp.disabled || inp.readOnly;
    };
    mirror();
    new MutationObserver(mirror).observe(inp, { attributes: true, attributeFilter: ['disabled', 'readonly', 'required', 'hidden'] });

    var show = function () { text.value = fmt(desc.get.call(inp), kind); text.setCustomValidity(''); };
    // Script khac gan inp.value = '2026-12-09' thi o chu cap nhat theo.
    Object.defineProperty(inp, 'value', { configurable: true, get: function () { return desc.get.call(this); }, set: function (v) { desc.set.call(this, v); show(); } });
    show();

    var outOfRange = function (v) {
      if (!v) return '';
      if (inp.min && v < inp.min) return 'Chọn từ ' + fmt(inp.min, kind) + ' trở đi.';
      if (inp.max && v > inp.max) return 'Chọn đến ' + fmt(inp.max, kind) + ' là muộn nhất.';
      return '';
    };
    var commit = function (final) {
      var v = parse(text.value, kind);
      if (v === null) { if (final) text.setCustomValidity('Nhập theo dạng ' + hint[kind] + '.'); return; }
      var bad = outOfRange(v); text.setCustomValidity(final ? bad : '');
      if (bad) return;
      if (desc.get.call(inp) !== v) { desc.set.call(inp, v); fire(inp, 'input'); fire(inp, 'change'); }
      if (final) text.value = fmt(v, kind);
    };
    text.addEventListener('input', function (e) {
      // Tu them dau / khi go so lien tuc: 25 -> 25/, 25/12 -> 25/12/
      if (e.inputType && e.inputType.indexOf('insert') === 0 && kind === 'time' && /^\d{2}$/.test(text.value)) text.value += ':';
      else if (e.inputType && e.inputType.indexOf('insert') === 0 && kind !== 'month' && kind !== 'time' && /^\d{2}$|^\d{1,2}\/\d{2}$/.test(text.value)) text.value += '/';
      if (e.inputType && e.inputType.indexOf('insert') === 0 && kind === 'month' && /^\d{2}$/.test(text.value)) text.value += '/';
      text.setCustomValidity('');
      if (text.value.length >= (kind === 'month' ? 7 : kind === 'time' ? 5 : 10) || !text.value) commit(false);
    });
    text.addEventListener('change', function () { commit(true); if (!text.validity.valid) text.reportValidity(); });
    text.addEventListener('keydown', function (e) { if (e.key === 'ArrowDown' && e.altKey) { e.preventDefault(); openPicker(); } });
    inp.addEventListener('input', show); inp.addEventListener('change', show);
    inp.addEventListener('invalid', function (e) { e.preventDefault(); text.setCustomValidity(inp.validationMessage || 'Hãy chọn ngày.'); text.reportValidity(); text.addEventListener('input', function once() { text.setCustomValidity(''); text.removeEventListener('input', once); }); });
    var openPicker = function () {
      if (inp.disabled || inp.readOnly) return;
      try { inp.showPicker(); } catch (x) { inp.focus(); inp.click(); }
    };
    btn.addEventListener('click', openPicker);
    // Form reset: hien lai gia tri mac dinh
    if (inp.form) inp.form.addEventListener('reset', function () { setTimeout(show, 0); });
  };

  var scan = function (root) {
    if (root.nodeType !== 1) return;
    if (root.matches && root.matches('input')) { enhance(root); return; }
    root.querySelectorAll('input[type=date],input[type="datetime-local"],input[type=month],input[type=time]').forEach(enhance);
  };
  scan(document.body);
  new MutationObserver(function (list) { list.forEach(function (m) { m.addedNodes.forEach(scan); }); }).observe(document.body, { childList: true, subtree: true });
  window.htDateEnhance = scan;
})();
