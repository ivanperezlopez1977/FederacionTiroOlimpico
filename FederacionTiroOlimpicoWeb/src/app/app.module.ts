import { NgModule } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';

import { AppComponent } from './app.component';

import { IntegranteComponent } from './componentes/integrantes/integrantes.component';

import  { ApiIntegrantesService } from './services/api-integrantes.service'

import { HttpClientModule } from '@angular/common/http'


@NgModule({
  declarations: [
    AppComponent,
    IntegranteComponent
  ],
  imports: [
    BrowserModule,
    HttpClientModule
  ],
  providers: [
    ApiIntegrantesService
  ],
  bootstrap: [
    AppComponent
  ]
})
export class AppModule { }
