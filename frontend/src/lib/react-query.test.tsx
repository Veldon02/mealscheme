import { onlineManager } from '@tanstack/react-query';
import { screen } from '@testing-library/react';
import { http, HttpResponse } from 'msw';
import { describe, expect, it, onTestFinished } from 'vitest';
import { useGetHello } from '@/api/generated/hello/hello';
import { env } from '@/config/env';
import { renderWithProviders } from '@/testing/render';
import { server } from '@/testing/server';

describe('query defaults', () => {
  it('fails instead of waiting when the browser is offline', async () => {
    goOffline();
    server.use(http.get(`${env.apiOrigin}/api/hello`, () => HttpResponse.error()));

    renderWithProviders(<RequestStatus />);

    expect(await screen.findByText('failed')).toBeInTheDocument();
  });
});

function goOffline() {
  onlineManager.setOnline(false);
  onTestFinished(() => onlineManager.setOnline(true));
}

function RequestStatus() {
  const { isError } = useGetHello();

  return <p>{isError ? 'failed' : 'waiting'}</p>;
}
