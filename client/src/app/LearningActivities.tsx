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
export function LearningActivities({ session, busy, onSubmit, onAcknowledge }: {
  session: Session; busy: boolean;
  onSubmit: (exerciseId: string, answer: ActivityAnswer) => Promise<AnswerResult>;
  onAcknowledge: (blockId: string) => void;
}) {
  const activities = session.activities ?? (session.currentActivity ? [session.currentActivity] : []);
  return <div className="learning-activities">{activities.map(activity => {
    const attempt = session.latestAttempts?.find(item => item.exerciseId === activity.exerciseId);
    const finalized = session.mode === 'Test' && attempt !== undefined;
    const blockId = activity.type === 'Instruction' && activity.required ? activity.blockId : null;
    return <section key={activity.blockId ?? 'legacy'} aria-label={`Hoạt động ${activity.position}`}>
      <p className="muted">Hoạt động {activity.position}/{session.activityCount ?? activities.length}</p>
      <ActivityRenderer activity={viewOf(activity)} locked={finalized} onSubmit={busy ? undefined : onSubmit} />
      {blockId && (activity.acknowledgedAt
        ? <p role="status">Đã xác nhận hướng dẫn</p>
        : <button type="button" disabled={busy} onClick={() => onAcknowledge(blockId)}>Xác nhận đã đọc</button>)}
      {attempt && <p className="muted">Lần trả lời {attempt.attemptNumber}: {attempt.correct === null ? 'Đã ghi nhận' : attempt.correct ? 'Chính xác' : 'Chưa chính xác'}</p>}
    </section>;
  })}</div>;
}
