/* =========================================================
   7. QUẢN TRỊ HỆ THỐNG – ADMIN (#admin)
   APIs:
     1) Thông tin chùa:       GET/POST/PUT/DELETE /api/admin/thong-tin-chua (POST/PUT dùng FormData)
     2) Bài giảng & Kinh:     GET/POST/PUT/DELETE /api/admin/baigiang-video (JSON)
     3) Kho dữ liệu quẻ:      GET/POST/PUT/DELETE /api/admin/que            (JSON)
     4) Công đức & Quy tắc:   GET /api/admin/lich-su-cong-duc
                              GET/PUT /api/admin/quy-tac-cong-duc
   ========================================================= */

const AdminState = {
  section: 'thong-tin',
  thongTin: [],
  ttCats: new Set(),
  baiGiang: [],
  que: [],
  queTypes: new Set(),
  quyTac: [],
  lichSuCongDuc: [],
  previewBlobUrl: null
};

const VALID_ADMIN_SECTIONS = ['thong-tin', 'bai-giang', 'que', 'cong-duc'];

function statusBadge(active, onLabel = 'Hiển thị', offLabel = 'Đang ẩn') {
  return active
    ? `<span class="badge badge-success">${esc(onLabel)}</span>`
    : `<span class="badge badge-soft">${esc(offLabel)}</span>`;
}

function handleAdminAuthError(err, boxSelector) {
  if (err?.status === 401 || err?.status === 403) {
    toast(err.message, 'error', 5000);
    showAdminGuard(err.message);
    return true;
  }
  if (boxSelector) {
    $(boxSelector).innerHTML = `<div class="alert alert-error">${esc(err?.message || 'Đã xảy ra lỗi.')}</div>`;
  }
  return false;
}

function showAdminGuard(customMessage) {
  $('#admin-app').classList.add('hidden');
  $('#admin-guard').classList.remove('hidden');
  if (customMessage) {
    $('#guard-desc').textContent = customMessage;
  } else if (Auth.isLoggedIn() && Auth.user) {
    $('#guard-desc').innerHTML = `Tài khoản <b>${esc(Auth.user.hoTen)}</b> hiện có vai trò <span class="badge badge-soft">${esc(Auth.user.vaiTro)}</span>, không có quyền truy cập khu vực Quản trị.`;
    $('#guard-actions').innerHTML = `
      <button type="button" class="btn btn-primary btn-lg" onclick="Auth.logout();renderLayout();Router.go('dang-nhap',{redirect:'admin'})">Đăng nhập tài khoản Quản trị</button>
      <a class="btn btn-outline btn-lg" href="#home">← Về Trang chủ</a>`;
  } else {
    $('#guard-desc').innerHTML = 'Trang quản trị chỉ dành cho tài khoản có vai trò Quản trị (<span class="mono">Admin</span> / <span class="mono">QuanTri</span>). Vui lòng đăng nhập bằng tài khoản quản trị để tiếp tục.';
    $('#guard-actions').innerHTML = `
      <a class="btn btn-primary btn-lg" href="#dang-nhap?redirect=admin">Đăng nhập Quản trị</a>
      <a class="btn btn-outline btn-lg" href="#home">← Về Trang chủ</a>`;
  }
  renderLayout();
}

function switchAdminSection(sec, updateUrl = true) {
  if (!VALID_ADMIN_SECTIONS.includes(sec)) sec = 'thong-tin';
  AdminState.section = sec;
  $$('.admin-side button').forEach(b => b.classList.toggle('active', b.dataset.section === sec));
  VALID_ADMIN_SECTIONS.forEach(s => $('#sec-' + s).classList.toggle('hidden', s !== sec));
  if (updateUrl && Router.current === 'admin') Router.replaceParams({ tab: sec });

  if (sec === 'thong-tin') loadThongTin();
  else if (sec === 'bai-giang') loadBaiGiang();
  else if (sec === 'que') loadQue();
  else if (sec === 'cong-duc') { loadQuyTac(); loadLichSuCongDuc(); }
}

/* =========================================================
   7.3. QUẢN LÝ THÔNG TIN CHÙA TAM CHÚC
   ========================================================= */
