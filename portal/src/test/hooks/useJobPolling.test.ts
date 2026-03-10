import { describe, it, expect, vi, beforeEach, afterEach } from 'vitest';
import { renderHook, act } from '@testing-library/react';
import { useJobPolling } from '../../hooks/useJobPolling';
import { apiClient } from '../../services/apiClient';
import type { JobStatusResponse } from '../../types/api';

vi.mock('../../services/apiClient', () => ({
  apiClient: {
    getJobStatus: vi.fn(),
  },
}));

const mockGetJobStatus = vi.mocked(apiClient.getJobStatus);

function delay(ms: number) {
  return new Promise(resolve => setTimeout(resolve, ms));
}

describe('useJobPolling', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('starts in idle state', () => {
    const { result } = renderHook(() => useJobPolling());
    expect(result.current.status).toBeNull();
    expect(result.current.isPolling).toBe(false);
    expect(result.current.error).toBeNull();
    expect(result.current.attempts).toBe(0);
  });

  it('sets isPolling to true when startPolling is called', () => {
    const { result } = renderHook(() => useJobPolling());
    act(() => result.current.startPolling('job-123'));
    expect(result.current.isPolling).toBe(true);
  });

  it('polls the API and updates state on Completed', async () => {
    const completedStatus: JobStatusResponse = {
      jobId: 'job-123',
      jobType: 'Move',
      state: 'Completed',
      createdAt: new Date().toISOString(),
      updatedAt: new Date().toISOString(),
    };
    mockGetJobStatus.mockResolvedValueOnce(completedStatus);

    const { result } = renderHook(() =>
      useJobPolling({ initialIntervalMs: 50 }),
    );

    act(() => result.current.startPolling('job-123'));
    await act(async () => { await delay(150); });

    expect(mockGetJobStatus).toHaveBeenCalledWith('job-123');
    expect(result.current.isPolling).toBe(false);
    expect(result.current.status?.state).toBe('Completed');
  });

  it('stops polling when job reaches Failed state', async () => {
    const failedStatus: JobStatusResponse = {
      jobId: 'job-456',
      jobType: 'Delete',
      state: 'Failed',
      createdAt: new Date().toISOString(),
      updatedAt: new Date().toISOString(),
      error: { message: 'File not found' },
    };
    mockGetJobStatus.mockResolvedValueOnce(failedStatus);

    const { result } = renderHook(() =>
      useJobPolling({ initialIntervalMs: 50 }),
    );

    act(() => result.current.startPolling('job-456'));
    await act(async () => { await delay(150); });

    expect(result.current.isPolling).toBe(false);
    expect(result.current.status?.state).toBe('Failed');
  });

  it('sets error when API call fails', async () => {
    mockGetJobStatus.mockRejectedValueOnce(new Error('Network error'));

    const { result } = renderHook(() =>
      useJobPolling({ initialIntervalMs: 50 }),
    );

    act(() => result.current.startPolling('job-err'));
    await act(async () => { await delay(150); });

    expect(result.current.isPolling).toBe(false);
    expect(result.current.error).toBe('Network error');
  });

  it('stops polling when stopPolling is called', () => {
    const { result } = renderHook(() => useJobPolling());
    act(() => result.current.startPolling('job-stop'));
    expect(result.current.isPolling).toBe(true);
    act(() => result.current.stopPolling());
    expect(result.current.isPolling).toBe(false);
  });

  it('cleans up timer on unmount', async () => {
    mockGetJobStatus.mockResolvedValue({
      jobId: 'job-unmount',
      jobType: 'Move',
      state: 'Processing',
      createdAt: new Date().toISOString(),
      updatedAt: new Date().toISOString(),
    });

    const { result, unmount } = renderHook(() =>
      useJobPolling({ initialIntervalMs: 50 }),
    );

    act(() => result.current.startPolling('job-unmount'));
    unmount();
    // Should not throw or leak
  });
});
