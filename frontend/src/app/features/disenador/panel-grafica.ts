import { Component, computed, input, model } from '@angular/core';
import { MatOption } from '@angular/material/core';
import { MatFormField, MatLabel } from '@angular/material/form-field';
import { MatSelect } from '@angular/material/select';
import { MatSlideToggle } from '@angular/material/slide-toggle';

import {
  NOMBRE_DE_AGREGACION,
  agregacionesNumericas,
  buscarCampo,
  categoriasDeGrafica,
  depurar,
  graficaPara,
  medidasDeGrafica,
} from '../../core/definicion';
import { Definicion, Grafica, Origen } from '../../core/modelos';

/** Una gráfica opcional que acompaña a la tabla, en la vista previa y en los archivos. */
@Component({
  selector: 'app-panel-grafica',
  imports: [MatFormField, MatLabel, MatOption, MatSelect, MatSlideToggle],
  template: `
    <mat-slide-toggle [checked]="!!definicion().grafica" (change)="activar($event.checked)">Incluir una gráfica</mat-slide-toggle>

    @if (definicion().grafica; as grafica) {
      <mat-form-field subscriptSizing="dynamic">
        <mat-label>Tipo de gráfica</mat-label>
        <mat-select [value]="grafica.tipo" (selectionChange)="cambiar({ tipo: $event.value, limite: null })">
          <mat-option value="barras">Barras</mat-option>
          <mat-option value="lineas">Líneas</mat-option>
          <mat-option value="dona">Dona</mat-option>
        </mat-select>
      </mat-form-field>
      <mat-form-field subscriptSizing="dynamic">
        <mat-label>Categorías</mat-label>
        <mat-select [value]="grafica.categoria" (selectionChange)="cambiar({ categoria: $event.value })">
          @for (campo of categorias(); track campo.clave) {
            <mat-option [value]="campo.clave">{{ campo.titulo }}</mat-option>
          }
        </mat-select>
      </mat-form-field>
      <div class="medida">
        <mat-form-field subscriptSizing="dynamic">
          <mat-label>Qué mide</mat-label>
          <mat-select [value]="grafica.medida" (selectionChange)="cambiar({ medida: $event.value })">
            @for (campo of medidas(); track campo.clave) {
              <mat-option [value]="campo.clave">{{ campo.titulo }}</mat-option>
            }
          </mat-select>
        </mat-form-field>
        <mat-form-field subscriptSizing="dynamic">
          <mat-label>Resumen</mat-label>
          <mat-select [value]="grafica.agregacion" (selectionChange)="cambiar({ agregacion: $event.value })">
            @for (agregacion of agregaciones(); track agregacion) {
              <mat-option [value]="agregacion">{{ nombres[agregacion] }}</mat-option>
            }
          </mat-select>
        </mat-form-field>
      </div>
      @if (definicion().modo === 'resumen') {
        <p class="ayuda">En un resumen, las categorías salen de los grupos.</p>
      }
    }
  `,
  styleUrl: './lista.scss',
  styles: `
    .medida {
      display: grid;
      grid-template-columns: 3fr 2fr;
      gap: 8px;
    }

    mat-form-field {
      width: 100%;
    }
  `,
})
export class PanelGrafica {
  readonly definicion = model.required<Definicion>();
  readonly origen = input.required<Origen>();

  protected readonly nombres = NOMBRE_DE_AGREGACION;
  protected readonly categorias = computed(() => categoriasDeGrafica(this.definicion(), this.origen()));
  protected readonly medidas = computed(() => medidasDeGrafica(this.origen()));
  protected readonly agregaciones = computed(() => {
    const campo = buscarCampo(this.origen(), this.definicion().grafica?.medida ?? '');
    return campo ? agregacionesNumericas(campo) : [];
  });

  protected activar(activa: boolean): void {
    this.definicion.set(
      activa ? graficaPara(this.definicion(), this.origen()) : { ...this.definicion(), grafica: null },
    );
  }

  protected cambiar(parte: Partial<Grafica>): void {
    const grafica = this.definicion().grafica;
    if (grafica) {
      this.definicion.set(depurar({ ...this.definicion(), grafica: { ...grafica, ...parte } }, this.origen()));
    }
  }
}
