import { QueryClient } from '@tanstack/react-query';

export const createQueryClient = () =>
  new QueryClient({
    defaultOptions: {
      queries: {
        retry: false,
        refetchOnWindowFocus: false,
        // The default pauses requests while offline, which would show "Loading…" forever instead of an error.
        networkMode: 'always',
      },
    },
  });
