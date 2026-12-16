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
        hint.textContent = j.thongDiep;
        wrap.classList.toggle('invalid', !j.hopLe);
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

  // ---------- báo cáo: "In" và "Tải PDF" (tạo PDF ngay trên trình duyệt rồi tải về qua liên kết tải xuống,
  // nên file hiện trong mục Tải xuống của trình duyệt; thư viện html2pdf.js đặt sẵn trong wwwroot/lib) ----------
  $$('[data-in-trang]').forEach(b => b.addEventListener('click', () => window.print()));
  const napHtml2pdf = () => window.html2pdf ? Promise.resolve() : new Promise((ok, loi) => {
    const s = document.createElement('script');
    s.src = '/lib/html2pdf/html2pdf.bundle.min.js'; s.onload = ok; s.onerror = loi;
    document.head.appendChild(s);
  });
  $$('[data-tai-pdf]').forEach(btn => btn.addEventListener('click', async () => {
    const el = $(btn.dataset.taiPdf);
    if (!el || btn.disabled) return;
    const nhan = btn.innerHTML;
    btn.disabled = true; btn.textContent = 'Đang tạo PDF...';
    el.classList.add('dang-xuat-pdf');
    try {
      await napHtml2pdf();
      const blob = await window.html2pdf().set({
        margin: [10, 10, 12, 10],
        image: { type: 'jpeg', quality: 0.96 },
        html2canvas: { scale: 2, backgroundColor: '#ffffff' },
        jsPDF: { unit: 'mm', format: 'a4', orientation: btn.dataset.ngang === 'true' ? 'landscape' : 'portrait' },
        pagebreak: { mode: ['css', 'legacy'], avoid: ['tr', '.sign', '.note'] },
      }).from(el).outputPdf('blob');
      const a = document.createElement('a');
      a.href = URL.createObjectURL(blob);
      a.download = btn.dataset.tenFile || 'bao-cao.pdf';
      document.body.appendChild(a); a.click(); a.remove();
      setTimeout(() => URL.revokeObjectURL(a.href), 30000);
    } catch (e) {
      console.error(e);
      btn.insertAdjacentHTML('afterend', '<span class="text-danger small" data-loi-pdf> Không tạo được PDF, hãy dùng nút In.</span>');
      setTimeout(() => $$('[data-loi-pdf]').forEach(x => x.remove()), 6000);
    } finally {
      el.classList.remove('dang-xuat-pdf');
      btn.disabled = false; btn.innerHTML = nhan;
    }
  }));

  // ---------- ô gợi ý học viên theo tên (Ghi danh mới): nhãn "Tên · HVxxxxx · SĐT · ...", mã học viên gửi qua ô ẩn ----------
  $$('[data-goiy-hv]').forEach(inp => {
    const hidden = $(inp.dataset.goiyHv), list = document.getElementById(inp.getAttribute('list'));
    const esc = s => s.replace(/&/g, '&amp;').replace(/"/g, '&quot;').replace(/</g, '&lt;');
    let t;
    const sync = () => {
      const m = inp.value.match(/·\s*(HV\d+)\s*·/);
      hidden.value = m ? m[1] : '';
      inp.setCustomValidity(inp.value && !hidden.value ? 'Vui lòng chọn học viên trong danh sách gợi ý (gõ tên rồi chọn dòng có mã học viên).' : '');
    };
    inp.addEventListener('input', () => {
      sync();
      clearTimeout(t);
      t = setTimeout(async () => {
        if (inp.value.trim().length < 2 || hidden.value) return;
        const r = await fetch('/HocVien/GoiY?q=' + encodeURIComponent(inp.value.trim()));
        const ds = await r.json();
        list.innerHTML = ds.map(x => `<option value="${esc(x.nhan)}"></option>`).join('');
      }, 250);
    });
    inp.addEventListener('change', sync);
    sync();
  });

  // ---------- form chuyển đổi: lọc lớp theo khóa, khối giám hộ theo tuổi ----------
  $$('[data-loc-lop]').forEach(sel => {
    const lop = $(sel.dataset.locLop), phi = $('[data-hoc-phi-out]');
    const f = () => {
      $$('option[data-khoa]', lop).forEach(o => { o.hidden = !sel.value || o.dataset.khoa !== sel.value; });
      if (lop.selectedOptions[0] && (lop.selectedOptions[0].hidden || lop.selectedOptions[0].disabled)) lop.value = '';
      if (phi) { const o = sel.selectedOptions[0]; phi.value = o && o.dataset.hocPhi ? o.dataset.hocPhi : (phi.tagName === 'OUTPUT' ? 'chọn khóa học' : ''); }
    };
    sel.addEventListener('change', f); f();
  });

  // ---------- form lead: tự đánh dấu "Khách hàng quay lại" khi trùng họ tên + SĐT; chỉ trùng SĐT thì cảnh báo ----------
  const dkl = $('[data-dang-ky-lai]');
  if (dkl) {
    const hoTen = $('input[name="HoTen"]'), sdtIn = $('input[name="SDT"]');
    const hidden = $('input[name="MaKhachHang"]'), note = $('[data-dang-ky-lai-note]'), canhBao = $('[data-sdt-canh-bao]');
    const hienCanhBao = s => { if (!canhBao) return; canhBao.textContent = s || ''; canhBao.hidden = !s; };
    let t;
    const kiemTra = () => {
      clearTimeout(t);
      t = setTimeout(async () => {
        const v = (sdtIn.value || '').replace(/\D/g, ''), ten = (hoTen.value || '').trim();
        if (v.length < 10 || ten.length < 2) { dkl.checked = false; if (hidden) hidden.value = ''; hienCanhBao(''); if (note) note.textContent = 'Hệ thống tự đánh dấu khi họ tên và số điện thoại trùng với khách hàng hoặc lead cũ.'; return; }
        const r = await fetch(`/Lead/KiemTraDangKyLai?hoTen=${encodeURIComponent(ten)}&sdt=${v}&ma=${encodeURIComponent(dkl.dataset.dangKyLai || '')}`);
        const j = await r.json();
        dkl.checked = !!j.la;
        if (hidden) hidden.value = j.maKhachHang || '';
        if (note) note.textContent = j.la ? j.moTa : 'Không trùng họ tên và số điện thoại với khách hàng hoặc lead cũ.';
        hienCanhBao(j.la ? '' : j.canhBao);
      }, 350);
    };
    [hoTen, sdtIn].forEach(x => x && x.addEventListener('input', kiemTra));
    if (hoTen && hoTen.value && sdtIn && sdtIn.value) kiemTra();
  }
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

  // ---------- chú thích khi rê chuột trên biểu đồ (data-tip) ----------
  if ($('[data-tip]')) {
    const tip = document.createElement('div');
    tip.className = 'viz-tip';
    document.body.appendChild(tip);
    const dat = (e) => {
      const x = Math.min(e.clientX + 14, window.innerWidth - tip.offsetWidth - 8);
      const y = e.clientY + 16 + tip.offsetHeight > window.innerHeight ? e.clientY - tip.offsetHeight - 10 : e.clientY + 16;
      tip.style.left = x + 'px'; tip.style.top = y + 'px';
    };
    document.addEventListener('mouseover', e => {
      const t = e.target.closest && e.target.closest('[data-tip]');
      if (!t) { tip.style.display = 'none'; return; }
      tip.textContent = t.getAttribute('data-tip');
      tip.style.display = 'block';
      dat(e);
    });
    document.addEventListener('mousemove', e => { if (tip.style.display === 'block') dat(e); });
    document.addEventListener('scroll', () => { tip.style.display = 'none'; }, true);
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
    txt.dataset.loiKhoa = goc.name || '';   // khóa để gắn thông báo lỗi riêng cho ô chữ (không có name)
    goc.required = false; goc.tabIndex = -1; goc.setAttribute('aria-hidden', 'true'); goc.classList.add('date-native');
    Object.assign(nut, { type: 'button', className: 'date-btn', title: 'Chọn ngày', tabIndex: -1, innerHTML: LICH });
    goc.parentNode.insertBefore(wrap, goc); wrap.append(txt, nut, goc);
    const dongBo = () => {
      const v = txt.value.trim(), iso = v ? sangIso(v) : '';
      goc.value = iso || '';
      if (iso === null) txt.setCustomValidity(/^\s*\d{1,2}[\/.\-]\d{1,2}[\/.\-]\d{4}\s*$/.test(v)
        ? `Ngày ${v} không tồn tại, vui lòng kiểm tra lại.`
        : 'Nhập ngày theo dạng dd/mm/yyyy, ví dụ 08/12/2026.');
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

  // ---------- hộp xác nhận riêng (thay cho confirm() của trình duyệt) ----------
  // Dùng: data-confirm="nội dung" trên <form> hoặc trên nút submit (nút ưu tiên hơn form),
  //       data-confirm-title, data-confirm-ok (nhãn nút đồng ý), data-confirm-note (ghi chú phụ),
  //       data-confirm-tone="danger" (thao tác nguy hiểm: biểu tượng và nút màu đỏ).
  //       <select data-confirm-change="...{gia_tri}...">: hỏi trước khi gửi form khi đổi lựa chọn;
  //       data-confirm-danger-if="A|B" + data-confirm-danger-note: các lựa chọn được coi là nguy hiểm.
  const ICON = {
    canhBao: '<svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M10.3 3.9 1.8 18a2 2 0 0 0 1.7 3h17a2 2 0 0 0 1.7-3L13.7 3.9a2 2 0 0 0-3.4 0z"/><path d="M12 9v4M12 17h.01"/></svg>',
    hoi: '<svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><circle cx="12" cy="12" r="10"/><path d="M9.1 9a3 3 0 0 1 5.8 1c0 2-3 3-3 3M12 17h.01"/></svg>',
    loi: '<svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><circle cx="12" cy="12" r="10"/><path d="M12 8v4M12 16h.01"/></svg>',
  };
  let hopXacNhan = null;
  const taoHopXacNhan = () => {
    const d = document.createElement('dialog');
    d.className = 'dlg-xac-nhan';
    d.setAttribute('aria-labelledby', 'xnTieuDe');
    d.setAttribute('aria-describedby', 'xnNoiDung');
    d.innerHTML = '<div class="xn-than"><div class="xn-icon" data-xn-icon></div><div class="xn-chu">' +
      '<h2 id="xnTieuDe" data-xn-tieu-de></h2><p id="xnNoiDung" class="xn-noi-dung" data-xn-noi-dung></p><p class="xn-ghi-chu" data-xn-ghi-chu></p></div></div>' +
      '<div class="dlg-foot"><button type="button" class="btn btn-outline" data-xn-huy>Quay lại</button><button type="button" class="btn" data-xn-ok></button></div>';
    document.body.appendChild(d);
    return d;
  };
  const xacNhan = ({ tieuDe, noiDung, ghiChu, nutOk, nguyHiem } = {}) => new Promise(xong => {
    hopXacNhan = hopXacNhan || taoHopXacNhan();
    const d = hopXacNhan, ok = $('[data-xn-ok]', d), huy = $('[data-xn-huy]', d), icon = $('[data-xn-icon]', d), gc = $('[data-xn-ghi-chu]', d);
    $('[data-xn-tieu-de]', d).textContent = tieuDe || 'Xác nhận thao tác';
    $('[data-xn-noi-dung]', d).textContent = noiDung || '';
    gc.textContent = ghiChu || '';
    gc.hidden = !ghiChu;
    icon.className = 'xn-icon ' + (nguyHiem ? 'nguy-hiem' : 'canh-bao');
    icon.innerHTML = nguyHiem ? ICON.canhBao : ICON.hoi;
    ok.textContent = nutOk || 'Đồng ý';
    ok.className = 'btn ' + (nguyHiem ? 'btn-do' : 'btn-primary');
    let daTraLoi = false;
    const ket = v => { if (daTraLoi) return; daTraLoi = true; d.close(); xong(v); };
    ok.onclick = () => ket(true);
    huy.onclick = () => ket(false);
    d.oncancel = e => { e.preventDefault(); ket(false); };   // phím Esc
    d.onclick = e => { if (e.target === d) ket(false); };     // bấm ra vùng tối bên ngoài hộp
    d.showModal();
    (nguyHiem ? huy : ok).focus();                             // thao tác nguy hiểm: con trỏ mặc định ở "Quay lại"
  });
  const tuyChon = el => ({
    tieuDe: el.dataset.confirmTitle, noiDung: el.dataset.confirm, ghiChu: el.dataset.confirmNote,
    nutOk: el.dataset.confirmOk, nguyHiem: el.dataset.confirmTone === 'danger',
  });
  $$('select[data-confirm-change]').forEach(s => {
    const cu = s.value;
    s.addEventListener('change', async () => {
      const moi = s.value, nguyHiem = (s.dataset.confirmDangerIf || '').split('|').includes(moi);
      const dongY = await xacNhan({
        tieuDe: s.dataset.confirmTitle, noiDung: s.dataset.confirmChange.replace('{gia_tri}', moi),
        ghiChu: nguyHiem ? s.dataset.confirmDangerNote : '', nutOk: s.dataset.confirmOk, nguyHiem,
      });
      if (dongY) s.form.submit(); else s.value = cu;
    });
  });

  // ---------- kiểm tra dữ liệu form (thay bong bóng cảnh báo của trình duyệt) ----------
  // Form chưa có novalidate: tắt bong bóng mặc định, tự kiểm tra khi gửi và báo lỗi ngay dưới từng ô.
  // Form đã có novalidate: giữ nguyên, máy chủ kiểm tra và báo lỗi từng trường.
  $$('form:not([novalidate])').forEach(f => { f.noValidate = true; f.dataset.tuKiemTra = '1'; });
  const nhanTruong = el => {
    const l = (el.id && document.querySelector(`label[for="${el.id}"]`)) || el.closest('.field')?.querySelector('label');
    let t = l ? l.textContent.replace('*', '').trim() : (el.getAttribute('aria-label') || '');
    // ô chọn không có nhãn: lấy từ dòng gợi ý đầu tiên, ví dụ "Chọn tư vấn viên nhận lead"
    if (!t && el.tagName === 'SELECT' && el.options[0] && el.options[0].value === '')
      t = el.options[0].text.replace(/^[\s-]*chọn\s+/i, '').replace(/[\s-]+$/, '');
    if (t && !/^[A-ZĐ]{2}/.test(t)) t = t.charAt(0).toLowerCase() + t.slice(1);
    return t;
  };
  const so = v => Number(v).toLocaleString('vi-VN');
  const thongDiepLoi = el => {
    const v = el.validity, ten = nhanTruong(el);
    if (v.customError) return el.validationMessage;
    if (v.valueMissing) return el.tagName === 'SELECT' || el.type === 'checkbox' || el.type === 'radio'
      ? (ten ? `Vui lòng chọn ${ten}.` : 'Vui lòng chọn một mục trong danh sách.')
      : (ten ? `Vui lòng nhập ${ten}.` : 'Vui lòng nhập thông tin này.');
    if (v.typeMismatch) return el.type === 'email' ? 'Email không đúng định dạng (ví dụ: ten@gmail.com).' : 'Giá trị không đúng định dạng.';
    if (v.patternMismatch) return el.title || 'Giá trị không đúng định dạng.';
    if (v.tooShort) return `Tối thiểu ${el.minLength} ký tự (hiện có ${el.value.length}).`;
    if (v.tooLong) return `Tối đa ${el.maxLength} ký tự.`;
    if (v.rangeUnderflow) return `Giá trị nhỏ nhất là ${so(el.min)}.`;
    if (v.rangeOverflow) return `Giá trị lớn nhất là ${so(el.max)}.`;
    if (v.stepMismatch) return Number(el.step) >= 1 ? `Giá trị phải là bội số của ${so(el.step)}.` : 'Giá trị không hợp lệ.';
    return el.validationMessage || 'Giá trị không hợp lệ.';
  };
  const khoaLoi = el => el.name || el.id || el.dataset.loiKhoa || '';
  const boLoi = el => {
    const f = el.closest('.field'), noi = f || el.parentNode;
    $$(':scope > [data-loi-client]', noi).filter(x => x.dataset.loiCho === khoaLoi(el)).forEach(x => x.remove());
    if (f && !$('[data-loi-client]', f)) f.classList.remove('invalid');
    el.classList.remove('o-loi');
    el.removeAttribute('aria-invalid');
  };
  const baoLoi = el => {
    boLoi(el);
    const f = el.closest('.field'), loi = document.createElement('div');
    loi.className = 'field-error loi-client';
    loi.dataset.loiClient = '1';
    loi.dataset.loiCho = khoaLoi(el);
    loi.innerHTML = ICON.loi + '<span></span>';
    loi.lastChild.textContent = thongDiepLoi(el);
    if (f) { f.classList.add('invalid'); f.appendChild(loi); }
    else { el.classList.add('o-loi'); el.insertAdjacentElement('afterend', loi); }
    el.setAttribute('aria-invalid', 'true');
  };
  const kiemTraForm = (form, nut) => {
    $$('[data-loi-tong]', form).forEach(x => x.remove());
    // bỏ qua ô date gốc đã ẩn: ô chữ dd/mm/yyyy thay thế nó tự báo lỗi
    const oNhap = $$('input, select, textarea', form).filter(el => el.willValidate && !el.classList.contains('date-native'));
    // nhóm radio cùng name chỉ báo một lỗi
    const sai = oNhap.filter(el => !el.checkValidity())
      .filter((el, i, ds) => el.type !== 'radio' || ds.findIndex(x => x.type === 'radio' && x.name === el.name) === i);
    oNhap.filter(el => !sai.includes(el)).forEach(boLoi);
    if (sai.length === 0) return true;
    sai.forEach(baoLoi);
    if (sai.length > 1) {
      const tong = document.createElement('div');
      tong.className = 'loi-tong';
      tong.dataset.loiTong = '1';
      tong.setAttribute('role', 'alert');
      // "Chưa thể đăng nhập." / "Chưa thể lưu yêu cầu."... theo nhãn nút đã bấm
      const tacVu = (nut && nut.textContent.trim()) || 'gửi';
      tong.innerHTML = ICON.loi + `<div><b></b> Còn <span data-so-loi>${sai.length}</span> mục cần kiểm tra lại (được đánh dấu đỏ bên dưới).</div>`;
      tong.querySelector('b').textContent = `Chưa thể ${tacVu.charAt(0).toLowerCase() + tacVu.slice(1)}.`;
      // đặt trong vùng nội dung của form (thân hộp thoại, mục form, phần đệm thẻ), sau tiêu đề nếu có
      const vung = sai[0].closest('.dlg-body, .form-section, .card-pad');
      const noi = vung && form.contains(vung) ? vung : form;
      const truoc = Array.from(noi.children).find(c => !/^H[1-6]$/.test(c.tagName) && !(c.tagName === 'INPUT' && c.type === 'hidden'));
      noi.insertBefore(tong, truoc || null);
    }
    sai[0].focus({ preventScroll: true });
    sai[0].scrollIntoView({ block: 'center', behavior: 'smooth' });
    return false;
  };
  // sửa xong ô nào thì kiểm tra lại ngay ô đó
  ['input', 'change'].forEach(ten => document.addEventListener(ten, e => {
    let el = e.target;
    if (el.type === 'radio' && el.form)   // lỗi của nhóm radio gắn trên ô đầu nhóm
      el = $$('input[type="radio"][aria-invalid="true"]', el.form).find(x => x.name === el.name) || el;
    if (!el.form || el.form.dataset.tuKiemTra !== '1' || el.getAttribute('aria-invalid') !== 'true') return;
    if (el.checkValidity()) boLoi(el); else baoLoi(el);
    // khung tổng hợp: cập nhật số mục còn sai, chỉ còn 1 mục thì bỏ khung
    const conSai = $$('[aria-invalid="true"]', el.form).length, tong = $('[data-loi-tong]', el.form);
    if (tong && conSai < 2) tong.remove();
    else if (tong) tong.querySelector('[data-so-loi]').textContent = conSai;
  }));

  // ---------- gửi form: kiểm tra dữ liệu, sau đó hỏi xác nhận (nếu có) ----------
  document.addEventListener('submit', async e => {
    const form = e.target, nut = e.submitter;
    if (form.dataset.tuKiemTra === '1' && !(nut && nut.formNoValidate) && !kiemTraForm(form, nut)) { e.preventDefault(); return; }
    const nguon = nut && nut.dataset.confirm !== undefined ? nut : form.dataset.confirm !== undefined ? form : null;
    if (!nguon || form._daXacNhan) return;
    e.preventDefault();
    if (!await xacNhan(tuyChon(nguon))) return;
    form._daXacNhan = true;
    try { if (nut) form.requestSubmit(nut); else form.requestSubmit(); } finally { form._daXacNhan = false; }
  });
})();
