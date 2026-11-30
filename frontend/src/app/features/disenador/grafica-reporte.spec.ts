import { TestBed } from '@angular/core/testing';

import { GraficaDeVista, TipoGrafica } from '../../core/modelos';
import { GraficaReporte } from './grafica-reporte';

function grafica(tipo: TipoGrafica, valores: number[]): GraficaDeVista {
  return {
    tipo,
    titulo: 'Total por región',
    tituloDeCategoria: 'Región',
    tituloDeMedida: 'Total',
    tipoDeMedida: 'moneda',
    aditiva: true,
    puntos: valores.map((valor, i) => ({ etiqueta: `R${i + 1}`, valor, texto: `$${valor}`, resto: false })),
  };
}

describe('gráfica de la vista previa', () => {
  const pintar = async (datos: GraficaDeVista) => {
    const fixture = TestBed.createComponent(GraficaReporte);
    fixture.componentRef.setInput('grafica', datos);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  };

  it('las barras miden en proporción al valor más grande', async () => {
    const elemento = await pintar(grafica('barras', [200, 50, 0]));

    const anchos = [...elemento.querySelectorAll<HTMLElement>('.barra')].map((b) => b.style.width);
    expect(anchos).toEqual(['100%', '25%', '0%']);
    expect(elemento.querySelector('figcaption')!.textContent).toBe('Total por región');
  });

  it('la dona reparte el círculo y muestra porcentajes', async () => {
    const elemento = await pintar(grafica('dona', [75, 25]));

    const porcientos = [...elemento.querySelectorAll('.porciento')].map((p) => p.textContent!.trim());
    expect(porcientos).toEqual(['75.0 %', '25.0 %']);
    const circulos = elemento.querySelectorAll('circle');
    expect(circulos[1]!.getAttribute('stroke-dasharray')).toBe('25 75');
  });

  it('las líneas llevan sus datos en una tabla para lectores de pantalla', async () => {
    const elemento = await pintar(grafica('lineas', [10, 30, 20]));

    expect(elemento.querySelectorAll('table.solo-lectores tbody tr')).toHaveLength(3);
    expect(elemento.querySelector('.extremos')!.textContent).toContain('Máximo: $30 (R2)');
    expect(elemento.querySelector('.lineas')!.getAttribute('aria-hidden')).toBe('true');
  });
});
