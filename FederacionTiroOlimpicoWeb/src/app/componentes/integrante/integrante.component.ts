import { Component, OnInit } from '@angular/core';
import { ApiIntegrantesService } from '../../services/api-integrantes.service';
import { Integrante } from '../../interface/integrante';

@Component({
  selector: 'app-integrante',
  templateUrl: './integrante.component.html',
  styleUrls: ['./integrante.component.css']
})
export class IntegranteComponent implements OnInit {

  public id:number = 0;

  integrante: Integrante;

  constructor(public apiIntegrantesService: ApiIntegrantesService) { 
    this.integrante={} as Integrante;
  }

  ngOnInit(): void {
    this.apiIntegrantesService.getOne(this.id).subscribe(
      (data: Integrante) => {
        this.integrante = data;
        console.log(data);
    });
  }

}