async function loadThongTin() {
  const keyword = $('#tt-keyword').value.trim();
  const danhMuc = $('#tt-danhMuc').value;
  $('#tt-msg').innerHTML = '';
  $('#tt-list').innerHTML = loadingHtml();
  try {
    const res = await api('/api/admin/thong-tin-chua', { query: { keyword, danhMuc } });
    const list = res?.data || [];
    AdminState.thongTin = list;
    $('#tt-total').textContent = `${fmtNum(res?.tongSo ?? list.length)} mục`;

    if (!keyword && !danhMuc) {
      list.forEach(x => { if (x.danhMuc) AdminState.ttCats.add(x.danhMuc); });
      renderTtCategoryOptions();
    }

    if (!list.length) {
      $('#tt-list').innerHTML = `<div class="card">${emptyHtml(res?.message || 'Chưa có dữ liệu thông tin chùa.')}</div>`;
      return;
    }

    $('#tt-list').innerHTML = `
      <div class="table-wrap">
        <table class="table">
          <thead>
            <tr>
              <th style="width:68px">Mã</th>
              <th style="width:76px">Ảnh</th>
              <th>Tiêu đề</th>
              <th style="width:150px">Danh mục</th>
              <th style="width:115px">Cập nhật</th>
              <th style="width:110px">Trạng thái</th>
              <th style="width:190px;text-align:right">Thao tác</th>
            </tr>
          </thead>
          <tbody>
            ${list.map(x => `
              <tr>
                <td class="mono muted">#${x.maThongTin}</td>
                <td>
                  ${x.hinhAnh
                    ? `<img src="${esc(fileUrl(x.hinhAnh))}" alt="" style="width:58px;height:40px;object-fit:cover;border-radius:5px;border:1px solid var(--outline-variant)" onerror="this.replaceWith(document.createTextNode('—'))">`
                    : '<span class="muted">—</span>'}
                </td>
                <td>
                  <b>${esc(x.tieuDe)}</b>
                  <div class="muted truncate" style="font-size:.8rem;max-width:340px">${esc(x.noiDung)}</div>
                </td>
                <td><span class="badge badge-gold">${esc(x.danhMuc)}</span></td>
                <td>${fmtDate(x.ngayCapNhat)}</td>
                <td>${statusBadge(x.trangThai)}</td>
                <td>
                  <div class="actions">
                    <button type="button" class="btn btn-outline btn-sm" onclick="viewThongTin(${x.maThongTin})">Xem</button>
                    <button type="button" class="btn btn-outline btn-sm" onclick="openThongTinForm(${x.maThongTin})">Sửa</button>
                    <button type="button" class="btn btn-danger btn-sm" onclick="deleteThongTin(${x.maThongTin})">Xóa</button>
                  </div>
                </td>
              </tr>`).join('')}
          </tbody>
        </table>
      </div>`;
  } catch (e) {
    $('#tt-list').innerHTML = '';
    handleAdminAuthError(e, '#tt-msg');
  }
}

function renderTtCategoryOptions() {
  const sel = $('#tt-danhMuc');
  const cur = sel.value;
  const cats = [...AdminState.ttCats].sort((a, b) => a.localeCompare(b, 'vi'));
  sel.innerHTML = '<option value="">Tất cả danh mục</option>' +
    cats.map(c => `<option value="${esc(c)}" ${c === cur ? 'selected' : ''}>${esc(c)}</option>`).join('');
}

async function viewThongTin(id) {
  $('#admin-d-title').textContent = 'Đang tải…';
  $('#admin-d-body').innerHTML = loadingHtml();
  openModal('admin-detail-modal');
  try {
    const x = await api('/api/admin/thong-tin-chua/' + id);
    $('#admin-d-title').textContent = x.tieuDe;
    $('#admin-d-body').innerHTML = `
      ${x.hinhAnh ? `<img src="${esc(fileUrl(x.hinhAnh))}" style="width:100%;max-height:360px;object-fit:cover;border-radius:var(--radius);margin-bottom:14px" onerror="this.remove()">` : ''}
      <div style="display:flex;gap:8px;flex-wrap:wrap;margin-bottom:14px">
        <span class="badge badge-soft mono">Mã #${x.maThongTin}</span>
        <span class="badge badge-gold">${esc(x.danhMuc)}</span>
        ${statusBadge(x.trangThai)}
        <span class="badge badge-soft">Cập nhật: ${fmtDate(x.ngayCapNhat)}</span>
        ${x.maNguoiTao != null ? `<span class="badge badge-soft">Người tạo #${x.maNguoiTao}</span>` : ''}
      </div>
      <div style="white-space:pre-line;line-height:1.8">${esc(x.noiDung)}</div>`;
  } catch (e) {
    $('#admin-d-title').textContent = 'Lỗi tải chi tiết';
    $('#admin-d-body').innerHTML = `<div class="alert alert-error">${esc(e.message)}</div>`;
  }
}

function clearTtPreview() {
  if (AdminState.previewBlobUrl) {
    URL.revokeObjectURL(AdminState.previewBlobUrl);
    AdminState.previewBlobUrl = null;
  }
  $('#tt-img-preview').removeAttribute('src');
  $('#tt-img-preview-wrap').classList.add('hidden');
}

function openThongTinForm(id = null) {
  $('#tt-form').reset();
  $('#tt-form-err').innerHTML = '';
  $('#tt-id').value = id || '';
  $('#tt-f-hinhAnh').value = '';
  clearTtPreview();

  if (id) {
    const item = AdminState.thongTin.find(x => x.maThongTin === id);
    if (!item) { toast('Không tìm thấy mục cần sửa.', 'error'); return; }
    $('#tt-modal-title').textContent = `Cập nhật thông tin #${id}`;
    $('#tt-f-tieuDe').value = item.tieuDe || '';
    $('#tt-f-danhMuc').value = item.danhMuc || '';
    $('#tt-f-noiDung').value = item.noiDung || '';
    $('#tt-f-trangThai').checked = Boolean(item.trangThai);
    $('#tt-img-hint').textContent = item.hinhAnh
      ? 'Để trống nếu muốn giữ nguyên hình ảnh hiện tại.'
      : 'Chưa có hình ảnh. Bạn có thể chọn tệp mới.';
    if (item.hinhAnh) {
      $('#tt-img-preview').src = fileUrl(item.hinhAnh);
      $('#tt-img-preview-wrap').classList.remove('hidden');
    }
  } else {
    $('#tt-modal-title').textContent = 'Thêm thông tin chùa mới';
    $('#tt-f-trangThai').checked = true;
    $('#tt-img-hint').textContent = 'Không bắt buộc. Chấp nhận .jpg, .jpeg, .png, .webp.';
  }
  openModal('tt-modal');
}

