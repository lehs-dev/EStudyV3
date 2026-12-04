import { useEffect, useRef, useState } from 'react';
import { api, ApiError } from '../shared/api';
import { LearningLink } from './LearningLink';
import type { NavigateLearning } from './LearningLink';
import type { LearningProfile } from './LearningProfilePage';
import type { ProgressEnrollment } from './ProgressPage';

export const learnerHomePath = '/learn/home';

type LearnerHome = {
  accountId: string;
  openSession: { sessionId: string; lessonTitle: string; status: 'Active' | 'Paused' } | null;
  dueVocabularyCount: number;
  pathSelection: { curriculumVersionId: string } | null;
  recentEnrollments: ProgressEnrollment[];
  totalXp: number;
  studyDay: { goalMinutes: number; activeSeconds: number; goalReached: boolean; streakDays: number };
};

const modules = [
  { href: '/', label: 'Khóa học' },
  { href: '/learn/grammar', label: 'Ngữ pháp' },
  { href: '/learn/vocabulary/collections', label: 'Bộ từ vựng' },
  { href: '/learn/dictionary', label: 'Từ điển' },
] as const;

export function LearnerHomePage({ accountId, profile, refreshKey, onNavigate, onUnauthorized }: {
  accountId: string;
  profile: LearningProfile;
  refreshKey: number;
  onNavigate: NavigateLearning;
  onUnauthorized: () => void;
}) {
  const [summary, setSummary] = useState<LearnerHome | null>(null);
  const [error, setError] = useState(false);
  const [reload, setReload] = useState(0);
  const heading = useRef<HTMLHeadingElement>(null);
  const unauthorized = useRef(onUnauthorized);
  unauthorized.current = onUnauthorized;

  useEffect(() => { heading.current?.focus(); }, []);
  useEffect(() => {
    const request = new AbortController();
    setSummary(null); setError(false);
    void api<LearnerHome>('/learner-home', undefined, request.signal).then(value => {
      if (request.signal.aborted) return;
      if (value.accountId !== accountId) { unauthorized.current(); return; }
      setSummary(value);
    }).catch(failure => {
      if (request.signal.aborted) return;
      if (failure instanceof ApiError && failure.status === 401) unauthorized.current();
      else setError(true);
    });
    return () => request.abort();
  }, [accountId, refreshKey, reload]);

  return <section className="learner-home" aria-labelledby="learner-home-title">
    <div className="hero">
      <h1 id="learner-home-title" ref={heading} tabIndex={-1}>Trang chủ học tập</h1>
      <p>Trình độ {profile.level}</p>
    </div>
    <h2>Hôm nay học gì?</h2>
    <nav className="home-modules" aria-label="Mô-đun học tập">
      {modules.map(module => <LearningLink key={module.href} href={module.href} onNavigate={onNavigate}>{module.label}</LearningLink>)}
    </nav>
    {error && <div className="panel">
      <p role="alert">Không tải được dữ liệu học tập.</p>
      <button type="button" className="secondary" onClick={() => setReload(value => value + 1)}>Thử lại</button>
    </div>}
    {!error && !summary && <p role="status">Đang tải dữ liệu học tập…</p>}
    {summary && <>
      <div className="home-work">
        <article className="panel">
          <h2>Mục tiêu hôm nay</h2>
          <p aria-label="Thời gian học hôm nay">{Math.floor(summary.studyDay.activeSeconds / 60)} phút {summary.studyDay.activeSeconds % 60} giây / {summary.studyDay.goalMinutes} phút</p>
          <progress aria-label="Tiến độ mục tiêu hôm nay" value={Math.min(summary.studyDay.activeSeconds, summary.studyDay.goalMinutes * 60)} max={summary.studyDay.goalMinutes * 60} />
          {summary.studyDay.goalReached && <p>Đã đạt mục tiêu hôm nay.</p>}
          <p>Chuỗi học tập · {summary.studyDay.streakDays} ngày</p>
        </article>
        <article className="panel">
          <h2>Tiếp tục học</h2>
          {summary.openSession ? <>
            <p>{summary.openSession.lessonTitle}</p>
            <LearningLink href={'/learn/session/' + encodeURIComponent(summary.openSession.sessionId)} onNavigate={onNavigate}>Mở phiên học</LearningLink>
          </> : <p>Chưa có phiên học đang mở.</p>}
        </article>
        <article className="panel">
          <h2>Ôn từ</h2>
          <p>{summary.dueVocabularyCount} từ đến hạn</p>
          <LearningLink href="/learn/vocabulary" onNavigate={onNavigate}>Mở kho từ và ôn tập</LearningLink>
        </article>
        <article className="panel">
          <h2>Lộ trình học tập</h2>
          {summary.pathSelection
            ? <LearningLink href={'/learn/paths/' + encodeURIComponent(summary.pathSelection.curriculumVersionId)} onNavigate={onNavigate}>Mở lộ trình đang học</LearningLink>
            : <LearningLink href="/learn/paths" onNavigate={onNavigate}>Chọn lộ trình</LearningLink>}
        </article>
      </div>
      <section className="panel" aria-labelledby="home-progress-title">
        <h2 id="home-progress-title">Tiến độ gần đây</h2>
        <p>{summary.totalXp.toLocaleString('vi-VN')} XP đã ghi nhận</p>
        {summary.recentEnrollments.length === 0 ? <p>Chưa ghi danh khóa học.</p> :
          <ul>{summary.recentEnrollments.map(enrollment => <li key={enrollment.enrollmentId}>
            <strong>{enrollment.courseTitle} · Phiên bản {enrollment.versionNumber}</strong>
            <p>{enrollment.completedLessons}/{enrollment.totalLessons} bài hoàn thành · Đã từng đạt {enrollment.passedLessons} bài</p>
          </li>)}</ul>}
        <LearningLink href="/learn/progress" onNavigate={onNavigate}>Xem tiến độ học tập</LearningLink>
      </section>
    </>}
  </section>;
}
