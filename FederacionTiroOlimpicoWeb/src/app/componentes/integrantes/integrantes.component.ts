import { Component, OnInit } from '@angular/core';
import { ApiIntegrantesService } from '../../services/api-integrantes.service';

//Interface
import { Integrante } from '../../interface/integrante';

@Component({
  selector: 'app-integrantes',
  templateUrl: './integrantes.component.html',
  styleUrls: ['./integrantes.component.css']
})

export class IntegrantesComponent implements OnInit {

  public integrantes: Integrante[]=[];

  constructor(public apiIntegrantesService: ApiIntegrantesService) { }

  ngOnInit(): void {
    this.apiIntegrantesService.getAll().subscribe(
      (data: Integrante[]) => {
        this.integrantes = data;
        console.log(data);
    });
  }
}
