import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    title: 'Reporteador: reportes en PDF y Excel',
    loadComponent: () => import('./features/inicio/inicio').then((m) => m.Inicio),
  },
  {
    path: 'disenador',
    title: 'Diseñador de reportes · Reporteador',
    loadComponent: () => import('./features/disenador/disenador').then((m) => m.Disenador),
  },
  { path: '**', redirectTo: '' },
];
