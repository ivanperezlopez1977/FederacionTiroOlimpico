import { Component, OnInit } from '@angular/core';
import { ApiIntegrantesService } from '../services/api-integrantes.service';
import { Integrante } from '../interface/integrante';

@Component({
  selector: 'app-integrante',
  templateUrl: './integrante.component.html',
  styleUrls: ['./integrante.component.css']
})

export class IntegranteComponent implements OnInit {

  integrantes: Integrante[]=[];

  constructor(public apiIntegrantesService: ApiIntegrantesService) { }

  ngOnInit(): void {
    this.apiIntegrantesService.getAll().subscribe(
      (data: Integrante[]) => {
        this.integrantes = data;
        console.log(data);
    });
  }
}
