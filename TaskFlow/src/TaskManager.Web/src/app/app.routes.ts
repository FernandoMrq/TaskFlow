import { Routes } from '@angular/router';
import { authGuard } from './core/auth/auth.guard';

/**
 * Top-level routes: lazy-loaded standalone components and auth guard on `/tasks`.
 * Login/register stay separate paths (pragmatic layout per Appendix A.14 — optional future `auth/` grouping).
 */
export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'tasks' },
  {
    path: 'login',
    loadComponent: () => import('./features/login/login.component').then((m) => m.LoginComponent),
  },
  {
    path: 'register',
    loadComponent: () => import('./features/register/register.component').then((m) => m.RegisterComponent),
  },
  {
    path: 'tasks',
    canActivate: [authGuard],
    loadComponent: () => import('./features/tasks/tasks-page.component').then((m) => m.TasksPageComponent),
  },
  { path: '**', redirectTo: 'tasks' },
];
