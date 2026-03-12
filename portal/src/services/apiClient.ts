import type {
  JobAcceptedResponse,
  JobStatusResponse,
  MoveRequest,
  CreateRequest,
  UploadRequest,
  DeleteRequest,
  ProblemDetails,
} from '../types/api';

// ── Job History types ────────────────────────────────────────────────

export interface JobSummary {
  jobId: string;
  jobType: string;
  state: string;
  createdAt: string;
  updatedAt: string;
  completedAt?: string;
  failedAt?: string;
}

export interface ListJobsResponse {
  items: JobSummary[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface ClearAllJobsResponse {
  deletedCount: number;
}

const API_BASE = import.meta.env.VITE_API_BASE_URL ?? '';
const MAX_RETRIES = 2;
const RETRY_DELAY_MS = 500;

class ApiError extends Error {
  status: number;
  details: ProblemDetails;

  constructor(status: number, details: ProblemDetails) {
    super(details.title);
    this.name = 'ApiError';
    this.status = status;
    this.details = details;
  }
}

function isRetryable(status: number): boolean {
  return status >= 500 || status === 408 || status === 429;
}

async function sleep(ms: number): Promise<void> {
  return new Promise(resolve => setTimeout(resolve, ms));
}

async function request<T>(path: string, options: RequestInit = {}): Promise<T> {
  const correlationId = crypto.randomUUID();
  const headers: Record<string, string> = {
    'X-Correlation-ID': correlationId,
    ...options.headers as Record<string, string>,
  };

  // Only set Content-Type for requests that carry a body
  if (options.body) {
    headers['Content-Type'] = headers['Content-Type'] ?? 'application/json';
  }

  let lastError: Error | undefined;

  for (let attempt = 0; attempt <= MAX_RETRIES; attempt++) {
    if (attempt > 0) {
      await sleep(RETRY_DELAY_MS * Math.pow(2, attempt - 1));
    }

    let response: Response;
    try {
      response = await fetch(`${API_BASE}${path}`, { ...options, headers });
    } catch (err) {
      lastError = err instanceof Error ? err : new Error('Network error');
      if (attempt < MAX_RETRIES) continue;
      throw lastError;
    }

    if (!response.ok) {
      if (isRetryable(response.status) && attempt < MAX_RETRIES) {
        lastError = new Error(`HTTP ${response.status}`);
        continue;
      }

      const contentType = response.headers.get('Content-Type') ?? '';
      let details: ProblemDetails;
      if (contentType.includes('json')) {
        try {
          details = (await response.json()) as ProblemDetails;
        } catch {
          details = {
            type: 'about:blank',
            title: response.statusText || 'Request failed',
            status: response.status,
          };
        }
      } else {
        const text = await response.text().catch(() => '');
        details = {
          type: 'about:blank',
          title: text.slice(0, 200) || response.statusText || 'Request failed',
          status: response.status,
        };
      }
      throw new ApiError(response.status, details);
    }

    const contentType = response.headers.get('Content-Type') ?? '';
    if (!contentType.includes('json')) {
      throw new Error(`Unexpected Content-Type: ${contentType}`);
    }

    return response.json() as Promise<T>;
  }

  throw lastError ?? new Error('Request failed after retries');
}

export const apiClient = {
  moveFile: (req: MoveRequest) =>
    request<JobAcceptedResponse>('/api/files/move', {
      method: 'POST',
      body: JSON.stringify(req),
    }),

  createFile: (req: CreateRequest) =>
    request<JobAcceptedResponse>('/api/files/create', {
      method: 'POST',
      body: JSON.stringify(req),
    }),

  uploadFile: (req: UploadRequest) =>
    request<JobAcceptedResponse>('/api/files/upload', {
      method: 'POST',
      body: JSON.stringify(req),
    }),

  deleteFile: (req: DeleteRequest) =>
    request<JobAcceptedResponse>('/api/files/delete', {
      method: 'POST',
      body: JSON.stringify(req),
    }),

  getJobStatus: (jobId: string) =>
    request<JobStatusResponse>(`/api/jobs/${jobId}/status`),
};

// ── Job History API functions ─────────────────────────────────────────

export async function listJobs(page = 1, pageSize = 100, state?: string): Promise<ListJobsResponse> {
  const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
  if (state) params.append('state', state);
  return request<ListJobsResponse>(`/api/jobs?${params}`);
}

export async function clearAllJobs(): Promise<ClearAllJobsResponse> {
  return request<ClearAllJobsResponse>('/api/jobs', { method: 'DELETE' });
}

export { ApiError };
