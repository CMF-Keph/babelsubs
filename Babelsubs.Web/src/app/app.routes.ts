import { Routes } from '@angular/router';
import { Home } from './features/home/home';
import { Redirect } from './core/redirect/redirect';
import { Dashboard } from './features/dashboard/dashboard';
import { MsalGuard } from '@azure/msal-angular';
import { Private } from './layout/private/private';

export const routes: Routes = [
  {
    path: '',
    component: Home,
  },
  {
    path: 'redirect',
    component: Redirect
  },
  {
    path: '',
    component: Private,
    canActivate: [MsalGuard],
    children: [
      {
        path: 'dashboard',
        component: Dashboard,
      },
    ]
  },
  {
    path: '**',
    redirectTo: '',
  },
];
