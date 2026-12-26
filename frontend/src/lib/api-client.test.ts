import { delay, http, HttpResponse } from 'msw';
import { describe, expect, it, vi } from 'vitest';
import { env } from '@/config/env';
import { apiFetch } from '@/lib/api-client';
import { ApiError } from '@/lib/api-error';
import { server } from '@/testing/server';

const url = `${env.apiOrigin}/api/things`;

describe('apiFetch', () => {
  it('returns the body of a successful response', async () => {
    server.use(http.get(url, () => HttpResponse.json({ name: 'Lasagna' })));

    const body = await apiFetch('/api/things');

    expect(body).toEqual({ name: 'Lasagna' });
  });

  it('throws the status and correlation id of a Problem Details response', async () => {
    server.use(http.get(url, () => HttpResponse.json({ title: 'Oops', correlationId: 'abc-123' }, { status: 500 })));

    const error = await catchError(apiFetch('/api/things'));

    expect(error).toBeInstanceOf(ApiError);
    expect(error).toMatchObject({ status: 500, correlationId: 'abc-123' });
  });

  it('throws without a correlation id when the error body is not JSON', async () => {
    server.use(http.get(url, () => HttpResponse.html('<h1>Bad gateway</h1>', { status: 502 })));

    const error = await catchError(apiFetch('/api/things'));

    expect(error).toBeInstanceOf(ApiError);
    expect(error).toMatchObject({ status: 502, correlationId: undefined });
  });

  it('throws without a status when the network fails', async () => {
    server.use(http.get(url, () => HttpResponse.error()));

    const error = await catchError(apiFetch('/api/things'));

    expect(error).toBeInstanceOf(ApiError);
    expect(error).toMatchObject({ status: undefined });
  });

  it('throws without a status after 60 seconds without an answer', async () => {
    vi.useFakeTimers();
    server.use(http.get(url, () => delay('infinite')));
    const onSettled = vi.fn();
    const request = catchError(apiFetch('/api/things')).finally(onSettled);

    await vi.advanceTimersByTimeAsync(59_999);
    expect(onSettled).not.toHaveBeenCalled();

    await vi.advanceTimersByTimeAsync(1);
    const error = await request;

    expect(error).toBeInstanceOf(ApiError);
    expect(error).toMatchObject({ status: undefined });
  });

  it('throws an AbortError when the caller aborts', async () => {
    server.use(http.get(url, () => delay('infinite')));
    const controller = new AbortController();
    const request = catchError(apiFetch('/api/things', { signal: controller.signal }));

    controller.abort();

    expect(await request).toMatchObject({ name: 'AbortError' });
  });
});

/** Turns the rejection into a value, so a test can check both its type and its fields. */
function catchError(promise: Promise<unknown>): Promise<unknown> {
  return promise.then(
    () => undefined,
    (error: unknown) => error,
  );
}
