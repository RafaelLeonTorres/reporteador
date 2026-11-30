import { Component, ElementRef, inject, input, output, resource, signal, viewChild } from '@angular/core';
import { MatAutocomplete, MatAutocompleteSelectedEvent, MatAutocompleteTrigger } from '@angular/material/autocomplete';
import { MatChipGrid, MatChipInput, MatChipInputEvent, MatChipRemove, MatChipRow } from '@angular/material/chips';
import { MatOption } from '@angular/material/core';
import { MatFormField, MatHint, MatLabel } from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';

import { ApiReportes } from '../../core/api-reportes';
import { retrasada } from '../../core/senales';

/**
 * Los valores de texto de un filtro: uno solo (con sugerencias si el campo tiene muchos valores, como un cliente) o una
 * lista de fichas para "es alguno de".
 */
@Component({
  selector: 'app-valores-de-texto',
  imports: [
    MatAutocomplete, MatAutocompleteTrigger, MatChipGrid, MatChipInput, MatChipRemove, MatChipRow, MatFormField,
    MatHint, MatIcon, MatInput, MatLabel, MatOption,
  ],
  template: `
    @if (multiple()) {
      <mat-form-field subscriptSizing="dynamic">
        <mat-label>{{ etiqueta() }}</mat-label>
        <mat-chip-grid #fichas [attr.aria-label]="etiqueta()">
          @for (valor of valores(); track valor) {
            <mat-chip-row (removed)="quitar(valor)">
              {{ valor }}
              <button matChipRemove type="button" [attr.aria-label]="'Quitar ' + valor">
                <mat-icon svgIcon="cerrar" aria-hidden="true" />
              </button>
            </mat-chip-row>
          }
        </mat-chip-grid>
        <input
          #entrada
          [matChipInputFor]="fichas"
          [matAutocomplete]="lista"
          [attr.aria-label]="etiqueta()"
          (input)="texto.set(entrada.value)"
          (focus)="enfocado.set(true)"
          (matChipInputTokenEnd)="agregar($event)"
        />
        <mat-hint>Escribe y presiona Enter.</mat-hint>
        <mat-autocomplete #lista="matAutocomplete" (optionSelected)="elegir($event)">
          @for (sugerencia of sugerencias.value() ?? []; track sugerencia) {
            <mat-option [value]="sugerencia">{{ sugerencia }}</mat-option>
          }
        </mat-autocomplete>
      </mat-form-field>
    } @else {
      <mat-form-field subscriptSizing="dynamic">
        <mat-label>{{ etiqueta() }}</mat-label>
        <input
          #unico
          matInput
          maxlength="100"
          autocomplete="off"
          [matAutocomplete]="listaUnica"
          [value]="valores()[0] ?? ''"
          (focus)="enfocado.set(true)"
          (input)="escribir(unico.value)"
        />
        <mat-autocomplete #listaUnica="matAutocomplete" (optionSelected)="elegirUnico($event)">
          @for (sugerencia of sugerencias.value() ?? []; track sugerencia) {
            <mat-option [value]="sugerencia">{{ sugerencia }}</mat-option>
          }
        </mat-autocomplete>
      </mat-form-field>
    }
  `,
  styles: `
    :host {
      display: block;
      width: 100%;
    }

    mat-form-field {
      width: 100%;
    }
  `,
})
export class ValoresDeTexto {
  private readonly api = inject(ApiReportes);

  readonly origen = input.required<string>();
  readonly campo = input.required<string>();
  readonly etiqueta = input.required<string>();
  readonly valores = input.required<string[]>();
  readonly multiple = input(false);
  /** Si el campo tiene sugerencias en la API. */
  readonly sugerible = input(true);
  readonly cambio = output<string[]>();

  protected readonly texto = signal('');
  protected readonly enfocado = signal(false);
  private readonly buscado = retrasada(this.texto, 250);
  private readonly entrada = viewChild<ElementRef<HTMLInputElement>>('entrada');

  // Se piden sugerencias solo cuando alguien está escribiendo en el campo.
  protected readonly sugerencias = resource({
    params: () =>
      this.sugerible() && this.enfocado()
        ? { origen: this.origen(), campo: this.campo(), texto: this.buscado() }
        : undefined,
    loader: ({ params }) => this.api.sugerencias(params.origen, params.campo, params.texto),
  });

  protected escribir(valor: string): void {
    this.texto.set(valor);
    this.cambio.emit([valor]);
  }

  protected elegirUnico(evento: MatAutocompleteSelectedEvent): void {
    this.cambio.emit([evento.option.value as string]);
  }

  protected agregar(evento: MatChipInputEvent): void {
    const valor = evento.value.trim();
    evento.chipInput.clear();
    this.texto.set('');
    this.sumar(valor);
  }

  protected elegir(evento: MatAutocompleteSelectedEvent): void {
    const entrada = this.entrada()?.nativeElement;
    if (entrada) {
      entrada.value = '';
    }

    this.texto.set('');
    evento.option.deselect();
    this.sumar(evento.option.value as string);
  }

  protected quitar(valor: string): void {
    this.cambio.emit(this.valores().filter((v) => v !== valor));
  }

  private sumar(valor: string): void {
    if (valor && !this.valores().includes(valor) && this.valores().length < 50) {
      this.cambio.emit([...this.valores(), valor]);
    }
  }
}
