/** Server-side base URL for the API; the browser uses NEXT_PUBLIC_API_URL directly. */
export const apiBaseUrl =
  process.env.API_INTERNAL_URL ?? process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5080';
