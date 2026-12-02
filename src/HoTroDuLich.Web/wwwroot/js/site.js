// Hop thoai cua trang thay cho confirm()/prompt() cua trinh duyet.
// htConfirm(loiNhan,{title,ok,cancel,danger}) -> Promise<boolean>.
// htAsk({title,message,choices:[{value,label}],text:{label,placeholder,required,max},ok,cancel,danger}) -> Promise<{choice,text}|null>.
(() => {
 const verbs=['Ngừng','Thu hồi','Kết thúc','Từ chối','Đưa thành viên','Xóa','Hủy','Rời','Gỡ','Bỏ','Rút','Ẩn'];
 let dlg=null,done=null,check=null,seq=0;
 const $=s=>dlg.querySelector(s);
 const build=()=>{
  dlg=document.createElement('dialog');dlg.className='ht-confirm';dlg.setAttribute('aria-labelledby','htc-title');dlg.setAttribute('aria-describedby','htc-msg');
  dlg.innerHTML='<div class="htc-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><path d="M12 3.5 2.5 20h19Z"/><path d="M12 10v4.5m0 3h.01"/></svg></div>'+
   '<div class="htc-body"><h2 id="htc-title"></h2><p id="htc-msg"></p><div class="htc-fields"></div><p class="htc-error" role="alert" hidden></p></div>'+
   '<div class="htc-actions"><button type="button" class="btn btn-outline" data-htc="0"></button><button type="button" class="btn" data-htc="1"></button></div>';
  document.body.appendChild(dlg);
  dlg.addEventListener('click',e=>{
   const b=e.target.closest('[data-htc]');
   if(!b){if(e.target===dlg)dlg.close('0');return;}
   if(b.dataset.htc==='1'&&check){const err=check();if(err){const p=$('.htc-error');p.textContent=err;p.hidden=false;return;}}
   dlg.close(b.dataset.htc);
  });
  const clear=()=>{$('.htc-error').hidden=true;};dlg.addEventListener('input',clear);dlg.addEventListener('change',clear);
  dlg.addEventListener('keydown',e=>{if(e.key==='Enter'&&e.target.matches('input[type=radio]')){e.preventDefault();$('[data-htc="1"]').click();}});
  dlg.addEventListener('close',()=>{const f=done;done=null;if(f)f(dlg.returnValue==='1');});
 };
 const open=(opt,resolve)=>{
  if(!dlg)build();
  if(done){const f=done;done=null;f(false);}
  const danger=!!opt.danger;
  $('#htc-title').textContent=opt.title||'';
  $('#htc-msg').textContent=opt.message||'';$('#htc-msg').hidden=!opt.message;
  $('.htc-error').hidden=true;$('.htc-fields').replaceChildren();check=null;
  const yes=$('[data-htc="1"]'),no=$('[data-htc="0"]');
  yes.textContent=opt.ok||'Đồng ý';no.textContent=opt.cancel||'Thôi';
  yes.className='btn '+(danger?'htc-danger':'btn-dark');dlg.classList.toggle('is-danger',danger);
  dlg.returnValue='';done=resolve;dlg.showModal();
  return {yes,no};
 };
 window.htConfirm=(message,opt)=>new Promise(resolve=>{
  opt=opt||{};message=String(message||'');
  if(!window.HTMLDialogElement){resolve(window.confirm(message));return;}
  const verb=verbs.find(v=>message.startsWith(v));
  const danger=opt.danger??!!verb;
  const parts=message.match(/^([^?]*\?)\s*(.*)$/s)||[null,message,''];
  const b=open({title:opt.title||parts[1],message:opt.title?message:parts[2],
   ok:opt.ok||(verb==='Đưa thành viên'?'Đưa ra khỏi nhóm':verb),cancel:opt.cancel,danger},resolve);
  (danger?b.no:b.yes).focus();
 });
 window.htAsk=opt=>new Promise(resolve=>{
  opt=opt||{};
  if(!window.HTMLDialogElement){const t=window.prompt(opt.title||'');resolve(t==null?null:{choice:null,text:t});return;}
  let radios=[],area=null;const id='htc'+(++seq);
  const b=open(opt,ok=>resolve(ok?{choice:(radios.find(r=>r.checked)||{}).value||null,text:area?area.value.trim():''}:null));
  const fields=$('.htc-fields');
  if(opt.choices&&opt.choices.length){
   const fs=document.createElement('fieldset');fs.className='htc-choices';
   const lg=document.createElement('legend');lg.textContent=opt.choiceLabel||'Chọn một lý do';fs.appendChild(lg);
   opt.choices.forEach((c,i)=>{const l=document.createElement('label'),r=document.createElement('input');r.type='radio';r.name=id;r.value=c.value;l.appendChild(r);l.append(' '+c.label);fs.appendChild(l);radios.push(r);});
   fields.appendChild(fs);
  }
  if(opt.text){
   const l=document.createElement('label');l.className='htc-text';l.htmlFor=id+'t';l.textContent=opt.text.label||'Lý do';
   if(!opt.text.required){const s=document.createElement('span');s.textContent=' (không bắt buộc)';l.appendChild(s);}
   area=document.createElement('textarea');area.id=id+'t';area.rows=3;area.maxLength=opt.text.max||500;area.placeholder=opt.text.placeholder||'';
   fields.appendChild(l);fields.appendChild(area);
  }
  check=()=>{
   if(radios.length&&!radios.some(r=>r.checked))return'Hãy chọn một lý do.';
   if(area&&opt.text.required&&!area.value.trim()){area.focus();return'Hãy nhập '+(opt.text.label||'lý do').toLowerCase()+'.';}
   return null;
  };
  (radios[0]||area||b.yes).focus();
 });
 // Form co data-confirm (tren form hoac tren nut gui): hoi bang hop canh bao roi moi gui.
 document.addEventListener('submit',e=>{
  const f=e.target,msg=e.submitter?.dataset.confirm||f.dataset.confirm;
  if(!msg||f.dataset.htcOk){delete f.dataset.htcOk;return;}
  e.preventDefault();e.stopImmediatePropagation();
  const by=e.submitter;
  window.htConfirm(msg,{ok:by?.dataset.confirmOk||f.dataset.confirmOk}).then(ok=>{if(!ok)return;f.dataset.htcOk='1';if(f.requestSubmit)f.requestSubmit(by&&by.form===f?by:undefined);else f.submit();});
 },true);
})();
(() => {
 const toggle=document.querySelector('.menu-toggle');
 const workspace=document.body.classList.contains('is-workspace');
 const navigation=(workspace&&document.querySelector('.workspace-sidebar'))||document.querySelector('.mainnav');
 const content=document.querySelector('.app-content');
 const scrim=document.querySelector('.nav-scrim');
 const breakpoint=matchMedia('(max-width:1000px)');
 const headerMenus=[...document.querySelectorAll('[data-header-menu]')];
 const visible=element=>{
  if(!element?.getClientRects().length||getComputedStyle(element).visibility==='hidden')return false;
  const closed=element.closest('details:not([open])');
  return !closed||closed.querySelector('summary')?.contains(element);
 };
 const updateAccessibility=()=>{
  const mobileOpen=breakpoint.matches&&navigation?.classList.contains('open');
  if(navigation)navigation.inert=breakpoint.matches&&!mobileOpen;
  if(content)content.inert=!!mobileOpen;
  document.documentElement.classList.toggle('menu-open',!!mobileOpen);
 };
 const closeMenu=(restoreFocus=false)=>{
  const wasOpen=navigation?.classList.contains('open');
  navigation?.classList.remove('open');
  toggle?.setAttribute('aria-expanded','false');
  toggle?.setAttribute('aria-label','Mở menu điều hướng');
  if(scrim)scrim.hidden=true;
  updateAccessibility();
  if(wasOpen&&restoreFocus)toggle?.focus();
 };
 toggle?.addEventListener('click',()=>{
  if(navigation?.classList.contains('open')){closeMenu(true);return;}
  headerMenus.forEach(menu=>menu.open=false);
  navigation?.classList.add('open');
  toggle.setAttribute('aria-expanded','true');
  toggle.setAttribute('aria-label','Đóng menu điều hướng');
  if(scrim)scrim.hidden=false;
  updateAccessibility();
  requestAnimationFrame(()=>[...(navigation?.querySelectorAll('a,button,summary')??[])].find(visible)?.focus());
 });
 breakpoint.addEventListener('change',()=>closeMenu());
 updateAccessibility();
 scrim?.addEventListener('click',()=>closeMenu(true));
 headerMenus.forEach(menu=>menu.addEventListener('toggle',()=>{
  if(menu.open)headerMenus.forEach(other=>{if(other!==menu)other.open=false;});
 }));
 document.addEventListener('keydown',e=>{
  if(e.key==='Escape'){
   const openMenu=headerMenus.find(menu=>menu.open&&menu.contains(document.activeElement));
   if(openMenu){openMenu.open=false;openMenu.querySelector('summary')?.focus();e.preventDefault();return;}
   if(navigation?.classList.contains('open')){closeMenu(true);e.preventDefault();return;}
   headerMenus.forEach(menu=>menu.open=false);
  }
  if(e.key==='Tab'&&breakpoint.matches&&navigation?.classList.contains('open')){
   const controls=[...navigation.querySelectorAll('a,button,summary,input,select,[tabindex]'),toggle].filter(element=>visible(element)&&!element.disabled&&element.tabIndex>=0);
   const index=controls.indexOf(document.activeElement);
   const next=(index+(e.shiftKey?-1:1)+controls.length)%controls.length;
   if(controls.length){e.preventDefault();controls[next].focus();}
  }
 });
 document.addEventListener('click',e=>{headerMenus.forEach(menu=>{if(!menu.contains(e.target))menu.open=false;});});
 document.querySelectorAll('.sidebar-nav a,.mainnav a').forEach(a=>a.addEventListener('click',()=>closeMenu()));
 document.querySelectorAll('.dismiss').forEach(b=>b.addEventListener('click',()=>b.closest('.toast-message').remove()));
 document.querySelectorAll('[data-email]').forEach(b=>b.addEventListener('click',()=>{document.querySelector('[name="Email"]').value=b.dataset.email;document.querySelector('[name="Password"]').value='HanhTrinh@2026';}));
 // Doi co so (nha cung cap) khi bieu mau tren trang dang co thay doi chua luu: hoi truoc khi bo.
 const editable=[...document.querySelectorAll('main form[method="post" i]')].filter(f=>!f.closest('.ws-branch-list'));
 editable.forEach(f=>{const mark=()=>{f.dataset.dirty='1';};f.addEventListener('input',mark);f.addEventListener('change',mark);f.addEventListener('submit',()=>{delete f.dataset.dirty;});});
 document.querySelectorAll('.ws-branch-list form').forEach(f=>f.addEventListener('submit',e=>{
  if(!editable.some(x=>x.dataset.dirty)||f.dataset.htcGo){delete f.dataset.htcGo;return;}
  e.preventDefault();window.htConfirm('Bạn đang sửa dở mà chưa lưu. Chuyển cơ sở bây giờ thì phần vừa sửa sẽ mất.',{title:'Chuyển sang cơ sở khác?',ok:'Vẫn chuyển',cancel:'Ở lại lưu',danger:true}).then(ok=>{if(ok){f.dataset.htcGo='1';f.requestSubmit(e.submitter||undefined);}});
 }));
 document.querySelectorAll('[data-back]').forEach(b=>b.addEventListener('click',()=>history.back()));
 document.querySelectorAll('[data-password-target]').forEach(b=>b.addEventListener('click',()=>{const input=document.getElementById(b.dataset.passwordTarget);const reveal=input.type==='password';input.type=reveal?'text':'password';b.textContent=reveal?'Ẩn':'Hiện';b.setAttribute('aria-label',reveal?'Ẩn mật khẩu':'Hiển thị mật khẩu');}));
 const role=document.querySelector('[data-account-role]');
 const updateRole=()=>{const provider=role?.value==='NHA_CUNG_CAP';document.querySelectorAll('[data-provider-fields]').forEach(e=>e.hidden=!provider);['Organization','Address','OrganizationType','ContactName','ContactPhone','ContactEmail','RegistrationDescription','Representative','Documents'].forEach(name=>{const input=document.querySelector('[name="'+name+'"]');if(input)input.required=provider;});};
 role?.addEventListener('change',updateRole);if(role)updateRole();
 document.querySelectorAll('.tabs').forEach(nav=>{const current=location.pathname.replace(/\/$/,'').toLowerCase();const match=[...nav.querySelectorAll('a')].find(a=>new URL(a.href).pathname.replace(/\/$/,'').toLowerCase()===current);if(match){nav.querySelectorAll('a').forEach(a=>{a.classList.remove('active');a.removeAttribute('aria-current');});match.classList.add('active');match.setAttribute('aria-current','page');}});
 document.querySelectorAll('.sidebar-nav a.active,.mainnav a.active').forEach(a=>a.setAttribute('aria-current','page'));
 const plans=document.querySelector('[data-plans]');
 if(plans){
  const cards=[...plans.querySelectorAll('[data-plan-card]')];
  const buttons=[...plans.querySelectorAll('[data-plan-filter]')];
  const query=plans.querySelector('[data-plan-query]');
  const count=plans.querySelector('[data-plan-count]');
  const empty=plans.querySelector('[data-plan-empty]');
  const tools=plans.querySelector('[data-plan-tools]');
  let selected='all';
  const normalize=value=>value.normalize('NFD').replace(/\p{Diacritic}/gu,'').replace(/đ/gi,'d').toLocaleLowerCase('vi');
  const filter=()=>{
   const term=normalize(query?.value.trim()??'');
   let matches=0;
   cards.forEach(card=>{const match=(selected==='all'||card.dataset.status===selected)&&normalize(card.dataset.search).includes(term);card.hidden=!match;if(match)matches++;});
   buttons.forEach(button=>button.setAttribute('aria-pressed',String(button.dataset.planFilter===selected)));
   if(count)count.textContent=matches+' chuyến đi phù hợp trong '+cards.length+' chuyến đi.';
   if(empty)empty.hidden=matches>0||cards.length===0;
  };
  if(tools)tools.hidden=false;
  buttons.forEach(button=>button.addEventListener('click',()=>{selected=button.dataset.planFilter;filter();}));
  query?.addEventListener('input',filter);
  plans.querySelector('[data-plan-reset]')?.addEventListener('click',()=>{selected='all';if(query)query.value='';filter();query?.focus();});
 }
})();
(() => {
 const data=document.getElementById('rejected-input');
 if(data){try{const values=JSON.parse(data.textContent);const id=values.Id?.[0];for(const form of document.querySelectorAll('form[method="post"]')){if(id&&form.querySelector('[name="Id"]')?.value!==id)continue;for(const [key,list] of Object.entries(values)){for(const input of form.elements){if(input.name!==key||['hidden','file','password','submit'].includes(input.type))continue;if(input.type==='checkbox'||input.type==='radio')input.checked=list.includes(input.value);else if(input.tagName==='SELECT'&&input.multiple)for(const option of input.options)option.selected=list.includes(option.value);else input.value=list[0]??'';}}}}catch{}}
 const summary=document.querySelector('.validation-summary-errors');
 if(summary){summary.setAttribute('role','alert');summary.tabIndex=-1;summary.focus();}
})();


