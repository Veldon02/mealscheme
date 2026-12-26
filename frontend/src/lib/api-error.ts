type ApiErrorDetails = {
  status?: number;
  correlationId?: string;
  cause?: unknown;
};

/** A request that failed. It has no status when there was no response. */
export class ApiError extends Error {
  override readonly name = 'ApiError';
  readonly status: number | undefined;
  readonly correlationId: string | undefined;

  constructor({ status, correlationId, cause }: ApiErrorDetails) {
    super(status === undefined ? 'No response from the API' : `The API answered with status ${status}`, { cause });
    this.status = status;
    this.correlationId = correlationId;
  }
}
