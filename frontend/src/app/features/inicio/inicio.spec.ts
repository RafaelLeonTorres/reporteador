import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MatIconRegistry } from '@angular/material/icon';
import { DomSanitizer } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';

import { definicionInicial } from '../../core/definicion';
import { Guardados } from '../../core/guardados';
import { registrarIconos } from '../../core/iconos';
import { provideIdioma } from '../../core/idioma';
import { CATALOGO } from '../../testing/datos';
import { Inicio } from './inicio';

describe('inicio', () => {
  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), provideIdioma()],
    });
    registrarIconos(TestBed.inject(MatIconRegistry), TestBed.inject(DomSanitizer));
  });

  afterEach(() => localStorage.clear());

  const refrescar = async () => {
    await new Promise((resolve) => setTimeout(resolve, 0));
    TestBed.tick();
  };

  it('muestra el periodo, los ejemplos con su enlace y los guardados que se pueden borrar', async () => {
    TestBed.inject(Guardados).guardar('Mensual', definicionInicial());
    const fixture = TestBed.createComponent(Inicio);
    const elemento: HTMLElement = fixture.nativeElement;
    const http = TestBed.inject(HttpTestingController);
    await refrescar();

    http.expectOne('/api/origenes').flush(CATALOGO);
    http.expectOne('/api/ejemplos').flush([
      {
        clave: 'categorias',
        nombre: 'Participación por categoría',
        descripcion: 'Con dona.',
        definicion: { modo: 'resumen', grafica: { tipo: 'dona' } },
      },
    ]);
    await refrescar();

    expect(elemento.querySelector('.estado')!.textContent).toContain('2 de enero de 2025');
    const ejemplo = elemento.querySelector<HTMLAnchorElement>('a.ejemplo')!;
    expect(ejemplo.getAttribute('href')).toBe('/disenador?ejemplo=categorias');
    expect(ejemplo.textContent).toContain('Gráfica de dona');
    expect(elemento.querySelector('.guardados a')!.textContent!.trim()).toBe('Mensual');

    elemento.querySelector<HTMLButtonElement>('button[aria-label="Borrar «Mensual»"]')!.click();
    await refrescar();
    [...elemento.querySelectorAll<HTMLButtonElement>('.confirmar button')][0]!.click();
    await refrescar();

    expect(elemento.querySelector('.guardados')).toBeNull();
    expect(TestBed.inject(Guardados).todos()).toEqual([]);
  });

  it('si la API no responde, lo explica', async () => {
    const fixture = TestBed.createComponent(Inicio);
    const http = TestBed.inject(HttpTestingController);
    await refrescar();

    http.expectOne('/api/origenes').error(new ProgressEvent('error'));
    http.expectOne('/api/ejemplos').error(new ProgressEvent('error'));
    await refrescar();

    const texto = (fixture.nativeElement as HTMLElement).textContent!;
    expect(texto).toContain('No se pudo conectar con la API');
    expect(texto).toContain('No se pudieron leer los ejemplos.');
  });
});
