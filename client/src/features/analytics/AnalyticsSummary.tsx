// UC-25 candidate display contract. Mount only in the authorized Teacher
// workspace after API/data integration. Never pass learner-level facts.
export type AnalyticsMetric = {
  numerator: number;
  denominator: number;
  ratePercent: number;
};

export type AnalyticsSummaryDto = {
  courseVersionId: string;
  periodStartUtc: string;
  periodEndUtc: string;
  metrics: { completion: AnalyticsMetric; error: AnalyticsMetric } | null;
};

type Props = { result: AnalyticsSummaryDto };

const format = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 2 });
const date = new Intl.DateTimeFormat('vi-VN', { timeZone: 'UTC', dateStyle: 'medium' });

export function AnalyticsSummary({ result }: Props) {
  const { metrics } = result;
  return (
    <section aria-label="Thống kê phiên bản">
      <h2>Thống kê phiên bản</h2>
      <p>{date.format(new Date(result.periodStartUtc))} – trước {date.format(new Date(result.periodEndUtc))} (UTC)</p>
      {metrics === null ? (
        <p role="status">Chưa có dữ liệu tổng hợp có thể hiển thị cho kỳ này.</p>
      ) : (
        <dl>
          <dt>Tỷ lệ hoàn thành phiên học</dt>
          <dd>{format.format(metrics.completion.ratePercent)}% ({format.format(metrics.completion.numerator)} / {format.format(metrics.completion.denominator)} phiên đã bắt đầu)</dd>
          <dt>Tỷ lệ kết quả sai</dt>
          <dd>{format.format(metrics.error.ratePercent)}% ({format.format(metrics.error.numerator)} / {format.format(metrics.error.denominator)} kết quả chấm cuối của phiên đã hoàn thành)</dd>
        </dl>
      )}
    </section>
  );
}