async function saveThongTin(e) {
  e.preventDefault();
  $('#tt-form-err').innerHTML = '';

  const id = $('#tt-id').value;
  const tieuDe = $('#tt-f-tieuDe').value.trim();
  const danhMuc = $('#tt-f-danhMuc').value.trim();
  const noiDung = $('#tt-f-noiDung').value.trim();
  const trangThai = $('#tt-f-trangThai').checked;
  const file = $('#tt-f-hinhAnh').files[0];

  if (!tieuDe || !danhMuc || !noiDung) {
    $('#tt-form-err').innerHTML = '<div class="alert alert-error">Vui lòng nhập đầy đủ tiêu đề, danh mục và nội dung.</div>';
    return;
  }
  if (file) {
    const extOk = /\.(jpg|jpeg|png|webp)$/i.test(file.name);
    if (!extOk) {
      $('#tt-form-err').innerHTML = '<div class="alert alert-error">Định dạng ảnh không hợp lệ. Chỉ chấp nhận .jpg, .jpeg, .png, .webp.</div>';
      return;
    }
    if (file.size > 5 * 1024 * 1024) {
      $('#tt-form-err').innerHTML = '<div class="alert alert-error">Dung lượng ảnh vượt quá 5 MB.</div>';
      return;
    }
  }

  const fd = new FormData();
  fd.append('tieuDe', tieuDe);
  fd.append('danhMuc', danhMuc);
  fd.append('noiDung', noiDung);
  fd.append('trangThai', String(trangThai));
  if (file) fd.append('hinhAnh', file);

  const btn = $('#tt-save-btn');
  btn.disabled = true;
  try {
    const res = await api(id ? `/api/admin/thong-tin-chua/${id}` : '/api/admin/thong-tin-chua', {
      method: id ? 'PUT' : 'POST',
      body: fd
    });
    toast(res?.message || (id ? 'Cập nhật thông tin chùa thành công.' : 'Thêm thông tin chùa thành công.'), 'success');
    closeModal('tt-modal');
    clearTtPreview();
    if (danhMuc) AdminState.ttCats.add(danhMuc);
    await loadThongTin();
  } catch (err) {
    if (!handleAdminAuthError(err)) {
      const prefix = err.status === 409 ? '⚠️ Trùng lặp dữ liệu (409): ' : '';
      $('#tt-form-err').innerHTML = `<div class="alert alert-error">${esc(prefix + err.message)}</div>`;
    }
  } finally {
    btn.disabled = false;
  }
}

async function deleteThongTin(id) {
  const item = AdminState.thongTin.find(x => x.maThongTin === id);
  const ok = await confirmDialog(`Bạn chắc chắn muốn xóa thông tin “${item?.tieuDe || '#' + id}”? Hành động này không thể hoàn tác.`, 'Xóa');
  if (!ok) return;
  try {
    const res = await api(`/api/admin/thong-tin-chua/${id}`, { method: 'DELETE' });
    toast(res?.message || 'Xóa thông tin chùa thành công.', 'success');
    await loadThongTin();
  } catch (err) {
    if (!handleAdminAuthError(err, '#tt-msg')) toast(err.message, 'error', 5000);
  }
}

/* =========================================================
   7.4. QUẢN LÝ KHO BÀI GIẢNG & KINH PHẬT
   ========================================================= */
async function loadBaiGiang() {
  const keyword = $('#bg-keyword').value.trim();
  $('#bg-msg').innerHTML = '';
  $('#bg-list').innerHTML = loadingHtml();
  try {
    const res = await api('/api/admin/baigiang-video', { query: { keyword } });
    const list = res?.data || [];
    AdminState.baiGiang = list;
    $('#bg-total').textContent = `${fmtNum(res?.tongSo ?? list.length)} nội dung`;

    if (!list.length) {
      $('#bg-list').innerHTML = `<div class="card">${emptyHtml(res?.message || 'Chưa có bài giảng hoặc kinh Phật nào.')}</div>`;
      return;
    }

    $('#bg-list').innerHTML = `
      <div class="table-wrap">
        <table class="table">
          <thead>
            <tr>
              <th style="width:68px">Mã</th>
              <th>Tiêu đề</th>
              <th style="width:170px">Giảng sư</th>
              <th style="width:140px">Loại nội dung</th>
              <th style="width:95px">Thời lượng</th>
              <th style="width:85px">Lượt xem</th>
              <th style="width:105px">Trạng thái</th>
              <th style="width:190px;text-align:right">Thao tác</th>
            </tr>
          </thead>
          <tbody>
            ${list.map(x => `
              <tr>
                <td class="mono muted">#${x.maNoiDung}</td>
                <td>
                  <b>${esc(x.tieuDe)}</b>
                  ${x.duongDanTep ? `<div class="mono muted truncate" style="font-size:.75rem;max-width:280px">${esc(x.duongDanTep)}</div>` : ''}
                </td>
                <td>${esc(x.tenGiangSu || '—')}</td>
                <td><span class="badge badge-gold">${esc(x.loaiNoiDung)}</span></td>
                <td class="mono">${x.thoiLuong != null ? x.thoiLuong + ' phút' : '—'}</td>
                <td class="mono">${fmtNum(x.luotXem)}</td>
                <td>${statusBadge(x.trangThai)}</td>
                <td>
                  <div class="actions">
                    <button type="button" class="btn btn-outline btn-sm" onclick="viewBaiGiang(${x.maNoiDung})">Xem</button>
                    <button type="button" class="btn btn-outline btn-sm" onclick="openBaiGiangForm(${x.maNoiDung})">Sửa</button>
                    ${x.trangThai
                      ? `<button type="button" class="btn btn-danger btn-sm" onclick="deleteBaiGiang(${x.maNoiDung})" title="Ẩn nội dung (xóa mềm)">Ẩn</button>`
                      : `<button type="button" class="btn btn-outline btn-sm" disabled title="Đã ẩn — nhấn Sửa để bật hiển thị lại">Đã ẩn</button>`}
                  </div>
                </td>
              </tr>`).join('')}
          </tbody>
        </table>
      </div>`;
  } catch (e) {
    $('#bg-list').innerHTML = '';
    handleAdminAuthError(e, '#bg-msg');
  }
}

