/* =========================================================
   Tam Chúc Cổ Tự – Lớp gọi API & Router SPA dùng chung
   Đổi API_BASE cho khớp cổng chạy TChuc WebAPI (launchSettings: http://localhost:5250)
   Có thể ghi đè nhanh trong mục "Đổi địa chỉ API" ở trang Đăng nhập
   hoặc: localStorage.setItem('tc_api_base', 'http://localhost:5000')
   ========================================================= */
const DEFAULT_API_BASE = 'http://localhost:5250';
function getApiBase() {
  return (localStorage.getItem('tc_api_base') || DEFAULT_API_BASE).replace(/\/+$/, '');
}
let API_BASE = getApiBase();

const Auth = {
  get token() { return localStorage.getItem('tc_token'); },
  get user() {
    try { return JSON.parse(localStorage.getItem('tc_user') || 'null'); } catch { return null; }
  },
  save(data) {
    localStorage.setItem('tc_token', data.accessToken);
    localStorage.setItem('tc_user', JSON.stringify(data.user));
    localStorage.setItem('tc_expires', data.expiresAtUtc);
  },
  updateUser(patch) {
    const u = Auth.user; if (!u) return;
    localStorage.setItem('tc_user', JSON.stringify({ ...u, ...patch }));
  },
  logout() {
    ['tc_token', 'tc_user', 'tc_expires'].forEach(k => localStorage.removeItem(k));
  },
  isLoggedIn() {
    const exp = localStorage.getItem('tc_expires');
    if (!Auth.token) return false;
    if (exp && new Date(exp) < new Date()) { Auth.logout(); return false; }
    return true;
  },
  isAdmin() {
    const r = (Auth.user?.vaiTro || '').toLowerCase();
    return Auth.isLoggedIn() && (r === 'admin' || r === 'quantri');
  },
  requireLogin() {
    if (!Auth.isLoggedIn()) {
      const current = (location.hash || '#home').replace(/^#/, '');
      Router.go('dang-nhap', { redirect: current });
      return false;
    }
    return true;
  }
};

class ApiError extends Error {
  constructor(status, message, body) { super(message); this.status = status; this.body = body; }
}

/**
 * Gọi API. options: { method, body (object | FormData), query (object), auth (bool), keepalive }
 */
async function api(path, options = {}) {
  const { method = 'GET', body, query, auth = true, keepalive = false } = options;
  API_BASE = getApiBase();
  let url = API_BASE + path;
  if (query) {
    const qs = new URLSearchParams();
    Object.entries(query).forEach(([k, v]) => { if (v !== undefined && v !== null && v !== '') qs.append(k, v); });
    const s = qs.toString(); if (s) url += '?' + s;
  }
  const headers = {};
  if (auth && Auth.token) headers['Authorization'] = 'Bearer ' + Auth.token;
  let payload;
  if (body instanceof FormData) payload = body;
  else if (body !== undefined) { headers['Content-Type'] = 'application/json'; payload = JSON.stringify(body); }

  let res;
  try {
    res = await fetch(url, { method, headers, body: payload, keepalive });
  } catch (e) {
    throw new ApiError(0, 'Không kết nối được tới máy chủ API (' + API_BASE + '). Hãy kiểm tra WebAPI đã chạy và đã bật CORS.');
  }
  const text = await res.text();
  let data = null;
  try { data = text ? JSON.parse(text) : null; } catch { data = text; }

  if (!res.ok) {
    let msg = data?.message || data?.title || `Lỗi ${res.status}`;
    if (data?.errors && typeof data.errors === 'object') {
      msg = Object.values(data.errors).flat().join(' ');
    }
    if (data?.chiTiet) msg += ' – ' + data.chiTiet;
    if (res.status === 401 && auth && Auth.token) {
      Auth.logout();
      renderLayout();
      msg = data?.message || 'Phiên đăng nhập đã hết hạn, vui lòng đăng nhập lại.';
    }
    throw new ApiError(res.status, msg, data);
  }
  return data;
}

/* ---------- Tiện ích ---------- */
const $ = (s, root = document) => root.querySelector(s);
const $$ = (s, root = document) => [...root.querySelectorAll(s)];

function esc(s) {
  return String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
}
function fmtNum(n) { return Number(n || 0).toLocaleString('vi-VN'); }
function fmtDate(d) {
  if (!d) return '';
  const dt = new Date(d);
  return isNaN(dt) ? d : dt.toLocaleDateString('vi-VN');
}
function fmtDuration(sec) {
  sec = Number(sec || 0);
  const h = Math.floor(sec / 3600), m = Math.floor((sec % 3600) / 60), s = Math.floor(sec % 60);
  const pad = x => String(x).padStart(2, '0');
  return h ? `${h}:${pad(m)}:${pad(s)}` : `${pad(m)}:${pad(s)}`;
}
function fileUrl(path) {
  if (!path) return '';
  if (/^https?:\/\//i.test(path) || path.startsWith('data:')) return path;
  return getApiBase() + '/' + path.replace(/^\/+/, '');
}
function initials(name) {
  return (name || '?').trim().split(/\s+/).slice(-1)[0].charAt(0).toUpperCase();
}

function toast(msg, type = 'info', ms = 3800) {
  let wrap = $('.toast-wrap');
  if (!wrap) { wrap = document.createElement('div'); wrap.className = 'toast-wrap'; document.body.appendChild(wrap); }
  const t = document.createElement('div');
  t.className = 'toast ' + type;
  t.textContent = msg;
  wrap.appendChild(t);
  setTimeout(() => { t.style.opacity = '0'; t.style.transition = '.3s'; setTimeout(() => t.remove(), 300); }, ms);
}

function loadingHtml() { return '<div class="loading-block"><span class="loader"></span></div>'; }
function emptyHtml(msg, emo = '🪷') { return `<div class="empty"><div class="emo">${emo}</div>${esc(msg)}</div>`; }

/* ---------- Modal ---------- */
function openModal(id) { $('#' + id)?.classList.add('open'); }
function closeModal(id) {
  const m = $('#' + id);
  if (!m) return;
  m.classList.remove('open');
  if (id === 'lec-detail-modal' && typeof window.onCloseLectureModal === 'function') {
    window.onCloseLectureModal();
  }
}
document.addEventListener('click', e => {
  if (e.target.classList?.contains('modal-backdrop')) closeModal(e.target.id);
  const c = e.target.closest?.('[data-close]');
  if (c) {
    const m = c.closest('.modal-backdrop');
    if (m) closeModal(m.id);
  }
});
document.addEventListener('keydown', e => {
  if (e.key === 'Escape') $$('.modal-backdrop.open').forEach(m => closeModal(m.id));
});

function confirmDialog(message, okText = 'Xác nhận') {
  return new Promise(resolve => {
    let m = $('#confirm-modal');
    if (!m) {
      m = document.createElement('div');
      m.id = 'confirm-modal'; m.className = 'modal-backdrop';
      m.innerHTML = `<div class="modal" style="width:min(420px,100%)">
        <div class="modal-head"><h3>Xác nhận</h3><button class="close-btn" data-close>×</button></div>
        <div class="modal-body"><p id="confirm-msg" style="margin:0"></p></div>
        <div class="modal-foot"><button class="btn btn-outline" id="confirm-cancel">Hủy</button><button class="btn btn-danger" id="confirm-ok"></button></div></div>`;
      document.body.appendChild(m);
    }
    $('#confirm-msg', m).textContent = message;
    $('#confirm-ok', m).textContent = okText;
    const done = v => { m.classList.remove('open'); resolve(v); };
    $('#confirm-ok', m).onclick = () => done(true);
    $('#confirm-cancel', m).onclick = () => done(false);
    m.classList.add('open');
  });
}

/* ---------- SPA Hash Router ---------- */
const VALID_VIEWS = ['home', 'thong-tin', 'tu-tap', 'bai-giang', 'cong-duc', 'dang-nhap', 'admin'];
const VIEW_TITLES = {
  'home': 'Chùa Tam Chúc Trực Tuyến',
  'thong-tin': 'Thông tin chùa Tam Chúc',
  'tu-tap': 'Không gian Tu tập Trực tuyến – Tam Chúc',
  'bai-giang': 'Bài giảng & Audio Kinh Phật – Tam Chúc',
  'cong-duc': 'Công đức & Bảng vàng – Tam Chúc',
  'dang-nhap': 'Ghi danh Phật tử – Tam Chúc Cổ Tự',
  'admin': 'Quản trị Hệ thống – Chùa Tam Chúc Trực Tuyến'
};

const Router = {
  current: 'home',
  params: new URLSearchParams(),
  hooks: {},       // { [view]: { enter(params), leave() } }
  _skipHashOnce: false,

  register(view, handlers) {
    Router.hooks[view] = handlers;
  },

  parseHash(rawHash = location.hash) {
    const clean = (rawHash || '').replace(/^#\/?/, '');
    const [rawView, rawQuery] = clean.split('?');
    const view = VALID_VIEWS.includes(rawView) ? rawView : 'home';
    return { view, params: new URLSearchParams(rawQuery || '') };
  },

  buildHash(view, params = {}) {
    const qs = new URLSearchParams();
    Object.entries(params).forEach(([k, v]) => {
      if (v !== undefined && v !== null && v !== '') qs.set(k, v);
    });
    const s = qs.toString();
    return '#' + view + (s ? '?' + s : '');
  },

  go(view, params = {}, replace = false) {
    const target = Router.buildHash(view, params);
    if (replace) {
      Router._skipHashOnce = true;
      history.replaceState(null, '', target);
      Router.render(target);
    } else if (location.hash === target) {
      Router.render(target);
    } else {
      location.hash = target;
    }
  },

  replaceParams(params = {}) {
    const target = Router.buildHash(Router.current, params);
    history.replaceState(null, '', target);
    Router.params = new URLSearchParams(target.split('?')[1] || '');
  },

  async render(rawHash = location.hash) {
    const { view, params } = Router.parseHash(rawHash);
    const prev = Router.current;

    if (prev && prev !== view && Router.hooks[prev]?.leave) {
      const canLeave = await Router.hooks[prev].leave();
      if (canLeave === false) {
        Router._skipHashOnce = true;
        location.hash = Router.buildHash(prev, Object.fromEntries(Router.params.entries()));
        return;
      }
    }

    Router.current = view;
    Router.params = params;

    // Ẩn/hiện các view trong 1 file HTML
    VALID_VIEWS.forEach(v => {
      const el = $('#view-' + v);
      if (el) el.classList.toggle('hidden', v !== view);
    });

    // Chế độ trang đăng nhập (ẩn header chung, dùng header riêng)
    const isAuthView = view === 'dang-nhap';
    $('#site-header')?.classList.toggle('hidden', isAuthView);
    document.body.classList.toggle('auth-mode', isAuthView);
    document.title = VIEW_TITLES[view] || 'Chùa Tam Chúc Trực Tuyến';

    // Đóng menu mobile nếu đang mở
    $('.nav')?.classList.remove('open');
    renderLayout();

    // Cập nhật thanh mini-player audio khi chuyển trang
    if (typeof window.syncMiniPlayer === 'function') window.syncMiniPlayer();

    if (prev !== view) window.scrollTo({ top: 0, behavior: 'instant' });

    if (Router.hooks[view]?.enter) {
      await Router.hooks[view].enter(params);
    }
  }
};

window.addEventListener('hashchange', () => {
  if (Router._skipHashOnce) { Router._skipHashOnce = false; return; }
  Router.render(location.hash);
});

/* ---------- Header / Footer dùng chung ---------- */
const NAV = [
  { view: 'home', label: 'Trang chủ' },
  { view: 'thong-tin', label: 'Thông tin chùa' },
  { view: 'tu-tap', label: 'Tu tập' },
  { view: 'bai-giang', label: 'Bài giảng & Kinh' },
  { view: 'cong-duc', label: 'Công đức & Bảng vàng' }
];

function renderLayout() {
  const curView = Router.current || 'home';
  const header = $('#site-header');
  if (header) {
    const user = Auth.isLoggedIn() ? Auth.user : null;
    const nav = NAV.map(n => `<a href="#${n.view}" class="${curView === n.view ? 'active' : ''}">${n.label}</a>`).join('')
      + (Auth.isAdmin() ? `<a href="#admin" class="${curView === 'admin' ? 'active' : ''}">Quản trị</a>` : '');
    header.className = 'site-header' + (curView === 'dang-nhap' ? ' hidden' : '');
    header.innerHTML = `
      <div class="container">
        <a class="brand" href="#home"><span class="brand-mark">卍</span>Tam Chúc Cổ Tự</a>
        <button class="menu-toggle" aria-label="Menu" onclick="document.querySelector('.nav').classList.toggle('open')">☰</button>
        <nav class="nav">${nav}</nav>
        <div class="header-actions">
          ${user ? `
            <span class="merit-chip" title="Tổng điểm công đức">🪷 <span id="hdr-merit">${fmtNum(user.tongDiemCongDuc)}</span> công đức</span>
            <div class="user-menu" id="user-menu">
              <button class="btn btn-outline btn-sm" onclick="document.getElementById('user-menu').classList.toggle('open')">
                <span class="avatar" style="width:22px;height:22px;border-radius:50%;background:var(--primary);color:#fff;display:grid;place-items:center;font-size:.7rem">${esc(initials(user.hoTen))}</span>
                ${esc(user.hoTen.split(' ').slice(-2).join(' '))} ▾
              </button>
              <div class="dropdown">
                <div class="dd-head"><b>${esc(user.hoTen)}</b><br><span class="muted">${esc(user.email)}</span></div>
                <a href="#cong-duc">🪷 Công đức của tôi</a>
                <a href="#tu-tap?tab=que">🎋 Lịch sử rút quẻ</a>
                ${Auth.isAdmin() ? '<a href="#admin">⚙️ Trang quản trị</a>' : ''}
                <button type="button" onclick="logoutAndGoHome()">↩ Đăng xuất</button>
              </div>
            </div>` : `<a class="btn btn-primary btn-sm" href="#dang-nhap">Đăng nhập</a>`}
        </div>
      </div>`;
  }
  const footer = $('#site-footer');
  if (footer) {
    footer.className = 'site-footer';
    footer.innerHTML = `<div class="container">
      <span>卍 Tam Chúc Cổ Tự Trực tuyến — Thị trấn Ba Sao, Kim Bảng, Hà Nam</span>
      <span>Nam mô A Di Đà Phật</span></div>`;
  }
}

function logoutAndGoHome() {
  Auth.logout();
  if (typeof window.stopLectureAudio === 'function') window.stopLectureAudio();
  toast('Đã đăng xuất tài khoản.', 'info');
  renderLayout();
  Router.go('home');
}

document.addEventListener('click', e => {
  const um = $('#user-menu');
  if (um && !um.contains(e.target)) um.classList.remove('open');
});

/** Làm mới điểm công đức trên header sau khi được cộng điểm */
function updateMerit(total) {
  if (total === undefined || total === null) return;
  Auth.updateUser({ tongDiemCongDuc: total });
  const el = $('#hdr-merit'); if (el) el.textContent = fmtNum(total);
}
