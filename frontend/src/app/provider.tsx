import type { ReactNode } from 'react';
import { CSPProvider } from '@base-ui/react/csp-provider';
import { QueryClientProvider, type QueryClient } from '@tanstack/react-query';

type AppProviderProps = {
  queryClient: QueryClient;
  children: ReactNode;
};

export function AppProvider({ queryClient, children }: AppProviderProps) {
  return (
    // Some Base UI components add inline <style> tags, which the Content-Security-Policy blocks (SEC-7).
    // Whoever first uses ScrollArea, Select or PasswordField adds the missing rules to our own CSS.
    <CSPProvider disableStyleElements>
      <QueryClientProvider client={queryClient}>{children}</QueryClientProvider>
    </CSPProvider>
  );
}
