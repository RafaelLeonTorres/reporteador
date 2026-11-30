import { Component, computed, input } from '@angular/core';

import { RenglonDeVista, VistaPrevia } from '../../core/modelos';

interface Fila {
  renglon: RenglonDeVista;
  /** En subtotales y totales: cuántas columnas iniciales sin valor abarca la etiqueta. */
  vacias: number;
}

/** La tabla de la vista previa, con encabezados de grupo, subtotales y total como en los archivos. */
@Component({
  selector: 'app-tabla-reporte',
  template: `
    @let v = vista();
    <div class="desplazable" role="region" tabindex="0" [attr.aria-label]="'Datos de ' + v.titulo">
      <table>
        <thead>
          <tr>
            @for (columna of v.columnas; track $index) {
              <th scope="col" [class.numero]="columna.numerica">{{ columna.titulo }}</th>
            }
          </tr>
        </thead>
        <tbody>
          @for (fila of filas(); track $index) {
            @let renglon = fila.renglon;
            @switch (renglon.tipo) {
              @case ('grupo') {
                <tr class="grupo">
                  <th scope="colgroup" [attr.colspan]="v.columnas.length" [style.padding-inline-start.rem]="0.6 + renglon.nivel">
                    {{ renglon.etiqueta }}
                  </th>
                </tr>
              }
              @case ('fila') {
                <tr>
                  @for (celda of renglon.celdas; track $index; let i = $index) {
                    <!-- Los textos largos se parten en renglones; las claves, las fechas y las cifras, no. -->
                    <td [class.numero]="v.columnas[i]?.numerica" [class.larga]="(celda?.length ?? 0) > 16">{{ celda }}</td>
                  }
                </tr>
              }
              @default {
                @if (fila.vacias === 0) {
                  <tr [class]="renglon.tipo">
                    <th scope="row" [attr.colspan]="v.columnas.length">{{ renglon.etiqueta }}</th>
                  </tr>
                }
                <tr [class]="renglon.tipo">
                  @if (fila.vacias > 0) {
                    <th scope="row" [attr.colspan]="fila.vacias" [style.padding-inline-start.rem]="0.6 + renglon.nivel">
                      {{ renglon.etiqueta }}
                    </th>
                  }
                  @for (celda of renglon.celdas?.slice(fila.vacias); track $index; let i = $index) {
                    <td [class.numero]="v.columnas[i + fila.vacias]?.numerica || !!celda">{{ celda ?? '' }}</td>
                  }
                </tr>
              }
            }
          } @empty {
            <tr>
              <td [attr.colspan]="v.columnas.length">No hay datos con esos filtros.</td>
            </tr>
          }
        </tbody>
      </table>
    </div>
  `,
  styles: `
    .desplazable {
      max-height: 70vh;
      overflow: auto;
      border: 1px solid var(--mat-sys-outline-variant);
      border-radius: var(--mat-sys-corner-medium);
      background-color: var(--sitio-surface);
    }

    table {
      width: 100%;
      border-collapse: collapse;
      font-size: 0.9rem;
    }

    thead th {
      position: sticky;
      top: 0;
      z-index: 1;
      background-color: var(--sitio-accent-soft);
      color: var(--sitio-ink);
      text-align: left;
      vertical-align: bottom;
    }

    th,
    td {
      padding: 4px 0.6rem;
      border-bottom: 1px solid var(--mat-sys-outline-variant);
    }

    td {
      white-space: nowrap;
    }

    td.larga:not(.numero) {
      min-width: 9rem;
      white-space: normal;
    }

    .numero {
      text-align: right;
      font-variant-numeric: tabular-nums;
    }

    thead th.numero {
      text-align: right;
    }

    .grupo th {
      background-color: var(--sitio-band);
      color: var(--sitio-accent);
      text-align: left;
    }

    .subtotal th,
    .subtotal td {
      border-top: 1px solid var(--mat-sys-outline);
      font-weight: 700;
      text-align: left;
    }

    .total th,
    .total td {
      border-top: 2px solid var(--sitio-ink);
      background-color: var(--sitio-band);
      font-weight: 800;
      text-align: left;
    }

    .subtotal td.numero,
    .total td.numero {
      text-align: right;
    }
  `,
})
export class TablaReporte {
  readonly vista = input.required<VistaPrevia>();

  protected readonly filas = computed<Fila[]>(() =>
    this.vista().renglones.map((renglon) => {
      const celdas = renglon.celdas ?? [];
      const primera = celdas.findIndex((c) => c !== null && c !== undefined);
      return { renglon, vacias: primera === -1 ? celdas.length : primera };
    }),
  );
}
