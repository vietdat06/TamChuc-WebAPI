/* =========================================================
   Tam Chúc Cổ Tự – Điều khiển các phân hệ SPA:
     1. Trang chủ (#home)
     2. Tra cứu thông tin chùa (#thong-tin)
     4. Bài giảng & Audio Kinh Phật (#bai-giang) + Mini-player xuyên trang
     5. Công đức & Bảng vàng (#cong-duc)
     6. Đăng nhập, Đăng ký & Cấu hình API (#dang-nhap)
   (Phân hệ 3 nằm ở tu-tap.js, phân hệ 7 nằm ở admin.js)
   ========================================================= */

/* =========================================================
   1. TRANG CHỦ (#home)
   ========================================================= */
(() => {
  let homeTimer = null;

  async function loadOverview() {
    const box = $('#home-overview-list');
    if (!box) return;
    box.innerHTML = '<div class="card"><span class="loader"></span></div>';
    try {
      const res = await api('/api/thong-tin-chua', { auth: false });
      const list = (res?.data || []).slice(0, 3);
      if (!list.length) {
        box.innerHTML = `<div class="card" style="grid-column:1/-1">${emptyHtml('Chưa có thông tin chùa.')}</div>`;
        return;
      }
      box.innerHTML = list.map(x => `
        <a class="card card-hover" href="#thong-tin?id=${x.maThongTin}" style="color:inherit;text-decoration:none">
          <span class="badge badge-gold">${esc(x.danhMuc)}</span>
          <h3 style="margin-top:10px">${esc(x.tieuDe)}</h3>
          <p class="muted" style="font-size:.88rem;margin:0">${esc((x.noiDung || '').slice(0, 140))}${(x.noiDung || '').length > 140 ? '…' : ''}</p>
        </a>`).join('');
    } catch (e) {
      box.innerHTML = `<div class="alert alert-error" style="grid-column:1/-1">${esc(e.message)}</div>`;
    }
  }

  async function loadLive() {
    try {
      const d = await api('/api/tu-tap/dang-thuc-hanh', { auth: false });
      $('#home-live-count').textContent = fmtNum(d.tongDangThucHanh);
      $('#home-cnt-mo').textContent = fmtNum(d.chiTiet?.['Gõ mõ'] || 0);
      $('#home-cnt-hat').textContent = fmtNum(d.chiTiet?.['Đếm tràng hạt'] || 0);
    } catch {
      $('#home-live-count').textContent = '0';
    }
  }

  async function loadMerit() {
    if (!Auth.isLoggedIn()) {
      $('#home-merit-desc').textContent = 'Đăng nhập để ghi nhận công đức sau mỗi thời khóa tu tập, dâng hương và rút quẻ.';
      $('#home-merit-box').innerHTML = '';
      $('#home-merit-cta').textContent = 'Ghi danh Phật tử';
      $('#home-merit-cta').href = '#dang-nhap';
      return;
    }
    try {
      const r = await api('/api/cong-duc/thong-tin');
      const d = r.data || r;
      updateMerit(d.tongDiemCongDuc);
      $('#home-merit-desc').textContent = 'Nam mô A Di Đà Phật, ' + (Auth.user?.hoTen || '') + '. Công đức tích lũy của bạn:';
      $('#home-merit-box').innerHTML = `<div style="display:flex;gap:24px;align-items:flex-end;margin:6px 0 18px">
        <div><div class="mono" style="font-size:2.6rem;font-weight:700;color:var(--primary);line-height:1">${fmtNum(d.tongDiemCongDuc)}</div><span class="muted">điểm công đức</span></div>
        <span class="badge badge-gold" style="font-size:.85rem">🪷 ${esc(d.capBacCongDuc)}</span></div>`;
      $('#home-merit-cta').textContent = 'Xem lịch sử công đức';
      $('#home-merit-cta').href = '#cong-duc';
    } catch (e) {
      if (e?.status === 401) {
        $('#home-merit-desc').textContent = 'Đăng nhập để ghi nhận công đức sau mỗi thời khóa tu tập, dâng hương và rút quẻ.';
        $('#home-merit-box').innerHTML = '';
        $('#home-merit-cta').textContent = 'Ghi danh Phật tử';
        $('#home-merit-cta').href = '#dang-nhap';
      }
    }
  }

  Router.register('home', {
    enter() {
      loadOverview();
      loadLive();
      loadMerit();
      clearInterval(homeTimer);
      homeTimer = setInterval(() => { if (Router.current === 'home') loadLive(); }, 15000);
    },
    leave() {
      clearInterval(homeTimer);
      homeTimer = null;
    }
  });
})();

/* =========================================================
   2. TRA CỨU THÔNG TIN CHÙA TAM CHÚC (#thong-tin)
   ========================================================= */
