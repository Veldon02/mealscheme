import { env } from '@/config/env';
import { ApiError } from '@/lib/api-error';

const TIMEOUT_MS = 60_000;

/** The one place that calls fetch. The generated client sends every request through it (ARC-3). */
export async function apiFetch<T>(url: string, init: RequestInit = {}): Promise<T> {
  const { response, body } = await send(url, init);
  if (!response.ok) {
    throw new ApiError({ status: response.status, correlationId: readCorrelationId(body) });
  }

  return JSON.parse(body) as T;
}

async function send(url: string, init: RequestInit) {
  // Not AbortSignal.timeout(), because fake timers can't move it forward in a test.
  const timeout = new AbortController();
  const timer = setTimeout(() => timeout.abort(), TIMEOUT_MS);
  const signal = init.signal ? AbortSignal.any([init.signal, timeout.signal]) : timeout.signal;

  try {
    const response = await fetch(env.apiOrigin + url, { ...init, signal });
    // Read inside the try, because the connection can also drop or time out halfway through the body.
    return { response, body: await response.text() };
  } catch (error) {
    if (init.signal?.aborted) {
      throw error;
    }

    throw new ApiError({ cause: error });
  } finally {
    clearTimeout(timer);
  }
}

/** Problem Details carry the id (ARC-2). An error page from the hosting platform is not JSON and has none. */
function readCorrelationId(body: string): string | undefined {
  try {
    const { correlationId } = JSON.parse(body) as { correlationId?: unknown };
    return typeof correlationId === 'string' ? correlationId : undefined;
  } catch {
    return undefined;
  }
}