async function viewBaiGiang(id) {
  $('#admin-d-title').textContent = 'Đang tải…';
  $('#admin-d-body').innerHTML = loadingHtml();
  openModal('admin-detail-modal');
  try {
    const x = await api('/api/admin/baigiang-video/' + id);
    $('#admin-d-title').textContent = x.tieuDe;
    $('#admin-d-body').innerHTML = `
      ${x.hinhAnh ? `<img src="${esc(fileUrl(x.hinhAnh))}" style="width:100%;max-height:300px;object-fit:cover;border-radius:var(--radius);margin-bottom:14px" onerror="this.remove()">` : ''}
      <div style="display:flex;gap:8px;flex-wrap:wrap;margin-bottom:14px">
        <span class="badge badge-soft mono">Mã #${x.maNoiDung}</span>
        <span class="badge badge-gold">${esc(x.loaiNoiDung)}</span>
        ${statusBadge(x.trangThai)}
        <span class="badge badge-soft">Giảng sư: ${esc(x.tenGiangSu || '—')}</span>
        <span class="badge badge-soft">⏱ ${x.thoiLuong != null ? x.thoiLuong + ' phút' : '—'}</span>
        <span class="badge badge-soft">👁 ${fmtNum(x.luotXem)} lượt xem</span>
      </div>
      <div class="card-soft" style="padding:12px 14px;margin-bottom:14px;font-size:.86rem">
        <div><b>Đường dẫn tệp:</b> ${x.duongDanTep ? `<a class="mono" target="_blank" href="${esc(fileUrl(x.duongDanTep))}">${esc(x.duongDanTep)}</a>` : '<span class="muted">Chưa có</span>'}</div>
        <div style="margin-top:4px"><b>Đường dẫn ảnh:</b> ${x.hinhAnh ? `<span class="mono">${esc(x.hinhAnh)}</span>` : '<span class="muted">Chưa có</span>'}</div>
      </div>
      ${x.noiDungVanBan ? `<h4>Nội dung văn bản</h4><div class="scripture">${esc(x.noiDungVanBan)}</div>` : '<p class="muted" style="margin:0">Không có nội dung văn bản đi kèm.</p>'}`;
  } catch (e) {
    $('#admin-d-title').textContent = 'Lỗi tải chi tiết';
    $('#admin-d-body').innerHTML = `<div class="alert alert-error">${esc(e.message)}</div>`;
  }
}

function openBaiGiangForm(id = null) {
  $('#bg-form').reset();
  $('#bg-form-err').innerHTML = '';
  $('#bg-id').value = id || '';

  if (id) {
    const item = AdminState.baiGiang.find(x => x.maNoiDung === id);
    if (!item) { toast('Không tìm thấy bài giảng cần sửa.', 'error'); return; }
    $('#bg-modal-title').textContent = `Cập nhật bài giảng / kinh #${id}`;
    $('#bg-f-tieuDe').value = item.tieuDe || '';
    $('#bg-f-tenGiangSu').value = item.tenGiangSu || '';
    $('#bg-f-loaiNoiDung').value = item.loaiNoiDung || '';
    $('#bg-f-thoiLuong').value = item.thoiLuong ?? '';
    $('#bg-f-hinhAnh').value = item.hinhAnh || '';
    $('#bg-f-duongDanTep').value = item.duongDanTep || '';
    $('#bg-f-noiDungVanBan').value = item.noiDungVanBan || '';
    $('#bg-f-trangThai').checked = Boolean(item.trangThai);
  } else {
    $('#bg-modal-title').textContent = 'Thêm bài giảng / kinh Phật mới';
    $('#bg-f-trangThai').checked = true;
  }
  openModal('bg-modal');
}

