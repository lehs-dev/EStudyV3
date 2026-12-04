import { useEffect, useRef, useState } from 'react';
import type { FormEvent } from 'react';
import { api, ApiError } from '../shared/api';
import type { Actor, Course } from '../shared/api';

type Page<T> = { items: T[]; total: number; page: number; pageSize: number };
type Offering = { id: string; courseId: string; title: string; level: string; revision: string; open: boolean; capacity: number | null; activeRelationships: number; activeVersionId: string | null };
type PublicOffering = { id: string; profileId: string; title: string; level: string; courseVersionId: string; revision: string; hasSeat: boolean };
type Relationship = { id: string; enrollmentId: string; courseVersionId: string; courseTitle: string; teacherName: string; alias: string; sharingPolicyVersion: string; activatedAt: string; revision: string; status: string; endedAt: string | null; endReason: string | null; lessons: { id: string; title: string }[] };
type JoinReceipt = { relationshipId: string; enrollmentId: string; courseVersionId: string };

function errorText(e: unknown) {
  if (e instanceof ApiError && e.status === 409) return 'Trạng thái đã thay đổi hoặc hết chỗ. Tải lại dữ liệu.';
  if (e instanceof ApiError && [401,403,404].includes(e.status)) return 'Tài nguyên hoặc quyền hiện hành không còn khả dụng.';
  return e instanceof Error ? e.message : 'Yêu cầu thất bại.';
}
function capacity(data: FormData) {
  const raw = String(data.get('capacity') ?? '');
  return raw === '' ? null : Number(raw);
}

export function TeacherOfferings({ accountId }: { accountId: string }) {
  const [courses, setCourses] = useState<Course[]>([]);
  const [data, setData] = useState<Page<Offering> | null>(null);
  const [page, setPage] = useState(1);
  const [refresh, setRefresh] = useState(0);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  useEffect(() => {
    let active = true; setData(null); setCourses([]); setError('');
    Promise.all([api<Page<Offering>>('/teacher/guidance/offerings?page=' + page), api<Course[]>('/studio/courses')])
      .then(([rows, owned]) => { if (active) { setData(rows); setCourses(owned); } })
      .catch(e => { if (active) setError(errorText(e)); });
    return () => { active = false; };
  }, [accountId, page, refresh]);
  async function save(event: FormEvent<HTMLFormElement>, offering?: Offering) {
    event.preventDefault();
    const d = new FormData(event.currentTarget); setBusy(true); setError('');
    try {
      await api('/teacher/guidance/offerings' + (offering ? '/' + offering.id : ''), { expectedAccountId: accountId,
        courseId: offering?.courseId ?? d.get('courseId'), expectedRevision: offering?.revision ?? null,
        capacity: capacity(d), open: d.get('open') === 'on' });
      setRefresh(x => x + 1);
    } catch (e) { setData(null); setCourses([]); setError(errorText(e)); }
    finally { setBusy(false); }
  }
  const logical = Array.from(new Map(courses.map(c => [c.courseId, c])).values());
  return <section className="panel"><h2>Khóa học hướng dẫn</h2>
    <p>Mở đăng ký trên khóa học do bạn sở hữu, với hồ sơ công khai đã duyệt. Đóng đăng ký không kết thúc quan hệ hiện hữu.</p>
    <button className="secondary" disabled={busy} onClick={() => setRefresh(x => x + 1)}>Tải lại offering</button>
    {error && <p role="alert">{error}</p>}{!data && !error && <p role="status">Đang tải...</p>}
    {data && <>
      {logical.length === 0 ? <p>Chưa có khóa học sở hữu. Tạo và gửi duyệt qua Teacher Studio.</p> : <form onSubmit={e => void save(e)}>
        <label htmlFor="teacher-offering-course">Khóa học</label><select id="teacher-offering-course" name="courseId" required>{logical.map(c => <option value={c.courseId} key={c.courseId}>{c.title}</option>)}</select>
        <label>Số chỗ (để trống = không giới hạn)<input name="capacity" type="number" min={1} step={1} /></label>
        <label><input name="open" type="checkbox" /> Mở đăng ký</label>
        <button disabled={busy}>Tạo offering</button>
      </form>}
      {data.items.length === 0 && <p>Chưa có offering.</p>}
      {data.items.map(item => <article className="panel" key={item.revision}><h3>{item.title}</h3>
        <p>{item.open ? 'Đang mở đăng ký' : 'Đã đóng đăng ký'} · {item.activeRelationships} quan hệ đang hoạt động</p>
        <p>{item.activeVersionId ? 'Có phiên bản xuất bản' : 'Chưa có phiên bản khả dụng'}</p>
        <form onSubmit={e => void save(e,item)}>
          <label>Số chỗ<input name="capacity" type="number" min={1} step={1} defaultValue={item.capacity ?? ''} /></label>
          <label><input name="open" type="checkbox" defaultChecked={item.open} /> Mở đăng ký</label>
          <button disabled={busy}>Cập nhật offering</button>
        </form>
      </article>)}
      <button disabled={busy || page <= 1} onClick={() => setPage(x => x - 1)}>Trang trước</button>
      <button disabled={busy || page * data.pageSize >= data.total} onClick={() => setPage(x => x + 1)}>Trang sau</button>
    </>}
  </section>;
}

