import { Component, computed, input } from '@angular/core';

import { GraficaDeVista, PuntoDeVista } from '../../core/modelos';

interface Segmento {
  punto: PuntoDeVista;
  color: string;
  largo: number;
  inicio: number;
  porciento: string;
}

/**
 * La gráfica de la vista previa. Las barras son HTML (se leen solas y se acomodan al ancho), y las líneas y la dona son
 * SVG con sus datos en una tabla para lectores de pantalla.
 */
@Component({
  selector: 'app-grafica-reporte',
  template: `
    @let g = grafica();
    <figure>
      <figcaption>{{ g.titulo }}</figcaption>

      @switch (g.tipo) {
        @case ('barras') {
          <ul class="barras">
            @for (punto of g.puntos; track punto.etiqueta; let i = $index) {
              <li>
                <span class="etiqueta">{{ punto.etiqueta }}</span>
                <span class="pista" aria-hidden="true">
                  <span class="barra" [style.width.%]="largoDeBarra(punto)" [style.background-color]="punto.resto ? 'var(--grafica-resto)' : 'var(--grafica-1)'"></span>
                </span>
                <span class="valor">{{ punto.texto }}</span>
              </li>
            }
          </ul>
        }
        @case ('lineas') {
          @let linea = trazo();
          <div class="lineas" aria-hidden="true">
            <svg viewBox="0 0 100 100" preserveAspectRatio="none">
              <line class="base" x1="0" [attr.y1]="linea.cero" x2="100" [attr.y2]="linea.cero" vector-effect="non-scaling-stroke" />
              <polyline [attr.points]="linea.puntos" vector-effect="non-scaling-stroke" />
              @for (p of linea.marcas; track $index) {
                <line class="punto" [attr.x1]="p.x" [attr.y1]="p.y" [attr.x2]="p.x" [attr.y2]="p.y" vector-effect="non-scaling-stroke">
                  <title>{{ p.titulo }}</title>
                </line>
              }
            </svg>
            <div class="eje">
              @for (etiqueta of linea.etiquetas; track $index) {
                <span [style.left.%]="etiqueta.x" [style.transform]="'translateX(' + -etiqueta.x + '%)'">{{ etiqueta.texto }}</span>
              }
            </div>
          </div>
          <p class="extremos">Máximo: {{ linea.maximo }} · Mínimo: {{ linea.minimo }}</p>
        }
        @case ('dona') {
          <div class="dona">
            <svg viewBox="0 0 42 42" aria-hidden="true">
              @for (s of segmentos(); track s.punto.etiqueta) {
                <circle
                  cx="21"
                  cy="21"
                  r="15.915"
                  [attr.stroke]="s.color"
                  [attr.stroke-dasharray]="s.largo + ' ' + (100 - s.largo)"
                  [attr.stroke-dashoffset]="25 - s.inicio"
                >
                  <title>{{ s.punto.etiqueta }}: {{ s.punto.texto }} ({{ s.porciento }})</title>
                </circle>
              }
            </svg>
            <ul>
              @for (s of segmentos(); track s.punto.etiqueta) {
                <li>
                  <span class="muestra" [style.background-color]="s.color" aria-hidden="true"></span>
                  <span class="etiqueta">{{ s.punto.etiqueta }}</span>
                  <span class="valor">{{ s.punto.texto }}</span>
                  <span class="porciento">{{ s.porciento }}</span>
                </li>
              }
            </ul>
          </div>
        }
      }

      @if (g.tipo === 'lineas') {
        <table class="solo-lectores">
          <caption>{{ g.titulo }}</caption>
          <thead>
            <tr><th scope="col">{{ g.tituloDeCategoria }}</th><th scope="col">{{ g.tituloDeMedida }}</th></tr>
          </thead>
          <tbody>
            @for (punto of g.puntos; track punto.etiqueta) {
              <tr><th scope="row">{{ punto.etiqueta }}</th><td>{{ punto.texto }}</td></tr>
            }
          </tbody>
        </table>
      }
      @if (g.nota) {
        <p class="nota">{{ g.nota }}</p>
      }
    </figure>
  `,
  styles: `
    figure {
      margin: 0;
    }

    figcaption {
      margin-bottom: 8px;
      font: var(--mat-sys-title-medium);
    }

    ul {
      margin: 0;
      padding: 0;
      list-style: none;
    }

    .barras li {
      display: grid;
      grid-template-columns: minmax(5rem, 10rem) 1fr auto;
      gap: 8px;
      align-items: center;
      padding: 2px 0;
      font-size: 0.9rem;
    }

    .etiqueta {
      overflow: hidden;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .barras .etiqueta {
      text-align: right;
    }

    .pista {
      display: block;
      height: 0.9rem;
    }

    .barra {
      display: block;
      height: 100%;
      min-width: 1px;
      border-radius: 3px;
    }

    .valor {
      font-variant-numeric: tabular-nums;
      white-space: nowrap;
    }

    .lineas svg {
      width: 100%;
      height: 12rem;
      overflow: visible;
    }

    .base {
      stroke: var(--mat-sys-outline-variant);
    }

    polyline {
      fill: none;
      stroke: var(--grafica-1);
      stroke-width: 2px;
      stroke-linejoin: round;
    }

    .punto {
      stroke: var(--grafica-1);
      stroke-width: 7px;
      stroke-linecap: round;
    }

    /* Cada etiqueta bajo su punto: al desplazarla su propio porcentaje, las de las orillas no se salen. */
    .eje {
      position: relative;
      height: 1.4rem;
      font-size: 0.75rem;
      color: var(--sitio-ink-2);

      span {
        position: absolute;
        white-space: nowrap;
      }
    }

    .extremos,
    .nota {
      margin: 4px 0 0;
      font-size: 0.85rem;
      color: var(--sitio-ink-2);
    }

    .dona {
      display: flex;
      flex-wrap: wrap;
      gap: 24px;
      align-items: center;

      svg {
        width: min(12rem, 100%);
        height: auto;
      }

      circle {
        fill: none;
        stroke-width: 6;
      }

      ul {
        flex: 1;
        min-width: 15rem;
        font-size: 0.9rem;
      }

      li {
        display: grid;
        grid-template-columns: auto 1fr auto auto;
        gap: 8px;
        align-items: center;
        padding: 2px 0;
      }
    }

    .muestra {
      width: 0.75rem;
      height: 0.75rem;
      border-radius: 2px;
    }

    .porciento {
      min-width: 3.5rem;
      color: var(--sitio-ink-2);
      text-align: right;
    }
  `,
})
export class GraficaReporte {
  readonly grafica = input.required<GraficaDeVista>();

