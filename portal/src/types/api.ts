export type JobState = 'Submitted' | 'Processing' | 'Completed' | 'Failed';

export interface JobAcceptedResponse {
  jobId: string;
  jobType: string;
  status: string;
  statusUrl: string;
}

export interface JobStatusResponse {
  jobId: string;
  jobType: string;
  state: JobState;
  createdAt: string;
  updatedAt: string;
  completedAt?: string;
  failedAt?: string;
  result?: Record<string, unknown>;
  error?: Record<string, unknown>;
}

export interface MoveRequest {
  sourcePath: string;
  destinationPath: string;
}

export interface CreateRequest {
  path: string;
  content?: string;
}

export interface UploadRequest {
  destinationPath: string;
  blobReference: string;
}

export interface DeleteRequest {
  path: string;
}

export interface ProblemDetails {
  type: string;
  title: string;
  status: number;
  errors?: Record<string, string[]>;
}
