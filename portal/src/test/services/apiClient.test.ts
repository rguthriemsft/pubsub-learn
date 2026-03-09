import { describe, it, expect, vi, beforeEach, afterEach } from 'vitest';
import { apiClient, ApiError } from '../../services/apiClient';

describe('apiClient', () => {
  beforeEach(() => {
    vi.stubGlobal('fetch', vi.fn());
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('sends POST request for moveFile', async () => {
    const mockResponse = {
      ok: true,
      json: () => Promise.resolve({ jobId: 'abc-123', statusUrl: '/api/jobs/abc-123/status' }),
    };
    vi.mocked(fetch).mockResolvedValueOnce(mockResponse as Response);

    const result = await apiClient.moveFile({
      sourcePath: '/a/b.txt',
      destinationPath: '/c/d.txt',
    });

    expect(fetch).toHaveBeenCalledOnce();
    const [url, options] = vi.mocked(fetch).mock.calls[0];
    expect(url).toContain('/api/files/move');
    expect((options as RequestInit).method).toBe('POST');
    expect(result.jobId).toBe('abc-123');
  });

  it('sends POST request for deleteFile', async () => {
    const mockResponse = {
      ok: true,
      json: () => Promise.resolve({ jobId: 'del-456', statusUrl: '/api/jobs/del-456/status' }),
    };
    vi.mocked(fetch).mockResolvedValueOnce(mockResponse as Response);

    const result = await apiClient.deleteFile({ sourcePath: '/x/y.txt' });
    expect(result.jobId).toBe('del-456');
  });

  it('sends GET request for getJobStatus', async () => {
    const mockResponse = {
      ok: true,
      json: () =>
        Promise.resolve({
          jobId: 'status-789',
          operationType: 'Move',
          state: 'Processing',
          createdAt: '2025-01-01T00:00:00Z',
        }),
    };
    vi.mocked(fetch).mockResolvedValueOnce(mockResponse as Response);

    const result = await apiClient.getJobStatus('status-789');
    const [url] = vi.mocked(fetch).mock.calls[0];
    expect(url).toContain('/api/jobs/status-789/status');
    expect(result.state).toBe('Processing');
  });

  it('includes X-Correlation-ID header in requests', async () => {
    const mockResponse = {
      ok: true,
      json: () => Promise.resolve({ jobId: 'corr-test', statusUrl: '/api/jobs/corr-test/status' }),
    };
    vi.mocked(fetch).mockResolvedValueOnce(mockResponse as Response);

    await apiClient.moveFile({ sourcePath: '/a', destinationPath: '/b' });
    const headers = (vi.mocked(fetch).mock.calls[0][1] as RequestInit).headers as Record<string, string>;
    expect(headers['X-Correlation-ID']).toBeDefined();
    expect(headers['X-Correlation-ID']).toMatch(
      /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/,
    );
  });

  it('throws ApiError on non-ok response', async () => {
    const problemDetails = {
      type: 'https://tools.ietf.org/html/rfc9110#section-15.5.5',
      title: 'Not Found',
      status: 404,
    };
    const mockResponse = {
      ok: false,
      status: 404,
      json: () => Promise.resolve(problemDetails),
    };
    vi.mocked(fetch).mockResolvedValueOnce(mockResponse as Response);

    await expect(apiClient.getJobStatus('missing')).rejects.toThrow(ApiError);
  });
});
