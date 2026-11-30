import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MatIconRegistry } from '@angular/material/icon';
import { DomSanitizer } from '@angular/platform-browser';

import { definicionInicial, depurar } from '../../core/definicion';
import { registrarIconos } from '../../core/iconos';
import { Definicion } from '../../core/modelos';
import { VENTAS } from '../../testing/datos';
import { PanelFiltros } from './panel-filtros';

describe('panel de filtros', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    registrarIconos(TestBed.inject(MatIconRegistry), TestBed.inject(DomSanitizer));
  });

  const pintar = async (filtros: Definicion['filtros']) => {
    const fixture = TestBed.createComponent(PanelFiltros);
    const definicion = { ...depurar(definicionInicial(), VENTAS), filtros };
    fixture.componentRef.setInput('definicion', definicion);
    fixture.componentRef.setInput('origen', VENTAS);
    const cambios: Definicion[] = [];
    fixture.componentInstance.definicion.subscribe((d) => cambios.push(d));
    await fixture.whenStable();
    return { fixture, elemento: fixture.nativeElement as HTMLElement, cambios };
  };

  const escribir = (entrada: HTMLInputElement, valor: string) => {
    entrada.value = valor;
    entrada.dispatchEvent(new Event('input', { bubbles: true }));
  };

  it('cada tipo de dato tiene su control', async () => {
    const { elemento } = await pintar([
      { campo: 'region', operador: 'igual', valores: ['Centro'] },
      { campo: 'fecha', operador: 'entre', valores: ['', ''] },
      { campo: 'margen', operador: 'mayor', valores: ['15'] },
      { campo: 'mes', operador: 'igual', valores: [''] },
    ]);

    const items = elemento.querySelectorAll('li');
    expect(items[0]!.querySelector('.valores mat-select')).not.toBeNull();
    expect([...items[1]!.querySelectorAll('input')].map((i) => i.type)).toEqual(['date', 'date']);
    expect(items[2]!.querySelector('input')!.getAttribute('inputmode')).toBe('decimal');
    expect(items[2]!.textContent).toContain('%');
    expect(items[3]!.querySelector('input')!.type).toBe('month');
  });

  it('dos cambios seguidos, antes de redibujar, no se pisan', async () => {
    const { elemento, cambios } = await pintar([{ campo: 'total', operador: 'entre', valores: ['', ''] }]);

    const [desde, hasta] = [...elemento.querySelectorAll<HTMLInputElement>('li input')];
    escribir(desde!, '100');
    escribir(hasta!, '200');

    expect(cambios.at(-1)!.filtros[0]!.valores).toEqual(['100', '200']);
  });

  it('avisa de un filtro incompleto y muestra el error de la API', async () => {
    const { fixture, elemento } = await pintar([
      { campo: 'total', operador: 'mayor', valores: [''] },
      { campo: 'total', operador: 'menor', valores: ['x'] },
    ]);
    expect(elemento.querySelectorAll('li')[0]!.textContent).toContain('Completa el valor');

    fixture.componentRef.setInput('errores', { 1: 'No es un número.' });
    await fixture.whenStable();

    expect(elemento.querySelectorAll('li')[1]!.querySelector('[role="alert"]')!.textContent).toBe('No es un número.');
  });

  it('quita un filtro', async () => {
    const { elemento, cambios } = await pintar([{ campo: 'total', operador: 'mayor', valores: ['1'] }]);

    elemento.querySelector<HTMLButtonElement>('button[aria-label="Quitar el filtro de Total"]')!.click();

    expect(cambios.at(-1)!.filtros).toEqual([]);
  });
});
