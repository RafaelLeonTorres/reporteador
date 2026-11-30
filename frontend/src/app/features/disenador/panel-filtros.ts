import { Component, input, model } from '@angular/core';
import { MatIconButton } from '@angular/material/button';
import { MatOption } from '@angular/material/core';
import { MatFormField, MatLabel, MatSuffix } from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { MatSelect, MatSelectChange } from '@angular/material/select';

import {
  LIMITES,
  agregarFiltro,
  buscarCampo,
  cambiarOperador,
  cambiarValores,
  filtroCompleto,
  nombreDeOperador,
  quitar,
} from '../../core/definicion';
import { Campo, Definicion, Filtro, Operador, Origen } from '../../core/modelos';
import { ValoresDeTexto } from './valores-de-texto';

/** Los filtros: cada uno con su operador y el control adecuado para su tipo de dato. */
@Component({
  selector: 'app-panel-filtros',
  imports: [
    MatFormField, MatIcon, MatIconButton, MatInput, MatLabel, MatOption, MatSelect, MatSuffix, ValoresDeTexto,
  ],
  template: `
    @if (definicion().filtros.length === 0) {
      <p class="ayuda">Sin filtros: entran todos los registros.</p>
    }

    <ul>
      @for (filtro of definicion().filtros; track $index + filtro.campo; let i = $index) {
        @let campo = campoDe(filtro);
        @if (campo) {
          <li class="filtro">
            <div class="cabecera">
              <strong>{{ campo.titulo }}</strong>
              <mat-form-field class="operador" subscriptSizing="dynamic">
                <mat-select [aria-label]="'Condición de ' + campo.titulo" [value]="filtro.operador" (selectionChange)="operador(i, $event.value)">
                  @for (op of campo.operadores; track op) {
                    <mat-option [value]="op">{{ nombre(op, campo) }}</mat-option>
                  }
                </mat-select>
              </mat-form-field>
              <button matIconButton type="button" [attr.aria-label]="'Quitar el filtro de ' + campo.titulo" (click)="quitarFiltro(i)">
                <mat-icon svgIcon="cerrar" aria-hidden="true" />
              </button>
            </div>

            <div class="valores">
              @if (campo.valores === 'lista') {
                <mat-form-field subscriptSizing="dynamic">
                  <mat-label>Valor de {{ campo.titulo }}</mat-label>
                  @if (esDeLista(filtro.operador)) {
                    <mat-select multiple [value]="filtro.valores" (selectionChange)="valores(i, $event.value)">
                      @for (opcion of campo.opciones ?? []; track opcion) {
                        <mat-option [value]="opcion">{{ opcion }}</mat-option>
                      }
                    </mat-select>
                  } @else {
                    <mat-select [value]="filtro.valores[0] ?? ''" (selectionChange)="valores(i, [$event.value])">
                      @for (opcion of campo.opciones ?? []; track opcion) {
                        <mat-option [value]="opcion">{{ opcion }}</mat-option>
                      }
                    </mat-select>
                  }
                </mat-form-field>
              } @else if (campo.tipo === 'texto') {
                <app-valores-de-texto
                  [origen]="origen().clave"
                  [campo]="campo.clave"
                  [etiqueta]="'Valor de ' + campo.titulo"
                  [valores]="filtro.valores"
                  [multiple]="esDeLista(filtro.operador)"
                  [sugerible]="campo.valores === 'sugerencias'"
                  (cambio)="valores(i, $event)"
                />
              } @else {
                @for (valor of filtro.valores; track $index; let j = $index) {
                  <mat-form-field subscriptSizing="dynamic">
                    <mat-label>{{ filtro.operador === 'entre' ? (j === 0 ? 'Desde' : 'Hasta') : 'Valor de ' + campo.titulo }}</mat-label>
                    <!-- Los números van como texto: con type="number", escribir "1." dejaría el campo vacío a la mitad. Una
                         fecha a medio escribir (badInput) tampoco se manda, para no borrar lo que ya se escribió. -->
                    <input
                      #dato
                      matInput
                      [type]="tipoDeEntrada(campo)"
                      [attr.inputmode]="campo.tipo === 'entero' ? 'numeric' : esFecha(campo) ? null : 'decimal'"
                      [attr.placeholder]="campo.tipo === 'mes' ? 'aaaa-mm' : null"
                      [value]="valor"
                      (input)="dato.validity.badInput || valorEn(i, j, dato.value)"
                    />
                    @if (campo.tipo === 'porcentaje') {
                      <span matTextSuffix>%</span>
                    }
                  </mat-form-field>
                }
              }
            </div>

            @if (errores()[i]; as error) {
              <p class="error" role="alert">{{ error }}</p>
            } @else if (!completo(filtro)) {
              <p class="ayuda">Completa el valor para aplicar este filtro.</p>
            }
          </li>
        }
      }
    </ul>

    @if (definicion().filtros.length < maximo) {
      <mat-form-field class="agregar" subscriptSizing="dynamic">
        <mat-label>Agregar filtro</mat-label>
        <mat-select [value]="null" (selectionChange)="agregar($event)">
          @for (campo of origen().campos; track campo.clave) {
            <mat-option [value]="campo.clave">{{ campo.titulo }}</mat-option>
          }
        </mat-select>
      </mat-form-field>
    }
  `,
  styleUrl: './lista.scss',
  styles: `
    .filtro {
      flex-direction: column;
      align-items: stretch;
      gap: 6px;
      padding: 8px;
    }

    /* El nombre del campo con su botón de quitar, y debajo la condición a todo lo ancho. */
    .cabecera {
      display: grid;
      grid-template-columns: minmax(0, 1fr) auto;
      grid-template-areas:
        'titulo quitar'
        'operador operador';
      align-items: center;

      strong {
        grid-area: titulo;
      }

      button {
        grid-area: quitar;
      }

      .operador {
        grid-area: operador;
        width: 100%;
      }
    }

    .valores {
      display: flex;
      flex-wrap: wrap;
      gap: 8px;

      > * {
        flex: 1;
        min-width: 8rem;
      }
    }

    .error {
      margin: 0;
      color: var(--mat-sys-error);
      font-size: 0.9rem;
    }
  `,
})
export class PanelFiltros {
  readonly definicion = model.required<Definicion>();
  readonly origen = input.required<Origen>();
  /** El mensaje de la API de cada filtro, por su posición en la definición. */
  readonly errores = input<Record<number, string>>({});

