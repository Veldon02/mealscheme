import { RouterProvider } from 'react-router/dom';
import { AppProvider } from '@/app/provider';
import { router } from '@/app/router';
import { strings } from '@/config/strings';
import { createQueryClient } from '@/lib/react-query';

const queryClient = createQueryClient();

export function App() {
  return (
    <AppProvider queryClient={queryClient}>
      <title>{strings.appTitle}</title>
      <RouterProvider router={router} />
    </AppProvider>
  );
}
