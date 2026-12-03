// Presentational component only. The authorized workspace owns fetching,
// cancellation, actor changes and error handling after the shared contract is
// finalized. No placeholder records or guessed endpoint URLs.
export type ReportQueueRow = {
  id: string;
  targetKind: 'Course' | 'User';
  targetId: string;
  stage: 'Open' | 'Assigned' | 'Investigating' | 'Resolved' | 'Dismissed';
  revision: string;
  createdAt: string;
};

export type ReportQueuePage = {
  items: readonly ReportQueueRow[];
  total: number;
  page: number;
  pageSize: number;
};

const stages: Record<ReportQueueRow['stage'], string> = {
  Open: 'Mới', Assigned: 'Đã phân công', Investigating: 'Đang điều tra',
  Resolved: 'Đã giải quyết', Dismissed: 'Đã bác bỏ',
};

type QueueProps = {
  page: ReportQueuePage | null;
  loading: boolean;
  error: string | null;
  onPage: (page: number) => void;
  onSelect: (reportId: string) => void;
  onRetry: () => void;
};

function target(row: ReportQueueRow) {
  return row.targetKind === 'Course' ? 'Khóa học' : 'Tài khoản';
}

export function ReportQueueView({ page, loading, error, onPage, onSelect, onRetry }: QueueProps) {
  // Do not display stale records during a new fetch or after an error.
  if (loading) return <p role="status">Đang tải hàng chờ report…</p>;
  if (error) return <div><p role="alert">{error}</p><button type="button" onClick={onRetry}>Thử lại</button></div>;
  if (!page) return null;
  const pageCount = Math.min(1000, Math.max(1, Math.ceil(page.total / page.pageSize)));

  return <section aria-label="Hàng chờ xử lý report">
    <h2>Hàng chờ report</h2>
    {page.items.length === 0 ? <p>Không có report trong trang này.</p> :
      <ul>{page.items.map(row => <li key={row.id}>
        <strong>{target(row)}</strong> · {stages[row.stage]} · <time dateTime={row.createdAt}>{new Date(row.createdAt).toLocaleString('vi-VN')}</time>
        {' '}<button type="button" onClick={() => onSelect(row.id)} aria-label={'Xem report ' + row.id}>Chi tiết</button>
      </li>)}</ul>}
    <nav aria-label="Phân trang report">
      <button type="button" disabled={page.page <= 1} onClick={() => onPage(page.page - 1)}>Trang trước</button>
      <span aria-live="polite"> Trang {page.page} / {pageCount} · {page.total} report </span>
      <button type="button" disabled={page.page >= pageCount} onClick={() => onPage(page.page + 1)}>Trang sau</button>
    </nav>
  </section>;
}

type Detail = { report: ReportQueueRow; assignedAdminId: string | null; resolvedAt: string | null };

export function ReportDetailSummary({ detail }: { detail: Detail }) {
  const row = detail.report;
  const terminal = row.stage === 'Resolved' || row.stage === 'Dismissed';
  return <section aria-label="Chi tiết report">
    <h2>Chi tiết report</h2>
    <dl>
      <dt>Report</dt><dd>{row.id}</dd>
      <dt>Đối tượng</dt><dd>{target(row)} · {row.targetId}</dd>
      <dt>Trạng thái</dt><dd>{stages[row.stage]}</dd>
      <dt>Admin phụ trách</dt><dd>{detail.assignedAdminId ?? 'Chưa phân công'}</dd>
      <dt>Thời điểm tạo</dt><dd><time dateTime={row.createdAt}>{new Date(row.createdAt).toLocaleString('vi-VN')}</time></dd>
      {detail.resolvedAt && <><dt>Thời điểm kết thúc</dt><dd><time dateTime={detail.resolvedAt}>{new Date(detail.resolvedAt).toLocaleString('vi-VN')}</time></dd></>}
    </dl>
    {terminal && <p role="status">Report đã kết thúc, chỉ được xem.</p>}
  </section>;
}