  protected readonly maximo = LIMITES.filtros;
  protected readonly completo = filtroCompleto;

  protected campoDe(filtro: Filtro): Campo | undefined {
    return buscarCampo(this.origen(), filtro.campo);
  }

  protected nombre(operador: Operador, campo: Campo): string {
    return nombreDeOperador(operador, campo.tipo);
  }

  protected esDeLista(operador: Operador): boolean {
    return operador === 'enLista' || operador === 'noEnLista';
  }

  protected esFecha(campo: Campo): boolean {
    return campo.tipo === 'fecha' || campo.tipo === 'mes';
  }

  protected tipoDeEntrada(campo: Campo): string {
    switch (campo.tipo) {
      case 'fecha':
        return 'date';
      case 'mes':
        return 'month';
      default:
        return 'text';
    }
  }

  protected agregar(evento: MatSelectChange): void {
    const clave = evento.value as string;
    evento.source.value = null;
    this.definicion.set(agregarFiltro(this.definicion(), this.origen(), clave));
  }

  protected operador(indice: number, operador: Operador): void {
    this.definicion.set(cambiarOperador(this.definicion(), indice, operador));
  }

  protected valores(indice: number, valores: string[]): void {
    this.definicion.set(cambiarValores(this.definicion(), indice, valores));
  }

  protected valorEn(indice: number, posicion: number, valor: string): void {
    const actuales = [...(this.definicion().filtros[indice]?.valores ?? [])];
    actuales[posicion] = valor;
    this.valores(indice, actuales);
  }

  protected quitarFiltro(indice: number): void {
    this.definicion.set(quitar(this.definicion(), this.origen(), 'filtros', indice));
  }
}
