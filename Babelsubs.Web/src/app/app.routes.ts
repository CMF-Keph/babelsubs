import { Routes } from '@angular/router';
import { Home } from './features/home/home';
import { Redirect } from './core/redirect/redirect';
import { Dashboard } from './features/dashboard/dashboard';
import { MsalGuard } from '@azure/msal-angular';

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
    path: 'dashboard',
    component: Dashboard,
    canActivate: [MsalGuard],
  },
  {
    path: '**',
    redirectTo: '',
  },
];