(() => {
  const allCats = new Set();

  function syncActiveCategoryCards() {
    const cur = ($('#info-danhMuc').value || '').toLowerCase();
    $$('#info-featured-cats .info-cat-card').forEach(card => {
      card.classList.toggle('active', Boolean(cur) && (card.dataset.cat || '').toLowerCase() === cur);
    });
  }

  function updateResultsHeading(keyword, danhMuc) {
    const titleEl = $('#info-results-title');
    const subEl = $('#info-results-sub');
    if (keyword && danhMuc) {
      titleEl.textContent = `Kết quả “${keyword}” trong ${danhMuc}`;
      subEl.textContent = 'Nhấn vào từng bài viết để xem nội dung chi tiết hoặc bấm Đặt lại để xem tất cả.';
    } else if (keyword) {
      titleEl.textContent = `Kết quả tìm kiếm cho “${keyword}”`;
      subEl.textContent = 'Các khu vực, công trình và bài viết khớp với từ khóa bạn nhập.';
    } else if (danhMuc) {
      titleEl.textContent = danhMuc;
      subEl.textContent = `Toàn bộ thông tin chi tiết thuộc chuyên mục ${danhMuc}.`;
    } else {
      titleEl.textContent = 'Thông tin chi tiết Chùa Tam Chúc';
      subEl.textContent = 'Nhấn vào từng bài viết để đọc thông tin đầy đủ về lịch sử, kiến trúc và hướng dẫn tham quan.';
    }
  }

  async function load(scrollToResults = false) {
    const keyword = $('#info-keyword').value.trim();
    const danhMuc = $('#info-danhMuc').value;
    updateResultsHeading(keyword, danhMuc);
    syncActiveCategoryCards();
    $('#info-list').innerHTML = loadingHtml();
    $('#info-msg').innerHTML = '';
    try {
      const res = await api('/api/thong-tin-chua', { auth: false, query: { keyword, danhMuc } });
      const list = res?.data || [];
      if (!keyword && !danhMuc) {
        allCats.clear();
        list.forEach(x => { if (x.danhMuc) allCats.add(x.danhMuc); });
        renderCats();
      }
      $('#info-total-badge').textContent = `${res?.tongSo ?? list.length} mục thông tin`;
      if (!list.length) {
        $('#info-list').innerHTML = `<div class="card" style="grid-column:1/-1">${emptyHtml(res?.message || 'Không tìm thấy thông tin phù hợp với từ khóa của bạn')}</div>`;
      } else {
        $('#info-list').innerHTML = list.map(x => `
          <article class="info-card-rich" onclick="showThongTinDetail(${x.maThongTin})">
            ${x.hinhAnh
              ? `<img class="thumb" src="${esc(fileUrl(x.hinhAnh))}" alt="${esc(x.tieuDe)}" data-cat="${esc(x.danhMuc)}" onerror="infoThumbFallback(this)">`
              : `<div class="thumb-fallback"><span style="font-size:26px">卍</span><span>${esc(x.danhMuc)}</span></div>`}
            <div class="body">
              <span class="badge badge-gold" style="align-self:flex-start">${esc(x.danhMuc)}</span>
              <h3>${esc(x.tieuDe)}</h3>
              <p>${esc(String(x.noiDung || '').replace(/\\n/g, ' '))}</p>
              <div class="foot"><span>Cập nhật ${fmtDate(x.ngayCapNhat)}</span><b>Xem chi tiết →</b></div>
            </div>
          </article>`).join('');
      }
      if (scrollToResults) {
        $('#info-results-section')?.scrollIntoView({ behavior: 'smooth', block: 'start' });
      }
      return list;
    } catch (e) {
      $('#info-list').innerHTML = '';
      $('#info-msg').innerHTML = `<div class="alert alert-error">${esc(e.message)}</div>`;
      return [];
    }
  }

  function renderCats() {
    const cur = $('#info-danhMuc').value;
    $('#info-danhMuc').innerHTML = '<option value="">Tất cả danh mục</option>' +
      [...allCats].map(c => `<option value="${esc(c)}" ${c === cur ? 'selected' : ''}>${esc(c)}</option>`).join('');
    $('#info-cat-tabs').innerHTML = `<button type="button" class="${!cur ? 'active' : ''}" data-cat="">Tất cả</button>` +
      [...allCats].map(c => `<button type="button" class="${c === cur ? 'active' : ''}" data-cat="${esc(c)}">${esc(c)}</button>`).join('');
    syncActiveCategoryCards();
  }

  async function selectCategory(cat, openMapIfMapCard = false) {
    $('#info-keyword').value = '';
    if (cat && !allCats.has(cat)) {
      allCats.add(cat);
    }
    renderCats();
    $('#info-danhMuc').value = cat;
    renderCats();
    if (openMapIfMapCard) {
      openModal('info-map-modal');
      await load(false);
      return;
    }
    await load(true);
  }

  async function showDetail(id) {
    $('#info-d-title').textContent = 'Đang tải…';
    $('#info-d-body').innerHTML = loadingHtml();
    openModal('info-detail-modal');
    try {
      const x = await api('/api/thong-tin-chua/' + id, { auth: false });
      $('#info-d-title').textContent = x.tieuDe;
      $('#info-d-body').innerHTML = `
        ${x.hinhAnh ? `<img src="${esc(fileUrl(x.hinhAnh))}" style="width:100%;max-height:380px;object-fit:cover;border-radius:var(--radius);margin-bottom:16px" onerror="this.remove()">` : ''}
        <div style="display:flex;gap:8px;flex-wrap:wrap;margin-bottom:14px">
          <span class="badge badge-gold">${esc(x.danhMuc)}</span>
          <span class="badge badge-soft">Cập nhật ${fmtDate(x.ngayCapNhat)}</span>
        </div>
        <div style="white-space:pre-line;line-height:1.85;font-size:.95rem">${esc(String(x.noiDung || '').replace(/\\n/g, '\n'))}</div>`;
    } catch (e) {
      $('#info-d-title').textContent = 'Thông báo';
      $('#info-d-body').innerHTML = `<div class="alert alert-error">${esc(e.status === 404 ? 'Thông tin này hiện không còn khả dụng' : e.message)}</div>`;
    }
  }
  window.showThongTinDetail = showDetail;
  window.infoThumbFallback = img => {
    const div = document.createElement('div');
    div.className = 'thumb-fallback';
    const icon = document.createElement('span');
    icon.style.fontSize = '26px';
    icon.textContent = '卍';
    const label = document.createElement('span');
    label.textContent = img.dataset.cat || 'Chùa Tam Chúc';
    div.append(icon, label);
    img.replaceWith(div);
  };

  document.addEventListener('DOMContentLoaded', () => {
    $('#info-search-form').addEventListener('submit', e => {
      e.preventDefault();
      renderCats();
      load(true);
    });
    $('#info-danhMuc').addEventListener('change', () => { renderCats(); load(false); });
    $('#info-reset-btn').addEventListener('click', () => {
      $('#info-keyword').value = '';
      $('#info-danhMuc').value = '';
      renderCats();
      load(false);
    });
    $('#info-cat-tabs').addEventListener('click', e => {
      const b = e.target.closest('button'); if (!b) return;
      $('#info-danhMuc').value = b.dataset.cat;
      renderCats();
      load(false);
    });

    // 6 thẻ Danh mục tra cứu
    const handleCardActivate = card => {
      if (!card) return;
      selectCategory(card.dataset.cat || '', card.dataset.map === 'true');
    };
    $('#info-featured-cats').addEventListener('click', e => {
      handleCardActivate(e.target.closest('.info-cat-card'));
    });
    $('#info-featured-cats').addEventListener('keydown', e => {
      if (e.key === 'Enter' || e.key === ' ') {
        const card = e.target.closest('.info-cat-card');
        if (card) { e.preventDefault(); handleCardActivate(card); }
      }
    });

    $('#info-all-works-btn').addEventListener('click', () => {
      $('#info-keyword').value = '';
      $('#info-danhMuc').value = '';
      renderCats();
      load(true);
    });

    // Nút mở modal bản đồ chỉ dẫn
    $('#info-open-map-btn').addEventListener('click', () => openModal('info-map-modal'));
    $('#info-d-map-btn').addEventListener('click', () => {
      closeModal('info-detail-modal');
      openModal('info-map-modal');
    });

    // Chọn công trình trên lộ trình bản đồ -> lọc & mở chi tiết
    $('#info-route-steps').addEventListener('click', async e => {
      const btn = e.target.closest('.route-step');
      if (!btn) return;
      const kw = btn.dataset.search || '';
      closeModal('info-map-modal');
      $('#info-danhMuc').value = '';
      $('#info-keyword').value = kw;
      renderCats();
      const list = await load(true);
      if (list.length === 1) showDetail(list[0].maThongTin);
    });
  });

  Router.register('thong-tin', {
    async enter(params) {
      const catParam = params.get('cat') || '';
      if (catParam) {
        $('#info-keyword').value = '';
        await load(false);
        $('#info-danhMuc').value = catParam;
        renderCats();
        await load(true);
      } else {
        await load(false);
      }
      const qid = params.get('id');
      if (qid) showDetail(qid);
    }
  });
})();

