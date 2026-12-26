import type { ReactElement, ReactNode } from 'react';
import { render } from '@testing-library/react';
import { userEvent } from '@testing-library/user-event';
import { AppProvider } from '@/app/provider';
import { createQueryClient } from '@/lib/react-query';

/** Renders inside the app's real provider. The query client is new, so no cached data passes between tests. */
export function renderWithProviders(ui: ReactElement) {
  const user = userEvent.setup();
  const queryClient = createQueryClient();
  const wrapper = ({ children }: { children: ReactNode }) => (
    <AppProvider queryClient={queryClient}>{children}</AppProvider>
  );

  return { user, ...render(ui, { wrapper }) };
}
