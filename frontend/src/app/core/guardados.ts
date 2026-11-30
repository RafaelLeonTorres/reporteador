import { DOCUMENT, Injectable, inject, signal } from '@angular/core';

import { normalizar } from './definicion';
import { Definicion } from './modelos';

export interface ReporteGuardado {
  id: string;
  nombre: string;
  actualizado: string;
  definicion: Definicion;
}

export const CLAVE_DE_GUARDADOS = 'reporteador.guardados.v1';
export const MAXIMO_DE_GUARDADOS = 50;

/** <c>crypto.randomUUID</c> solo existe en contextos seguros: abriendo la app por IP en la red local no está. */
function nuevoId(): string {
  return crypto.randomUUID?.() ?? `${Date.now().toString(36)}-${Math.random().toString(36).slice(2, 10)}`;
}

/** Tus reportes guardados: viven en este navegador (localStorage), no en el servidor. */
@Injectable({ providedIn: 'root' })
export class Guardados {
  private readonly almacen = inject(DOCUMENT).defaultView?.localStorage;
  readonly todos = signal<ReporteGuardado[]>(this.leer());

  buscar(id: string): ReporteGuardado | undefined {
    return this.todos().find((r) => r.id === id);
  }

  /** Guarda con ese nombre; si ya existe uno igual (sin distinguir mayúsculas), lo reemplaza. */
  guardar(nombre: string, definicion: Definicion): ReporteGuardado {
    const limpio = nombre.trim();
    const existente = this.todos().find((r) => r.nombre.toLocaleLowerCase('es') === limpio.toLocaleLowerCase('es'));
    const reporte: ReporteGuardado = {
      id: existente?.id ?? nuevoId(),
      nombre: limpio,
      actualizado: new Date().toISOString(),
      definicion: structuredClone(definicion),
    };
    const otros = this.todos().filter((r) => r.id !== reporte.id);
    this.escribir([reporte, ...otros].slice(0, MAXIMO_DE_GUARDADOS));
    return reporte;
  }

  borrar(id: string): void {
    this.escribir(this.todos().filter((r) => r.id !== id));
  }

  private leer(): ReporteGuardado[] {
    try {
      const datos: unknown = JSON.parse(this.almacen?.getItem(CLAVE_DE_GUARDADOS) ?? '[]');
      if (!Array.isArray(datos)) {
        return [];
      }

      // Lo guardado puede venir de otra versión o haberse editado a mano: solo se usa lo que tiene la forma esperada.
      return datos
        .filter(
          (r): r is ReporteGuardado =>
            !!r && typeof r.id === 'string' && typeof r.nombre === 'string' && typeof r.definicion === 'object',
        )
        .map((r) => ({ ...r, definicion: normalizar(r.definicion) }));
    } catch {
      return [];
    }
  }

  private escribir(reportes: ReporteGuardado[]): void {
    this.todos.set(reportes);
    try {
      this.almacen?.setItem(CLAVE_DE_GUARDADOS, JSON.stringify(reportes));
    } catch {
      // Sin almacenamiento (modo privado o lleno): se conservan hasta cerrar la página.
    }
  }
}
