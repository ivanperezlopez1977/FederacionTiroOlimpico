import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule, Routes } from '@angular/router';

import { IntegranteComponent } from './componentes/integrante/integrante.component';
import { IntegrantesComponent } from './componentes/integrantes/integrantes.component';

const APP_ROUTES:Routes=[
  { path: 'integrante/:id', component: IntegranteComponent },
  { path: 'integrantes', component: IntegrantesComponent }
];

export const APP_ROUTING=RouterModule.forRoot(APP_ROUTES);