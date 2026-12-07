import React, { useEffect, useRef, useState } from 'react';
import { createRoot } from 'react-dom/client';
import Landing51, { Brand } from './Landing51';
import Onboarding61 from './Onboarding61';
import OwlAssistant from './OwlAssistant';
import GuidedTour, { learnerSteps, useGuidedTour } from './GuidedTour';
import { academic, demoPassword, useRemote } from './academic';
import { CourseHub, CurriculumPanel, LoadState } from './academic-courses';
import { StaffPortal } from './academic-staff';
import { contentDefault } from './authored';
import { packs, typingLessons } from './study/catalog';
import { GrammarPage, PronunciationPage, ReadingPage, RoadmapStudy, TypingPage, VideoPage, VocabularyPage } from './study/StudyPages';
import { speak } from './study/Runner';
import './style.css';
import './upgrade.css';
import './workspace-v4.css';
import './v6/v6.css';
import './v61.css';
import './study/study.css';
import './academic.css';

const pages = {
  'go-cau': TypingPage, 'tu-vung': VocabularyPage, 'ngu-phap': GrammarPage,
  'phat-am': PronunciationPage, 'luyen-dich-thuat': ReadingPage, video: VideoPage,
};
const locationRoute = () => location.hash.slice(1) || '/';
const go = path => { location.hash = path; window.scrollTo(0, 0); };
const say = (text, accent) => speak(text, accent);

function App() {
  const [route, setRoute] = useState(locationRoute);
  const [auth, setAuth] = useState('');
  const [account, setAccount] = useState(null);
  const [booting, setBooting] = useState(true);
  const [error, setError] = useState('');
  const [toast, setToast] = useState('');
  const adminPage = /^\/admin(?:\/|$)/.test(location.pathname);
  const [pathname, query = ''] = route.split('?');
  const parts = pathname.split('/').filter(Boolean);
  const active = account && (adminPage === (account.kind === 'Admin')) ? account : null;
  const catalog = useRemote(!active || active.kind === 'Learner' ? '/catalog' : null);
  const site = useRemote(!active || active.kind === 'Learner' ? '/catalog/demo-site' : null);

  function notify(message) {
    setToast(message);
    window.setTimeout(() => setToast(previous => previous === message ? '' : previous), 3200);
  }

  async function loadAccount() {
    try { setAccount(await academic('/auth/demo-account')); }
    catch (error) {
      setAccount(null);
      if (error.status !== 401) setError(error.message);
    } finally { setBooting(false); }
  }

  useEffect(() => {
    const changeRoute = () => { setRoute(locationRoute()); window.scrollTo(0, 0); };
    window.addEventListener('hashchange', changeRoute);
    loadAccount();
    return () => window.removeEventListener('hashchange', changeRoute);
  }, []);

  async function login(email, password, registration) {
    if (registration) await academic('/auth/demo-register', registration);
    await academic('/auth/demo-login', { email, password, portal: adminPage ? 'admin' : 'web' });
    const user = await academic('/auth/demo-account');
    setAccount(user);
    setError('');
    setAuth('');
    if (user.kind === 'Admin') go('/overview');
    else if (user.kind === 'Teacher') go('/teacher/overview');
    else if (parts[0] !== 'khoa-hoc') go('/');
  }

  async function logout() {
    try { await academic('/auth/logout', {}); }
    catch (error) {
      if (error.status !== 401) { notify(error.message); return; }
    }
    setAccount(null);
    go(adminPage ? '/' : '/landing');
  }

  if (booting) return <div className="academic-loading" role="status"><Brand/>Đang kiểm tra phiên…</div>;

  let content;
  if (adminPage) content = active
    ? <StaffPortal key={active.id} account={active} parts={parts} logout={logout} onRename={name => setAccount(previous => ({ ...previous, name }))}/>
    : <Auth mode="login" setMode={setAuth} submit={login} admin/>;
  else if (active?.kind === 'Teacher') content = <StaffPortal key={active.id} account={active}
    parts={parts.length === 1 && parts[0] === 'teacher' && query ? ['teacher', new URLSearchParams(query).get('tab')] : parts} logout={logout} onRename={name => setAccount(previous => ({ ...previous, name }))}/>;
  else if (active) content = <Learner key={active.id} account={active} {...{ route, parts, catalog, site, notify, logout }}/>;
  else if (parts[0] === 'khoa-hoc' || parts[0] === 'giao-vien') {
    content = <div className="v6-guest"><header className="v6-guest-head">
      <a href="#/landing"><Brand/></a><div className="v6-actions">
        <button className="btn" onClick={() => setAuth('login')}>Đăng nhập</button>
        <button className="btn dark" onClick={() => setAuth('register')}>Đăng ký</button>
      </div></header><CourseHub parts={parts} catalog={catalog} onLogin={() => setAuth('login')}/></div>;
  } else {
    content = <Landing51 open={setAuth} catalog={catalog.value?.items} catalogError={catalog.error || site.error}
      announcement={site.value?.announcement} demo={() => login('demo@estudy.test', demoPassword).catch(e => notify(e.message))}/>;
  }

  return <>{error && <p className="academic-error" role="alert">{error} <button className="btn" onClick={loadAccount}>Thử lại</button></p>}
    {content}{auth && !adminPage && <Auth mode={auth} setMode={setAuth} submit={login} close={() => setAuth('')}/>}
    {toast && <div role="status" className="toast">{toast}</div>}</>;
}

