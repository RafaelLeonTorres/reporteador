import { TestBed } from '@angular/core/testing';

import { VistaPrevia } from '../../core/modelos';
import { vistaDePrueba } from '../../testing/datos';
import { TablaReporte } from './tabla-reporte';

describe('tabla de la vista previa', () => {
  const pintar = async (vista: VistaPrevia) => {
    const fixture = TestBed.createComponent(TablaReporte);
    fixture.componentRef.setInput('vista', vista);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  };

  /** El texto de una fila, con las celdas separadas por un espacio. */
  const texto = (el: Element) =>
    (el.matches('tr') ? [...el.children].map((c) => c.textContent) : [el.textContent])
      .join(' ')
      .replace(/\s+/g, ' ')
      .trim();

  it('pinta grupos, filas, subtotales y totales', async () => {
    const elemento = await pintar(
      vistaDePrueba({
        columnas: [
          { titulo: 'Folio', tipo: 'texto', numerica: false },
          { titulo: 'Cliente', tipo: 'texto', numerica: false },
          { titulo: 'Total', tipo: 'moneda', numerica: true },
        ],
        renglones: [
          { tipo: 'grupo', nivel: 0, etiqueta: 'Región: Centro' },
          { tipo: 'fila', nivel: 1, celdas: ['A', 'Uno', '$10.00'] },
          { tipo: 'subtotal', nivel: 0, etiqueta: 'Total de Centro', celdas: [null, null, '$10.00'] },
          { tipo: 'total', nivel: 0, etiqueta: 'Total general', celdas: [null, null, '$10.00'] },
        ],
      }),
    );

    const filas = [...elemento.querySelectorAll('tbody tr')];
    expect(filas.map(texto)).toEqual(['Región: Centro', 'A Uno $10.00', 'Total de Centro $10.00', 'Total general $10.00']);
    // La etiqueta abarca las columnas sin total.
    expect(filas[2]!.querySelector('th')!.getAttribute('colspan')).toBe('2');
    expect(filas[0]!.querySelector('th')!.getAttribute('colspan')).toBe('3');
    expect(filas[1]!.querySelectorAll('td')[2]!.classList.contains('numero')).toBe(true);
  });

  it('si la primera columna tiene total, la etiqueta va en su propio renglón', async () => {
    const elemento = await pintar(
      vistaDePrueba({ renglones: [{ tipo: 'total', nivel: 0, etiqueta: 'Total general', celdas: ['3', '$1.00'] }] }),
    );

    expect([...elemento.querySelectorAll('tbody tr')].map(texto)).toEqual(['Total general', '3 $1.00']);
  });

  it('sin renglones lo dice', async () => {
    const elemento = await pintar(vistaDePrueba({ renglones: [] }));

    expect(texto(elemento.querySelector('tbody')!)).toBe('No hay datos con esos filtros.');
  });
});
