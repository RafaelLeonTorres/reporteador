import { CdkDrag, CdkDragDrop, CdkDragHandle, CdkDropList } from '@angular/cdk/drag-drop';
import { Component, computed, input, model } from '@angular/core';
import { MatIconButton } from '@angular/material/button';
import { MatOption } from '@angular/material/core';
import { MatFormField, MatLabel } from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatSelect, MatSelectChange } from '@angular/material/select';

import {
  LIMITES,
  NOMBRE_DE_AGREGACION,
  agregarColumna,
  buscarCampo,
  cambiarColumna,
  columnasDisponibles,
  mover,
  quitar,
} from '../../core/definicion';
import { Agregacion, Columna, Definicion, Origen } from '../../core/modelos';

/** Las columnas del reporte: se agregan, se ordenan (arrastrando o con los botones) y se elige cómo se resumen. */
@Component({
  selector: 'app-panel-columnas',
  imports: [CdkDrag, CdkDragHandle, CdkDropList, MatFormField, MatIcon, MatIconButton, MatLabel, MatOption, MatSelect],
  template: `
    <p class="ayuda">
      @if (definicion().modo === 'resumen') {
        Las medidas de cada grupo. La primera columna es el grupo más interno.
      } @else {
        Lo que se ve de cada registro. La agregación es la de los subtotales.
      }
    </p>

    <ul cdkDropList (cdkDropListDropped)="soltar($event)" [attr.aria-label]="'Columnas del reporte'">
      @for (columna of definicion().columnas; track columna.campo + '|' + columna.agregacion; let i = $index; let ultimo = $last) {
        <li cdkDrag>
          <span class="asa" cdkDragHandle aria-hidden="true"><mat-icon svgIcon="arrastrar" /></span>
          <span class="nombre">{{ titulo(columna.campo) }}</span>
          @if (agregaciones(columna); as opciones) {
            <mat-form-field class="agregacion" subscriptSizing="dynamic">
              <mat-select
                [aria-label]="'Cómo resumir ' + titulo(columna.campo)"
                [value]="columna.agregacion ?? ''"
                (selectionChange)="resumir(i, $event.value)"
              >
                @if (definicion().modo === 'detalle') {
                  <mat-option value="">Sin total</mat-option>
                }
                @for (agregacion of opciones; track agregacion) {
                  <mat-option [value]="agregacion">{{ nombres[agregacion] }}</mat-option>
                }
              </mat-select>
            </mat-form-field>
          }
          <span class="botones">
            <button matIconButton type="button" [disabled]="i === 0" [attr.aria-label]="'Subir ' + titulo(columna.campo)" (click)="mover_(i, i - 1)">
              <mat-icon svgIcon="arriba" aria-hidden="true" />
            </button>
            <button matIconButton type="button" [disabled]="ultimo" [attr.aria-label]="'Bajar ' + titulo(columna.campo)" (click)="mover_(i, i + 1)">
              <mat-icon svgIcon="abajo" aria-hidden="true" />
            </button>
            <button
              matIconButton
              type="button"
              [disabled]="definicion().columnas.length === 1"
              [attr.aria-label]="'Quitar ' + titulo(columna.campo)"
              (click)="quitarColumna(i)"
            >
              <mat-icon svgIcon="cerrar" aria-hidden="true" />
            </button>
          </span>
        </li>
      }
    </ul>

    @if (definicion().columnas.length < maximo) {
      <mat-form-field class="agregar" subscriptSizing="dynamic">
        <mat-label>Agregar columna</mat-label>
        <mat-select [value]="null" (selectionChange)="agregar($event)">
          @for (campo of disponibles(); track campo.clave) {
            <mat-option [value]="campo.clave">{{ campo.titulo }}</mat-option>
          }
        </mat-select>
      </mat-form-field>
    } @else {
      <p class="ayuda">Un reporte admite hasta {{ maximo }} columnas.</p>
    }
  `,
  styleUrl: './lista.scss',
})
export class PanelColumnas {
  readonly definicion = model.required<Definicion>();
  readonly origen = input.required<Origen>();

  protected readonly nombres = NOMBRE_DE_AGREGACION;
  protected readonly maximo = LIMITES.columnas;
  protected readonly disponibles = computed(() => columnasDisponibles(this.definicion(), this.origen()));

  protected titulo(clave: string): string {
    return buscarCampo(this.origen(), clave)?.titulo ?? clave;
  }

  /** Las agregaciones que se pueden elegir; nulo si el campo no se resume. */
  protected agregaciones(columna: Columna): Agregacion[] | null {
    const campo = buscarCampo(this.origen(), columna.campo);
    return campo && campo.agregaciones.length > 0 ? campo.agregaciones : null;
  }

  protected agregar(evento: MatSelectChange): void {
    const clave = evento.value as string;
    evento.source.value = null;
    this.definicion.set(agregarColumna(this.definicion(), this.origen(), clave));
  }

  protected resumir(indice: number, valor: Agregacion | ''): void {
    this.definicion.set(cambiarColumna(this.definicion(), this.origen(), indice, valor || null));
  }

  protected mover_(desde: number, hasta: number): void {
    this.definicion.set({ ...this.definicion(), columnas: mover(this.definicion().columnas, desde, hasta) });
  }

  protected soltar(evento: CdkDragDrop<unknown>): void {
    this.mover_(evento.previousIndex, evento.currentIndex);
  }

  protected quitarColumna(indice: number): void {
    this.definicion.set(quitar(this.definicion(), this.origen(), 'columnas', indice));
  }
}
