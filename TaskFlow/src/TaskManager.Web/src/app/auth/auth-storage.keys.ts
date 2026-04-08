/** Shared with HTTP interceptors to avoid circular AuthService ↔ HttpClient injection. */
export const AUTH_TOKEN_STORAGE_KEY = 'taskflow.auth.token';
export const AUTH_USER_STORAGE_KEY = 'taskflow.auth.user';