/* =========================================================
   4. BÀI GIẢNG, VIDEO & AUDIO KINH PHẬT (#bai-giang)
      + Mini-player nổi giữ âm thanh xuyên trang
   ========================================================= */
(() => {
  let items = [], curType = '', current = null;
  const types = new Set(), loggedView = new Set();

  const isAudio = p => /\.(mp3|m4a|wav|ogg|aac)(\?|$)/i.test(p || '');
  const isVideo = p => /\.(mp4|webm|mov)(\?|$)/i.test(p || '') || /youtube\.com|youtu\.be/i.test(p || '');
  const isPdf = p => /\.pdf(\?|$)/i.test(p || '');
  const kindIcon = x => /video/i.test(x.loaiNoiDung) ? '🎬' : /kinh/i.test(x.loaiNoiDung) ? '📖' : '🎧';

  function getAudio() { return $('#lec-audio'); }

  function syncMiniPlayer() {
    const audio = getAudio();
    const mp = $('#mini-player');
    if (!mp) return;
    const active = Boolean(current && audio?.src && Router.current !== 'bai-giang');
    mp.classList.toggle('hidden', !active);
    if (active) {
      $('#mp-title').textContent = current.tieuDe;
      $('#mp-play').textContent = audio.paused ? '▶' : '❚❚';
      $('#mp-sub').textContent = `${fmtDuration(audio.currentTime)} / ${fmtDuration(audio.duration)}`;
    }
  }
  window.syncMiniPlayer = syncMiniPlayer;

  async function load() {
    $('#lec-list').innerHTML = loadingHtml();
    $('#lec-msg').innerHTML = '';
    try {
      const data = await api('/api/baigiang-video', {
        auth: false,
        query: { keyword: $('#lec-keyword').value.trim(), loaiNoiDung: curType }
      });
      items = Array.isArray(data) ? data : (data?.data || []);
      if (!curType && !$('#lec-keyword').value.trim()) {
        types.clear();
        items.forEach(x => { if (x.loaiNoiDung) types.add(x.loaiNoiDung); });
        renderTypes();
      }
      $('#lec-total-badge').textContent = `${items.length} nội dung`;
      render();
    } catch (e) {
      $('#lec-list').innerHTML = '';
      $('#lec-msg').innerHTML = `<div class="alert alert-error">${esc(e.message)}</div>`;
    }
  }

  function renderTypes() {
    $('#lec-type-tabs').innerHTML = `<button type="button" class="${!curType ? 'active' : ''}" data-type="">Tất cả</button>` +
      [...types].map(t => `<button type="button" class="${t === curType ? 'active' : ''}" data-type="${esc(t)}">${esc(t)}</button>`).join('');
  }

  function render() {
    if (!items.length) {
      $('#lec-list').innerHTML = `<div class="card" style="grid-column:1/-1">${emptyHtml('Không tìm thấy bài giảng/video phù hợp.')}</div>`;
      return;
    }
    $('#lec-list').innerHTML = items.map(x => `
      <article class="card lecture-card ${current?.maNoiDung === x.maNoiDung ? 'playing' : ''}">
        ${x.hinhAnh ? `<img src="${esc(fileUrl(x.hinhAnh))}" style="aspect-ratio:16/9;object-fit:cover;border-radius:var(--radius-sm);margin-bottom:6px" onerror="this.remove()">` : ''}
        <div class="top"><span>${kindIcon(x)} ${esc(x.loaiNoiDung)}</span><span>${fmtNum(x.luotXem)} lượt nghe</span></div>
        <h3>${esc(x.tieuDe)}</h3>
        <p class="muted" style="font-size:.86rem;margin:0">Giảng sư: ${esc(x.tenGiangSu || 'Đang cập nhật')}</p>
        <div class="foot">
          <span>⏱ ${x.thoiLuong != null ? x.thoiLuong + ' phút' : '—'}</span>
          <span style="display:flex;gap:6px">
            <button type="button" class="btn btn-outline btn-sm" onclick="openLectureDetail(${x.maNoiDung}, false)">Chi tiết</button>
            <button type="button" class="btn btn-primary btn-sm" onclick="openLectureDetail(${x.maNoiDung}, true)">▶ Nghe ngay</button>
          </span>
        </div>
      </article>`).join('');
  }

  async function openDetail(id, autoplay) {
    try {
      const d = await api('/api/baigiang-video/' + id, { auth: false });
      const it = items.find(i => i.maNoiDung === id); if (it) it.luotXem = d.luotXem;
      const src = fileUrl(d.duongDanTep);

      if (autoplay && isAudio(d.duongDanTep)) {
        playAudio(d, src);
        render();
        return;
      }

      $('#lec-d-title').textContent = d.tieuDe;
      let media = '';
      if (isVideo(d.duongDanTep)) {
        const yt = d.duongDanTep.match(/(?:v=|youtu\.be\/|embed\/)([\w-]{11})/);
        media = yt
          ? `<iframe style="width:100%;aspect-ratio:16/9;border:0;border-radius:var(--radius)" src="https://www.youtube.com/embed/${yt[1]}" allowfullscreen></iframe>`
          : `<video id="lec-video-el" controls style="width:100%;border-radius:var(--radius);background:#000" src="${esc(src)}"></video>`;
      } else if (isAudio(d.duongDanTep)) {
        media = `<button type="button" class="btn btn-primary" id="lec-modal-play-audio">▶ Phát audio trên trình phát</button>`;
      } else if (isPdf(d.duongDanTep)) {
        media = `<a class="btn btn-primary" target="_blank" href="${esc(src)}">📄 Mở tệp kinh (PDF)</a>`;
      }

      $('#lec-d-body').innerHTML = `
        <div style="display:flex;gap:8px;flex-wrap:wrap;margin-bottom:14px">
          <span class="badge badge-gold">${esc(d.loaiNoiDung)}</span>
          <span class="badge badge-soft">Giảng sư: ${esc(d.tenGiangSu || '—')}</span>
          <span class="badge badge-soft">⏱ ${d.thoiLuong ?? '—'} phút</span>
          <span class="badge badge-soft">👁 ${fmtNum(d.luotXem)} lượt</span>
        </div>
        ${media ? `<div style="margin-bottom:16px">${media}</div>` : ''}
        ${d.noiDungVanBan ? `<h4>Nội dung văn bản</h4><div class="scripture">${esc(d.noiDungVanBan)}</div>` : (!media ? emptyHtml('Nội dung này chưa có tệp phát hay văn bản đi kèm.') : '')}`;

      const modalAudioBtn = $('#lec-modal-play-audio');
      if (modalAudioBtn) {
        modalAudioBtn.onclick = () => { closeModal('lec-detail-modal'); playAudio(d, src); render(); };
      }

      openModal('lec-detail-modal');
      const v = $('#lec-video-el');
      if (v) {
        v.addEventListener('play', () => logView(d.maNoiDung), { once: true });
        if (autoplay) v.play().catch(() => { });
      }
      if (d.noiDungVanBan || isPdf(d.duongDanTep)) logView(d.maNoiDung);
      render();
    } catch (e) {
      toast(e.status === 422 ? 'Không thể phát nội dung vào thời điểm này, vui lòng thử lại sau' : e.message, 'error', 5000);
    }
  }
  window.openLectureDetail = openDetail;

  window.onCloseLectureModal = () => {
    const v = $('#lec-video-el');
    if (v) v.pause();
    const iframe = $('#lec-d-body iframe');
    if (iframe) iframe.removeAttribute('src');
  };

  function resetPlayerUi(statusText = 'Chưa chọn bài · Hãy chọn một bài giảng bên dưới') {
    $('#np-play').textContent = '▶';
    $('#np-status').textContent = statusText;
    $('#np-title').textContent = 'Nam mô Bổn Sư Thích Ca Mâu Ni Phật';
    $('#np-sub').textContent = '—';
    $('#np-cur').textContent = '00:00';
    $('#np-dur').textContent = '00:00';
    $('#np-fill').style.width = '0%';
  }

  function stopAudio(statusText) {
    const audio = getAudio();
    current = null;
    if (audio) {
      audio.pause();
      audio.removeAttribute('src');
      audio.load();
    }
    resetPlayerUi(statusText);
    syncMiniPlayer();
    render();
  }
  window.stopLectureAudio = () => stopAudio();

  function playAudio(d, src) {
    const audio = getAudio();
    current = d;
    audio.src = src;
    $('#np-title').textContent = d.tieuDe;
    $('#np-sub').textContent = `Giảng sư: ${d.tenGiangSu || '—'} · ${d.loaiNoiDung}`;
    $('#np-status').textContent = 'Đang tải âm thanh…';
    audio.play().catch(err => {
      if (err?.name === 'NotAllowedError') {
        $('#np-status').textContent = 'Sẵn sàng phát · Nhấn nút ▶ để nghe';
        toast('Trình duyệt chặn tự phát, hãy nhấn nút ▶', 'info');
      }
    });
    syncMiniPlayer();
  }

  async function logView(maNoiDung) {
    if (!Auth.isLoggedIn() || loggedView.has(maNoiDung)) return;
    loggedView.add(maNoiDung);
    const now = new Date();
    const thoiGianXem = [now.getHours(), now.getMinutes(), now.getSeconds()].map(x => String(x).padStart(2, '0')).join(':');
    try { await api('/api/lich-su-xem', { method: 'POST', body: { maNoiDung, thoiGianXem } }); } catch (e) { console.warn(e.message); }
  }

  document.addEventListener('DOMContentLoaded', () => {
    const audio = getAudio();
    const togglePlay = () => {
      if (!audio.src) { toast('Hãy chọn một bài giảng để nghe.', 'info'); return; }
      audio.paused ? audio.play().catch(() => { }) : audio.pause();
    };
    $('#np-play').onclick = togglePlay;
    $('#mp-play').onclick = togglePlay;
    $('#mp-info').onclick = () => Router.go('bai-giang');
    $('#mp-close').onclick = () => stopAudio();

    audio.addEventListener('play', () => {
      $('#np-play').textContent = '❚❚';
      if (current) {
        $('#np-status').textContent = 'Đang phát · ' + fmtNum(current.luotXem) + ' lượt nghe';
        logView(current.maNoiDung);
      }
      syncMiniPlayer();
    });
    audio.addEventListener('pause', () => {
      $('#np-play').textContent = '▶';
      if (current && audio.src) {
        $('#np-status').textContent = 'Tạm dừng · ' + fmtNum(current.luotXem) + ' lượt nghe';
      }
      syncMiniPlayer();
    });
    audio.addEventListener('loadedmetadata', () => {
      $('#np-dur').textContent = fmtDuration(audio.duration);
      syncMiniPlayer();
    });
    audio.addEventListener('timeupdate', () => {
      $('#np-cur').textContent = fmtDuration(audio.currentTime);
      $('#np-fill').style.width = (audio.duration ? audio.currentTime / audio.duration * 100 : 0) + '%';
      if (!$('#mini-player').classList.contains('hidden')) {
        $('#mp-sub').textContent = `${fmtDuration(audio.currentTime)} / ${fmtDuration(audio.duration)}`;
      }
    });
    audio.addEventListener('error', () => {
      if (!audio.getAttribute('src')) return;
      const failedTitle = current?.tieuDe || '';
      stopAudio(failedTitle ? `Không thể phát: ${failedTitle}` : 'Không thể phát nội dung vào thời điểm này');
      toast('Không thể phát nội dung vào thời điểm này, vui lòng thử lại sau', 'error');
    });
    $('#np-bar').onclick = e => {
      if (!audio.duration) return;
      const r = e.currentTarget.getBoundingClientRect();
      audio.currentTime = (e.clientX - r.left) / r.width * audio.duration;
    };

    $('#lec-type-tabs').addEventListener('click', e => {
      const b = e.target.closest('button'); if (!b) return;
      curType = b.dataset.type; renderTypes(); load();
    });
    $('#lec-search-form').addEventListener('submit', e => { e.preventDefault(); load(); });
    $('#lec-reset-btn').addEventListener('click', () => {
      $('#lec-keyword').value = '';
      curType = '';
      renderTypes();
      load();
    });
  });

  Router.register('bai-giang', {
    enter() {
      syncMiniPlayer();
      load();
    }
  });
})();