  private readonly maximo = computed(() => Math.max(0, ...this.grafica().puntos.map((p) => p.valor)));

  protected largoDeBarra(punto: PuntoDeVista): number {
    const maximo = this.maximo();
    return maximo > 0 && punto.valor > 0 ? (punto.valor / maximo) * 100 : 0;
  }

  /** La línea en un cuadro de 100 × 100 que se estira al ancho; los puntos van como trazos de largo cero. */
  protected readonly trazo = computed(() => {
    const puntos = this.grafica().puntos;
    const valores = puntos.map((p) => p.valor);
    const minimo = Math.min(0, ...valores);
    const maximo = Math.max(0, ...valores);
    const rango = maximo - minimo || 1;
    const x = (i: number) => ((i + 0.5) / puntos.length) * 100;
    const y = (v: number) => 96 - ((v - minimo) / rango) * 92;
    const cada = Math.max(1, Math.ceil(puntos.length / 8));
    const extremo = (comparar: (a: number, b: number) => boolean) =>
      puntos.reduce((mejor, p) => (comparar(p.valor, mejor.valor) ? p : mejor), puntos[0]!);
    return {
      puntos: puntos.map((p, i) => `${x(i)},${y(p.valor)}`).join(' '),
      marcas: puntos.length <= 40 ? puntos.map((p, i) => ({ x: x(i), y: y(p.valor), titulo: `${p.etiqueta}: ${p.texto}` })) : [],
      cero: y(0),
      // Las etiquetas del eje, una de cada tantas, para que no se encimen.
      etiquetas: puntos
        .map((p, i) => ({ texto: p.etiqueta, x: x(i), i }))
        .filter(({ i }) => (puntos.length - 1 - i) % cada === 0),
      maximo: puntos.length ? `${extremo((a, b) => a > b).texto} (${extremo((a, b) => a > b).etiqueta})` : '—',
      minimo: puntos.length ? `${extremo((a, b) => a < b).texto} (${extremo((a, b) => a < b).etiqueta})` : '—',
    };
  });

  protected readonly segmentos = computed<Segmento[]>(() => {
    const puntos = this.grafica().puntos;
    const total = puntos.reduce((suma, p) => suma + p.valor, 0) || 1;
    let inicio = 0;
    return puntos.map((punto, i) => {
      const largo = (punto.valor / total) * 100;
      const segmento = {
        punto,
        color: punto.resto ? 'var(--grafica-resto)' : `var(--grafica-${(i % 10) + 1})`,
        largo,
        inicio,
        porciento: `${largo.toFixed(1)} %`,
      };
      inicio += largo;
      return segmento;
    });
  });
}
