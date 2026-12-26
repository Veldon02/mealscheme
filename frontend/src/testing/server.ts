import { setupServer } from 'msw/node';

/** Has no handlers of its own: each test states its responses with `server.use(...)`. */
export const server = setupServer();
