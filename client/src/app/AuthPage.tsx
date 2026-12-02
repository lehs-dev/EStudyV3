import { useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { api } from '../shared/api';

type AuthMode = 'register' | 'login' | 'confirm-email' | 'resend-confirmation';
const message = (error: unknown) => error instanceof Error ? error.message : 'Có lỗi xảy ra. Vui lòng thử lại.';

export function AuthPage({ mode }: { mode: AuthMode }) {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [password, setPassword] = useState('');
  const [confirmation] = useState(() => {
    const params = new URLSearchParams(window.location.hash.slice(1));
    return { userId: params.get('userId') ?? '', token: params.get('token') ?? '' };
  });
  useEffect(() => {
    if (mode === 'confirm-email' && window.location.hash)
      window.history.replaceState(null, '', window.location.pathname);
  }, [mode]);
  const register = mode === 'register';
  const login = mode === 'login';
  const credentialForm = register || login;
  const submit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (busy) return;
    const formElement = event.currentTarget;
    const form = new FormData(formElement);
    setError(''); setNotice(''); setBusy(true);
    try {
      if (register) {
        if (form.get('password') !== form.get('confirmPassword')) {
          setError('Mật khẩu xác nhận không khớp.'); return;
        }
        await api('/auth/register', { email: form.get('email'), password: form.get('password'),
          confirmPassword: form.get('confirmPassword'), displayName: form.get('displayName') });
        setNotice('Nếu email có thể đăng ký, bạn sẽ nhận được liên kết xác thực. Hãy kiểm tra hộp thư và thư rác.');
        setPassword(''); formElement.reset();
      } else if (login) {
        await api('/auth/login', { email: form.get('email'), password: form.get('password') });
        window.location.assign('/');
      } else if (mode === 'confirm-email') {
        await api('/auth/confirm-email', confirmation);
        setNotice('Email đã được xác thực. Bạn có thể đăng nhập.');
      } else {
        await api('/auth/resend-confirmation', { email: form.get('email') });
        setNotice('Nếu tài khoản phù hợp, một liên kết xác thực sẽ được gửi. Vui lòng kiểm tra hộp thư.');
      }
    } catch (e) { setError(message(e)); }
    finally { setBusy(false); }
  };
  const title = register ? 'Đăng ký' : login ? 'Đăng nhập' : mode === 'confirm-email' ? 'Xác thực email' : 'Gửi lại email xác thực';
  const passwordRules = [
    ['8–128 ký tự', password.length >= 8 && password.length <= 128],
    ['Chữ hoa và chữ thường', /[A-Z]/.test(password) && /[a-z]/.test(password)],
    ['Chữ số và ký tự đặc biệt', /[0-9]/.test(password) && /[^A-Za-z0-9]/.test(password)],
  ] as const;
  return <main className="auth-page">
    <section className="auth-card" aria-labelledby="auth-title">
      <a className="auth-brand" href="/"><span className="logo">E</span><span>EStudy</span></a>
      <h1 id="auth-title">{title}</h1>
      <p className="auth-subtitle">{register ? 'Bắt đầu hành trình học tiếng Anh của bạn.' : login ? 'Chào mừng bạn trở lại!' : 'Bảo vệ tài khoản và xác minh email của bạn.'}</p>
      {error && <p role="alert" className="error">{error}</p>}
      {notice && <p role="status" className="notice">{notice}</p>}
      <form onSubmit={submit}>
        {register && <label>Tên hiển thị <span className="auth-optional">(tùy chọn)</span><input name="displayName" maxLength={40} autoComplete="nickname" placeholder="Tên bạn muốn hiển thị" /></label>}
        {mode !== 'confirm-email' && <label>Email<input name="email" type="email" required maxLength={254} autoComplete="email" placeholder="you@example.com" /></label>}
        {credentialForm && <>
          <label htmlFor="auth-password">Mật khẩu</label>
          <div className="auth-password"><input id="auth-password" name="password" type={showPassword ? 'text' : 'password'} required minLength={8} maxLength={128} autoComplete={register ? 'new-password' : 'current-password'} value={password} onChange={e => setPassword(e.target.value)} aria-describedby={register ? 'password-rules' : undefined} />
            <button type="button" className="secondary" aria-pressed={showPassword} onClick={() => setShowPassword(v => !v)}>{showPassword ? 'Ẩn' : 'Hiện'}</button></div>
          {register && <><ul id="password-rules" className="auth-rules">{passwordRules.map(([rule, ok]) => <li key={rule} className={ok ? 'satisfied' : ''}>{ok ? '✓' : '○'} {rule}</li>)}</ul>
            <label>Xác nhận mật khẩu<input name="confirmPassword" type={showPassword ? 'text' : 'password'} required minLength={8} maxLength={128} autoComplete="new-password" /></label></>}
        </>}
        {mode === 'confirm-email' && !notice && <p>Chỉ xác thực nếu chính bạn đã đăng ký tài khoản này.</p>}
        {mode === 'confirm-email' && !confirmation.token && <p role="alert">Liên kết không hợp lệ. Hãy yêu cầu gửi lại email.</p>}
        <button className="auth-submit" disabled={busy || (mode === 'confirm-email' && (!confirmation.token || !confirmation.userId || !!notice))}>{busy ? 'Đang xử lý…' : title}</button>
      </form>
      <div className="auth-links">{register ? <span>Đã có tài khoản? <a href="/login">Đăng nhập</a></span> : <span><a href="/register">Tạo tài khoản Learner</a></span>}
        <a href="/resend-confirmation">Gửi lại email xác thực</a>
        {mode !== 'login' && mode !== 'register' && <a href="/login">Về đăng nhập</a>}
        <a href="/">Khám phá học liệu</a></div>
    </section>
  </main>;
}
