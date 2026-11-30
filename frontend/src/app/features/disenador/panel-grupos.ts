import { Component, computed, input, model } from '@angular/core';
import { MatIconButton } from '@angular/material/button';
import { MatOption } from '@angular/material/core';
import { MatFormField, MatLabel } from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatSelect, MatSelectChange } from '@angular/material/select';

import {
  LIMITES,
  agregarGrupo,
  agregarOrden,
  buscarCampo,
  depurar,
  gruposDisponibles,
  mover,
  opcionesDeOrden,
  quitar,
} from '../../core/definicion';
import { Definicion, Orden, Origen } from '../../core/modelos';

/** Cómo se agrupan los datos (con encabezados y subtotales) y en qué orden van. */
@Component({
  selector: 'app-panel-grupos',
  imports: [MatFormField, MatIcon, MatIconButton, MatLabel, MatOption, MatSelect],
  template: `
    <h3>Agrupar por</h3>
    @if (definicion().modo === 'resumen') {
      <p class="ayuda">Un renglón por cada combinación; los grupos de afuera llevan subtotal.</p>
    }
    <ul aria-label="Grupos">
      @for (grupo of definicion().grupos; track grupo.campo; let i = $index; let ultimo = $last) {
        <li>
          <span class="nombre">{{ titulo(grupo.campo) }}</span>
          <button matIconButton type="button" [attr.aria-label]="textoDeDireccion('grupo ' + titulo(grupo.campo), grupo.descendente)" (click)="invertirGrupo(i)">
            <mat-icon [svgIcon]="grupo.descendente ? 'abajo' : 'arriba'" aria-hidden="true" />
          </button>
          <span class="botones">
            <button matIconButton type="button" [disabled]="i === 0" [attr.aria-label]="'Subir el grupo ' + titulo(grupo.campo)" (click)="moverGrupo(i, i - 1)">
              <mat-icon svgIcon="arriba" aria-hidden="true" />
            </button>
            <button
              matIconButton
              type="button"
              [disabled]="ultimo"
              [attr.aria-label]="'Bajar el grupo ' + titulo(grupo.campo)"
              (click)="moverGrupo(i, i + 1)"
            >
              <mat-icon svgIcon="abajo" aria-hidden="true" />
            </button>
            <button
              matIconButton
              type="button"
              [disabled]="definicion().modo === 'resumen' && definicion().grupos.length === 1"
              [attr.aria-label]="'Quitar el grupo ' + titulo(grupo.campo)"
              (click)="quitarGrupo(i)"
            >
              <mat-icon svgIcon="cerrar" aria-hidden="true" />
            </button>
          </span>
        </li>
      }
    </ul>
    @if (definicion().grupos.length < maximoDeGrupos) {
      <mat-form-field class="agregar" subscriptSizing="dynamic">
        <mat-label>Agregar grupo</mat-label>
        <mat-select [value]="null" (selectionChange)="agregar($event)">
          @for (campo of disponibles(); track campo.clave) {
            <mat-option [value]="campo.clave">{{ campo.titulo }}</mat-option>
          }
        </mat-select>
      </mat-form-field>
    }

    <h3>Ordenar</h3>
    <ul aria-label="Criterios de orden">
      @for (criterio of definicion().orden; track criterio.campo + '|' + criterio.agregacion; let i = $index) {
        <li>
          <mat-form-field class="nombre" subscriptSizing="dynamic">
            <mat-select [aria-label]="'Criterio de orden ' + (i + 1)" [value]="valorDeOrden(criterio)" (selectionChange)="cambiarCriterio(i, $event.value)">
              @for (opcion of opciones(); track opcion.valor) {
                <mat-option [value]="opcion.valor">{{ opcion.titulo }}</mat-option>
              }
            </mat-select>
          </mat-form-field>
          <button matIconButton type="button" [attr.aria-label]="textoDeDireccion('criterio ' + (i + 1), criterio.descendente)" (click)="invertirOrden(i)">
            <mat-icon [svgIcon]="criterio.descendente ? 'abajo' : 'arriba'" aria-hidden="true" />
          </button>
          <button matIconButton type="button" [attr.aria-label]="'Quitar el criterio ' + (i + 1)" (click)="quitarOrden(i)">
            <mat-icon svgIcon="cerrar" aria-hidden="true" />
          </button>
        </li>
      }
    </ul>
    @if (definicion().orden.length < maximoDeOrden) {
      <button type="button" class="nuevo" (click)="agregarCriterio()">
        <mat-icon svgIcon="agregar" aria-hidden="true" />
        Agregar criterio de orden
      </button>
    }
  `,
  styleUrl: './lista.scss',
  styles: `
    h3 {
      margin: 4px 0 0;
      font: var(--mat-sys-title-small);
    }

    .nuevo {
      display: inline-flex;
      gap: 6px;
      align-items: center;
      align-self: flex-start;
      min-height: 2.5rem;
      padding: 0 12px;
      border: 1px solid var(--mat-sys-outline-variant);
      border-radius: var(--mat-sys-corner-small);
      background: transparent;
      color: var(--mat-sys-primary);
      font: inherit;
      font-weight: 600;
      cursor: pointer;

      &:hover {
        border-color: var(--mat-sys-primary);
      }

      &:focus-visible {
        outline: 3px solid var(--sitio-accent);
        outline-offset: 2px;
      }
    }
  `,
})
export class PanelGrupos {
  readonly definicion = model.required<Definicion>();
  readonly origen = input.required<Origen>();

