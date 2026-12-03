import { useEffect, useRef, useState } from 'react';
import type { FormEvent } from 'react';
import { api, ApiError } from '../shared/api';

type Audio = { path: string; accent: string; attribution: string; licenseCode: string };
type Sense = { entryId: string; displayTerm: string; meaning: string; partOfSpeech: string | null; ipa: string | null; example: string | null; source: string; licenseCode: string; attribution: string; audio: Audio | null };
type SearchPage = { items: Sense[]; hasMore: boolean };

export function DictionaryPage({ onUnauthorized }: { onUnauthorized: () => void }) {
  const [query, setQuery] = useState('');
  const [result, setResult] = useState<SearchPage | null>(null);
  const [detail, setDetail] = useState<Sense | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [audioError, setAudioError] = useState(false);
  const request = useRef<AbortController | null>(null);
  useEffect(() => () => request.current?.abort(), []);

  async function load<T>(path: string, accept: (value: T) => void) {
    request.current?.abort();
    const controller = new AbortController();
    request.current = controller;
    setBusy(true);
    setError('');
    try {
      const value = await api<T>(path, undefined, controller.signal);
      if (!controller.signal.aborted) accept(value);
    } catch (e) {
      if (!controller.signal.aborted) {
        if (e instanceof ApiError && e.status === 401) onUnauthorized();
        else setError(e instanceof Error ? e.message : 'Không tải được từ điển.');
      }
    } finally {
      if (!controller.signal.aborted) setBusy(false);
    }
  }

  function search(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    setResult(null);
    setDetail(null);
    void load<SearchPage>('/dictionary?' + new URLSearchParams({ q: query, limit: '20' }), setResult);
  }

  function open(id: string) {
    setDetail(null);
    setAudioError(false);
    void load<Sense>('/dictionary/' + encodeURIComponent(id), setDetail);
  }

  return <section aria-label="Từ điển">
    <h2>Từ điển</h2>
    <form className="panel" onSubmit={search}>
      <label>Tra từ<input type="search" value={query} onChange={e => setQuery(e.target.value)} required maxLength={200} /></label>
      <button disabled={busy}>Tra cứu</button>
    </form>
    {busy && <p role="status">Đang tra cứu…</p>}
    {error && <p role="alert" className="error">{error}</p>}
    {result && result.items.length === 0 && <p role="status">Không tìm thấy từ phù hợp.</p>}
    {result && result.items.length > 0 && <ul>{result.items.map(item =>
      <li key={item.entryId}><button type="button" className="secondary" disabled={busy} onClick={() => open(item.entryId)}>{item.displayTerm} — {item.meaning}</button></li>)}</ul>}
    {result?.hasMore && <p>Chỉ hiển thị tối đa 20 nghĩa. Hãy thu hẹp từ khóa.</p>}
    {detail && <article className="panel">
      <h3>{detail.displayTerm}</h3>
      {detail.partOfSpeech && <p>{detail.partOfSpeech}</p>}
      <p>{detail.meaning}</p>
      {detail.ipa && <p>IPA: {detail.ipa}</p>}
      {detail.example && <p>{detail.example}</p>}
      {detail.audio && !audioError ? <>
        <audio controls preload="none" src={detail.audio.path} onError={() => setAudioError(true)} aria-label="Phát âm" />
        <p>{detail.audio.accent} · {detail.audio.attribution} · {detail.audio.licenseCode}</p>
      </> : <p>Chưa có audio. {detail.ipa ? 'Bạn có thể xem IPA ở trên.' : 'Chưa có IPA.'}</p>}
      <p>Nguồn: {detail.source} · {detail.licenseCode} · {detail.attribution}</p>
      <button disabled title="Chờ tích hợp kho UC-10">Lưu vào kho từ</button>
      <p className="muted">Chưa thể lưu: đang chờ tích hợp kho từ UC-10.</p>
    </article>}
  </section>;
}
