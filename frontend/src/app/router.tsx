import { createBrowserRouter, type RouteObject } from 'react-router';
import { Home } from '@/app/routes/home';
import { NotFound } from '@/app/routes/not-found';
import { MainError } from '@/components/errors/main-error';
import { paths } from '@/config/paths';

/** Exported for tests: the router below is created once and would keep its page from one test to the next. */
export const routes: RouteObject[] = [
  {
    ErrorBoundary: MainError,
    children: [
      { path: paths.home, Component: Home },
      { path: '*', Component: NotFound },
    ],
  },
];

export const router = createBrowserRouter(routes);
