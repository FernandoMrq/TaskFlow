import { HttpInterceptorFn } from '@angular/common/http';
import { AUTH_TOKEN_STORAGE_KEY } from '../../auth/auth-storage.keys';

function isAnonymousAuthPath(url: string): boolean {
  const path = url.toLowerCase();
  return path.includes('/api/auth/login') || path.includes('/api/auth/register');
}

export const jwtInterceptor: HttpInterceptorFn = (req, next) => {
  if (isAnonymousAuthPath(req.url)) {
    return next(req);
  }
  const token = localStorage.getItem(AUTH_TOKEN_STORAGE_KEY);
  if (!token) {
    return next(req);
  }
  return next(req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }));
};
