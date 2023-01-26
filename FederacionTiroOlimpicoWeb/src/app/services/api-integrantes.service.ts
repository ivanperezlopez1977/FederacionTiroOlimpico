import { Injectable } from '@angular/core';
import { HttpClient, HttpHeaders, HttpParams } from '@angular/common/http';
import { Integrante } from '../interface/integrante';
import { interval, take, lastValueFrom, Observable } from 'rxjs';

@Injectable({
  providedIn: 'root'
})

export class ApiIntegrantesService {

  private apiURL = "https://localhost:7037/api/Integrantes/";

  constructor(private httpClient: HttpClient) { }

  public getAll(): Promise<Integrante[]> {
    return lastValueFrom(this.httpClient.get<Integrante[]>(this.apiURL));
  }

  public getOne(id: number) { 
    return this.httpClient.get<Integrante>(this.apiURL + id);
  }
}
