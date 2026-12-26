import { defineConfig } from 'orval';

export default defineConfig({
  mealScheme: {
    input: '../backend/openapi/MealScheme.Api.json',
    output: {
      target: 'src/api/generated',
      client: 'react-query',
      httpClient: 'fetch',
      mode: 'tags-split',
      clean: true,
      indexFiles: false,
      override: {
        fetch: { includeHttpResponseReturnType: false },
        mutator: { path: 'src/lib/api-client.ts', name: 'apiFetch' },
      },
    },
  },
});