  protected readonly maximoDeGrupos = LIMITES.grupos;
  protected readonly maximoDeOrden = LIMITES.orden;
  protected readonly disponibles = computed(() => gruposDisponibles(this.definicion(), this.origen()));
  protected readonly opciones = computed(() => opcionesDeOrden(this.definicion(), this.origen()));

  protected titulo(clave: string): string {
    return buscarCampo(this.origen(), clave)?.titulo ?? clave;
  }

  protected textoDeDireccion(que: string, descendente: boolean): string {
    return descendente ? `Orden descendente del ${que}: cambiar a ascendente` : `Orden ascendente del ${que}: cambiar a descendente`;
  }

  protected valorDeOrden(criterio: Orden): string {
    return `${criterio.campo}|${criterio.agregacion ?? ''}`;
  }

  protected agregar(evento: MatSelectChange): void {
    const clave = evento.value as string;
    evento.source.value = null;
    this.definicion.set(agregarGrupo(this.definicion(), this.origen(), clave));
  }

  protected invertirGrupo(indice: number): void {
    const grupos = this.definicion().grupos.map((g, i) => (i === indice ? { ...g, descendente: !g.descendente } : g));
    this.definicion.set({ ...this.definicion(), grupos });
  }

  protected moverGrupo(desde: number, hasta: number): void {
    const grupos = mover(this.definicion().grupos, desde, hasta);
    this.definicion.set(depurar({ ...this.definicion(), grupos }, this.origen()));
  }

  protected quitarGrupo(indice: number): void {
    this.definicion.set(quitar(this.definicion(), this.origen(), 'grupos', indice));
  }

  protected agregarCriterio(): void {
    this.definicion.set(agregarOrden(this.definicion(), this.origen()));
  }

  protected cambiarCriterio(indice: number, valor: string): void {
    const opcion = this.opciones().find((o) => o.valor === valor);
    if (!opcion) {
      return;
    }

    const orden = this.definicion().orden.map((o, i) =>
      i === indice ? { ...o, campo: opcion.campo, agregacion: opcion.agregacion } : o,
    );
    this.definicion.set(depurar({ ...this.definicion(), orden }, this.origen()));
  }

  protected invertirOrden(indice: number): void {
    const orden = this.definicion().orden.map((o, i) => (i === indice ? { ...o, descendente: !o.descendente } : o));
    this.definicion.set({ ...this.definicion(), orden });
  }

  protected quitarOrden(indice: number): void {
    this.definicion.set(quitar(this.definicion(), this.origen(), 'orden', indice));
  }
}