async function saveBaiGiang(e) {
  e.preventDefault();
  $('#bg-form-err').innerHTML = '';

  const id = $('#bg-id').value;
  const tieuDe = $('#bg-f-tieuDe').value.trim();
  const tenGiangSu = $('#bg-f-tenGiangSu').value.trim();
  const loaiNoiDung = $('#bg-f-loaiNoiDung').value.trim();
  const thoiLuongRaw = $('#bg-f-thoiLuong').value.trim();
  const hinhAnh = $('#bg-f-hinhAnh').value.trim() || null;
  const duongDanTep = $('#bg-f-duongDanTep').value.trim() || null;
  const noiDungVanBan = $('#bg-f-noiDungVanBan').value.trim() || null;
  const trangThai = $('#bg-f-trangThai').checked;

  if (!tieuDe || !tenGiangSu || !loaiNoiDung) {
    $('#bg-form-err').innerHTML = '<div class="alert alert-error">Vui lòng nhập đầy đủ tiêu đề, tên giảng sư và loại nội dung.</div>';
    return;
  }

  let thoiLuong = null;
  if (thoiLuongRaw !== '') {
    thoiLuong = Number(thoiLuongRaw);
    if (!Number.isInteger(thoiLuong) || thoiLuong < 0) {
      $('#bg-form-err').innerHTML = '<div class="alert alert-error">Thời lượng phải là số nguyên không âm.</div>';
      return;
    }
  }

  const body = { tieuDe, tenGiangSu, loaiNoiDung, thoiLuong, hinhAnh, duongDanTep, noiDungVanBan, trangThai };
  const btn = $('#bg-save-btn');
  btn.disabled = true;
  try {
    const res = await api(id ? `/api/admin/baigiang-video/${id}` : '/api/admin/baigiang-video', {
      method: id ? 'PUT' : 'POST',
      body
    });
    toast(res?.message || (id ? 'Cập nhật bài giảng thành công.' : 'Thêm bài giảng thành công.'), 'success');
    closeModal('bg-modal');
    await loadBaiGiang();
  } catch (err) {
    if (!handleAdminAuthError(err)) {
      const prefix = err.status === 409 ? '⚠️ Trùng lặp dữ liệu (409): ' : '';
      $('#bg-form-err').innerHTML = `<div class="alert alert-error">${esc(prefix + err.message)}</div>`;
    }
  } finally {
    btn.disabled = false;
  }
}

async function deleteBaiGiang(id) {
  const item = AdminState.baiGiang.find(x => x.maNoiDung === id);
  const ok = await confirmDialog(
    `Ẩn bài giảng/kinh Phật “${item?.tieuDe || '#' + id}” khỏi danh sách người dùng? (Lịch sử xem của Phật tử vẫn được bảo toàn, có thể bật hiển thị lại bằng nút Sửa.)`,
    'Ẩn nội dung'
  );
  if (!ok) return;
  try {
    const res = await api(`/api/admin/baigiang-video/${id}`, { method: 'DELETE' });
    toast(res?.message || 'Đã ẩn bài giảng/kinh Phật thành công.', 'success');
    await loadBaiGiang();
  } catch (err) {
    if (!handleAdminAuthError(err, '#bg-msg')) toast(err.message, 'error', 5000);
  }
}

/* =========================================================
   7.5. QUẢN LÝ KHO DỮ LIỆU QUẺ
   ========================================================= */
async function loadQue() {
  const keyword = $('#q-keyword').value.trim();
  const loaiQue = $('#q-loaiQue').value;
  const trangThai = $('#q-trangThai').value;
  $('#q-msg').innerHTML = '';
  $('#q-list').innerHTML = loadingHtml();
  try {
    const res = await api('/api/admin/que', { query: { keyword, loaiQue, trangThai } });
    const list = res?.data || [];
    AdminState.que = list;
    $('#q-total').textContent = `${fmtNum(res?.total ?? list.length)} quẻ`;

    if (!keyword && !loaiQue && !trangThai) {
      list.forEach(x => { if (x.loaiQue) AdminState.queTypes.add(x.loaiQue); });
      renderQueTypeOptions();
    }

    if (!list.length) {
      $('#q-list').innerHTML = `<div class="card">${emptyHtml('Không tìm thấy dữ liệu quẻ phù hợp.', '🎋')}</div>`;
      return;
    }

    $('#q-list').innerHTML = `
      <div class="table-wrap">
        <table class="table">
          <thead>
            <tr>
              <th style="width:90px">Số quẻ</th>
              <th>Tên quẻ</th>
              <th style="width:140px">Loại quẻ</th>
              <th>Nội dung</th>
              <th style="width:110px">Trạng thái</th>
              <th style="width:190px;text-align:right">Thao tác</th>
            </tr>
          </thead>
          <tbody>
            ${list.map(x => `
              <tr>
                <td class="mono" style="font-weight:700;color:var(--primary)">Quẻ ${esc(x.soQue)}</td>
                <td><b>${esc(x.tenQue)}</b></td>
                <td><span class="badge badge-gold">${esc(x.loaiQue)}</span></td>
                <td><div class="muted truncate" style="max-width:300px">${esc(x.noiDung)}</div></td>
                <td>${statusBadge(x.trangThai)}</td>
                <td>
                  <div class="actions">
                    <button type="button" class="btn btn-outline btn-sm" onclick="viewQue(${x.maQue})">Xem</button>
                    <button type="button" class="btn btn-outline btn-sm" onclick="openQueForm(${x.maQue})">Sửa</button>
                    <button type="button" class="btn btn-danger btn-sm" onclick="deleteQue(${x.maQue})">Xóa</button>
                  </div>
                </td>
              </tr>`).join('')}
          </tbody>
        </table>
      </div>`;
  } catch (e) {
    $('#q-list').innerHTML = '';
    handleAdminAuthError(e, '#q-msg');
  }
}

