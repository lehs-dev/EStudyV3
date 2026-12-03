import { useRef, useState } from 'react';
import { api, ApiError } from '../shared/api';
import type { AnswerResult, Session, SessionActivity } from '../shared/api';
import { ActivityRenderer } from '../shared/ActivityRenderer';
import type { ActivityAnswer, ActivityView } from '../shared/ActivityRenderer';

function viewOf(activity: SessionActivity): ActivityView {
  const type = activity.type === 'Instruction' ? 'instruction' : activity.schemaVersion.split('/')[0];
  return { id: activity.blockId ?? 'legacy', position: activity.position, type, schemaVersion: activity.schemaVersion,
    exerciseId: activity.exerciseId, evaluatorVersion: activity.evaluatorVersion,
    text: activity.type === 'Instruction' ? activity.payload.text : activity.payload.prompt,
    options: activity.payload.options, blankCount: activity.payload.prompt?.match(/___/g)?.length,
    maxPoints: activity.maxPoints, required: activity.required };
}
export function LearningActivities({ session, onUpdated, onUnauthorized }: {
  session: Session; onUpdated: (value: Session) => void; onUnauthorized: () => void;
}) {
  const latest = useRef(session);
  latest.current = session;
  const pending = useRef(false);
  const [busy, setBusy] = useState(false);
  const [notice, setNotice] = useState('');
  const retry = useRef<{ intent: string; key: string } | null>(null);
  const refresh = async () => {
    const refreshed = await api<Session>(`/sessions/${session.id}`);
    latest.current = refreshed;
    onUpdated(refreshed);
    return refreshed;
  };
  const submit = async (exerciseId: string, answer: ActivityAnswer) => {
    if (pending.current || latest.current.status !== 'Active') throw new Error('Phiên học không sẵn sàng.');
    pending.current = true; setBusy(true); setNotice('');
    const revision = latest.current.revision;
    const intent = JSON.stringify({ exerciseId, revision, answer });
    if (retry.current?.intent !== intent) retry.current = { intent, key: crypto.randomUUID() };
    const requestKey = retry.current.key;
    try {
      const result = await api<AnswerResult>(`/sessions/${session.id}/answers`, { exerciseId, revision, requestKey, answer });
      retry.current = null;
      const next = { ...latest.current, revision: result.revision, lastActivityAt: result.occurredAt,
        latestAttempts: [...(latest.current.latestAttempts ?? []).filter(a => a.exerciseId !== exerciseId), result] };
      latest.current = next; onUpdated(next);
      return result;
    } catch (e) {
      if (e instanceof ApiError && e.status === 401) onUnauthorized();
      if (e instanceof ApiError && e.status === 409) {
        retry.current = null;
        try { await refresh(); } catch { /* preserve conflict; do not retry intent */ }
        throw new Error('Phiên học đã thay đổi. Kiểm tra lại trạng thái rồi gửi câu trả lời mới.');
      }
      if (e instanceof ApiError && e.status < 500) retry.current = null;
      throw e;
    } finally { pending.current = false; setBusy(false); }
  };
  const resume = async () => {
    if (pending.current) return;
    pending.current = true; setBusy(true); setNotice('');
    try { const resumed = await api<Session>(`/sessions/${session.id}/resume`, { revision: latest.current.revision }); latest.current = resumed; retry.current = null; onUpdated(resumed); }
    catch (e) {
      if (e instanceof ApiError && e.status === 401) onUnauthorized();
      else { setNotice(e instanceof Error ? e.message : 'Không thể tiếp tục phiên.'); if (e instanceof ApiError && e.status === 409) await refresh().catch(() => {}); }
    } finally { pending.current = false; setBusy(false); }
  };
  const activities = session.activities ?? (session.currentActivity ? [session.currentActivity] : []);
  return <>
    {session.status === 'Paused' && <button disabled={busy} onClick={() => void resume()}>Tiếp tục phiên học</button>}
    {notice && <p role="alert">{notice}</p>}
    {activities.map(activity => {
      const attempt = session.latestAttempts?.find(item => item.exerciseId === activity.exerciseId);
      const finalized = session.mode === 'Test' && attempt !== undefined;
      return <section key={activity.blockId ?? 'legacy'} aria-label={`Hoạt động ${activity.position}`}>
        <p className="muted">Hoạt động {activity.position}/{session.activityCount ?? activities.length}</p>
        <ActivityRenderer activity={viewOf(activity)} locked={finalized}
          onSubmit={session.status === 'Active' && !busy ? submit : undefined} />
        {attempt && <p className="muted">Lần trả lời {attempt.attemptNumber}: {attempt.correct === null ? 'Đã ghi nhận' : attempt.correct ? 'Chính xác' : 'Chưa chính xác'}</p>}
      </section>;
    })}
  </>;
}
