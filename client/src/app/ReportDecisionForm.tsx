import { useState } from 'react';
import type { FormEvent } from 'react';

// Presentation-only; no endpoint or persisted status contract until UC-17.
// The caller must mount this only for an authorized report detail and key it
// by actor/report/revision. Eligible assignees must come from a scoped API.
export type ReportDecisionAction = 'assign' | 'investigate' | 'resolve' | 'dismiss';
export type ReportDecisionInput = {
  action: ReportDecisionAction;
  revision: string;
  reason: string;
  outcome: string | null;
  assigneeId: string | null;
};
type Props = {
  revision: string;
  action: ReportDecisionAction;
  assignees: readonly { id: string; label: string }[];
  busy: boolean;
  onSubmit: (input: ReportDecisionInput) => void;
};

const labels: Record<ReportDecisionAction, string> = {
  assign: 'Phân công', investigate: 'Điều tra', resolve: 'Giải quyết', dismiss: 'Bác bỏ',
};

export function ReportDecisionForm({ revision, action, assignees, busy, onSubmit }: Props) {
  const [reason, setReason] = useState('');
  const [outcome, setOutcome] = useState('');
  const [assigneeId, setAssigneeId] = useState('');
  const terminal = action === 'resolve' || action === 'dismiss';
  const validAssignee = action !== 'assign' || assignees.some(a => a.id === assigneeId);
  const valid = reason.trim().length > 0 && reason.trim().length <= 2000
    && (!terminal || (outcome.trim().length > 0 && outcome.trim().length <= 2000))
    && validAssignee && revision.length > 0;

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy || !valid) return;
    onSubmit({
      action, revision, reason: reason.trim(),
      outcome: terminal ? outcome.trim() : null,
      assigneeId: action === 'assign' ? assigneeId : null,
    });
  }

  return <form onSubmit={submit}>
    <fieldset disabled={busy}>
      <legend>{labels[action]}</legend>
      {action === 'assign' && <label>Admin phụ trách
        <select required value={assigneeId} onChange={event => setAssigneeId(event.target.value)}>
          <option value="">Chọn Admin đủ điều kiện</option>
          {assignees.map(a => <option key={a.id} value={a.id}>{a.label}</option>)}
        </select>
      </label>}
      <label>Lý do
        <textarea required maxLength={2000} value={reason} onChange={event => setReason(event.target.value)} />
      </label>
      {terminal && <label>Kết quả xử lý
        <textarea required maxLength={2000} value={outcome} onChange={event => setOutcome(event.target.value)} />
      </label>}
      {terminal && <p>Quyết định kết thúc report; không thay đổi publication hoặc lịch sử học.</p>}
      <button type="submit" disabled={!valid || busy}>{busy ? 'Đang xử lý…' : labels[action]}</button>
    </fieldset>
  </form>;
}
