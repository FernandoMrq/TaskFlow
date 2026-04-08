import { Routes } from '@angular/router';
import { authGuard } from './auth/auth.guard';

/**
 * Top-level routes: lazy-loaded standalone components and auth guard on `/tasks`.
 * Route paths are stable; page components live under `pages/` per recommended layout.
 */
export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'tasks' },
  {
    path: 'login',
    loadComponent: () => import('./pages/login/login.component').then((m) => m.LoginComponent),
  },
  {
    path: 'register',
    loadComponent: () => import('./pages/register/register.component').then((m) => m.RegisterComponent),
  },
  {
    path: 'tasks',
    canActivate: [authGuard],
    loadComponent: () => import('./pages/tasks/tasks-page.component').then((m) => m.TasksPageComponent),
  },
  { path: '**', redirectTo: 'tasks' },
];
