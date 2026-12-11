// Cai dat tai khoan: xem truoc anh moi chon, dem ky tu, bao rieng khi dang co thay doi chua luu.
(function () {
  'use strict';
  var form = document.querySelector('[data-acc-form]');
  if (!form) return;
  var picked = form.querySelector('[data-picked]');
  var names = {};
  function showPicked() {
    var parts = [];
    if (names.avatar) parts.push('ảnh đại diện: ' + names.avatar);
    if (names.cover) parts.push('ảnh bìa: ' + names.cover);
    if (!picked) return;
    picked.hidden = parts.length === 0;
    picked.textContent = parts.length ? 'Đã chọn ' + parts.join(' · ') + '. Bấm Lưu thay đổi để cập nhật.' : '';
  }
  form.querySelectorAll('[data-pick]').forEach(function (input) {
    input.addEventListener('change', function () {
      var kind = input.dataset.pick, file = input.files && input.files[0], box = form.querySelector('[data-preview="' + kind + '"]');
      names[kind] = file ? file.name : null;
      showPicked();
      if (!file || !box || !/^image\/(jpeg|png)$/.test(file.type)) return;
      if (file.size > 5 * 1024 * 1024) { names[kind] = null; input.value = ''; showPicked(); if (picked) { picked.hidden = false; picked.textContent = 'Ảnh lớn hơn 5 MB. Hãy chọn ảnh nhỏ hơn.'; } return; }
      var img = box.querySelector('img');
      if (!img) { img = document.createElement('img'); img.alt = kind === 'cover' ? 'Ảnh bìa mới' : 'Ảnh đại diện mới'; box.textContent = ''; box.appendChild(img); }
      if (img.dataset.url) URL.revokeObjectURL(img.dataset.url);
      img.dataset.url = img.src = URL.createObjectURL(file);
    });
  });
  form.querySelectorAll('[data-count-for]').forEach(function (out) {
    var field = form.querySelector('#' + out.dataset.countFor);
    if (!field || !field.maxLength || field.maxLength < 0) return;
    function update() { out.textContent = field.value.length + '/' + field.maxLength; }
    field.addEventListener('input', update); update();
  });
})();
