import { TestBed } from '@angular/core/testing';

import { definicionInicial } from './definicion';
import { CLAVE_DE_GUARDADOS, Guardados, MAXIMO_DE_GUARDADOS } from './guardados';

describe('reportes guardados', () => {
  beforeEach(() => localStorage.clear());
  afterEach(() => localStorage.clear());

  const crear = () => TestBed.inject(Guardados);

  it('guarda en localStorage y reemplaza el del mismo nombre', () => {
    const guardados = crear();

    const primero = guardados.guardar('Mensual', definicionInicial());
    const segundo = guardados.guardar('  mensual ', { ...definicionInicial(), titulo: 'Otro título' });

    expect(segundo.id).toBe(primero.id);
    expect(guardados.todos()).toHaveLength(1);
    expect(JSON.parse(localStorage.getItem(CLAVE_DE_GUARDADOS)!)[0].definicion.titulo).toBe('Otro título');
  });

  it('borra y conserva como máximo los más recientes', () => {
    const guardados = crear();
    for (let i = 0; i < MAXIMO_DE_GUARDADOS + 3; i++) {
      guardados.guardar(`Reporte ${i}`, definicionInicial());
    }

    expect(guardados.todos()).toHaveLength(MAXIMO_DE_GUARDADOS);
    expect(guardados.todos()[0]?.nombre).toBe(`Reporte ${MAXIMO_DE_GUARDADOS + 2}`);

    guardados.borrar(guardados.todos()[0]!.id);
    expect(guardados.todos()).toHaveLength(MAXIMO_DE_GUARDADOS - 1);
  });

  it('ignora lo que no tiene la forma esperada', () => {
    localStorage.setItem(
      CLAVE_DE_GUARDADOS,
      JSON.stringify([null, { id: 1 }, { id: 'a', nombre: 'Bueno', actualizado: '', definicion: { titulo: 't' } }]),
    );

    expect(crear().todos().map((r) => r.nombre)).toEqual(['Bueno']);
    expect(crear().buscar('a')?.definicion.filtros).toEqual([]);
  });

  it('un JSON roto no rompe la app', () => {
    localStorage.setItem(CLAVE_DE_GUARDADOS, '{no es json');

    expect(crear().todos()).toEqual([]);
  });
});