export function PublicGuidedOfferings({ profileId, accountId, onJoined }: { profileId: string; accountId?: string; onJoined?: () => void }) {
  const [data, setData] = useState<Page<PublicOffering> | null>(null);
  const [page, setPage] = useState(1);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const [refresh, setRefresh] = useState(0);
  const request = useRef<{ fingerprint: string; id: string } | null>(null);
  const mounted = useRef(true);
  useEffect(() => { mounted.current = true; return () => { mounted.current = false; }; }, []);
  useEffect(() => {
    let active = true; setData(null); setError('');
    api<Page<PublicOffering>>('/catalog/teachers/' + profileId + '/offerings?page=' + page)
      .then(value => { if (active) setData(value); }).catch(e => { if (active) setError(errorText(e)); });
    return () => { active = false; };
  }, [profileId, accountId, page, refresh]);
  async function join(event: FormEvent<HTMLFormElement>, item: PublicOffering) {
    event.preventDefault(); if (!accountId) return;
    const d = new FormData(event.currentTarget);
    const input = { expectedAccountId: accountId, expectedCourseVersionId: item.courseVersionId, expectedOfferingRevision: item.revision,
      consent: d.get('consent') === 'on', sharingPolicyVersion: 'guided/1', alias: String(d.get('alias') ?? '').trim() };
    const fingerprint = JSON.stringify([item.id,input]);
    if (request.current?.fingerprint !== fingerprint) request.current = { fingerprint, id: crypto.randomUUID() };
    setBusy(true); setError('');
    try {
      await api<JoinReceipt>('/guided/offerings/' + item.id + '/join', { ...input, requestId: request.current.id });
      request.current = null; if (mounted.current) onJoined?.();
    } catch (e) { setData(null); setError(errorText(e)); }
    finally { setBusy(false); }
  }
  return <section><h3>Khóa học có gia sư</h3>
    <button className="secondary" disabled={busy} onClick={() => setRefresh(x => x + 1)}>Tải lại khóa học</button>
    {error && <p role="alert">{error}</p>}{!data && !error && <p role="status">Đang tải...</p>}
    {data && <>{data.items.length === 0 && <p>Chưa có offering khả dụng.</p>}
      {data.items.map(item => <article className="panel" key={item.id}><h4>{item.title} · {item.level}</h4>
        <p>{item.hasSeat ? 'Có thể đăng ký' : 'Hết chỗ'}</p>
        {accountId && item.hasSeat ? <form onSubmit={e => void join(e,item)}>
          <label>Tên chia sẻ với gia sư<input name="alias" required maxLength={80} /></label>
          <p>Gia sư chỉ được xem alias, khóa học này và tiến độ được phép từ các phiên bắt đầu sau khi đăng ký. Không chia sẻ lịch sử tự học trước đó, email, câu trả lời chi tiết hay dữ liệu khác. Bạn có thể kết thúc quan hệ mà vẫn giữ lịch sử học.</p>
          <label><input name="consent" type="checkbox" required /> Tôi đồng ý đăng ký và chia sẻ phạm vi trên.</label>
          <button disabled={busy}>Đăng ký học với gia sư</button>
        </form> : !accountId && <p>Đăng nhập Learner để đăng ký.</p>}
      </article>)}
      <button disabled={busy || page <= 1} onClick={() => setPage(x => x - 1)}>Trang trước</button>
      <button disabled={busy || page * data.pageSize >= data.total} onClick={() => setPage(x => x + 1)}>Trang sau</button>
    </>}
  </section>;
}

