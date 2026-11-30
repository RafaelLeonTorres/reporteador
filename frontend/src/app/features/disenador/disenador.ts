import { DecimalPipe } from '@angular/common';
import { httpResource } from '@angular/common/http';
import { Component, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatFormField, MatLabel } from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { MatProgressBar } from '@angular/material/progress-bar';

import { ApiReportes, Formato, ServicioCatalogo } from '../../core/api-reportes';
import { definicionInicial, depurar, filtroCompleto, normalizar, paraLaApi } from '../../core/definicion';
import { descargarArchivo } from '../../core/descarga';
import { aErrorApi } from '../../core/errores-api';
import { Guardados } from '../../core/guardados';
import { Definicion, VistaPrevia } from '../../core/modelos';
import { conUltimoValor, retrasada } from '../../core/senales';
import { GraficaReporte } from './grafica-reporte';
import { PanelColumnas } from './panel-columnas';
import { PanelDatos } from './panel-datos';
import { PanelFiltros } from './panel-filtros';
import { PanelGrafica } from './panel-grafica';
import { PanelGrupos } from './panel-grupos';
import { TablaReporte } from './tabla-reporte';

/**
 * El diseñador: a la izquierda la configuración y a la derecha la vista previa, que se actualiza sola. Lo que se descarga
 * es exactamente lo que se ve, porque la API calcula las tres salidas con el mismo motor.
 */
@Component({
  selector: 'app-disenador',
  imports: [
    DecimalPipe, GraficaReporte, MatButton, MatFormField, MatIcon, MatInput, MatLabel, MatProgressBar, PanelColumnas,
    PanelDatos, PanelFiltros, PanelGrafica, PanelGrupos, TablaReporte,
  ],
  templateUrl: './disenador.html',
  styleUrl: './disenador.scss',
})
export class Disenador {
  private readonly api = inject(ApiReportes);
  protected readonly catalogo = inject(ServicioCatalogo);
  private readonly guardados = inject(Guardados);

  /** De la URL: <c>/disenador?ejemplo=clave</c> o <c>?guardado=id</c>. */
  readonly ejemplo = input<string>();
  readonly guardado = input<string>();

  readonly definicion = signal<Definicion>(definicionInicial());
  protected readonly cargandoEjemplo = signal(false);
  protected readonly falloAlCargar = signal<string | null>(null);

  protected readonly origenes = this.catalogo.origenes;
  protected readonly origen = computed(() => this.catalogo.origen(this.definicion().origen));

  /** El JSON que se manda; sin título (o mientras se carga un ejemplo) no se manda nada. */
  private readonly cuerpo = computed(() => {
    const definicion = this.definicion();
    if (!this.origen() || this.cargandoEjemplo() || !definicion.titulo.trim()) {
      return undefined;
    }

    return JSON.stringify(paraLaApi(definicion));
  });

  // Una pausa para no pedir en cada tecla; la primera vista previa (antes no había nada que pedir) sale de inmediato.
  private readonly cuerpoRetrasado = retrasada(this.cuerpo, 400, (anterior) => anterior === undefined);

  protected readonly previa = httpResource<VistaPrevia>(() => {
    const body = this.cuerpoRetrasado();
    return body
      ? { url: '/api/reportes/vista-previa', method: 'POST', body, headers: { 'Content-Type': 'application/json' } }
      : undefined;
  });

  protected readonly fallo = computed(() => {
    const error = this.previa.error();
    return error ? aErrorApi(error) : null;
  });

  /** La última vista previa buena, para no parpadear mientras llega la siguiente. */
  protected readonly vista = conUltimoValor(() => (this.previa.hasValue() ? this.previa.value() : undefined));

  protected readonly actualizando = computed(() => this.previa.isLoading() || this.cuerpo() !== this.cuerpoRetrasado());