function Auth({ mode, setMode, close, submit, admin = false }) {
  const [name, setName] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [confirmation, setConfirmation] = useState('');
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const register = mode === 'register';
  const accounts = admin ? [['Quản trị viên', 'admin@estudy.test']]
    : [['Học viên', 'student@estudy.test'], ['Giáo viên', 'teacher@estudy.test']];

  async function enter(event) {
    event.preventDefault();
    if (busy) return;
    setBusy(true);
    setError('');
    try {
      await submit(email, password, register ? { name, email, password, confirmPassword: confirmation } : undefined);
    } catch (error) { setError(error.message); }
    finally { setBusy(false); }
  }

  return <div className={admin ? 'academic-admin-login' : 'overlay'} onClick={close}>
    <form className="modal auth-upgrade" onClick={e => e.stopPropagation()} onSubmit={enter}>
      {close && <button className="close" type="button" aria-label="Đóng" onClick={close}>×</button>}
      <Brand/><h1>{admin ? 'Quản trị EStudy' : register ? 'Tạo tài khoản' : 'Chào mừng trở lại!'}</h1>
      <p className="muted">{register ? 'Dùng email giả kết thúc bằng @estudy.test. Bản demo mô phỏng xác nhận email.'
        : admin ? 'Cổng quản trị cho bản demo cục bộ.' : 'Học viên và giáo viên đăng nhập tại đây.'}</p>
      {!register && <div className="auth-demo"><small>TÀI KHOẢN TRẢI NGHIỆM</small>
        {accounts.map(([role, address]) => <button key={address} type="button" onClick={() => { setEmail(address); setPassword(demoPassword); }}>
          <span>{role === 'Giáo viên' ? '👩🏻‍🏫' : admin ? '⚙' : '🎓'}</span><div><b>{role}</b><small>{address}</small></div><span>↗</span>
        </button>)}</div>}
      {register && <label>Tên hiển thị<input autoComplete="name" value={name} maxLength={40} required onChange={e => setName(e.target.value)}/></label>}
      <label>Email<input type="email" autoComplete="username" value={email} maxLength={254} required onChange={e => setEmail(e.target.value)}/></label>
      <label>Mật khẩu<input type="password" autoComplete={register ? 'new-password' : 'current-password'} value={password} maxLength={128}
        minLength={register ? 8 : 1} required onChange={e => setPassword(e.target.value)}/></label>
      {register && <><small>Ít nhất 8 ký tự, gồm chữ hoa, chữ thường, số và ký tự đặc biệt.</small>
        <label>Xác nhận mật khẩu<input autoComplete="new-password" type="password" required value={confirmation} onChange={e => setConfirmation(e.target.value)}/></label></>}
      {error && <p className="ws-error" role="alert">{error}</p>}
      <button className="btn dark" type="submit" disabled={busy}>{busy ? 'Đang xử lý…' : register ? 'Đăng ký →' : 'Đăng nhập →'}</button>
      {admin ? <a href="/">Về trang chủ EStudy</a> : <p>{register ? 'Đã có tài khoản?' : 'Chưa có tài khoản?'}{' '}
        <button type="button" className="text-link" onClick={() => { setMode(register ? 'login' : 'register'); setError(''); }}>{register ? 'Đăng nhập' : 'Đăng ký'}</button></p>}
    </form>
  </div>;
}

