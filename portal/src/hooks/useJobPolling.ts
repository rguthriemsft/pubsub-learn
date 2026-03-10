import { useCallback, useEffect, useRef, useState } from 'react';
import type { JobStatusResponse } from '../types/api';
import { apiClient } from '../services/apiClient';

interface UseJobPollingOptions {
  initialIntervalMs?: number;
  maxIntervalMs?: number;
  maxAttempts?: number;
  wallClockTimeoutMs?: number;
}

interface PollingState {
  status: JobStatusResponse | null;
  isPolling: boolean;
  error: string | null;
  attempts: number;
}

export function useJobPolling(options: UseJobPollingOptions = {}) {
  const {
    initialIntervalMs = 1000,
    maxIntervalMs = 10000,
    maxAttempts = 60,
    wallClockTimeoutMs = 300000,
  } = options;

  const [state, setState] = useState<PollingState>({
    status: null,
    isPolling: false,
    error: null,
    attempts: 0,
  });

  const timerRef = useRef<ReturnType<typeof setTimeout> | undefined>(undefined);
  const jobIdRef = useRef<string | null>(null);
  const attemptRef = useRef<number>(0);
  const startTimeRef = useRef<number>(0);

  const stopPolling = useCallback(() => {
    if (timerRef.current) {
      clearTimeout(timerRef.current);
      timerRef.current = undefined;
    }
    jobIdRef.current = null;
    attemptRef.current = 0;
    setState(prev => ({ ...prev, isPolling: false }));
  }, []);

  const poll = useCallback(
    async (jobId: string, interval: number) => {
      if (jobIdRef.current !== jobId) return;

      try {
        const status = await apiClient.getJobStatus(jobId);
        attemptRef.current++;

        setState({
          status,
          isPolling: status.state !== 'Completed' && status.state !== 'Failed',
          error: null,
          attempts: attemptRef.current,
        });

        if (status.state === 'Completed' || status.state === 'Failed') {
          jobIdRef.current = null;
          return;
        }

        if (attemptRef.current >= maxAttempts || Date.now() - startTimeRef.current >= wallClockTimeoutMs) {
          setState(prev => ({
            ...prev,
            isPolling: false,
            error: 'Polling timed out — maximum attempts reached.',
          }));
          jobIdRef.current = null;
          return;
        }

        const nextInterval = Math.min(interval * 1.5, maxIntervalMs);
        timerRef.current = setTimeout(() => poll(jobId, nextInterval), nextInterval);
      } catch (err) {
        setState(prev => ({
          ...prev,
          isPolling: false,
          error: err instanceof Error ? err.message : 'Failed to poll job status.',
        }));
        jobIdRef.current = null;
      }
    },
    [maxAttempts, maxIntervalMs, wallClockTimeoutMs],
  );

  const startPolling = useCallback(
    (jobId: string) => {
      stopPolling();
      jobIdRef.current = jobId;
      attemptRef.current = 0;
      startTimeRef.current = Date.now();
      setState({ status: null, isPolling: true, error: null, attempts: 0 });
      timerRef.current = setTimeout(() => poll(jobId, initialIntervalMs), initialIntervalMs);
    },
    [stopPolling, poll, initialIntervalMs],
  );

  useEffect(() => {
    return () => {
      if (timerRef.current) clearTimeout(timerRef.current);
    };
  }, []);

  return { ...state, startPolling, stopPolling };
}
