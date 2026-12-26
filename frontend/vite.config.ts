import react from '@vitejs/plugin-react';
import { loadEnv } from 'vite';
import { defineConfig } from 'vitest/config';

export default defineConfig(({ command, mode }) => {
  // It ends up in the bundle, so a missing value would only show in the browser.
  if (command === 'build' && !loadEnv(mode, import.meta.dirname).VITE_API_ORIGIN) {
    throw new Error('VITE_API_ORIGIN is not set. See frontend/README.md.');
  }

  return {
    plugins: [react()],
    resolve: { tsconfigPaths: true },
    // The API allows this origin only, so another port would fail CORS (SEC-4).
    server: { port: 5173, strictPort: true },
    // Vite turns small images into data: URLs otherwise, which the Content-Security-Policy blocks (SEC-7).
    build: { assetsInlineLimit: 0 },
    test: {
      environment: 'jsdom',
      setupFiles: 'src/testing/setup.ts',
      env: { VITE_API_ORIGIN: 'http://api.test' },
      restoreMocks: true,
    },
  };
});
