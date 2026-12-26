import { screen } from '@testing-library/react';
import { http, HttpResponse } from 'msw';
import { describe, expect, it } from 'vitest';
import { env } from '@/config/env';
import { Hello } from '@/features/hello/components/hello';
import { renderWithProviders } from '@/testing/render';
import { server } from '@/testing/server';

const url = `${env.apiOrigin}/api/hello`;

describe('Hello', () => {
  it('shows the message and version', async () => {
    server.use(http.get(url, () => HttpResponse.json({ message: 'Hello!', version: '1.2.3' })));

    renderWithProviders(<Hello />);

    expect(await screen.findByRole('heading', { name: 'Hello!' })).toBeInTheDocument();
    expect(screen.getByText('API version: 1.2.3')).toBeInTheDocument();
  });

  it('shows the message after a failed request and Try again', async () => {
    server.use(
      http.get(url, () => new HttpResponse(null, { status: 500 }), { once: true }),
      http.get(url, () => HttpResponse.json({ message: 'Hello!', version: '1.2.3' })),
    );
    const { user } = renderWithProviders(<Hello />);

    await user.click(await screen.findByRole('button', { name: 'Try again' }));

    expect(await screen.findByRole('heading', { name: 'Hello!' })).toBeInTheDocument();
  });
});
