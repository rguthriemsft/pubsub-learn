import { useState, useEffect, useCallback, useRef, useMemo } from 'react';
import type { JobSummary } from '../services/apiClient';
import { listJobs, clearAllJobs } from '../services/apiClient';

export type TimeFilter = '30m' | '60m' | 'all';

const TIME_FILTER_MS: Record<TimeFilter, number | null> = {
  '30m': 30 * 60 * 1000,
  '60m': 60 * 60 * 1000,
  all: null,
};

const POLL_INTERVAL_MS = 5000;

interface UseJobHistoryResult {
  jobs: JobSummary[];
  filteredJobs: JobSummary[];
  totalCount: number;
  loading: boolean;
  error: string | null;
  refresh: () => void;
  clearAll: () => Promise<void>;
  isClearing: boolean;
}

export function useJobHistory(timeFilter: TimeFilter): UseJobHistoryResult {
  const [jobs, setJobs] = useState<JobSummary[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [isClearing, setIsClearing] = useState(false);

  const timerRef = useRef<ReturnType<typeof setInterval> | undefined>(undefined);
  // Track whether this is the first load vs. a background refresh
  const initialLoadDone = useRef(false);

  const fetchJobs = useCallback(async (isBackground = false) => {
    // Only show loading spinner for the initial fetch, not background refreshes
    if (!isBackground) setLoading(true);
    setError(null);

    try {
      const response = await listJobs();
      setJobs(response.items);
      setTotalCount(response.totalCount);
      initialLoadDone.current = true;
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to fetch jobs.');
    } finally {
      if (!isBackground) setLoading(false);
    }
  }, []);

  // Initial fetch + auto-refresh interval
  useEffect(() => {
    fetchJobs(false);

    timerRef.current = setInterval(() => {
      fetchJobs(true);
    }, POLL_INTERVAL_MS);

    return () => {
      if (timerRef.current) clearInterval(timerRef.current);
    };
  }, [fetchJobs]);

  const refresh = useCallback(() => {
    fetchJobs(false);
  }, [fetchJobs]);

  const clearAll = useCallback(async () => {
    setIsClearing(true);
    try {
      await clearAllJobs();
      await fetchJobs(false);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to clear jobs.');
    } finally {
      setIsClearing(false);
    }
  }, [fetchJobs]);

  // Client-side time filtering
  const filteredJobs = useMemo(() => {
    const thresholdMs = TIME_FILTER_MS[timeFilter];
    if (thresholdMs === null) return jobs;

    const cutoff = Date.now() - thresholdMs;
    return jobs.filter((job) => new Date(job.createdAt).getTime() >= cutoff);
  }, [jobs, timeFilter]);

  return {
    jobs,
    filteredJobs,
    totalCount,
    loading,
    error,
    refresh,
    clearAll,
    isClearing,
  };
}
