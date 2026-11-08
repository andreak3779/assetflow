import { Routes } from '@angular/router';

import { authGuard } from './core/auth/auth.guard';

export const routes: Routes = [
  {
    path: 'login',
    loadComponent: () => import('./features/auth/login.component').then((m) => m.LoginComponent),
  },
  {
    path: '',
    loadComponent: () => import('./features/shell/shell.component').then((m) => m.ShellComponent),
    canActivate: [authGuard],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      {
        path: 'dashboard',
        loadComponent: () =>
          import('./features/dashboard/dashboard.component').then((m) => m.DashboardComponent),
      },
      {
        path: 'assets',
        loadComponent: () =>
          import('./features/assets/asset-list.component').then((m) => m.AssetListComponent),
      },
      {
        path: 'assets/:id',
        loadComponent: () =>
          import('./features/assets/asset-detail.component').then((m) => m.AssetDetailComponent),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
