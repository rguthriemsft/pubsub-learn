import type {
  JobAcceptedResponse,
  JobStatusResponse,
  MoveRequest,
  CreateRequest,
  UploadRequest,
  DeleteRequest,
  ProblemDetails,
} from '../types/api';

const API_BASE = import.meta.env.VITE_API_BASE_URL ?? '';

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

async function request<T>(path: string, options: RequestInit = {}): Promise<T> {
  const correlationId = crypto.randomUUID();
  const response = await fetch(`${API_BASE}${path}`, {
    ...options,
    headers: {
      'Content-Type': 'application/json',
      'X-Correlation-ID': correlationId,
      ...options.headers,
    },
  });

  if (!response.ok) {
    let details: ProblemDetails;
    try {
      details = (await response.json()) as ProblemDetails;
    } catch {
      details = {
        type: 'about:blank',
        title: response.statusText || 'Request failed',
        status: response.status,
      };
    }
    throw new ApiError(response.status, details);
  }

  return response.json() as Promise<T>;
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

export { ApiError };
