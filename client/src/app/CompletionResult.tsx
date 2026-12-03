// Presentation only. The complete endpoint must supply the committed result;
// neither the form nor a locally rounded score may decide pass or completion.
export type CompletionResultData = Readonly<{
  earnedPoints: number;
  maxPoints: number;
  scorePercent: number | null;
  passed: boolean | null;
}>;

export function CompletionResult({ result }: { result: CompletionResultData }) {
  const assessment = result.passed === null
    ? 'Không có điểm đánh giá'
    : result.passed ? 'Đạt' : 'Chưa đạt';
  return <section aria-label="Kết quả hoàn thành">
    <article className="panel" role="status">
      <h2>Đã hoàn thành bài học</h2>
      <p>{assessment}</p>
      {result.scorePercent !== null &&
        <p>Điểm: {result.earnedPoints} / {result.maxPoints} ({result.scorePercent}%)</p>}
    </article>
  </section>;
}
