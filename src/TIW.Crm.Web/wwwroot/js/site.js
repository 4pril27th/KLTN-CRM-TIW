// TIW CRM - tương tác phía client (không phụ thuộc thư viện ngoài)
(function () {
  const $ = (s, r = document) => r.querySelector(s);
  const $$ = (s, r = document) => Array.from(r.querySelectorAll(s));
  const params = new URLSearchParams(location.search);

  // ---------- dialog ----------
  $$('[data-open]').forEach(b => b.addEventListener('click', () => {
    const d = document.getElementById(b.dataset.open);
    if (!d) return;
    if (b.dataset.kh) { const i = $('[data-kh-input]', d); if (i) { i.value = b.dataset.kh; i.dispatchEvent(new Event('change')); } }
    if (b.dataset.hd) { const s = $('[data-hd-input]', d); if (s) s.value = b.dataset.hd; }
    d.showModal();
  }));
  $$('dialog [data-close]').forEach(b => b.addEventListener('click', () => b.closest('dialog').close()));
  // mở sẵn dialog ghi nhận tương tác khi đi từ nút "Gọi"
  if (params.get('ghiNhan') === '1') { const d = document.getElementById('dlgTuongTac'); if (d) d.showModal(); }
  // mở sẵn dialog tri ân (từ danh sách cần tri ân)
  const dTa = document.getElementById('dlgTriAn');
  if (dTa && dTa.dataset.prefillKh) {
    const i = $('[data-kh-input]', dTa); i.value = dTa.dataset.prefillKh; i.dispatchEvent(new Event('change'));
    if (dTa.dataset.prefillHd) $('[data-hd-input]', dTa).value = dTa.dataset.prefillHd;
    dTa.showModal();
  }

  // ---------- chuông thông báo ----------
  $$('[data-notif-toggle]').forEach(b => b.addEventListener('click', e => { e.stopPropagation(); b.closest('[data-notif]').classList.toggle('open'); }));
  document.addEventListener('click', () => $$('[data-notif].open').forEach(n => n.classList.remove('open')));

  // ---------- bộ lọc tự gửi ----------
  $$('form[data-autosubmit] select').forEach(s => s.addEventListener('change', () => s.form.submit()));

  // ---------- chọn tất cả ----------
  $$('[data-check-all]').forEach(c => c.addEventListener('change', () =>
    $$(`input[name="${c.dataset.checkAll}"]:not(:disabled)`).forEach(x => x.checked = c.checked)));

  // ---------- hiện/ẩn mật khẩu ----------
  $$('[data-toggle-pw]').forEach(b => b.addEventListener('click', () => {
    const i = document.getElementById(b.dataset.togglePw);
    i.type = i.type === 'password' ? 'text' : 'password';
    b.textContent = i.type === 'password' ? 'Hiện' : 'Ẩn';
  }));

  // ---------- form lead: phụ huynh / tuổi / hạn thi / trùng SĐT ----------
  $$('[data-toggle-target]').forEach(c => {
    const t = $(c.dataset.toggleTarget);
    const f = () => { if (t) t.style.display = c.checked ? '' : 'none'; };
    c.addEventListener('change', f); f();
  });
  const tuoi = (iso, tai = new Date()) => {
    if (!iso) return null;
    const d = new Date(iso + 'T00:00:00');
    let t = tai.getFullYear() - d.getFullYear();
    const m = tai.getMonth() - d.getMonth();
    if (m < 0 || (m === 0 && tai.getDate() < d.getDate())) t--;
    return t;
  };
  const nsInput = $('[data-tuoi]');
  if (nsInput) {
    const f = () => {
      const t = tuoi(nsInput.value), box = $('[data-tuoi-canh-bao]');
      if (t !== null && t >= 0 && t < 18) {
        $('[data-tuoi-text]').textContent = `Học viên ${t} tuổi, chưa đủ 18. Khi chuyển đổi, hệ thống sẽ yêu cầu nhập thông tin người bảo hộ làm khách hàng.`;
        box.style.display = '';
      } else box.style.display = 'none';
    };
    nsInput.addEventListener('change', f); f();
  }
  const han = $('[data-han-thi]');
  if (han) {
    const f = () => {
      const h = $('[data-han-thi-hint]');
      if (!han.value) { if (!h.dataset.err) h.textContent = ''; return; }
      const goc = new Date((han.dataset.ngayTao || new Date().toISOString().slice(0, 10)) + 'T00:00:00');
      const n = Math.round((new Date(han.value + 'T00:00:00') - goc) / 86400000);
      h.textContent = n >= 0 ? `Cách ngày tạo lead khoảng ${n} ngày.` : 'Hạn thi nằm trước ngày tạo lead.';
    };
    han.addEventListener('change', f); f();
  }
  const sdt = $('[data-check-sdt]');
  if (sdt) {
    let t;
    sdt.addEventListener('input', () => {
      clearTimeout(t);
      t = setTimeout(async () => {
        const v = sdt.value.replace(/\D/g, ''), hint = $('[data-sdt-hint]'), wrap = sdt.closest('.field');
        if (v.length < 10) { hint.className = 'hint'; hint.textContent = 'Số điện thoại là khóa chống trùng lead.'; wrap.classList.remove('invalid'); return; }
        const r = await fetch(`/Lead/KiemTraSdt?sdt=${v}&ma=${encodeURIComponent(sdt.dataset.checkSdt || '')}`);
        const j = await r.json();
        hint.className = j.hopLe ? 'hint ok' : 'hint err';
        hint.textContent = j.thongDiep + (j.maKhachHang && j.hopLe ? ` Số này trùng khách hàng cũ ${j.maKhachHang} - ${j.tenKhachHang}.` : '');
        wrap.classList.toggle('invalid', !j.hopLe);
        const kh = $('[data-goiy-kh]');
        if (j.hopLe && j.maKhachHang && kh && !kh.value) { kh.value = `${j.maKhachHang} · ${j.tenKhachHang}`; kh.dispatchEvent(new Event('change')); }
      }, 350);
    });
  }

  // ---------- ô gợi ý khách hàng (datalist) ----------
  $$('[data-goiy-kh]').forEach(inp => {
    const hidden = $(inp.dataset.goiyKh), list = document.getElementById(inp.getAttribute('list'));
    let t;
    const sync = () => { const m = inp.value.match(/^(KH\d+)/); if (hidden) hidden.value = m ? m[1] : ''; };
    inp.addEventListener('input', () => {
      sync();
      clearTimeout(t);
      t = setTimeout(async () => {
        if (inp.value.length < 2 || /^KH\d+ ·/.test(inp.value)) return;
        const r = await fetch('/KhachHang/GoiY?q=' + encodeURIComponent(inp.value));
        const ds = await r.json();
        list.innerHTML = ds.map(x => `<option value="${x.nhan.replace(/"/g, '&quot;')}"></option>`).join('');
      }, 250);
    });
    inp.addEventListener('change', sync);
    sync();
  });

  // ---------- form chuyển đổi: lọc lớp theo khóa, khối giám hộ theo tuổi ----------
  $$('[data-loc-lop]').forEach(sel => {
    const lop = $(sel.dataset.locLop);
    const f = () => {
      $$('option[data-khoa]', lop).forEach(o => { o.hidden = sel.value && o.dataset.khoa !== sel.value; });
      if (lop.selectedOptions[0] && lop.selectedOptions[0].hidden) lop.value = '';
    };
    sel.addEventListener('change', f); f();
  });
  const nsCd = $('[data-ns-cd]');
  if (nsCd) {
    const f = () => {
      const cu = $('[data-hv-cu]:checked');
      const iso = cu && cu.value ? cu.dataset.ns : nsCd.value;
      const hvMoi = $('#khoiHvMoi');
      if (hvMoi) hvMoi.style.display = cu && cu.value ? 'none' : '';
      const t = tuoi(iso), out = $('[data-tuoi-cd]');
      if (out) out.textContent = t === null ? '' : `Học viên ${t} tuổi${t < 18 ? ' (dưới 18 - cần người giám hộ)' : ''}`;
      const giamHo = t === null || t < 18;
      $$('[data-giam-ho]').forEach(x => x.style.display = giamHo ? '' : 'none');
      const n1 = $('[data-khoi-giam-ho-note]'), n2 = $('[data-khoi-ban-than-note]');
      if (n1) n1.style.display = giamHo ? '' : 'none';
      if (n2) n2.style.display = giamHo ? 'none' : '';
    };
    nsCd.addEventListener('change', f);
    $$('[data-hv-cu]').forEach(r => r.addEventListener('change', f));
    f();
  }

  // ---------- gợi ý tên tài khoản ----------
  const ten = $('[data-goiy-tk]'), tk = $('[data-tk]');
  if (ten && tk) ten.addEventListener('change', async () => {
    if (tk.value) return;
    const r = await fetch('/NguoiDung/GoiYTaiKhoan?hoTen=' + encodeURIComponent(ten.value));
    tk.placeholder = await r.json();
  });

  // ---------- menu trên màn hình nhỏ ----------
  // tên mục hiện dạng tooltip khi menu thu gọn còn icon (màn hình 761–1100px)
  $$('.nav a').forEach(a => { if (!a.title) a.title = a.textContent.trim(); });
  const app = $('.app');
  $$('[data-nav-toggle]').forEach(b => b.addEventListener('click', () => app.classList.toggle('nav-open')));
  document.addEventListener('keydown', e => { if (e.key === 'Escape') app?.classList.remove('nav-open'); });
  // màn hình hẹp: panel chi tiết nằm dưới danh sách -> cuộn tới khi vừa chọn một lead
  if (params.get('chon') && matchMedia('(max-width: 1000px)').matches) $('.split .side')?.scrollIntoView({ block: 'start' });

  // ---------- hiện nhanh số điện thoại đang che ----------
  // gắn trực tiếp lên nút (không ủy quyền) để chặn được onclick mở lead của dòng chứa nó
  $$('[data-sdt-toggle]').forEach(b => b.addEventListener('click', async e => {
    e.preventDefault(); e.stopPropagation();
    const w = b.closest('[data-sdt-url]'), so = $('.so', w);
    if (w.classList.contains('mo')) { so.textContent = w.dataset.che; w.classList.remove('mo'); b.title = 'Hiện số điện thoại'; return; }
    if (!w.dataset.full) {
      try {
        const r = await fetch(w.dataset.sdtUrl, { headers: { Accept: 'application/json' } });
        if (!r.ok) throw new Error();
        w.dataset.full = (await r.json()).sdt;
      } catch { b.title = 'Không tải được số điện thoại, thử lại sau'; return; }
    }
    w.dataset.che = w.dataset.che || so.textContent;
    so.textContent = w.dataset.full; w.classList.add('mo'); b.title = 'Ẩn số điện thoại';
  }));

  // ---------- ô ngày luôn hiển thị dd/mm/yyyy ----------
  // Ô date của trình duyệt tự định dạng theo ngôn ngữ máy (có máy hiện mm/dd/yyyy), nên thay bằng ô chữ dd/mm/yyyy;
  // ô date gốc được giữ (ẩn) để gửi giá trị yyyy-mm-dd lên máy chủ và để mở lịch chọn ngày.
  const sangDmy = v => { const m = /^(\d{4})-(\d{2})-(\d{2})$/.exec(v || ''); return m ? `${m[3]}/${m[2]}/${m[1]}` : ''; };
  const sangIso = v => {
    const m = /^\s*(\d{1,2})[\/.\-](\d{1,2})[\/.\-](\d{4})\s*$/.exec(v || '');
    if (!m) return null;
    const d = new Date(+m[3], +m[2] - 1, +m[1]);
    if (d.getFullYear() !== +m[3] || d.getMonth() !== +m[2] - 1 || d.getDate() !== +m[1]) return null;
    return `${m[3]}-${m[2].padStart(2, '0')}-${m[1].padStart(2, '0')}`;
  };
  const LICH = '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect x="3" y="4" width="18" height="18" rx="2"/><path d="M16 2v4M8 2v4M3 10h18"/></svg>';
  $$('input[type="date"]').forEach(goc => {
    const wrap = document.createElement('div'), txt = document.createElement('input'), nut = document.createElement('button');
    wrap.className = 'date-input';
    Object.assign(txt, { type: 'text', inputMode: 'numeric', placeholder: 'dd/mm/yyyy', autocomplete: 'off', maxLength: 10, value: sangDmy(goc.value), required: goc.required });
    if (goc.id) { txt.id = goc.id; goc.removeAttribute('id'); }
    goc.required = false; goc.tabIndex = -1; goc.setAttribute('aria-hidden', 'true'); goc.classList.add('date-native');
    Object.assign(nut, { type: 'button', className: 'date-btn', title: 'Chọn ngày', tabIndex: -1, innerHTML: LICH });
    goc.parentNode.insertBefore(wrap, goc); wrap.append(txt, nut, goc);
    const dongBo = () => {
      const v = txt.value.trim(), iso = v ? sangIso(v) : '';
      goc.value = iso || '';
      if (iso === null) txt.setCustomValidity('Nhập ngày theo dạng dd/mm/yyyy, ví dụ 08/12/2026.');
      else if (iso && goc.min && iso < goc.min) txt.setCustomValidity(`Ngày không được trước ${sangDmy(goc.min)}.`);
      else if (iso && goc.max && iso > goc.max) txt.setCustomValidity(`Ngày không được sau ${sangDmy(goc.max)}.`);
      else txt.setCustomValidity('');
    };
    txt.addEventListener('input', e => {
      // tự thêm dấu "/" sau ngày và tháng khi gõ liền các chữ số
      if (e.inputType === 'insertText' && /^(\d{2}|\d{2}\/\d{2})$/.test(txt.value)) txt.value += '/';
      dongBo();
    });
    txt.addEventListener('change', () => {
      const so = txt.value.replace(/\D/g, '');
      if (/^\d{8}$/.test(txt.value.trim())) txt.value = `${so.slice(0, 2)}/${so.slice(2, 4)}/${so.slice(4)}`;
      dongBo();
      if (goc.value) txt.value = sangDmy(goc.value);
      goc.dispatchEvent(new Event('change'));   // các xử lý cũ (tính tuổi, hạn thi...) vẫn nghe trên ô date gốc
    });
    nut.addEventListener('click', () => { try { goc.showPicker(); } catch { txt.focus(); } });
    goc.addEventListener('change', e => { if (e.isTrusted) { txt.value = sangDmy(goc.value); dongBo(); } });
  });
})();