function Learner({ account, route, parts, catalog, site, notify, logout }) {
  const base = parts[0] || '';
  const params = new URLSearchParams(route.split('?')[1]);
  const home = useRemote('/demo/home', account.id);
  const dictionary = useRemote('/demo/dictionary', account.id);
  const [menu, setMenu] = useState(false);
  const [gear, setGear] = useState(false);
  const [lookup, setLookup] = useState(null);
  const [busy, setBusy] = useState(false);
  const [dark, setDark] = useState(() => localStorage.getItem('estudy:dark') === 'yes');
  const draftKey = 'estudy:onboarding-draft:' + account.id;
  const [draft, setDraft] = useState(() => {
    try { return JSON.parse(localStorage.getItem(draftKey)); } catch { return null; }
  });
  const current = useRef(null);
  const queue = useRef(Promise.resolve());
  const data = { ...home.value, ...home.value?.preferences, id: account.id, email: account.email, dark,
    onboardingDraft: draft, words: dictionary.value, saved: home.value?.saved || [] };
  current.current = data;
  const setup = home.value && (!data.onboarded || base === 'chao-mung');
  const tour = useGuidedTour('learner', account.id, Boolean(home.value && !setup && !base));

  useEffect(() => { setMenu(false); setGear(false); }, [route]);
  useEffect(() => {
    document.documentElement.dataset.dark = dark ? 'yes' : 'no';
    return () => { delete document.documentElement.dataset.dark; };
  }, [dark]);
  useEffect(() => {
    function open(event) { setLookup({ query: event.detail || '', key: Date.now() }); }
    window.addEventListener('estudy-lookup', open);
    return () => window.removeEventListener('estudy-lookup', open);
  }, []);
  useEffect(() => {
    if (home.value && !data.onboarded && base !== 'chao-mung') go('/chao-mung');
    if (home.value && data.onboarded && base === 'tu-dien') {
      setLookup({ query: params.get('q') || '', key: Date.now() });
      go('/');
    }
  }, [home.value, route]);

  function patch(update) {
    if (typeof update !== 'function' && 'onboardingDraft' in update) {
      localStorage.setItem(draftKey, JSON.stringify(update.onboardingDraft));
      setDraft(update.onboardingDraft);
      return Promise.resolve();
    }
    const task = queue.current.catch(() => {}).then(async () => {
      const changes = typeof update === 'function' ? update(current.current) : update;
      if ('videos' in changes) {
        const key = 'estudy:local-video:' + account.id;
        localStorage.setItem(key, JSON.stringify(changes.videos));
        await home.reload();
      }
      if ('accent' in changes && current.current.accent !== changes.accent) {
        await academic('/demo/profile', { ...current.current.preferences, accent: changes.accent }, account.id);
        const updated = await home.reload();
        current.current = { ...current.current, ...updated.preferences, preferences: updated.preferences };
      }
      const bank = Object.fromEntries(['saved', 'customSets', 'dictionaryHistory'].filter(key => key in changes).map(key => [key, changes[key]]));
      if (!Object.keys(bank).length) return;
      await academic('/demo/bank', bank, account.id);
      current.current = { ...current.current, ...bank };
      await home.reload();
    });
    queue.current = task;
    task.catch(error => notify(error.message));
    return task;
  }

  async function finishOnboarding(values) {
    await academic('/demo/profile', { ...values, name: data.name }, account.id);
    localStorage.removeItem(draftKey);
    setDraft(null);
    await home.reload();
    go('/');
  }

  async function check() {
    if (busy) return;
    setBusy(true);
    try {
      await academic('/demo/check-in', {}, account.id);
      await home.reload();
      notify('Điểm danh thành công!');
    } catch (error) { notify(error.message); }
    finally { setBusy(false); }
  }

  function openDictionary(query = '') {
    setLookup({ query, key: Date.now() });
    if (dictionary.error) dictionary.reload().catch(() => {});
  }

  if (!home.value) return <div className="academic-loading" role={home.error ? 'alert' : 'status'}><Brand/>
    {home.error || 'Đang tải hồ sơ…'}{home.error && <button className="btn" onClick={() => home.reload().catch(() => {})}>Thử lại</button>}
    <button className="btn" onClick={logout}>Đăng xuất</button></div>;
  if (setup) return <Onboarding61 data={data} userId={account.id} required={!data.onboarded}
    patch={patch} onFinish={finishOnboarding} onLogout={logout} say={say}/>;

  try { data.videos = JSON.parse(localStorage.getItem('estudy:local-video:' + account.id)) || []; }
  catch { data.videos = []; }

  const context = { data, parts, params, route, patch, notify, refresh: home.reload, openDictionary };
  const Study = pages[base];
  const teacherArea = ['giao-vien', 'khoa-hoc', 'bai-duoc-giao'].includes(base);
  const nav = [{ id: '', name: 'Trang chủ', icon: '🏠', color: 'yellow' },
    ...contentDefault.modules.filter(module => !module.hidden && module.id !== 'tu-dien' && module.id !== 'giao-vien'),
    { id: 'ban-be', name: 'Tiến độ & xếp hạng', icon: '🏆', color: 'peach' },
    { id: 'giao-vien', name: 'Học cùng giáo viên', icon: '👩🏻‍🏫', color: 'pink' }];
  let page;
  if (!base || base === 'landing' || base === 'tu-dien') page = <Home {...{ data, catalog, site, check, busy, openDictionary }}/>;
  else if (base === 'tu-vung' && !dictionary.value) page = <Panel title="Từ vựng">{dictionary.error ? <p role="alert">{dictionary.error} <button className="btn" onClick={() => dictionary.reload().catch(() => {})}>Thử lại</button></p> : <p role="status">Đang tải kho từ…</p>}</Panel>;
  else if (Study) page = <Study key={parts.join('/')} {...context}/>;
  else if (teacherArea) page = <CourseHub {...{ parts, catalog, account, notify }} refresh={home.reload}/>;
  else if (base === 'lo-trinh') page = <><CurriculumPanel account={account} parts={parts} notify={notify}/><RoadmapStudy {...context}/></>;
  else if (base === 'ban-be' || base === 'hoat-dong') page = <><Ranking account={account}/><History data={data}/></>;
  else if (base === 'cai-dat' && params.get('tab') === 'activity') page = <History data={data}/>;
  else if (base === 'cai-dat' && params.get('tab') === 'payments') page = <Panel title="Lịch sử giao dịch"><p>Các khóa trong bản demo được ghi danh miễn phí.</p></Panel>;
  else if (base === 'cai-dat') page = <Profile data={data} refresh={home.reload} notify={notify} setDark={setDark}/>;
  else if (base === 'phap-ly') page = <Panel title="Thông tin bản demo"><p>{contentDefault.site.legal}</p></Panel>;
  else page = <Panel title="Không tìm thấy trang"><a href="#/">Về trang chủ →</a></Panel>;

  return <div className="app"><aside className={menu ? 'sidebar open' : 'sidebar'}>
    <a href="#/" className="brand"><Brand/></a>
    <nav data-tour="learner-nav">{nav.map(item => <a data-tour={item.id === 'giao-vien' ? 'learner-assignment' : undefined}
      key={item.id} href={'#/' + item.id} className={'nav ' + (item.id === base || (item.id === 'giao-vien' && teacherArea) ? 'active' : '')}>
      <span className={'nav-icon ' + item.color}>{item.icon}</span>{item.name}</a>)}</nav>
    <div className="profile"><div className="profile-top"><span className="avatar">🌱</span>
      <div><b>{data.name}</b><small>Trình độ {data.level} · Học viên</small></div>
      <button type="button" className="profile-gear" data-tour="learner-settings" aria-label="Mở cài đặt" aria-expanded={gear} onClick={() => setGear(!gear)}>⚙</button>
      </div>{gear && <div className="profile-menu">
      <a href="#/cai-dat">⚙ Cài đặt & hồ sơ</a><a href="#/hoat-dong">📅 Lịch hoạt động</a>
      <button onClick={() => { setGear(false); tour.start(); go('/'); }}>✦ Hướng dẫn giao diện</button>
      <button onClick={logout}>↪ Đăng xuất</button></div>}
      <div className="profile-stats"><span>🔥 {data.streak}<small>Ngày streak</small></span><span>⭐ {data.xp}<small>Tổng XP</small></span></div>
    </div>
  </aside><main><div className="mobile-head"><button data-tour="learner-mobile" aria-label="Mở điều hướng" onClick={() => setMenu(!menu)}>☰</button><Brand/></div>
    {home.error && <p role="alert" className="academic-error">{home.error}</p>}{page}
    <footer>{contentDefault.site.footer} · <a href="#/phap-ly">Thông tin bản demo</a></footer>
  </main>{lookup && !dictionary.value && <div className="academic-lookup-status">
    <LoadState remote={dictionary} loading="Đang tải kho từ…"/>
    <button className="btn" onClick={() => setLookup(null)}>Đóng tra từ</button>
  </div>}
  <OwlAssistant data={data} patch={patch} words={dictionary.value || []} notify={notify} say={say} lookup={dictionary.value ? lookup : null}
    onLookup={openDictionary} closeLookup={() => setLookup(null)}
    onTasks={() => { go('/'); setTimeout(() => document.querySelector('[data-tour=learner-plan]')?.scrollIntoView(), 100); }}
    onReport={() => notify('Báo lỗi: gửi mô tả cho nhóm EStudy trong buổi demo.')}
    onTour={() => { tour.start(); go('/'); }}/>
  {tour.active && <GuidedTour scope="learner" steps={learnerSteps} onClose={tour.finish}/>}</div>;
}