type ScopedLessonProgress = { lessonId: string; title: string; completed: boolean; passed: boolean | null; bestScorePercent: number | null; lastStudiedAt: string | null; activeSeconds: number };
type ScopedProgress = { relationshipId: string; alias: string; courseTitle: string; lessons: Page<ScopedLessonProgress> };

function ScopedProgressPanel({ accountId, relationshipId, onClose }: { accountId: string; relationshipId: string; onClose: () => void }) {
  const [page, setPage] = useState(1);
  const [data, setData] = useState<ScopedProgress | null>(null);
  const [error, setError] = useState('');
  const [refresh, setRefresh] = useState(0);
  useEffect(() => {
    const controller = new AbortController();
    setData(null); setError('');
    async function load() {
      try {
        const result = await api<ScopedProgress>('/teacher/guidance/relationships/' + relationshipId + '/progress?page=' + page, undefined, controller.signal);
        const actor = await api<Actor>('/auth/me', undefined, controller.signal);
        if (!controller.signal.aborted && actor.id === accountId && actor.permissions.includes('teachers.progress.read-scoped') &&
            actor.permissions.includes('teachers.relationships.manage-own') && result.relationshipId === relationshipId) setData(result);
        else if (!controller.signal.aborted) setError('Tài khoản hoặc quyền đã thay đổi.');
      } catch (e) { if (!controller.signal.aborted) { setData(null); setError(errorText(e)); } }
    }
    void load();
    return () => controller.abort();
  }, [accountId, relationshipId, page, refresh]);
  return <section className="panel" aria-label="Tiến độ trong phạm vi hướng dẫn">
    <h3>Tiến độ trong phạm vi hướng dẫn</h3>
    <button className="secondary" onClick={onClose}>Đóng tiến độ</button>
    <button className="secondary" onClick={() => { setData(null); setRefresh(x => x + 1); }}>Tải lại tiến độ</button>
    {error && <p role="alert">{error}</p>}
    {!data && !error && <p role="status">Đang tải...</p>}
    {data && <>
      <p>{data.alias} · {data.courseTitle}</p>
      <p>Chỉ các hoạt động đã ghi nhận của phiên bắt đầu từ lúc đồng ý chia sẻ. Thời gian trước khi có ghi nhận theo phiên không được ước tính.</p>
      {data.lessons.items.map(lesson => <article key={lesson.lessonId} className="panel">
        <h4>{lesson.title}</h4>
        <p>{lesson.completed ? 'Đã hoàn thành' : 'Chưa hoàn thành'} · {lesson.passed === null ? 'Chưa có kết quả chấm điểm' : lesson.passed ? 'Đạt' : 'Chưa đạt'}</p>
        <p>Điểm cao nhất: {lesson.bestScorePercent === null ? '—' : lesson.bestScorePercent.toLocaleString('vi-VN', { maximumFractionDigits: 2 }) + '%'}</p>
        <p>Thời gian học ghi nhận: {lesson.activeSeconds} giây</p>
        <p>Lần học gần nhất: {lesson.lastStudiedAt ? new Date(lesson.lastStudiedAt).toLocaleString('vi-VN') : '—'}</p>
      </article>)}
      <button disabled={page <= 1} onClick={() => { setData(null); setPage(x => x - 1); }}>Trang tiến độ trước</button>
      <button disabled={page * data.lessons.pageSize >= data.lessons.total} onClick={() => { setData(null); setPage(x => x + 1); }}>Trang tiến độ sau</button>
    </>}
  </section>;
}

