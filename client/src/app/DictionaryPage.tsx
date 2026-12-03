import { useEffect, useRef, useState } from 'react';
import type { FormEvent } from 'react';
import { api, ApiError } from '../shared/api';

// Mirrors UC-10 VocabularyEntryDto and LearnerVocabularyDto. Do not own a second bank.
type Sense = { id: string; displayTerm: string; languageCode: string; senseKey: string; meaning: string; partOfSpeech: string | null; ipa: string | null; example: string | null; source: string; licenseCode: string; attribution: string; audioUrl: string | null; audioAccent: string | null; audioSource: string | null; audioLicenseCode: string | null; audioAttribution: string | null };
type SearchPage = { accountId: string; items: Sense[]; hasMore: boolean };
type SavedItem = { id: string; entryId: string; stage: number; dueAt: string; addedAt: string; policyVersion: string; isSuspended: boolean; revision: string };

export function DictionaryPage({ accountId, onUnauthorized }: { accountId: string; onUnauthorized: () => void }) {
  const [query, setQuery] = useState('');
  const [result, setResult] = useState<SearchPage | null>(null);
  const [detail, setDetail] = useState<Sense | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [audioError, setAudioError] = useState(false);
  const request = useRef<AbortController | null>(null);
  const writing = useRef(false);
  useEffect(() => () => request.current?.abort(), []);

  async function load<T>(path: string, accept: (value: T) => void, body?: object) {
    request.current?.abort();
    const controller = new AbortController();
    request.current = controller;
    setBusy(true);
    setError('');
    setNotice('');
    try {
      const value = await api<T>(path, body, controller.signal);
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
    if (writing.current) return;
    setResult(null);
    setDetail(null);
    void load<SearchPage>('/dictionary?' + new URLSearchParams({ q: query, limit: '20' }), value => {
      if (value.accountId !== accountId) throw new Error('Tài khoản đã thay đổi. Hãy tải lại.');
      setResult(value);
    });
  }

  function open(id: string) {
    if (writing.current) return;
    setDetail(null);
    setAudioError(false);
    void load<Sense>('/dictionary/' + encodeURIComponent(id), value => {
      if (value.id !== id) throw new Error('Phản hồi không đúng mục từ.');
      setDetail(value);
    });
  }

  async function save() {
    if (!detail || writing.current || busy) return;
    const id = detail.id;
    writing.current = true;
    try {
      // Exact UC-10 command: expectedAccountId is a stale-tab precondition,
      // not authority over the bank. Server owns idempotency and the transaction.
      await load<SavedItem>('/vocabulary/' + encodeURIComponent(id) + '/add', item => {
        if (item.entryId !== id) throw new Error('Phản hồi không đúng mục từ.');
        setNotice('Đã lưu đúng nghĩa này vào kho cá nhân.');
      }, { expectedAccountId: accountId });
    } finally {
      writing.current = false;
    }
  }

  return <section aria-label="Từ điển">
    <h2>Từ điển</h2>
    <form className="panel" onSubmit={search}>
      <label>Tra từ<input type="search" value={query} onChange={e => setQuery(e.target.value)} required maxLength={200} /></label>
      <button disabled={busy}>Tra cứu</button>
    </form>
    {busy && <p role="status">Đang xử lý…</p>}
    {error && <p role="alert" className="error">{error}</p>}
    {notice && <p role="status" className="notice">{notice}</p>}
    {result && result.items.length === 0 && <p role="status">Không tìm thấy từ phù hợp.</p>}
    {result && result.items.length > 0 && <ul>{result.items.map(item =>
      <li key={item.id}><button type="button" className="secondary" disabled={busy} onClick={() => open(item.id)}>{item.displayTerm} — {item.meaning}</button></li>)}</ul>}
    {result?.hasMore && <p>Chỉ hiển thị tối đa 20 nghĩa. Hãy thu hẹp từ khóa.</p>}
    {detail && <article className="panel">
      <h3>{detail.displayTerm}</h3>
      {detail.partOfSpeech && <p>{detail.partOfSpeech}</p>}
      <p>{detail.meaning}</p>
      {detail.ipa && <p>IPA: {detail.ipa}</p>}
      {detail.example && <p>{detail.example}</p>}
      {detail.audioUrl && !audioError ? <>
        <audio key={detail.id} controls preload="none" src={detail.audioUrl} onError={() => setAudioError(true)} aria-label="Phát âm" />
        <p>{detail.audioAccent} · {detail.audioAttribution} · {detail.audioLicenseCode} · {detail.audioSource}</p>
      </> : <p>Chưa có audio. {detail.ipa ? 'Bạn có thể xem IPA ở trên.' : 'Chưa có IPA.'}</p>}
      <p>Nguồn: {detail.source} · {detail.licenseCode} · {detail.attribution}</p>
      <button type="button" disabled={busy} onClick={() => void save()}>Lưu vào kho từ</button>
    </article>}
  </section>;
}