function Panel({ title, children, color = 'cream', extra, tour }) {
  return <section data-tour={tour} className={'panel ' + color}><div className="section-head"><h2>{title}</h2>{extra}</div>{children}</section>;
}

function Home({ data, catalog, site, check, busy, openDictionary }) {
  const done = data.dailyPlan.filter(item => data.todayDone.includes(item.completionKey));
  const next = data.dailyPlan.find(item => !data.todayDone.includes(item.completionKey));
  const cards = contentDefault.modules.filter(module => !module.hidden && module.id !== 'tu-dien');
  const pack = packs.find(item => item.id === 'lo-trinh-' + data.level.toLowerCase()) || packs[0];
  const lessons = typingLessons(pack);
  const count = lessons.filter(lesson => data.done.includes('go-cau/' + pack.id + '/' + lesson.id)).length;
  const today = new Date();
  return <>{site.value?.announcement && <div className="site-announcement">{site.value.announcement}</div>}
    <section className="greeting panel cream home61-hero"><div className="home61-intro"><div>
      <span className="home61-kicker">HÀNH TRÌNH TIẾNG ANH CỦA BẠN</span><h1>Chào {data.name}! <span>✦</span></h1>
      <p>Học mỗi ngày một chút, tiến gần hơn đến mục tiêu {data.targetLevel}.</p><div className="actions">
        <a className="btn dark" href={next ? '#/' + next.id : '#/lo-trinh'}>{next ? 'Tiếp tục học →' : 'Xem lộ trình →'}</a><button className="btn" onClick={() => openDictionary()}>📖 Tra từ nhanh</button></div>
      </div><img className="home61-owl" src="/owl-estudy.svg" alt=""/></div>
      <div className="streak" data-tour="learner-streak"><span className="date"><small>Hôm nay</small><b>{today.getDate()} Th {today.getMonth() + 1}</b></span>
        <div className="streak-label">🔥 <b>{data.streak} ngày</b><small>Chuỗi học tập</small></div>
        <div><small>Mục tiêu mỗi ngày</small><b>{data.minutes} phút</b></div>
        <button className="btn red" onClick={check} disabled={busy || Boolean(data.day)}>{data.day ? '✓ Đã điểm danh' : '🔥 Điểm danh'}</button></div>
    </section>
    <div className="home-title"><h2>{contentDefault.site.homeTitle}</h2><span>— Học mỗi ngày một chút, đều đặn là được.</span></div>
    <div className="feature-grid" data-tour="learner-modules">{cards.map(module => <a key={module.id} href={'#/' + module.id} className={'feature ' + module.color}>
      <small className="pill">{module.count.toUpperCase()}</small><b>{module.short || module.name}</b><small>{module.desc}</small><span className="feature-art">{module.icon}</span></a>)}</div>
    <Panel title="Khóa học đã xuất bản" color="blue" extra={<a href="#/khoa-hoc">Xem tất cả →</a>}>
      {catalog.error && <p role="alert">{catalog.error}</p>}
      <div className="study-grid">{catalog.value?.items.slice(0, 3).map(course => <a key={course.id} className="study-tile" href={'#/khoa-hoc/' + course.id}>
        <span className="study-tile-icon">📘</span><div><b>{course.title}</b><small>{course.level} · Miễn phí</small></div><span>›</span></a>)}</div>
    </Panel><div className="split">
      <Panel title="🗒️ Kế hoạch hôm nay." tour="learner-plan" color="yellow" extra={data.dailyPlan.length > 0 && <span className="ring">{done.length}/{data.dailyPlan.length}<small>bài</small></span>}>
        <div className="rows">{data.dailyPlan.map(item => <a className={'line ' + (item.id === next?.id ? 'highlight' : '')} key={item.id} href={'#/' + item.id}>
          <span className="line-icon">{done.includes(item) ? '✅' : '◯'}</span><div><small>{item.type}</small><b>{item.title}</b></div><span>{item.minutes} phút ›</span></a>)}</div>
        {data.dailyPlan.length === 0 && <p>Chưa có bài gợi ý phù hợp với trình độ và thời lượng hiện tại. Bạn có thể mở lộ trình để học thêm.</p>}
        {data.dailyPlan.length > 0 && !next && <p>Đã hoàn thành các bài gợi ý hôm nay.</p>}
        <div className="plan-foot"><b>Bài đã làm · {done.reduce((sum, item) => sum + item.minutes, 0)}/{data.minutes} phút ước tính</b></div>
      </Panel>
      <Panel title="🗺️ Lộ trình." tour="learner-road" extra={<a href="#/lo-trinh">Mở →</a>}>
        <div className="road-stat"><strong>{Math.round(count * 100 / lessons.length)}%</strong><p>{count}/{lessons.length} bài gõ trong lộ trình {pack.level}</p></div>
        <a className="btn" href="#/lo-trinh">Xem lộ trình và giáo trình →</a>
      </Panel></div><div className="split"><Ranking account={data}/><History data={data} short/></div>
  </>;
}

