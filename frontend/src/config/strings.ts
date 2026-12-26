/** Every text the user sees, in one place so that the app can be translated later (UX-10). */
export const strings = {
  appTitle: 'Meal scheme',
  goHome: 'Go to the home page',
  tryAgain: 'Try again',
  loading: 'Loading…',
  wakingUp: 'Waking up the server…',
  pageNotFound: 'Page not found',
  apiVersion: (version: string) => `API version: ${version}`,
  errors: {
    general: 'Something went wrong.',
    server: 'Something went wrong on the server.',
    connection: "Can't reach the server. Check your connection and try again.",
    id: (correlationId: string) => `Error id: ${correlationId}`,
  },
};
