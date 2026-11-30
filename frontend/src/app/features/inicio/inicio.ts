import { DatePipe } from '@angular/common';
import { Component, computed, inject, resource, signal } from '@angular/core';
import { MatAnchor, MatButton, MatIconButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { RouterLink } from '@angular/router';

import { ApiReportes, ServicioCatalogo } from '../../core/api-reportes';
import { Guardados, ReporteGuardado } from '../../core/guardados';
import { TipoGrafica } from '../../core/modelos';

const NOMBRE_DE_GRAFICA: Record<TipoGrafica, string> = {
  barras: 'barras',
  lineas: 'líneas',
  dona: 'dona',
};

@Component({
  selector: 'app-inicio',
  imports: [DatePipe, MatAnchor, MatButton, MatIcon, MatIconButton, RouterLink],
  template: `
    <section class="portada">
      <h1>Reportes en PDF y Excel</h1>
      <p>
        Elige columnas, filtros, grupos y una gráfica sobre las ventas de una distribuidora ficticia. La vista previa se
        calcula igual que los archivos, así que lo que ves es lo que descargas.
      </p>
      <ul class="ventajas">
        <li><strong>PDF</strong> con encabezados que se repiten, subtotales, gráfica y etiquetas para lectores de pantalla.</li>
        <li><strong>Excel</strong> con números de verdad, subtotales con fórmulas, esquema para contraer y gráfica nativa.</li>
        <li><strong>API</strong> documentada en <a href="/api/scalar" target="_blank" rel="noopener">/api/scalar</a>.</li>
      </ul>
      <a matButton="filled" routerLink="/disenador">
        Abrir el diseñador
        <mat-icon svgIcon="siguiente" iconPositionEnd aria-hidden="true" />
      </a>
      <p class="estado" role="status">
        @if (catalogo.recurso.error()) {
          No se pudo conectar con la API. Revisa que los contenedores estén corriendo (<code>docker compose ps</code>).
        } @else if (periodo(); as p) {
          Datos del {{ p.desde | date: 'longDate' }} al {{ p.hasta | date: 'longDate' }}.
        } @else {
          Consultando el servicio…
        }
      </p>
    </section>

    <section aria-labelledby="titulo-ejemplos">
      <h2 id="titulo-ejemplos">Reportes de ejemplo</h2>
      @if (ejemplos.error()) {
        <p class="falla" role="alert">No se pudieron leer los ejemplos.</p>
      } @else if (ejemplos.hasValue()) {
        <ul class="tarjetas">
          @for (ejemplo of ejemplos.value(); track ejemplo.clave) {
            <li>
              <a class="ejemplo" routerLink="/disenador" [queryParams]="{ ejemplo: ejemplo.clave }">
                <strong>{{ ejemplo.nombre }}</strong>
                <span>{{ ejemplo.descripcion }}</span>
                <span class="etiquetas">
                  <span>{{ ejemplo.definicion.modo === 'resumen' ? 'Resumen' : 'Detalle' }}</span>
                  @if (ejemplo.definicion.grafica; as grafica) {
                    <span>Gráfica de {{ nombreDeGrafica[grafica.tipo] }}</span>
                  }
                </span>
              </a>
            </li>
          }
        </ul>
      } @else {
        <p class="nota">Cargando ejemplos…</p>
      }
    </section>

    <section aria-labelledby="titulo-guardados">
      <h2 id="titulo-guardados">Tus reportes guardados</h2>
      @if (guardados.todos().length === 0) {
        <p class="nota">Cuando guardes un reporte en el diseñador, aparecerá aquí. Se guarda solo en este navegador.</p>
      } @else {
        <ul class="guardados">
          @for (reporte of guardados.todos(); track reporte.id) {
            <li>
              <a routerLink="/disenador" [queryParams]="{ guardado: reporte.id }">{{ reporte.nombre }}</a>
              <span class="nota">{{ reporte.actualizado | date: 'medium' }}</span>
              @if (porBorrar() === reporte.id) {
                <span class="confirmar">
                  ¿Borrarlo?
                  <button matButton type="button" (click)="borrar(reporte)">Sí, borrar</button>
                  <button matButton type="button" (click)="porBorrar.set(null)">No</button>
                </span>
              } @else {
                <button matIconButton type="button" [attr.aria-label]="'Borrar «' + reporte.nombre + '»'" (click)="porBorrar.set(reporte.id)">
                  <mat-icon svgIcon="borrar" aria-hidden="true" />
                </button>
              }
            </li>
          }
        </ul>
      }
      <p class="solo-lectores" role="status">{{ aviso() }}</p>
    </section>
  `,
  styles: `
    :host {
      display: block;
      max-width: 68rem;
      margin: 0 auto;
      padding: 24px clamp(1rem, 4vw, 2.5rem) 48px;
    }

    h1 {
      margin: 0 0 8px;
      font: var(--mat-sys-headline-large);
    }

    h2 {
      margin: 40px 0 16px;
      font: var(--mat-sys-title-large);
    }

    .portada p {
      max-width: 46rem;
    }

    .ventajas {
      padding-left: 1.2rem;
      color: var(--sitio-ink-2);

      strong {
        color: var(--sitio-ink);
      }
    }

    .estado,
    .nota {
      color: var(--sitio-ink-2);
      font-size: 0.93rem;
    }

    .tarjetas {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(16rem, 1fr));
      gap: 16px;
      padding: 0;
      list-style: none;
    }

    .ejemplo {
      display: flex;
      flex-direction: column;
      gap: 6px;
      height: 100%;
      box-sizing: border-box;
      padding: 16px;
      border: 1px solid var(--sitio-line);
      border-radius: var(--mat-sys-corner-medium);
      background-color: var(--sitio-surface);
      color: var(--sitio-ink);
      text-decoration: none;

      &:hover {
        border-color: var(--sitio-accent);
      }

      span {
        color: var(--sitio-ink-2);
        font-size: 0.93rem;
      }

      .etiquetas {
        display: flex;
        flex-wrap: wrap;
        gap: 6px;
        margin-top: auto;
        padding-top: 6px;

        span {
          padding: 1px 8px;
          border-radius: 999px;
          background-color: var(--sitio-accent-soft);
          color: var(--sitio-accent-strong);
          font-size: 0.8rem;
        }
      }
    }

    .guardados {
      padding: 0;
      list-style: none;

      li {
        display: flex;
        flex-wrap: wrap;
        gap: 4px 12px;
        align-items: center;
        padding: 8px 0;
        border-bottom: 1px solid var(--sitio-line);
      }

      a {
        flex: 1;
        min-width: 12rem;
        color: var(--sitio-accent);
        font-weight: 600;
        padding-block: 4px;
      }
    }

    .falla {
      color: var(--mat-sys-error);
    }
  `,
})
export class Inicio {
  private readonly api = inject(ApiReportes);
  protected readonly guardados = inject(Guardados);
  protected readonly catalogo = inject(ServicioCatalogo);
  protected readonly nombreDeGrafica = NOMBRE_DE_GRAFICA;

  protected readonly ejemplos = resource({ loader: () => this.api.ejemplos() });
  protected readonly periodo = computed(() =>
    this.catalogo.recurso.hasValue() ? this.catalogo.recurso.value().periodo : undefined,
  );
  protected readonly porBorrar = signal<string | null>(null);
  protected readonly aviso = signal('');

  protected borrar(reporte: ReporteGuardado): void {
    this.guardados.borrar(reporte.id);
    this.porBorrar.set(null);
    this.aviso.set(`Se borró «${reporte.nombre}».`);
  }
}
