import { HttpClient, HttpResponse, httpResource } from '@angular/common/http';
import { Injectable, computed, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';

import { nombreDeDescarga } from './descarga';
import { paraLaApi } from './definicion';
import { conCuerpoLegible } from './errores-api';
import { Catalogo, Definicion, Ejemplo, Origen } from './modelos';

export type Formato = 'pdf' | 'excel';

export interface ArchivoDescargado {
  nombre: string;
  contenido: Blob;
}

/** El catálogo de orígenes, que no cambia mientras la API corre: se pide una vez para toda la app. */
@Injectable({ providedIn: 'root' })
export class ServicioCatalogo {
  readonly recurso = httpResource<Catalogo>(() => '/api/origenes');
  readonly origenes = computed<Origen[]>(() => (this.recurso.hasValue() ? this.recurso.value().origenes : []));

  origen(clave: string): Origen | undefined {
    return this.origenes().find((o) => o.clave === clave);
  }
}

@Injectable({ providedIn: 'root' })
export class ApiReportes {
  private readonly http = inject(HttpClient);

  ejemplos(): Promise<Ejemplo[]> {
    return firstValueFrom(this.http.get<Ejemplo[]>('/api/ejemplos'));
  }

  sugerencias(origen: string, campo: string, texto: string): Promise<string[]> {
    return firstValueFrom(
      this.http.get<string[]>(`/api/origenes/${origen}/campos/${campo}/valores`, { params: { q: texto } }),
    );
  }

  /** Genera el archivo en la API. Un error llega ya con su explicación (problem+json). */
  async exportar(formato: Formato, definicion: Definicion): Promise<ArchivoDescargado> {
    let respuesta: HttpResponse<Blob>;
    try {
      respuesta = await firstValueFrom(
        this.http.post(`/api/reportes/${formato}`, paraLaApi(definicion), {
          observe: 'response',
          responseType: 'blob',
        }),
      );
    } catch (error) {
      throw await conCuerpoLegible(error);
    }

    const porOmision = formato === 'pdf' ? 'reporte.pdf' : 'reporte.xlsx';
    return {
      nombre: nombreDeDescarga(respuesta.headers.get('content-disposition'), porOmision),
      contenido: respuesta.body ?? new Blob(),
    };
  }
}