/* =========================================================
   5. CÔNG ĐỨC & BẢNG VÀNG (#cong-duc)
   ========================================================= */
(() => {
  const RANKS = [
    { name: 'Sơ Tâm', char: '初', min: 0, max: 49, range: '0 – 49 điểm', desc: 'Khởi đầu hành trình chiêm bái, gieo duyên lành cùng cửa Phật.' },
    { name: 'Phát Tâm', char: '發', min: 50, max: 199, range: '50 – 199 điểm', desc: 'Khởi phát thiện niệm, duy trì thời khóa dâng hương và tu tập đều đặn.' },
    { name: 'Thiện Tâm', char: '善', min: 200, max: 499, range: '200 – 499 điểm', desc: 'Tâm thiện vững bền, chuyên cần hành trì gõ mõ, lần tràng hạt mỗi ngày.' },
    { name: 'Đại Thiện Tâm', char: '大', min: 500, max: Infinity, range: 'Từ 500 điểm trở lên', desc: 'Công đức viên mãn, tâm đại bi rộng mở, tấm gương tinh tấn nơi đạo tràng.' }
  ];
  const KNOWN_ACTIVITY_HINTS = ['dâng hương', 'gõ mõ', 'tràng hạt', 'rút quẻ'];
  let initialLoaded = false;

  function activityIcon(label) {
    const s = (label || '').toLowerCase();
    if (s.includes('hương')) return '🕯';
    if (s.includes('mõ')) return '🥁';
    if (s.includes('hạt')) return '📿';
    if (s.includes('quẻ')) return '🎋';
    return '🪷';
  }

  function renderRanks(activeName = '') {
    $('#cd-ranks-grid').innerHTML = RANKS.map((r, idx) => {
      const isCurrent = activeName && r.name.toLowerCase() === activeName.toLowerCase();
      return `
        <div class="card" style="${isCurrent ? 'border-color:var(--primary);box-shadow:0 0 0 2px rgba(74,21,18,.15);background:linear-gradient(#fffdf9,#fbf2e2)' : ''}">
          <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:12px">
            <span style="width:40px;height:40px;border-radius:50%;display:grid;place-items:center;font-family:var(--font-display);font-weight:700;font-size:1.1rem;background:${isCurrent ? 'var(--primary)' : 'linear-gradient(135deg,var(--accent),var(--primary-container))'};color:#fff">${r.char}</span>
            ${isCurrent ? '<span class="badge badge-gold">★ Cấp bậc hiện tại</span>' : `<span class="badge badge-soft">Bậc 0${idx + 1}</span>`}
          </div>
          <h3 style="margin-bottom:4px">${esc(r.name)}</h3>
          <div class="mono" style="font-size:.84rem;font-weight:700;color:var(--secondary);margin-bottom:8px">${esc(r.range)}</div>
          <p class="muted" style="font-size:.84rem;margin:0">${esc(r.desc)}</p>
        </div>`;
    }).join('');
  }

  function updateRankProgress(points, rankName) {
    const idx = RANKS.findIndex(r => r.name.toLowerCase() === (rankName || '').toLowerCase());
    const cur = idx >= 0 ? RANKS[idx] : RANKS[0];
    const next = idx >= 0 && idx < RANKS.length - 1 ? RANKS[idx + 1] : null;
    if (!next) {
      $('#cd-rank-bar').style.width = '100%';
      $('#cd-stat-rank-hint').textContent = 'Bạn đã đạt cấp bậc công đức cao nhất!';
      return;
    }
    const span = next.min - cur.min;
    const pct = Math.max(0, Math.min(100, Math.round(((points - cur.min) / span) * 100)));
    const remain = Math.max(0, next.min - points);
    $('#cd-rank-bar').style.width = pct + '%';
    $('#cd-stat-rank-hint').textContent = `Còn ${fmtNum(remain)} điểm để đạt ${next.name}`;
  }

  function showGuest(expiredMsg) {
    $('#cd-member-box').classList.add('hidden');
    $('#cd-guest-box').classList.remove('hidden');
    if (expiredMsg) {
      $('#cd-guest-msg').innerHTML = `<span style="color:var(--error);font-weight:600">${esc(expiredMsg)}</span>`;
    } else {
      $('#cd-guest-msg').textContent = 'Hãy đăng nhập tài khoản Phật tử để theo dõi tổng điểm công đức, cấp bậc hành trì và toàn bộ lịch sử tích điểm từ các hoạt động dâng hương, gõ mõ, đếm tràng hạt, rút quẻ.';
    }
    renderRanks('');
    renderLayout();
  }

  function appendDynamicActivities(list) {
    const sel = $('#cd-user-loaiHoatDong');
    const existing = new Set([...sel.options].map(o => o.value.toLowerCase()));
    list.forEach(item => {
      const name = (item.loaiHoatDong || '').trim();
      if (!name) return;
      const lower = name.toLowerCase();
      if (KNOWN_ACTIVITY_HINTS.some(k => lower.includes(k))) return;
      if (existing.has(lower)) return;
      existing.add(lower);
      const opt = document.createElement('option');
      opt.value = name;
      opt.textContent = '🪷 ' + name;
      sel.appendChild(opt);
    });
  }

  async function loadSummary() {
    $('#cd-info-msg').innerHTML = '';
    try {
      const res = await api('/api/cong-duc/thong-tin');
      const info = res?.data ?? res;
      const points = Number(info?.tongDiemCongDuc ?? 0);
      const rank = info?.capBacCongDuc || 'Sơ Tâm';

      updateMerit(points);
      $('#cd-stat-points').textContent = fmtNum(points);
      const userName = (Auth.user?.hoTen || '').trim();
      $('#cd-stat-points-hint').textContent = userName
        ? (/^phật tử(?:\s|$)/i.test(userName) ? userName : `Phật tử ${userName}`)
        : 'Tổng điểm công đức hiện có';
      $('#cd-stat-rank').textContent = rank;
      updateRankProgress(points, rank);
      renderRanks(rank);

      if (res?.message) {
        $('#cd-info-msg').innerHTML = `<div class="alert alert-info">🪷 ${esc(res.message)}</div>`;
      }
      return true;
    } catch (e) {
      if (e.status === 401) { showGuest(e.message); return false; }
      $('#cd-info-msg').innerHTML = `<div class="alert alert-error">${esc(e.message)}</div>`;
      return false;
    }
  }

  async function loadHistory(isInitial = false) {
    const tuNgay = $('#cd-user-tuNgay').value;
    const denNgay = $('#cd-user-denNgay').value;
    const loaiHoatDong = $('#cd-user-loaiHoatDong').value;
    const isFiltered = Boolean(tuNgay || denNgay || loaiHoatDong);

    $('#cd-history-error').innerHTML = '';
    $('#cd-history-list').innerHTML = loadingHtml();

    try {
      const res = await api('/api/cong-duc/lich-su', { query: { tuNgay, denNgay, loaiHoatDong } });
      const list = Array.isArray(res) ? res : (res?.data || []);
      const msg = res?.message || '';

      $('#cd-history-badge').textContent = `${fmtNum(list.length)} lượt`;

      if (isInitial || (!initialLoaded && !isFiltered)) {
        initialLoaded = true;
        $('#cd-stat-count').textContent = fmtNum(list.length);
        $('#cd-stat-count-hint').textContent = list.length
          ? `Gần nhất: ${fmtDate(list[0].thoiGianTichDiem)}`
          : 'Chưa có lượt tích điểm nào';
        appendDynamicActivities(list);
      }

      if (!list.length) {
        const fallbackMsg = isFiltered
          ? 'Không tìm thấy lịch sử công đức phù hợp với điều kiện lọc.'
          : 'Bạn chưa có lịch sử tích điểm công đức nào.';
        const cta = !isFiltered
          ? `<div style="margin-top:14px"><a class="btn btn-primary btn-sm" href="#tu-tap">Bắt đầu tu tập tích công đức →</a></div>`
          : `<div style="margin-top:14px"><button class="btn btn-outline btn-sm" type="button" onclick="resetUserCongDucFilters()">Xóa bộ lọc</button></div>`;
        $('#cd-history-list').innerHTML = `<div class="empty"><div class="emo">🪷</div>${esc(msg || fallbackMsg)}${cta}</div>`;
        return;
      }

      const sumFiltered = list.reduce((acc, x) => acc + Number(x.diemCongDuc || 0), 0);
      $('#cd-history-list').innerHTML = `
        <div class="table-wrap">
          <table class="table">
            <thead>
              <tr>
                <th style="width:76px">Mã</th>
                <th style="width:130px">Ngày tích điểm</th>
                <th style="width:200px">Loại hoạt động</th>
                <th style="width:130px">Điểm công đức</th>
                <th>Ghi chú</th>
              </tr>
            </thead>
            <tbody>
              ${list.map(x => `
                <tr>
                  <td class="mono muted">#${esc(x.maLichSu)}</td>
                  <td>${fmtDate(x.thoiGianTichDiem)}</td>
                  <td><span class="badge badge-gold">${activityIcon(x.loaiHoatDong)} ${esc(x.loaiHoatDong)}</span></td>
                  <td class="mono" style="color:var(--success);font-weight:700">+${fmtNum(x.diemCongDuc)} điểm</td>
                  <td>${esc(x.ghiChu || '—')}</td>
                </tr>`).join('')}
            </tbody>
          </table>
        </div>
        ${isFiltered ? `<div class="muted" style="font-size:.82rem;margin-top:10px;text-align:right">Tổng điểm trong kết quả lọc: <b class="mono" style="color:var(--primary)">+${fmtNum(sumFiltered)} điểm</b></div>` : ''}`;
    } catch (e) {
      $('#cd-history-list').innerHTML = '';
      if (e.status === 401) { showGuest(e.message); return; }
      const label = e.status === 400 ? '⚠️ Điều kiện ngày lọc không hợp lệ: ' : '';
      $('#cd-history-error').innerHTML = `<div class="alert alert-error">${esc(label + e.message)}</div>`;
      toast(e.message, 'error');
    }
  }

  function resetFilters() {
    $('#cd-user-tuNgay').value = '';
    $('#cd-user-denNgay').value = '';
    $('#cd-user-loaiHoatDong').value = '';
    loadHistory(false);
  }
  window.resetUserCongDucFilters = resetFilters;

  document.addEventListener('DOMContentLoaded', () => {
    $('#cd-user-filter-form').addEventListener('submit', e => { e.preventDefault(); loadHistory(false); });
    $('#cd-user-reset-btn').addEventListener('click', resetFilters);
  });

  Router.register('cong-duc', {
    async enter() {
      initialLoaded = false;
      renderRanks('');
      if (!Auth.isLoggedIn()) { showGuest(); return; }
      $('#cd-guest-box').classList.add('hidden');
      $('#cd-member-box').classList.remove('hidden');
      const ok = await loadSummary();
      if (ok) await loadHistory(true);
    }
  });
})();

