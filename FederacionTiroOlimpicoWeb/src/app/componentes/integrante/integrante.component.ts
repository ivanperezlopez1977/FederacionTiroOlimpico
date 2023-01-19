import { Component, OnInit } from '@angular/core';
import { ActivatedRoute } from '@angular/router';

import { ApiIntegrantesService } from '../../services/api-integrantes.service';
import { Integrante } from '../../interface/integrante';
import { Parser } from '@angular/compiler';

@Component({
  selector: 'app-integrante',
  templateUrl: './integrante.component.html',
  styleUrls: ['./integrante.component.css']
})
export class IntegranteComponent implements OnInit {

  integrante: Integrante;

  constructor(public apiIntegrantesService: ApiIntegrantesService, private activatedRoute: ActivatedRoute) { 
    this.integrante={} as Integrante;
  }

  ngOnInit(): void {
    let id = this.activatedRoute.snapshot.paramMap.get('id') || '0';

    this.apiIntegrantesService.getOne(parseInt(id)).subscribe(
      (data: Integrante) => {
        this.integrante = data;
        console.log(data);
    });
  }

}
