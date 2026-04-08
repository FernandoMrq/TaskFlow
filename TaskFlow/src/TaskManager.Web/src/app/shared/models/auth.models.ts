/** Request body for POST `/api/auth/login`. */
export interface LoginRequest {
  email: string;
  password: string;
}

/** Request body for POST `/api/auth/register`. */
export interface RegisterRequest {
  email: string;
  password: string;
  name: string;
}

/** API response after successful login or registration (JWT + profile fields). */
export interface AuthResponse {
  token: string;
  userId: string;
  email: string;
  name: string;
}

/** Subset of auth profile stored in session and {@link localStorage}. */
export interface AuthUser {
  userId: string;
  email: string;
  name: string;
}