/* =========================================================
   6. ĐĂNG NHẬP, ĐĂNG KÝ & CẤU HÌNH API (#dang-nhap)
   ========================================================= */
(() => {
  let redirectTarget = 'home';

  function safeRedirectHash(raw) {
    if (!raw) return 'home';
    const val = raw.trim().replace(/^#\/?/, '').replace(/\.html$/i, '');
    const viewName = val.split('?')[0];
    if (!VALID_VIEWS.includes(viewName) || viewName === 'dang-nhap') return 'home';
    return val;
  }

  function showAlert(msg, type = 'error') {
    if (!msg) { $('#auth-alert').innerHTML = ''; return; }
    if (type === 'success') {
      $('#auth-alert').innerHTML = `<div class="alert" style="background:#dcefe1;color:var(--success);border:1px solid #b8dfc3">✓ ${esc(msg)}</div>`;
    } else {
      $('#auth-alert').innerHTML = `<div class="alert alert-error">${esc(msg)}</div>`;
    }
  }

  function setMode(mode, keepAlert = false) {
    const isLogin = mode !== 'register';
    $$('#auth-toggle button').forEach(b => {
      const active = (b.dataset.mode === 'login') === isLogin;
      b.classList.toggle('active', active);
      b.setAttribute('aria-selected', active ? 'true' : 'false');
    });
    $('#login-form').classList.toggle('hidden', !isLogin);
    $('#register-form').classList.toggle('hidden', isLogin);
    $('#auth-sub').textContent = isLogin
      ? 'Đăng nhập để lưu hành trình tu tập, dâng hương và tích lũy công đức.'
      : 'Tạo tài khoản Phật tử mới để tham gia không gian tu tập trực tuyến Tam Chúc.';
    if (!keepAlert) showAlert('');
  }

  function refreshAlreadyLogged() {
    const box = $('#already-logged');
    if (Auth.isLoggedIn() && Auth.user) {
      box.classList.remove('hidden');
      box.innerHTML = `Bạn đang đăng nhập với tài khoản <b>${esc(Auth.user.hoTen)}</b> (${esc(Auth.user.vaiTro)}).
        <div style="margin-top:8px;display:flex;gap:8px;flex-wrap:wrap">
          <a class="btn btn-primary btn-sm" href="#${esc(redirectTarget)}">Tiếp tục</a>
          <button type="button" class="btn btn-outline btn-sm" id="auth-quick-logout">Đăng xuất</button>
        </div>`;
      $('#auth-quick-logout').onclick = () => {
        Auth.logout();
        if (typeof window.stopLectureAudio === 'function') window.stopLectureAudio();
        renderLayout();
        refreshAlreadyLogged();
        toast('Đã đăng xuất tài khoản.', 'info');
      };
    } else {
      box.classList.add('hidden');
      box.innerHTML = '';
    }
  }

  document.addEventListener('DOMContentLoaded', () => {
    $('#auth-toggle').addEventListener('click', e => {
      const b = e.target.closest('button'); if (!b) return;
      setMode(b.dataset.mode);
    });

    $('#toggle-login-pass').addEventListener('click', () => {
      const inp = $('#login-pass');
      inp.type = inp.type === 'password' ? 'text' : 'password';
    });

    // Đăng nhập
    $('#login-form').addEventListener('submit', async e => {
      e.preventDefault();
      showAlert('');
      const email = $('#login-email').value.trim();
      const matKhau = $('#login-pass').value;
      if (!email || !matKhau) {
        showAlert('Vui lòng nhập đầy đủ email và mật khẩu.');
        return;
      }
      const btn = $('#login-btn');
      btn.disabled = true;
      btn.textContent = 'Đang đăng nhập…';
      try {
        const res = await api('/api/auth/login', {
          method: 'POST', auth: false, body: { email, matKhau }
        });
        if (!res?.data?.accessToken) throw new Error('Phản hồi đăng nhập không hợp lệ từ máy chủ.');
        Auth.save(res.data);
        renderLayout();
        toast(res.message || 'Đăng nhập thành công.', 'success');
        $('#login-pass').value = '';
        location.hash = '#' + redirectTarget;
      } catch (err) {
        showAlert(err.message);
      } finally {
        btn.disabled = false;
        btn.textContent = 'Đăng nhập';
      }
    });

    // Đăng ký
    $('#register-form').addEventListener('submit', async e => {
      e.preventDefault();
      showAlert('');
      const hoTen = $('#reg-name').value.trim();
      const email = $('#reg-email').value.trim();
      const soDienThoai = $('#reg-phone').value.trim();
      const matKhau = $('#reg-pass').value;
      const matKhau2 = $('#reg-pass2').value;

      if (!hoTen || !email || !matKhau) {
        showAlert('Vui lòng nhập đầy đủ họ tên, email và mật khẩu.');
        return;
      }
      if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) {
        showAlert('Email không đúng định dạng.');
        return;
      }
      if (matKhau.length < 6 || matKhau.length > 100) {
        showAlert('Mật khẩu phải có từ 6 đến 100 ký tự.');
        return;
      }
      if (matKhau !== matKhau2) {
        showAlert('Mật khẩu xác nhận không khớp.');
        return;
      }
      if (soDienThoai && !/^\+?[0-9]{8,14}$/.test(soDienThoai)) {
        showAlert('Số điện thoại không hợp lệ (8–14 chữ số, có thể bắt đầu bằng +).');
        return;
      }

      const btn = $('#reg-btn');
      btn.disabled = true;
      btn.textContent = 'Đang đăng ký…';
      try {
        const res = await api('/api/auth/register', {
          method: 'POST', auth: false,
          body: { hoTen, email, matKhau, soDienThoai: soDienThoai || null }
        });
        toast(res?.message || 'Đăng ký tài khoản thành công.', 'success');
        $('#register-form').reset();
        setMode('login', true);
        $('#login-email').value = email;
        $('#login-pass').value = '';
        showAlert('Đăng ký tài khoản thành công! Hãy đăng nhập với email vừa tạo.', 'success');
        $('#login-pass').focus();
      } catch (err) {
        showAlert(err.message);
      } finally {
        btn.disabled = false;
        btn.textContent = 'Đăng ký Phật tử';
      }
    });

    // Cấu hình API_BASE
    $('#cur-api-base').textContent = getApiBase();
    $('#open-api-cfg').addEventListener('click', () => {
      $('#api-input').value = getApiBase();
      $('#api-err').innerHTML = '';
      openModal('api-modal');
    });
    $('#api-reset').addEventListener('click', () => {
      localStorage.removeItem('tc_api_base');
      API_BASE = getApiBase();
      $('#cur-api-base').textContent = API_BASE;
      closeModal('api-modal');
      toast('Đã khôi phục địa chỉ API mặc định: ' + API_BASE, 'success');
    });
    $('#api-form').addEventListener('submit', e => {
      e.preventDefault();
      const val = $('#api-input').value.trim().replace(/\/+$/, '');
      if (!/^https?:\/\/[^/\s]+/i.test(val)) {
        $('#api-err').innerHTML = '<div class="alert alert-error" style="margin:0">Địa chỉ API phải bắt đầu bằng http:// hoặc https://</div>';
        return;
      }
      localStorage.setItem('tc_api_base', val);
      API_BASE = val;
      $('#cur-api-base').textContent = val;
      closeModal('api-modal');
      toast('Đã lưu địa chỉ API: ' + val, 'success');
    });
  });

  Router.register('dang-nhap', {
    enter(params) {
      redirectTarget = safeRedirectHash(params.get('redirect'));
      $('#cur-api-base').textContent = getApiBase();
      const mode = (params.get('mode') === 'register' || params.get('tab') === 'register') ? 'register' : 'login';
      setMode(mode);
      refreshAlreadyLogged();
    }
  });
})();

/* =========================================================
   KHỞI CHẠY ROUTER SAU KHI TẤT CẢ MODULE ĐÃ GẮN SỰ KIỆN
   ========================================================= */
document.addEventListener('DOMContentLoaded', () => {
  queueMicrotask(async () => {
    if (Auth.isLoggedIn()) {
      try {
        const me = await api('/api/auth/me');
        if (me?.maNguoiDung) { Auth.updateUser(me); renderLayout(); }
      } catch { }
    }
    Router.render(location.hash || '#home');
  });
});