// Compare only the chosen saved services; the server repeats these checks.
for (const form of document.querySelectorAll('[data-compare-form]')) {
    form.addEventListener('submit', event => {
        const selected = document.querySelectorAll('input[form="compare-form"][name="ids"]:checked').length;
        const message = document.getElementById('compare-error');
        if (selected < 2 || selected > 3) {
            event.preventDefault();
            message.textContent = 'Chọn từ 2 đến 3 dịch vụ để so sánh.';
            message.tabIndex = -1;
            message.focus();
        } else message.textContent = '';
    });
}

const productErrors = document.querySelector('[data-product-errors]');
if (productErrors) {
    productErrors.focus();
    productErrors.querySelectorAll('a[href^="#"]').forEach(link => link.addEventListener('click', event => {
        const field = document.getElementById(link.hash.slice(1));
        if (!field) return;
        event.preventDefault();
        field.focus();
        field.scrollIntoView({ block: 'center' });
    }));
}

// Form quyet dinh (quan tri): chon quyet dinh truoc, o noi dung doi nhan / bat buoc theo quyet dinh.
document.querySelectorAll('[data-decision-form]').forEach(function (form) {
  var text = form.querySelector('[data-decision-text]'), label = form.querySelector('[data-decision-label]'), submit = form.querySelector('[data-decision-submit]');
  function sync() {
    var r = form.querySelector('input[name="Decision"]:checked'); if (!r || !text) return;
    var need = r.dataset.required === '1';
    label.textContent = r.dataset.label + (need ? ' *' : '');
    text.required = need; if (r.dataset.placeholder) text.placeholder = r.dataset.placeholder;
    if (submit) { submit.textContent = r.closest('.decision-option').querySelector('strong').textContent; submit.classList.toggle('btn-danger', r.value === 'TuChoi'); }
  }
  form.addEventListener('change', function (e) { if (e.target.name === 'Decision') sync(); });
  sync();
});
document.querySelectorAll('[data-history-back]').forEach(function (b) { b.addEventListener('click', function () { if (history.length > 1) history.back(); else location.href = '/'; }); });
// Nut can ly do (An / Tu choi): nhac nhap ly do trong cung form truoc khi gui.
document.addEventListener('click', function (e) {
  var b = e.target.closest('button[data-need-reason]'); if (!b || !b.form) return;
  var f = b.form.querySelector('[name="Reason"]'); if (!f || f.value.trim()) return;
  e.preventDefault(); f.setCustomValidity('Nhập lý do trước khi ' + b.textContent.trim().toLowerCase() + '.'); f.reportValidity(); f.focus();
  f.addEventListener('input', function () { f.setCustomValidity(''); }, { once: true });
});
// Chon sao: hien chu thich ngan theo so sao.
document.querySelectorAll('.star-pick').forEach(function (box) {
  var cap = box.parentElement.querySelector('[data-star-caption]'); var words = { 1: 'Rất tệ', 2: 'Chưa tốt', 3: 'Tạm được', 4: 'Tốt', 5: 'Rất tốt' };
  function sync() { var c = box.querySelector('input:checked'); if (cap) cap.textContent = c ? c.value + ' sao · ' + words[c.value] : 'Chọn số sao'; }
  box.addEventListener('change', sync); sync();
});