export function GuidedRelationships({ accountId, teacher, showProgress = false, onStart }: { accountId: string; teacher: boolean; showProgress?: boolean; onStart?: (enrollment: string, lesson: string) => void }) {
  const path = teacher ? '/teacher/guidance/relationships' : '/guided/relationships';
  const [selectedProgress, setSelectedProgress] = useState<string | null>(null);
  const [data, setData] = useState<Page<Relationship> | null>(null);
  const [page, setPage] = useState(1);
  const [error, setError] = useState('');
  const [refresh, setRefresh] = useState(0);
  const [busy, setBusy] = useState(false);
  useEffect(() => {
    let active = true; setData(null); setError('');
    api<Page<Relationship>>(path + '?page=' + page).then(value => { if (active) setData(value); })
      .catch(e => { if (active) setError(errorText(e)); });
    return () => { active = false; };
  }, [path, accountId, page, refresh]);
  useEffect(() => {
    const revalidate = () => { setSelectedProgress(null); setData(null); setRefresh(x => x + 1); };
    window.addEventListener("focus", revalidate);
    return () => window.removeEventListener("focus", revalidate);
  }, [accountId]);
  useEffect(() => { setSelectedProgress(null); }, [accountId, showProgress, page, refresh]);
  async function end(event: FormEvent<HTMLFormElement>, item: Relationship) {
    event.preventDefault(); const d = new FormData(event.currentTarget); setSelectedProgress(null); setBusy(true); setError('');
    try {
      await api(path + '/' + item.id + '/end', { expectedAccountId: accountId, expectedRevision: item.revision, reason: d.get('reason') });
      setRefresh(x => x + 1);
    } catch (e) { setData(null); setError(errorText(e)); }
    finally { setBusy(false); }
  }
  return <section className="panel"><h2>{teacher ? 'Học viên hướng dẫn' : 'Khóa học với gia sư'}</h2>
    <button className="secondary" disabled={busy} onClick={() => { setSelectedProgress(null); setData(null); setRefresh(x => x + 1); }}>Tải lại quan hệ</button>
    {error && <p role="alert">{error}</p>}{!data && !error && <p role="status">Đang tải...</p>}
    {data && <>{data.items.length === 0 && <p>Chưa có quan hệ trong phạm vi.</p>}
      {data.items.map(item => <article className="panel" key={item.id}><h3>{item.courseTitle}</h3>
        <p>{teacher ? item.alias : item.teacherName} · {item.status}</p><p>Đăng ký: {new Date(item.activatedAt).toLocaleString('vi-VN')}</p>
        {item.endedAt && <p>Kết thúc: {new Date(item.endedAt).toLocaleString('vi-VN')} · {item.endReason}</p>}
        {!teacher && <ul>{item.lessons.map(l => <li key={l.id}>{l.title} <button className="secondary" onClick={() => onStart?.(item.enrollmentId,l.id)}>Học bài</button></li>)}</ul>}
        {teacher && showProgress && item.status === 'Active' && <button className="secondary" onClick={() => setSelectedProgress(item.id)}>Xem tiến độ</button>}
        {teacher && showProgress && selectedProgress === item.id && item.status === 'Active' &&
          <ScopedProgressPanel key={accountId + ':' + item.id} accountId={accountId} relationshipId={item.id} onClose={() => setSelectedProgress(null)} />}
        {item.status === 'Active' && <form onSubmit={e => void end(e,item)}>{teacher && <label>Lý do kết thúc<textarea name="reason" required maxLength={1000} /></label>}
          <button disabled={busy}>Kết thúc hướng dẫn</button></form>}
      </article>)}
      <button disabled={busy || page <= 1} onClick={() => setPage(x => x - 1)}>Trang trước</button>
      <button disabled={busy || page * data.pageSize >= data.total} onClick={() => setPage(x => x + 1)}>Trang sau</button>
    </>}
  </section>;
}