function renderQueTypeOptions() {
  const sel = $('#q-loaiQue');
  const cur = sel.value;
  const types = [...AdminState.queTypes].sort((a, b) => a.localeCompare(b, 'vi'));
  sel.innerHTML = '<option value="">Tất cả loại quẻ</option>' +
    types.map(t => `<option value="${esc(t)}" ${t === cur ? 'selected' : ''}>${esc(t)}</option>`).join('');
}

function viewQue(maQue) {
  const q = AdminState.que.find(x => x.maQue === maQue);
  if (!q) return;
  $('#admin-d-title').textContent = `Chi tiết Quẻ số ${q.soQue}`;
  $('#admin-d-body').innerHTML = `
    <div style="margin-bottom:14px;display:flex;gap:8px;flex-wrap:wrap">
      <span class="badge badge-soft mono">MaQue #${q.maQue}</span>
      ${statusBadge(q.trangThai, 'Đang mở rút', 'Đang ẩn')}
    </div>
    <div class="que-result" style="margin-top:18px">
      <span class="so">Quẻ số ${esc(q.soQue)}</span>
      <div style="display:flex;justify-content:space-between;align-items:center;gap:10px;margin-top:6px">
        <h3 style="margin:0;font-size:1.3rem">${esc(q.tenQue)}</h3>
        <span class="badge badge-gold">${esc(q.loaiQue)}</span>
      </div>
      <div class="que-poem">${esc(String(q.noiDung ?? '').replace(/\\n/g, '\n'))}</div>
      <h4 style="font-size:.95rem;margin-bottom:4px">Lời giải nghĩa</h4>
      <p style="white-space:pre-line;margin:0">${esc(String(q.loiGiaiNghia ?? '').replace(/\\n/g, '\n'))}</p>
    </div>`;
  openModal('admin-detail-modal');
}

function openQueForm(maQue = null) {
  $('#q-form').reset();
  $('#q-form-err').innerHTML = '';
  $('#q-id').value = maQue || '';

  if (maQue) {
    const item = AdminState.que.find(x => x.maQue === maQue);
    if (!item) { toast('Không tìm thấy quẻ cần sửa.', 'error'); return; }
    $('#q-modal-title').textContent = `Cập nhật Quẻ số ${item.soQue}`;
    $('#q-f-soQue').value = item.soQue;
    $('#q-f-tenQue').value = item.tenQue || '';
    $('#q-f-loaiQue').value = item.loaiQue || '';
    $('#q-f-noiDung').value = item.noiDung || '';
    $('#q-f-loiGiaiNghia').value = item.loiGiaiNghia || '';
    $('#q-f-trangThai').checked = Boolean(item.trangThai);
  } else {
    $('#q-modal-title').textContent = 'Thêm quẻ mới';
    $('#q-f-trangThai').checked = true;
  }
  openModal('q-modal');
}

async function saveQue(e) {
  e.preventDefault();
  $('#q-form-err').innerHTML = '';

  const maQue = $('#q-id').value;
  const soQue = Number($('#q-f-soQue').value);
  const tenQue = $('#q-f-tenQue').value.trim();
  const loaiQue = $('#q-f-loaiQue').value.trim();
  const noiDung = $('#q-f-noiDung').value.trim();
  const loiGiaiNghia = $('#q-f-loiGiaiNghia').value.trim();
  const trangThai = $('#q-f-trangThai').checked;

  if (!Number.isInteger(soQue) || soQue <= 0) {
    $('#q-form-err').innerHTML = '<div class="alert alert-error">Số quẻ phải là số nguyên dương (≥ 1).</div>';
    return;
  }
  if (!tenQue || !loaiQue || !noiDung || !loiGiaiNghia) {
    $('#q-form-err').innerHTML = '<div class="alert alert-error">Vui lòng nhập đầy đủ tên quẻ, loại quẻ, nội dung và lời giải nghĩa.</div>';
    return;
  }

  const body = { soQue, tenQue, loaiQue, noiDung, loiGiaiNghia, trangThai };
  const btn = $('#q-save-btn');
  btn.disabled = true;
  try {
    const res = await api(maQue ? `/api/admin/que/${maQue}` : '/api/admin/que', {
      method: maQue ? 'PUT' : 'POST',
      body
    });
    toast(res?.message || (maQue ? 'Cập nhật quẻ thành công.' : 'Thêm quẻ thành công.'), 'success');
    closeModal('q-modal');
    if (loaiQue) AdminState.queTypes.add(loaiQue);
    await loadQue();
  } catch (err) {
    if (!handleAdminAuthError(err)) {
      const prefix = err.status === 409 ? '⚠️ Xung đột dữ liệu (409 Conflict): ' : '';
      $('#q-form-err').innerHTML = `<div class="alert alert-error">${esc(prefix + err.message)}</div>`;
      if (err.status === 409) toast(err.message, 'error', 5500);
    }
  } finally {
    btn.disabled = false;
  }
}

