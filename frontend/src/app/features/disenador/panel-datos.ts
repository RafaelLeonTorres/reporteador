import { Component, input, model } from '@angular/core';
import { MatOption } from '@angular/material/core';
import { MatError, MatFormField, MatHint, MatLabel } from '@angular/material/form-field';
import { MatInput } from '@angular/material/input';
import { MatRadioButton, MatRadioGroup } from '@angular/material/radio';
import { MatSelect } from '@angular/material/select';

import { cambiarModo, definicionPara } from '../../core/definicion';
import { Definicion, Modo, Origen, Orientacion, TamanoHoja } from '../../core/modelos';

/** De dónde salen los datos, cómo se llama el reporte, en qué modo va y en qué hoja se imprime. */
@Component({
  selector: 'app-panel-datos',
  imports: [MatError, MatFormField, MatHint, MatInput, MatLabel, MatOption, MatRadioButton, MatRadioGroup, MatSelect],
  template: `
    <mat-form-field subscriptSizing="dynamic">
      <mat-label>Origen de datos</mat-label>
      <mat-select [value]="definicion().origen" (selectionChange)="cambiarOrigen($event.value)">
        @for (o of origenes(); track o.clave) {
          <mat-option [value]="o.clave">{{ o.titulo }}</mat-option>
        }
      </mat-select>
      <mat-hint>{{ origen().descripcion }}</mat-hint>
    </mat-form-field>

    <mat-form-field subscriptSizing="dynamic">
      <mat-label>Título</mat-label>
      <input
        #titulo
        matInput
        maxlength="120"
        required
        [value]="definicion().titulo"
        (input)="emitir({ titulo: titulo.value })"
      />
      <mat-error>Escribe un título.</mat-error>
    </mat-form-field>

    <mat-form-field subscriptSizing="dynamic">
      <mat-label>Subtítulo (opcional)</mat-label>
      <input #subtitulo matInput maxlength="200" [value]="definicion().subtitulo" (input)="emitir({ subtitulo: subtitulo.value })" />
    </mat-form-field>

    <fieldset>
      <legend>Modo</legend>
      <mat-radio-group [value]="definicion().modo" (change)="modo($event.value)">
        <mat-radio-button value="detalle">Detalle: un renglón por registro</mat-radio-button>
        <mat-radio-button value="resumen">Resumen: un renglón por grupo</mat-radio-button>
      </mat-radio-group>
    </fieldset>

    <div class="hoja">
      <mat-form-field subscriptSizing="dynamic">
        <mat-label>Hoja</mat-label>
        <mat-select [value]="definicion().pagina.tamano" (selectionChange)="tamano($event.value)">
          <mat-option value="carta">Carta</mat-option>
          <mat-option value="a4">A4</mat-option>
          <mat-option value="oficio">Oficio</mat-option>
        </mat-select>
      </mat-form-field>
      <mat-form-field subscriptSizing="dynamic">
        <mat-label>Orientación</mat-label>
        <mat-select [value]="definicion().pagina.orientacion" (selectionChange)="orientacion($event.value)">
          <mat-option value="vertical">Vertical</mat-option>
          <mat-option value="horizontal">Horizontal</mat-option>
        </mat-select>
      </mat-form-field>
    </div>
    @if (definicion().columnas.length > 7 && definicion().pagina.orientacion === 'vertical') {
      <p class="consejo">Con tantas columnas, la hoja horizontal se lee mejor.</p>
    }
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: 12px;
    }

    mat-form-field {
      width: 100%;
    }

    fieldset {
      margin: 0;
      padding: 0;
      border: 0;
    }

    legend {
      padding: 0;
      font-weight: 600;
      font-size: 0.93rem;
    }

    mat-radio-group {
      display: flex;
      flex-direction: column;
    }

    .hoja {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 8px;
    }

    .consejo {
      margin: 0;
      color: var(--sitio-ink-2);
      font-size: 0.9rem;
    }
  `,
})
export class PanelDatos {
  readonly definicion = model.required<Definicion>();
  readonly origen = input.required<Origen>();
  readonly origenes = input.required<Origen[]>();

  protected emitir(parte: Partial<Definicion>): void {
    this.definicion.set({ ...this.definicion(), ...parte });
  }

  protected cambiarOrigen(clave: string): void {
    const nuevo = this.origenes().find((o) => o.clave === clave);
    if (nuevo && clave !== this.definicion().origen) {
      this.definicion.set(definicionPara(nuevo, this.definicion()));
    }
  }

  protected modo(modo: Modo): void {
    this.definicion.set(cambiarModo(this.definicion(), this.origen(), modo));
  }

  protected tamano(tamano: TamanoHoja): void {
    this.emitir({ pagina: { ...this.definicion().pagina, tamano } });
  }

  protected orientacion(orientacion: Orientacion): void {
    this.emitir({ pagina: { ...this.definicion().pagina, orientacion } });
  }
}