  /** Los errores de la API sobre filtros, en la posición que tienen en la definición. */
  protected readonly erroresDeFiltro = computed<Record<number, string>>(() => {
    const campos = this.fallo()?.campos ?? {};
    // La API numera solo los filtros que se mandaron (los completos).
    const enviados = this.definicion()
      .filtros.map((filtro, indice) => ({ filtro, indice }))
      .filter(({ filtro }) => filtroCompleto(filtro))
      .map(({ indice }) => indice);
    const errores: Record<number, string> = {};
    for (const [campo, mensajes] of Object.entries(campos)) {
      const coincidencia = /^filtros\[(\d+)\]/.exec(campo);
      const original = coincidencia ? enviados[Number(coincidencia[1])] : undefined;
      if (original !== undefined && mensajes[0]) {
        errores[original] = mensajes[0];
      }
    }

    return errores;
  });

  protected readonly mensajes = computed(() => Object.values(this.fallo()?.campos ?? {}).flat());

  protected readonly exportando = signal<Formato | null>(null);
  protected readonly falloDeExportacion = signal<string | null>(null);
  protected readonly aviso = signal('');
  protected readonly guardando = signal(false);
  protected readonly nombre = signal('');

  constructor() {
    effect(() => {
      const clave = this.ejemplo();
      if (clave) {
        untracked(() => void this.cargarEjemplo(clave));
      }
    });
    effect(() => {
      const id = this.guardado();
      if (id) {
        untracked(() => this.cargarGuardado(id));
      }
    });
  }

  protected cambiar(definicion: Definicion): void {
    this.definicion.set(definicion);
    this.falloDeExportacion.set(null);
  }

  protected puedeExportar(formato: Formato): boolean {
    const vista = this.vista();
    if (!vista || !this.cuerpo() || this.fallo() || this.exportando()) {
      return false;
    }

    return formato === 'pdf' ? vista.pdf.disponible : vista.excel.disponible;
  }

  protected async exportar(formato: Formato): Promise<void> {
    if (!this.puedeExportar(formato)) {
      return;
    }

    this.exportando.set(formato);
    this.falloDeExportacion.set(null);
    this.aviso.set(formato === 'pdf' ? 'Generando el PDF…' : 'Generando el Excel…');
    try {
      const archivo = await this.api.exportar(formato, this.definicion());
      descargarArchivo(archivo.nombre, archivo.contenido);
      this.aviso.set(`Se descargó ${archivo.nombre}.`);
    } catch (error) {
      const explicado = aErrorApi(error);
      this.falloDeExportacion.set(explicado.detalle ?? explicado.titulo);
      this.aviso.set('');
    } finally {
      this.exportando.set(null);
    }
  }

  protected abrirGuardado(): void {
    if (!this.nombre()) {
      this.nombre.set(this.definicion().titulo);
    }

    this.guardando.set(true);
  }

  protected guardar(evento: Event, nombre: string): void {
    evento.preventDefault();
    if (!nombre.trim()) {
      return;
    }

    const reporte = this.guardados.guardar(nombre, this.definicion());
    this.nombre.set(reporte.nombre);
    this.guardando.set(false);
    this.aviso.set(`Guardado «${reporte.nombre}» en este navegador.`);
  }

  private async cargarEjemplo(clave: string): Promise<void> {
    this.cargandoEjemplo.set(true);
    this.falloAlCargar.set(null);
    try {
      const ejemplos = await this.api.ejemplos();
      const ejemplo = ejemplos.find((e) => e.clave === clave);
      if (ejemplo) {
        this.definicion.set(normalizar(ejemplo.definicion));
        this.nombre.set('');
      } else {
        this.falloAlCargar.set('No existe ese ejemplo.');
      }
    } catch (error) {
      this.falloAlCargar.set(aErrorApi(error).titulo);
    } finally {
      this.cargandoEjemplo.set(false);
    }
  }

  private cargarGuardado(id: string): void {
    const reporte = this.guardados.buscar(id);
    if (!reporte) {
      this.falloAlCargar.set('Ese reporte guardado ya no existe en este navegador.');
      return;
    }

    this.falloAlCargar.set(null);
    this.nombre.set(reporte.nombre);
    const definicion = normalizar(reporte.definicion);
    const origen = this.catalogo.origen(definicion.origen);
    this.definicion.set(origen ? depurar(definicion, origen) : definicion);
  }
}
