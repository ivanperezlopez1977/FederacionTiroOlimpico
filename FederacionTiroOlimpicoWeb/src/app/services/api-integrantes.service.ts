import { Injectable } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Integrante } from '../interface/integrante';

@Injectable({
  providedIn: 'root'
})

export class ApiIntegrantesService {

  private apiURL = "https://localhost:7037/api/Integrantes";
    
  httpOptions = {
    headers: new HttpHeaders({
      'Content-Type': 'application/json',
      'Access-Control-Allow-Origin': '*',
      'Allow': 'GET, POST, OPTIONS, PUT, DELETE'
    })
  }

  constructor(private httpClient: HttpClient) { }

  public getAll() { 
    return this.httpClient.get<Integrante>(this.apiURL);
  }
}
