import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { ApiReportes } from './api-reportes';
import { definicionInicial } from './definicion';
import { ErrorApi, aErrorApi } from './errores-api';

describe('API de reportes', () => {
  let api: ApiReportes;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(ApiReportes);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('descarga con el nombre que manda la API', async () => {
    const archivo = api.exportar('excel', definicionInicial());
    const peticion = http.expectOne('/api/reportes/excel');
    expect(peticion.request.method).toBe('POST');
    expect(peticion.request.responseType).toBe('blob');
    peticion.flush(new Blob(['PK']), {
      headers: { 'content-disposition': "attachment; filename=a.xlsx; filename*=UTF-8''ventas_2026-11-30.xlsx" },
    });

    expect((await archivo).nombre).toBe('ventas_2026-11-30.xlsx');
  });

  it('explica el error aunque llegue como archivo', async () => {
    const archivo = api.exportar('pdf', definicionInicial());
    http
      .expectOne('/api/reportes/pdf')
      .flush(new Blob([JSON.stringify({ title: 'No se puede generar ese reporte', detail: 'Demasiados renglones.' })]), {
        status: 422,
        statusText: 'Unprocessable Entity',
      });

    const error = await archivo.then(
      () => null,
      (e: unknown) => aErrorApi(e),
    );
    expect(error).toBeInstanceOf(ErrorApi);
    expect(error?.detalle).toBe('Demasiados renglones.');
  });

  it('pide sugerencias con el texto como parámetro', async () => {
    const sugerencias = api.sugerencias('ventas', 'cliente', 'grupo & co');
    const peticion = http.expectOne((p) => p.url === '/api/origenes/ventas/campos/cliente/valores');
    expect(peticion.request.params.get('q')).toBe('grupo & co');
    peticion.flush(['Grupo Cedro']);

    expect(await sugerencias).toEqual(['Grupo Cedro']);
  });
});