function Ranking({ account }) {
  const ranking = useRemote('/leaderboard?period=all-time', account.id);
  return <Panel title="🏆 Bảng xếp hạng XP" color="peach">
    {ranking.error && <p role="alert">{ranking.error}</p>}
    {ranking.loading && !ranking.value && <p role="status">Đang tải bảng xếp hạng…</p>}
    <div className="rows">{ranking.value?.items?.slice(0, 8).map((item, index) =>
      <div className="line" key={index}><b>#{item.rank} {item.displayName}{item.isYou ? ' · Bạn' : ''}</b><span>{item.xp} XP</span></div>)}</div>
    {ranking.value?.items?.length === 0 && <p>Chưa có học viên đạt XP.</p>}
  </Panel>;
}

function History({ data, short }) {
  const completed = data.history;
  return <Panel title="📅 Lịch sử học tập" color="pink" extra={short && <a href="#/hoat-dong">Xem tất cả →</a>}>
    {completed.length === 0 && <p>Chưa có phiên học hoàn thành.</p>}
    <div className="rows">{completed.slice(0, short ? 4 : 150).map(s => <div className="line" key={s.id}>
      <div><b>{s.title}</b><small>{s.courseTitle || 'Tự học'} · {new Date(s.completedAt).toLocaleString('vi-VN')}</small></div>
      <span>{s.percent === null ? 'Không tính điểm' : Number(s.percent.toFixed(1)) + '%'}</span>
    </div>)}</div></Panel>;
}

function Profile({ data, refresh, notify, setDark }) {
  const [name, setName] = useState(data.name);
  const [busy, setBusy] = useState(false);
  async function save(e) {
    e.preventDefault();
    if (busy) return;
    setBusy(true);
    try {
      await academic('/demo/profile', { ...data.preferences, name }, data.id);
      await refresh();
      notify('Đã cập nhật hồ sơ');
    } catch (error) { notify(error.message); }
    finally { setBusy(false); }
  }
  return <><Panel title="Hồ sơ & cài đặt"><form className="academic-form" onSubmit={save}>
    <label>Tên hiển thị<input required minLength={2} maxLength={40} value={name} onChange={e => setName(e.target.value)}/></label>
    <label>Email<input value={data.email} readOnly/></label><p>Trình độ {data.level} · {data.minutes} phút/ngày · {data.accent}</p>
    <button className="btn dark" type="submit" disabled={busy}>Lưu hồ sơ</button>
    <a className="btn" href="#/chao-mung">Thiết lập lại hành trình học →</a>
    <label className="academic-checkbox"><input type="checkbox" checked={data.dark} onChange={e => {
      localStorage.setItem('estudy:dark', e.target.checked ? 'yes' : 'no'); setDark(e.target.checked);
    }}/> Giao diện tối</label>
  </form></Panel><TeacherApplication data={data}/></>;
}

function TeacherApplication({ data }) {
  const current = useRemote('/teacher-applications/me', data.id);
  const [editing, setEditing] = useState(false);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const application = current.value?.application;
  const status = { Pending: 'Chờ xét duyệt', Approved: 'Đã duyệt', Rejected: 'Từ chối' };
  async function submit(event) {
    event.preventDefault();
    if (busy) return;
    const form = Object.fromEntries(new FormData(event.currentTarget));
    setBusy(true);
    setError('');
    try {
      await academic('/teacher-applications/me', { ...form, expectedAccountId: data.id, requestId: crypto.randomUUID(),
        previousApplicationId: application?.id || null, previousRevision: application?.revision || null });
      await current.reload();
      setEditing(false);
    } catch (error) { setError(error.message); }
    finally { setBusy(false); }
  }
  return <Panel title="Ứng tuyển giảng viên"><LoadState remote={current}/>
    {application && <p>{status[application.status]}{application.decisionReason && ' · ' + application.decisionReason}</p>}
    {current.value && (!application || application.status === 'Rejected') && (editing ?
      <form className="academic-form" onSubmit={submit}>
        <label>Họ tên<input name="fullName" required maxLength={160} defaultValue={application?.fullName || data.name}/></label>
        {[['bio','Giới thiệu'], ['teachingExperience','Kinh nghiệm giảng dạy'], ['motivation','Lý do ứng tuyển'],
          ['qualificationSummary','Bằng cấp hoặc chứng chỉ']].map(([field, label]) =>
          <label key={field}>{label}<textarea name={field} required maxLength={2000} defaultValue={application?.[field]}/></label>)}
        {error && <p className="academic-error" role="alert">{error}</p>}
        <button className="btn dark" type="submit" disabled={busy}>Gửi hồ sơ</button>
        <button className="btn" type="button" onClick={() => setEditing(false)}>Hủy</button>
      </form> : <button className="btn" onClick={() => setEditing(true)}>{application ? 'Gửi lại hồ sơ' : 'Tạo hồ sơ ứng tuyển'}</button>)}
  </Panel>;
}

createRoot(document.getElementById('root')).render(<App/>);
