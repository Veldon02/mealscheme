import { screen } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { RequestError } from '@/components/request-state/request-error';
import { ApiError } from '@/lib/api-error';
import { renderWithProviders } from '@/testing/render';

describe('RequestError', () => {
  it('shows the server error for status 500 and the general error for status 404', () => {
    const { rerender } = renderWithProviders(<RequestError error={new ApiError({ status: 500 })} onRetry={vi.fn()} />);
    expect(screen.getByText('Something went wrong on the server.')).toBeInTheDocument();

    rerender(<RequestError error={new ApiError({ status: 404 })} onRetry={vi.fn()} />);
    expect(screen.getByText('Something went wrong.')).toBeInTheDocument();
  });

  it('shows the error id when the API sent one', () => {
    const error = new ApiError({ status: 500, correlationId: 'abc-123' });

    renderWithProviders(<RequestError error={error} onRetry={vi.fn()} />);

    expect(screen.getByText('Error id: abc-123')).toBeInTheDocument();
  });

  it('shows no error id when the API sent none', () => {
    renderWithProviders(<RequestError error={new ApiError({ status: 502 })} onRetry={vi.fn()} />);

    expect(screen.queryByText(/error id/i)).not.toBeInTheDocument();
  });

  it('shows the connection error when there was no response', () => {
    renderWithProviders(<RequestError error={new ApiError({})} onRetry={vi.fn()} />);

    expect(screen.getByText("Can't reach the server. Check your connection and try again.")).toBeInTheDocument();
  });

  it('calls onRetry when Try again is clicked', async () => {
    const onRetry = vi.fn();
    const { user } = renderWithProviders(<RequestError error={new ApiError({})} onRetry={onRetry} />);

    await user.click(screen.getByRole('button', { name: 'Try again' }));

    expect(onRetry).toHaveBeenCalledOnce();
  });
});
