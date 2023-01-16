import { TestBed } from '@angular/core/testing';

import { ApiIntegrantesService } from './api-integrantes.service';

describe('ApiIntegrantesService', () => {
  let service: ApiIntegrantesService;

  beforeEach(() => {
    TestBed.configureTestingModule({});
    service = TestBed.inject(ApiIntegrantesService);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });
});
