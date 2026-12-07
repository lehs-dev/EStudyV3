import { useCallback, useEffect, useRef, useState } from 'react';
import { api } from './shared/api';

export { api };

export async function academic(path, body, accountId, signal) {
  return api(path, body, signal, accountId);
}

export function useRemote(path, accountId) {
  const [state, setState] = useState({ value: null, error: '', loading: Boolean(path) });
  const generation = useRef(0);
  const reload = useCallback(async () => {
    const request = ++generation.current;
    if (!path) {
      setState({ value: null, error: '', loading: false });
      return null;
    }
    setState(current => ({ ...current, error: '', loading: true }));
    try {
      const value = await academic(path, undefined, accountId);
      if (request === generation.current) setState({ value, error: '', loading: false });
      return value;
    } catch (error) {
      if (request === generation.current) setState({ value: null, error: error.message, loading: false });
      throw error;
    }
  }, [path, accountId]);

  useEffect(() => {
    setState({ value: null, error: '', loading: Boolean(path) });
    reload().catch(() => {});
    return () => { generation.current++; };
  }, [reload]);

  return { ...state, reload };
}

export const demoPassword = 'EStudy!Demo26';
