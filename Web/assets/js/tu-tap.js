/* =========================================================
   3. KHÔNG GIAN TU TẬP: Gõ mõ, Đếm tràng hạt, Dâng hương, Rút quẻ
   APIs:
     GET  /api/tu-tap/dang-thuc-hanh?loaiHinh=        (số người đang thực hành)
     POST /api/tu-tap/dang-thuc-hanh                  (THAM_GIA | CHUYEN_LOAI_HINH | ROI_PHIEN)
     GET  /api/lich-su-tu-tap/thong-ke?loaiHinh=      (thống kê + lịch sử gần đây)
     POST /api/lich-su-tu-tap                         (lưu phiên + xét cộng điểm)
     POST /api/dang-huong                             (dâng hương)
     POST /api/que/rut-que   |  GET /api/que/lich-su  (rút quẻ)
   ========================================================= */
(() => {
  const LOAI = { mo: 'Gõ mõ', hat: 'Đếm tràng hạt' };
  const VALID_TABS = ['mo', 'hat', 'huong', 'kinh', 'que'];
  const BEADS = 27;
  const MAX_TAPS_PER_SEC = 15;

  const S = {
    tab: 'mo',
    count: 0,
    startAt: null,
    elapsed: 0,
    joinedLoai: null,
    tapTimes: [],
    autoTimer: null,
    tickTimer: null,
    liveTimer: null
  };

  /* ---------------- Âm thanh (Web Audio, không cần file) ---------------- */
  let audioCtx;
  function playKnock(type) {
    if (!$('#ttap-sound').checked) return;
    try {
      audioCtx = audioCtx || new (window.AudioContext || window.webkitAudioContext)();
      const t = audioCtx.currentTime;
      const osc = audioCtx.createOscillator();
      const gain = audioCtx.createGain();
      const filter = audioCtx.createBiquadFilter();
      filter.type = 'bandpass';
      if (type === 'mo') {
        osc.type = 'triangle';
        osc.frequency.setValueAtTime(520, t);
        osc.frequency.exponentialRampToValueAtTime(240, t + 0.12);
        filter.frequency.value = 600; filter.Q.value = 3;
        gain.gain.setValueAtTime(0.9, t);
        gain.gain.exponentialRampToValueAtTime(0.001, t + 0.28);
      } else {
        osc.type = 'sine';
        osc.frequency.setValueAtTime(1400, t);
        osc.frequency.exponentialRampToValueAtTime(900, t + 0.05);
        filter.frequency.value = 1500; filter.Q.value = 2;
        gain.gain.setValueAtTime(0.35, t);
        gain.gain.exponentialRampToValueAtTime(0.001, t + 0.09);
      }
      osc.connect(filter).connect(gain).connect(audioCtx.destination);
      osc.start(t); osc.stop(t + 0.3);
    } catch { }
  }

  /* ---------------- Số người đang thực hành ---------------- */
  function renderLive(d) {
    if (!d) return;
    $('#ttap-live-total').textContent = fmtNum(d.tongDangThucHanh);
    const loai = LOAI[S.tab];
    if (loai) $('#ttap-live-type').textContent = fmtNum(d.chiTiet?.[loai] ?? 0);
  }
  async function loadLive() {
    try { renderLive(await api('/api/tu-tap/dang-thuc-hanh', { auth: false })); } catch { }
  }

  async function presence(hanhDong, loaiHinh, loaiHinhCu, keepalive = false) {
    if (!Auth.isLoggedIn()) return;
    try {
      const d = await api('/api/tu-tap/dang-thuc-hanh', {
        method: 'POST', keepalive,
        body: { hanhDong, loaiHinh, loaiHinhCu }
      });
      renderLive(d?.soNguoiDangThucHanh || d);
    } catch (e) { if (!keepalive) console.warn(e.message); }
  }

  /* ---------------- Thống kê ---------------- */
  async function loadStats() {
    if (!Auth.isLoggedIn()) {
      $('#ttap-stats').innerHTML = `<div style="grid-column:1/-1">${emptyHtml('Đăng nhập để xem thống kê tu tập.', '🔒')}</div>`;
      $('#ttap-recent').innerHTML = emptyHtml('Chưa có dữ liệu.');
      $('#ttap-stat-short').textContent = '';
      return;
    }
    const loai = LOAI[S.tab];
    $('#ttap-stats').innerHTML = loadingHtml();
    try {
      const d = await api('/api/lich-su-tu-tap/thong-ke', { query: { loaiHinh: loai } });
      const unit = S.tab === 'mo' ? 'lần gõ' : 'hạt';
      $('#ttap-stats').innerHTML = `
        <div class="card-soft stat" style="padding:12px"><div class="label">Tổng số phiên</div><div class="value" style="font-size:1.5rem">${fmtNum(d.tongSoPhien)}</div></div>
        <div class="card-soft stat" style="padding:12px"><div class="label">Tổng ${unit}</div><div class="value" style="font-size:1.5rem">${fmtNum(d.tongSoLanGoHoacTrangHat)}</div></div>
        <div class="card-soft stat" style="padding:12px"><div class="label">Tổng thời lượng</div><div class="value" style="font-size:1.5rem">${fmtDuration(d.tongThoiLuongPhien)}</div></div>`;
      $('#ttap-stat-short').textContent = `${fmtNum(d.tongSoPhien)} phiên đã thực hành`;
      const recent = d.lichSuGanDay || [];
      $('#ttap-recent').innerHTML = recent.length ? `<table class="table"><thead><tr><th>Ngày</th><th>Loại hình</th><th>Số lần</th><th>Thời lượng</th></tr></thead><tbody>
        ${recent.map(r => `<tr><td>${fmtDate(r.thoiGianThucHien)}</td><td>${esc(r.loaiHinh)}</td><td class="mono">${fmtNum(r.soLanGoHoacTrangHat)}</td><td class="mono">${r.thoiLuongPhien != null ? fmtDuration(r.thoiLuongPhien) : '—'}</td></tr>`).join('')}
        </tbody></table>` : emptyHtml('Bạn chưa có phiên tu tập nào. Hãy bắt đầu ngay!');
    } catch (e) {
      $('#ttap-stats').innerHTML = `<div class="alert alert-error" style="grid-column:1/-1">${esc(e.message)}</div>`;
    }
  }

  /* ---------------- Thực hành ---------------- */
  function buildBeads() {
    const box = $('#beads');
    $$('span', box).forEach(s => s.remove());
    const R = 118, C = 130;
    for (let i = 0; i < BEADS; i++) {
      const a = (i / BEADS) * Math.PI * 2 - Math.PI / 2;
      const s = document.createElement('span');
      s.style.left = (C + R * Math.cos(a) - 11) + 'px';
      s.style.top = (C + R * Math.sin(a) - 11) + 'px';
      box.appendChild(s);
    }
  }

  function renderPractice() {
    const isMo = S.tab === 'mo';
    $('#mo-btn').classList.toggle('hidden', !isMo);
    $('#beads').classList.toggle('hidden', isMo);
    $('#practice-title').textContent = isMo ? 'Gõ mõ Tỉnh tâm' : 'Đếm tràng hạt Niệm Phật';
    $('#practice-desc').textContent = isMo
      ? 'Mỗi tiếng mõ là một niệm tỉnh thức. Hãy gõ chậm rãi, đều đặn và giữ hơi thở an nhiên.'
      : 'Mỗi hạt một câu “Nam mô A Di Đà Phật”. Lần đủ 108 hạt để trọn một chuỗi niệm.';
    $('#count-label').textContent = isMo ? 'Số lần gõ phiên này' : 'Số hạt đã lần phiên này';
    $('#tap-btn').innerHTML = isMo ? '🥁 Gõ mõ ngay' : '📿 Lần hạt';
    $('#action-word').textContent = isMo ? 'gõ' : 'lần hạt';
    $('#ttap-stage .bg')?.classList.toggle('hidden', !isMo);
    renderCount();
  }

  function renderCount() {
    $('#ttap-count').textContent = fmtNum(S.count);
    $('#bead-center').textContent = S.count;
    const target = +$('#ttap-target').value;
    const pct = Math.min(100, Math.round(S.count / target * 100));
    $('#target-label').textContent = fmtNum(target);
    $('#target-pct').textContent = pct + '%';
    $('#target-bar').style.width = pct + '%';
    const pos = S.count % BEADS;
    $$('#beads span').forEach((b, i) => {
      b.classList.toggle('done', i < pos || (S.count > 0 && pos === 0));
      b.classList.toggle('current', i === pos);
    });
    $('#ttap-timer').textContent = fmtDuration(currentElapsed());
  }

  function currentElapsed() {
    return S.elapsed + (S.startAt ? (Date.now() - S.startAt) / 1000 : 0);
  }

  function tap() {
    const now = Date.now();
    S.tapTimes = S.tapTimes.filter(t => now - t < 1000);
    if (S.tapTimes.length >= MAX_TAPS_PER_SEC) return;
    S.tapTimes.push(now);

    if (!S.startAt) {
      S.startAt = now;
      S.tickTimer = setInterval(() => $('#ttap-timer').textContent = fmtDuration(currentElapsed()), 500);
    }
    if (S.joinedLoai !== LOAI[S.tab]) {
      presence('THAM_GIA', LOAI[S.tab]);
      S.joinedLoai = LOAI[S.tab];
    }
    S.count++;
    playKnock(S.tab);
    renderCount();

    const target = +$('#ttap-target').value;
    if (S.count === target) toast(`🙏 Bạn đã đạt mục tiêu ${target} lần. Hãy lưu phiên để ghi nhận công đức!`, 'success');

    const stage = $('#ttap-stage');
    if (S.tab === 'mo') {
      const btn = $('#mo-btn');
      btn.classList.remove('hit'); void btn.offsetWidth; btn.classList.add('hit');
      const r = document.createElement('span'); r.className = 'ripple'; btn.appendChild(r);
      setTimeout(() => { r.remove(); btn.classList.remove('hit'); }, 600);
    }
    const p = document.createElement('span');
    p.className = 'plus-one'; p.textContent = '+1';
    const rect = stage.getBoundingClientRect();
    p.style.left = (rect.width / 2 + (Math.random() * 80 - 40)) + 'px';
    p.style.top = (rect.height / 2 - 120) + 'px';
    stage.appendChild(p);
    setTimeout(() => p.remove(), 800);
  }

  function resetSession(keepJoin = true) {
    S.count = 0; S.startAt = null; S.elapsed = 0;
    clearInterval(S.tickTimer); S.tickTimer = null;
    if (!keepJoin) S.joinedLoai = null;
    renderCount();
  }

  async function saveSession() {
    if (S.count <= 0) { toast('Bạn chưa thực hiện lượt nào trong phiên này.', 'error'); return false; }
    if (!Auth.isLoggedIn()) {
      toast('Vui lòng đăng nhập để lưu lịch sử tu tập và nhận điểm công đức.', 'error');
      setTimeout(() => Auth.requireLogin(), 1000);
      return false;
    }
    const btn = $('#ttap-save-btn'); btn.disabled = true;
    const body = { loaiHinh: LOAI[S.tab], soLanGoHoacTrangHat: S.count, thoiLuongPhien: Math.round(currentElapsed()) };
    try {
      const r = await api('/api/lich-su-tu-tap', { method: 'POST', body });
      toast(r.message || 'Đã lưu phiên tu tập.', r.duocCongDiem ? 'success' : 'info', 5500);
      if (r.duocCongDiem) updateMerit(r.tongDiemCongDucMoi);
      renderLive(r.soNguoiDangThucHanh);
      resetSession(false);
      loadStats();
      return true;
    } catch (e) {
      toast(e.message, 'error', 5500);
      return false;
    } finally { btn.disabled = false; }
  }

  async function handleUnsaved() {
    if (S.count > 0) {
      const save = await confirmDialog(`Bạn có ${S.count} lượt chưa lưu. Lưu tiến trình trước khi chuyển?`, 'Lưu');
      if (save) { const ok = await saveSession(); if (ok) return; }
    }
    if (S.joinedLoai) presence('ROI_PHIEN', S.joinedLoai);
    resetSession(false);
  }

  function toggleAuto() {
    clearInterval(S.autoTimer); S.autoTimer = null;
    if ($('#ttap-auto').checked) S.autoTimer = setInterval(tap, S.tab === 'mo' ? 1000 : 800);
  }

  /* ---------------- Tabs trong Tu tập ---------------- */
  async function switchTab(tab, updateUrl = true) {
    if (!VALID_TABS.includes(tab)) tab = 'mo';
    const prev = S.tab;
    const wasPractice = !!LOAI[prev];
    const toPractice = !!LOAI[tab];

    if (tab !== prev) {
      if (wasPractice && toPractice) {
        if (S.count > 0) {
          const save = await confirmDialog(`Bạn có ${S.count} lượt ${LOAI[prev]} chưa lưu. Lưu trước khi chuyển?`, 'Lưu');
          if (save) await saveSession();
        }
        if (S.joinedLoai) presence('CHUYEN_LOAI_HINH', LOAI[tab], S.joinedLoai);
        S.joinedLoai = S.joinedLoai ? LOAI[tab] : null;
        resetSession();
      } else if (wasPractice) {
        await handleUnsaved();
      }
    }

    $('#ttap-auto').checked = false; toggleAuto();
    S.tab = tab;
    $$('#ttap-tabs button').forEach(b => b.classList.toggle('active', b.dataset.tab === tab));
    $('#panel-practice').classList.toggle('hidden', !toPractice);
    $('#panel-huong').classList.toggle('hidden', tab !== 'huong');
    $('#panel-kinh').classList.toggle('hidden', tab !== 'kinh');
    $('#panel-que').classList.toggle('hidden', tab !== 'que');
    if (updateUrl && Router.current === 'tu-tap') Router.replaceParams({ tab });

    if (toPractice) { renderPractice(); loadStats(); loadLive(); }
    if (tab === 'que') loadQueHistory();
  }

  /* ---------------- Dâng hương ---------------- */
  const KHU_VUC = [
    ['🛕', 'Điện Tam Thế'], ['🪷', 'Điện Quán Âm'], ['☸️', 'Điện Pháp Chủ'],
    ['⛰️', 'Chùa Ngọc'], ['🏯', 'Tháp Chuông'], ['🌳', 'Vườn Cột Kinh']
  ];
  const LOAI_HUONG = [
    ['🟫', 'Hương trầm'], ['🌸', 'Hương sen'], ['🌿', 'Hương quế'],
    ['🪵', 'Hương bài'], ['🌼', 'Hương nhài'], ['✨', 'Hương nụ']
  ];
  let burnTimer;

  function renderOptions(boxId, items) {
    $(boxId).innerHTML = items.map(([e, n]) => `<div class="option" data-val="${esc(n)}"><span class="emo">${e}</span>${esc(n)}</div>`).join('');
    $(boxId).addEventListener('click', ev => {
      const o = ev.target.closest('.option'); if (!o) return;
      $$('.option', $(boxId)).forEach(x => x.classList.remove('active'));
      o.classList.add('active');
    });
  }
  const selected = boxId => $('.option.active', $(boxId))?.dataset.val || '';

  function meritReasonText(code) {
    const map = {
      DAT_GIOI_HAN_NGAY: 'Bạn đã đạt giới hạn lượt tích điểm công đức trong ngày.',
      QUY_TAC_NGUNG_HOAT_DONG: 'Quy tắc cộng điểm cho hoạt động này hiện đang tạm ngưng.',
      PHAT_HIEN_SPAM: 'Hệ thống phát hiện thao tác bất thường nên không cộng điểm cho lượt này.'
    };
    return map[code] || code || '';
  }

  async function dangHuong(e) {
    e.preventDefault();
    const khuVucTho = selected('#khuvuc-opts');
    const loaiHuong = selected('#huong-opts');
    const burn = +$('#burn-time').value;
    const loiKhanNguyen = $('#loi-khan').value.trim();
    if (!khuVucTho || !loaiHuong || !burn) { toast('Vui lòng chọn đủ thông tin', 'error'); return; }
    if (!Auth.requireLogin()) return;

    const btn = $('#huong-btn'); btn.disabled = true;
    try {
      const r = await api('/api/dang-huong', { method: 'POST', body: { khuVucTho, loaiHuong, loiKhanNguyen: loiKhanNguyen || null } });
      const d = r.data || {};
      toast(r.message || 'Dâng hương thành công', 'success');
      if (d.duocCongDiem) { updateMerit(d.tongDiemCongDucMoi); toast(`🪷 +${d.diemCongDucNhanDuoc} điểm công đức`, 'success'); }
      else if (d.lyDoKhongCongDiem) toast(meritReasonText(d.lyDoKhongCongDiem), 'info', 5000);
      startBurning(d.khuVucTho || khuVucTho, d.loaiHuong || loaiHuong, d.loiKhanNguyen || loiKhanNguyen, burn);
    } catch (err) {
      toast(err.message, 'error', 5000);
    } finally { btn.disabled = false; }
  }

  function startBurning(kv, lh, prayer, seconds) {
    clearInterval(burnTimer);
    const altar = $('#altar');
    altar.classList.remove('fading');
    $('#altar-idle').classList.add('hidden');
    $('#altar-active').classList.remove('hidden');
    $('#altar-info').textContent = `${kv} · ${lh} · ${new Date().toLocaleDateString('vi-VN')}`;
    $('#prayer-text').textContent = prayer || 'Nam mô Bổn Sư Thích Ca Mâu Ni Phật. Nguyện cầu quốc thái dân an, gia đạo bình an.';
    $('#sticks').innerHTML = [0, 1, 2].map(() => `<div class="stick" style="height:140px;transition-duration:${seconds}s"><span class="smoke"></span><span class="smoke"></span><span class="smoke"></span></div>`).join('');
    requestAnimationFrame(() => requestAnimationFrame(() => $$('#sticks .stick').forEach(s => s.style.height = '40px')));
    const end = Date.now() + seconds * 1000;
    const tick = () => {
      const left = Math.max(0, (end - Date.now()) / 1000);
      $('#burn-left').textContent = fmtDuration(left);
      if (left <= 0) {
        clearInterval(burnTimer);
        altar.classList.add('fading');
        setTimeout(() => {
          $('#altar-active').classList.add('hidden');
          $('#altar-idle').classList.remove('hidden');
          altar.classList.remove('fading');
        }, 2600);
      }
    };
    tick(); burnTimer = setInterval(tick, 1000);
  }

  /* ---------------- Rút quẻ ---------------- */
  const fmtMultiline = s => esc(String(s ?? '').replace(/\\n/g, '\n'));
  function queHtml(q, extra = '') {
    return `<div class="que-result">
      <span class="so">Quẻ số ${esc(q.soQue)}</span>
      <div style="display:flex;justify-content:space-between;align-items:center;gap:10px;margin-top:6px">
        <h3 style="margin:0;font-size:1.35rem">${esc(q.tenQue)}</h3>
        <span class="badge badge-gold">${esc(q.loaiQue)}</span>
      </div>
      <div class="que-poem">${fmtMultiline(q.noiDung)}</div>
      <h4 style="font-size:.95rem;margin-bottom:4px">Lời giải nghĩa</h4>
      <p style="white-space:pre-line;margin:0">${fmtMultiline(q.loiGiaiNghia)}</p>
      ${extra}
    </div>`;
  }

  async function rutQue() {
    if (!Auth.requireLogin()) return;
    const btn = $('#que-btn'); btn.disabled = true;
    const tube = $('#que-tube'); tube.classList.add('shaking');
    $('#que-result').innerHTML = '';
    const loiCauNguyen = $('#loi-cau').value.trim();
    try {
      const [r] = await Promise.all([
        api('/api/que/rut-que', { method: 'POST', body: { loiCauNguyen: loiCauNguyen || null } }),
        new Promise(res => setTimeout(res, 1600))
      ]);
      const q = r.data;
      const merit = q.duocCongDiem
        ? `<p class="badge badge-success" style="margin-top:14px">🪷 +${q.diemCongDucNhanDuoc} điểm công đức</p>`
        : (q.lyDoKhongCongDiem ? `<p class="muted" style="margin-top:14px;font-size:.85rem">${esc(meritReasonText(q.lyDoKhongCongDiem))}</p>` : '');
      $('#que-result').innerHTML = queHtml(q, merit);
      if (q.duocCongDiem) updateMerit(q.tongDiemCongDucMoi);
      loadQueHistory();
    } catch (e) {
      $('#que-result').innerHTML = `<div class="alert alert-error">${esc(e.message)}</div>`;
    } finally { btn.disabled = false; tube.classList.remove('shaking'); }
  }

  async function loadQueHistory() {
    const box = $('#que-history');
    if (!Auth.isLoggedIn()) { box.innerHTML = emptyHtml('Đăng nhập để xem lịch sử rút quẻ.', '🔒'); return; }
    box.innerHTML = loadingHtml();
    try {
      const r = await api('/api/que/lich-su');
      const list = r.data || [];
      $('#que-total').textContent = `${r.total ?? list.length} lượt`;
      box.innerHTML = list.length ? `<div class="table-wrap"><table class="table">
        <thead><tr><th>Ngày rút</th><th>Số quẻ</th><th>Tên quẻ</th><th>Loại</th><th>Lời cầu nguyện</th><th></th></tr></thead>
        <tbody>${list.map((q, i) => `<tr>
          <td>${fmtDate(q.thoiGianRut)}</td><td class="mono">${esc(q.soQue)}</td><td><b>${esc(q.tenQue)}</b></td>
          <td><span class="badge badge-gold">${esc(q.loaiQue)}</span></td>
          <td class="truncate">${esc(q.loiCauNguyen || '—')}</td>
          <td><button type="button" class="btn btn-outline btn-sm" data-i="${i}">Xem lại</button></td></tr>`).join('')}
        </tbody></table></div>` : emptyHtml('Bạn chưa rút quẻ lần nào.');
      $$('button[data-i]', box).forEach(b => b.onclick = () => {
        $('#que-result').innerHTML = queHtml(list[b.dataset.i]);
        $('#que-result').scrollIntoView({ behavior: 'smooth', block: 'center' });
      });
    } catch (e) { box.innerHTML = `<div class="alert alert-error">${esc(e.message)}</div>`; }
  }

  /* ---------------- Khởi tạo & đăng ký Router ---------------- */
  document.addEventListener('DOMContentLoaded', () => {
    buildBeads();
    renderOptions('#khuvuc-opts', KHU_VUC);
    renderOptions('#huong-opts', LOAI_HUONG);

    $('#mo-btn').addEventListener('click', tap);
    $('#bead-center').addEventListener('click', tap);
    $('#tap-btn').addEventListener('click', tap);
    $('#ttap-reset-btn').addEventListener('click', () => resetSession());
    $('#ttap-save-btn').addEventListener('click', saveSession);
    $('#ttap-target').addEventListener('change', renderCount);
    $('#ttap-auto').addEventListener('change', toggleAuto);
    $('#ttap-tabs').addEventListener('click', e => { const b = e.target.closest('button'); if (b) switchTab(b.dataset.tab); });
    $('#huong-form').addEventListener('submit', dangHuong);
    $('#que-btn').addEventListener('click', rutQue);

    document.addEventListener('keydown', e => {
      if (Router.current === 'tu-tap' && e.code === 'Space' && LOAI[S.tab] &&
          !['INPUT', 'TEXTAREA', 'SELECT', 'BUTTON'].includes(document.activeElement.tagName)) {
        e.preventDefault(); tap();
      }
    });

    window.addEventListener('beforeunload', e => {
      if (S.count > 0) { e.preventDefault(); e.returnValue = ''; }
    });
    window.addEventListener('pagehide', () => {
      if (S.joinedLoai) presence('ROI_PHIEN', S.joinedLoai, null, true);
    });
  });

  Router.register('tu-tap', {
    enter(params) {
      $('#ttap-login-hint').classList.toggle('hidden', Auth.isLoggedIn());
      const initTab = params.get('tab') || 'mo';
      switchTab(initTab, false);
      loadLive();
      clearInterval(S.liveTimer);
      S.liveTimer = setInterval(() => { if (Router.current === 'tu-tap') loadLive(); }, 10000);
    },
    async leave() {
      $('#ttap-auto').checked = false; toggleAuto();
      clearInterval(S.liveTimer); S.liveTimer = null;
      await handleUnsaved();
      return true;
    }
  });
})();
