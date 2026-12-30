import { Routes } from '@angular/router';
import { Landing } from './landing';

export const routes: Routes = [
  { path: '', component: Landing },
  {
    path: 'admin',
    title: 'Admin | Blue Paws',
    loadComponent: () => import('./admin/admin').then((m) => m.Admin),
  },
  { path: '**', redirectTo: '' },
];
