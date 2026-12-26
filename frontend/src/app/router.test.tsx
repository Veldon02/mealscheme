import { screen } from '@testing-library/react';
import { createMemoryRouter, type RouteObject } from 'react-router';
import { RouterProvider } from 'react-router/dom';
import { describe, expect, it, vi } from 'vitest';
import { routes } from '@/app/router';
import { renderWithProviders } from '@/testing/render';

describe('router', () => {
  it('shows the not found page with a link home for an unknown path', () => {
    renderAt('/no-such-page', routes);

    expect(screen.getByRole('heading', { name: 'Page not found' })).toBeInTheDocument();
    expect(screen.getByRole('link')).toHaveAttribute('href', '/');
  });

  it('shows an error without details when a page crashes', () => {
    // React reports the crash to the console as well.
    vi.spyOn(console, 'error').mockImplementation(() => {});
    const crashingPage = { path: '/crash', Component: CrashingPage };

    const { container } = renderAt('/crash', [{ ...routes[0], children: [crashingPage] } as RouteObject]);

    expect(screen.getByRole('heading', { name: 'Something went wrong.' })).toBeInTheDocument();
    expect(screen.getByRole('link')).toHaveAttribute('href', '/');
    expect(container).not.toHaveTextContent('secret details');
  });
});

function renderAt(path: string, routeList: RouteObject[]) {
  const router = createMemoryRouter(routeList, { initialEntries: [path] });

  return renderWithProviders(<RouterProvider router={router} />);
}

function CrashingPage(): never {
  throw new Error('secret details');
}
