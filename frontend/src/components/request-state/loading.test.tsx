import { act, screen } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { Loading } from '@/components/request-state/loading';
import { renderWithProviders } from '@/testing/render';

describe('Loading', () => {
  it('shows the loading text at first', () => {
    renderWithProviders(<Loading />);

    expect(screen.getByText('Loading…')).toBeInTheDocument();
  });

  it('shows the waking up hint after 3 seconds', () => {
    vi.useFakeTimers();
    renderWithProviders(<Loading />);

    act(() => vi.advanceTimersByTime(2_999));
    expect(screen.getByText('Loading…')).toBeInTheDocument();

    act(() => vi.advanceTimersByTime(1));
    expect(screen.getByText('Waking up the server…')).toBeInTheDocument();
    expect(screen.queryByText('Loading…')).not.toBeInTheDocument();
  });
});
