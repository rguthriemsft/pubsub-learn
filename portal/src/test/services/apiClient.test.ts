import { describe, it, expect, vi, beforeEach, afterEach } from 'vitest';
import { apiClient, ApiError } from '../../services/apiClient';

function mockHeaders(contentType = 'application/json') {
  return { get: (name: string) => (name.toLowerCase() === 'content-type' ? contentType : null) };
}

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
      headers: mockHeaders(),
      json: () => Promise.resolve({ jobId: 'abc-123', statusUrl: '/api/jobs/abc-123/status' }),
    };
    vi.mocked(fetch).mockResolvedValueOnce(mockResponse as unknown as Response);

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
      headers: mockHeaders(),
      json: () => Promise.resolve({ jobId: 'del-456', statusUrl: '/api/jobs/del-456/status' }),
    };
    vi.mocked(fetch).mockResolvedValueOnce(mockResponse as unknown as Response);

    const result = await apiClient.deleteFile({ path: '/x/y.txt' });
    expect(result.jobId).toBe('del-456');
  });

  it('sends GET request for getJobStatus', async () => {
    const mockResponse = {
      ok: true,
      headers: mockHeaders(),
      json: () =>
        Promise.resolve({
          jobId: 'status-789',
          operationType: 'Move',
          state: 'Processing',
          createdAt: '2025-01-01T00:00:00Z',
        }),
    };
    vi.mocked(fetch).mockResolvedValueOnce(mockResponse as unknown as Response);

    const result = await apiClient.getJobStatus('status-789');
    const [url] = vi.mocked(fetch).mock.calls[0];
    expect(url).toContain('/api/jobs/status-789/status');
    expect(result.state).toBe('Processing');
  });

  it('includes X-Correlation-ID header in requests', async () => {
    const mockResponse = {
      ok: true,
      headers: mockHeaders(),
      json: () => Promise.resolve({ jobId: 'corr-test', statusUrl: '/api/jobs/corr-test/status' }),
    };
    vi.mocked(fetch).mockResolvedValueOnce(mockResponse as unknown as Response);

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
      statusText: 'Not Found',
      headers: mockHeaders('application/problem+json'),
      json: () => Promise.resolve(problemDetails),
    };
    vi.mocked(fetch).mockResolvedValueOnce(mockResponse as unknown as Response);

    await expect(apiClient.getJobStatus('missing')).rejects.toThrow(ApiError);
  });

  it('retries on 5xx errors', async () => {
    const failResponse = {
      ok: false,
      status: 500,
      statusText: 'Internal Server Error',
      headers: mockHeaders(),
      json: () => Promise.resolve({ type: 'about:blank', title: 'Error', status: 500 }),
      text: () => Promise.resolve('Error'),
    };
    const successResponse = {
      ok: true,
      headers: mockHeaders(),
      json: () => Promise.resolve({ jobId: 'retry-ok', statusUrl: '/api/jobs/retry-ok/status' }),
    };
    vi.mocked(fetch)
      .mockResolvedValueOnce(failResponse as unknown as Response)
      .mockResolvedValueOnce(successResponse as unknown as Response);

    const result = await apiClient.getJobStatus('retry-test');
    expect(result.jobId).toBe('retry-ok');
    expect(fetch).toHaveBeenCalledTimes(2);
  });

  it('validates response content-type', async () => {
    const htmlResponse = {
      ok: true,
      headers: mockHeaders('text/html'),
      json: () => Promise.resolve({}),
    };
    vi.mocked(fetch).mockResolvedValueOnce(htmlResponse as unknown as Response);

    await expect(apiClient.getJobStatus('ct-test')).rejects.toThrow('Unexpected Content-Type');
  });
});
