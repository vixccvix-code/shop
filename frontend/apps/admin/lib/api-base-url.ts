/**
 * Server-side base URL for the API. Inside docker-compose the API is reachable as http://api:8080,
 * which the browser cannot use, so the server-side hop reads API_INTERNAL_URL first (T010).
 */
export const apiBaseUrl =
  process.env.API_INTERNAL_URL ?? process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5080';
