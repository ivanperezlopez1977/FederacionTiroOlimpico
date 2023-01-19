import { NgModule } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';

import { AppComponent } from './app.component';

//Componentes
import { IntegrantesComponent } from './componentes/integrantes/integrantes.component';
import { IntegranteComponent } from './componentes/integrante/integrante.component';

//Servicios
import  { ApiIntegrantesService } from './services/api-integrantes.service'

//Módulos
import { HttpClientModule } from '@angular/common/http';

//Rutas
import { APP_ROUTING } from './app-routing.module';

@NgModule({
  declarations: [
    AppComponent,
    IntegrantesComponent,
    IntegranteComponent,
  ],
  imports: [
    BrowserModule,
    HttpClientModule,
    APP_ROUTING
  ],
  providers: [
    ApiIntegrantesService
  ],
  bootstrap: [
    AppComponent
  ]
})
export class AppModule { }