async function deleteQue(maQue) {
  const item = AdminState.que.find(x => x.maQue === maQue);
  const ok = await confirmDialog(`Bạn có chắc muốn xóa Quẻ số ${item?.soQue ?? maQue} (“${item?.tenQue || ''}”)?`, 'Xóa quẻ');
  if (!ok) return;
  $('#q-msg').innerHTML = '';
  try {
    const res = await api(`/api/admin/que/${maQue}`, { method: 'DELETE' });
    toast(res?.message || 'Xóa quẻ thành công.', 'success');
    await loadQue();
  } catch (err) {
    if (handleAdminAuthError(err)) return;
    const prefix = err.status === 409 ? '⚠️ Không thể xóa (409 Conflict): ' : '';
    $('#q-msg').innerHTML = `<div class="alert alert-error">${esc(prefix + err.message)}</div>`;
    toast(err.message, 'error', 6000);
  }
}

/* =========================================================
   7.6. QUẢN LÝ CÔNG ĐỨC & QUY TẮC TÍNH ĐIỂM
   ========================================================= */
async function loadQuyTac() {
  $('#qt-msg').innerHTML = '';
  $('#qt-list').innerHTML = loadingHtml();
  try {
    const res = await api('/api/admin/quy-tac-cong-duc');
    const list = Array.isArray(res) ? res : (res?.data || []);
    AdminState.quyTac = list;

    if (!list.length) {
      $('#qt-list').innerHTML = emptyHtml('Chưa có quy tắc tính điểm công đức nào.');
      return;
    }

    $('#qt-list').innerHTML = `
      <div class="table-wrap">
        <table class="table">
          <thead>
            <tr>
              <th style="width:76px">Mã QT</th>
              <th style="width:170px">Mã hoạt động</th>
              <th>Tên hoạt động</th>
              <th style="width:130px">Điểm thưởng</th>
              <th style="width:140px">Giới hạn / ngày</th>
              <th style="width:120px">Trạng thái</th>
              <th style="width:110px;text-align:right">Thao tác</th>
            </tr>
          </thead>
          <tbody>
            ${list.map(x => `
              <tr>
                <td class="mono muted">#${x.maQuyTac}</td>
                <td><span class="mono" style="font-weight:600;color:var(--primary)">${esc(x.maHoatDong)}</span></td>
                <td><b>${esc(x.tenHoatDong)}</b></td>
                <td class="mono" style="color:var(--success);font-weight:700">+${fmtNum(x.mucDiemThuong)} điểm</td>
                <td class="mono">${fmtNum(x.gioiHanLuotNgay)} lượt</td>
                <td>${statusBadge(x.trangThai, 'Đang áp dụng', 'Tạm ngưng')}</td>
                <td>
                  <div class="actions">
                    <button type="button" class="btn btn-outline btn-sm" onclick="openQuyTacForm(${x.maQuyTac})">Chỉnh sửa</button>
                  </div>
                </td>
              </tr>`).join('')}
          </tbody>
        </table>
      </div>`;
  } catch (e) {
    $('#qt-list').innerHTML = '';
    handleAdminAuthError(e, '#qt-msg');
  }
}

function openQuyTacForm(maQuyTac) {
  const item = AdminState.quyTac.find(x => x.maQuyTac === maQuyTac);
  if (!item) return;
  $('#qt-form-err').innerHTML = '';
  $('#qt-id').value = item.maQuyTac;
  $('#qt-f-maHoatDong').value = item.maHoatDong || '';
  $('#qt-f-tenHoatDong').value = item.tenHoatDong || '';
  $('#qt-f-mucDiemThuong').value = item.mucDiemThuong ?? 0;
  $('#qt-f-gioiHanLuotNgay').value = item.gioiHanLuotNgay ?? 0;
  $('#qt-f-trangThai').checked = Boolean(item.trangThai);
  openModal('qt-modal');
}

async function saveQuyTac(e) {
  e.preventDefault();
  $('#qt-form-err').innerHTML = '';

  const maQuyTac = $('#qt-id').value;
  const tenHoatDong = $('#qt-f-tenHoatDong').value.trim();
  const mucDiemThuong = Number($('#qt-f-mucDiemThuong').value);
  const gioiHanLuotNgay = Number($('#qt-f-gioiHanLuotNgay').value);
  const trangThai = $('#qt-f-trangThai').checked;

  if (!tenHoatDong || tenHoatDong.length > 255 ||
      !Number.isInteger(mucDiemThuong) || mucDiemThuong < 0 ||
      !Number.isInteger(gioiHanLuotNgay) || gioiHanLuotNgay < 0) {
    $('#qt-form-err').innerHTML = '<div class="alert alert-error">Vui lòng nhập tên hoạt động hợp lệ (tối đa 255 ký tự) và điểm thưởng, giới hạn lượt là số nguyên không âm.</div>';
    return;
  }

  const btn = $('#qt-save-btn');
  btn.disabled = true;
  try {
    const res = await api(`/api/admin/quy-tac-cong-duc/${maQuyTac}`, {
      method: 'PUT',
      body: { tenHoatDong, mucDiemThuong, gioiHanLuotNgay, trangThai }
    });
    toast(res?.message || 'Cập nhật quy tắc tính điểm công đức thành công.', 'success');
    closeModal('qt-modal');
    await loadQuyTac();
  } catch (err) {
    if (!handleAdminAuthError(err)) {
      $('#qt-form-err').innerHTML = `<div class="alert alert-error">${esc(err.message)}</div>`;
    }
  } finally {
    btn.disabled = false;
  }
}

async function loadLichSuCongDuc() {
  const keyword = $('#cd-keyword').value.trim();
  const tuNgay = $('#cd-tuNgay').value;
  const denNgay = $('#cd-denNgay').value;
  $('#cd-msg').innerHTML = '';
  $('#cd-list').innerHTML = loadingHtml();
  try {
    const res = await api('/api/admin/lich-su-cong-duc', {
      query: { keyword, tuNgay, denNgay }
    });
    const list = Array.isArray(res) ? res : (res?.data || []);
    AdminState.lichSuCongDuc = list;
    const totalPts = list.reduce((sum, x) => sum + Number(x.diemCongDuc || 0), 0);
    $('#cd-total').textContent = `${fmtNum(list.length)} lượt · +${fmtNum(totalPts)} điểm`;

    if (!list.length) {
      $('#cd-list').innerHTML = emptyHtml('Không tìm thấy lịch sử tích điểm công đức nào phù hợp.');
      return;
    }

    $('#cd-list').innerHTML = `
      <div class="table-wrap">
        <table class="table">
          <thead>
            <tr>
              <th style="width:76px">Mã LS</th>
              <th style="width:120px">Ngày</th>
              <th style="width:200px">Phật tử</th>
              <th style="width:170px">Hoạt động</th>
              <th style="width:110px">Điểm</th>
              <th>Ghi chú</th>
            </tr>
          </thead>
          <tbody>
            ${list.map(x => `
              <tr>
                <td class="mono muted">#${x.maLichSu}</td>
                <td>${fmtDate(x.thoiGianTichDiem)}</td>
                <td><b>${esc(x.hoTen)}</b> <span class="mono muted" style="font-size:.78rem">(#${x.maNguoiDung})</span></td>
                <td><span class="badge badge-gold">${esc(x.tenHoatDong)}</span></td>
                <td class="mono" style="color:var(--success);font-weight:700">+${fmtNum(x.diemCongDuc)}</td>
                <td>${esc(x.ghiChu || '—')}</td>
              </tr>`).join('')}
          </tbody>
        </table>
      </div>`;
  } catch (e) {
    $('#cd-list').innerHTML = '';
    if (!handleAdminAuthError(e, '#cd-msg')) toast(e.message, 'error');
  }
}

/* =========================================================
   KHỞI TẠO SỰ KIỆN & ĐĂNG KÝ ROUTER
   ========================================================= */
document.addEventListener('DOMContentLoaded', () => {
  $$('.admin-side button').forEach(b => {
    b.addEventListener('click', () => switchAdminSection(b.dataset.section));
  });

  // Thông tin chùa
  $('#tt-add-btn').addEventListener('click', () => openThongTinForm());
  $('#tt-form').addEventListener('submit', saveThongTin);
  $('#tt-filter-form').addEventListener('submit', e => { e.preventDefault(); loadThongTin(); });
  $('#tt-danhMuc').addEventListener('change', loadThongTin);
  $('#tt-reset-btn').addEventListener('click', () => {
    $('#tt-keyword').value = '';
    $('#tt-danhMuc').value = '';
    loadThongTin();
  });
  $('#tt-f-hinhAnh').addEventListener('change', e => {
    const file = e.target.files[0];
    if (!file) return;
    if (AdminState.previewBlobUrl) URL.revokeObjectURL(AdminState.previewBlobUrl);
    AdminState.previewBlobUrl = URL.createObjectURL(file);
    $('#tt-img-preview').src = AdminState.previewBlobUrl;
    $('#tt-img-preview-wrap').classList.remove('hidden');
  });

  // Bài giảng & Kinh Phật
  $('#bg-add-btn').addEventListener('click', () => openBaiGiangForm());
  $('#bg-form').addEventListener('submit', saveBaiGiang);
  $('#bg-filter-form').addEventListener('submit', e => { e.preventDefault(); loadBaiGiang(); });
  $('#bg-reset-btn').addEventListener('click', () => {
    $('#bg-keyword').value = '';
    loadBaiGiang();
  });

  // Kho dữ liệu quẻ
  $('#q-add-btn').addEventListener('click', () => openQueForm());
  $('#q-form').addEventListener('submit', saveQue);
  $('#q-filter-form').addEventListener('submit', e => { e.preventDefault(); loadQue(); });
  $('#q-loaiQue').addEventListener('change', loadQue);
  $('#q-trangThai').addEventListener('change', loadQue);
  $('#q-reset-btn').addEventListener('click', () => {
    $('#q-keyword').value = '';
    $('#q-loaiQue').value = '';
    $('#q-trangThai').value = '';
    loadQue();
  });

  // Công đức & Quy tắc
  $('#qt-reload-btn').addEventListener('click', loadQuyTac);
  $('#qt-form').addEventListener('submit', saveQuyTac);
  $('#cd-filter-form').addEventListener('submit', e => { e.preventDefault(); loadLichSuCongDuc(); });
  $('#cd-reset-btn').addEventListener('click', () => {
    $('#cd-keyword').value = '';
    $('#cd-tuNgay').value = '';
    $('#cd-denNgay').value = '';
    loadLichSuCongDuc();
  });
});

Router.register('admin', {
  enter(params) {
    if (!Auth.isAdmin()) {
      showAdminGuard();
      return;
    }
    $('#admin-guard').classList.add('hidden');
    $('#admin-app').classList.remove('hidden');
    const initTab = params.get('tab') || 'thong-tin';
    switchAdminSection(initTab, false);
  }
});
