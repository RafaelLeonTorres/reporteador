// Lo que la API manda y recibe (Reporteador.Api). Las opciones van como texto en camelCase.

export type Modo = 'detalle' | 'resumen';
export type TipoDato = 'texto' | 'entero' | 'decimal' | 'moneda' | 'porcentaje' | 'fecha' | 'mes';
export type Agregacion = 'suma' | 'promedio' | 'minimo' | 'maximo' | 'conteo' | 'ponderado';
export type Operador =
  | 'igual'
  | 'distinto'
  | 'contiene'
  | 'empiezaCon'
  | 'enLista'
  | 'noEnLista'
  | 'mayor'
  | 'mayorOIgual'
  | 'menor'
  | 'menorOIgual'
  | 'entre';
export type TipoGrafica = 'barras' | 'lineas' | 'dona';
export type TamanoHoja = 'carta' | 'a4' | 'oficio';
export type Orientacion = 'vertical' | 'horizontal';

export interface Columna {
  campo: string;
  agregacion?: Agregacion | null;
}

export interface Grupo {
  campo: string;
  descendente: boolean;
}

export interface Filtro {
  campo: string;
  operador: Operador;
  valores: string[];
}

export interface Orden {
  campo: string;
  agregacion?: Agregacion | null;
  descendente: boolean;
}

export interface Grafica {
  tipo: TipoGrafica;
  categoria: string;
  medida: string;
  agregacion: Agregacion;
  limite?: number | null;
}

export interface Pagina {
  tamano: TamanoHoja;
  orientacion: Orientacion;
}

/** La forma de un reporte, tal como se manda a la API. */
export interface Definicion {
  titulo: string;
  subtitulo: string;
  origen: string;
  modo: Modo;
  columnas: Columna[];
  grupos: Grupo[];
  filtros: Filtro[];
  orden: Orden[];
  grafica: Grafica | null;
  pagina: Pagina;
}

export interface Campo {
  clave: string;
  titulo: string;
  tipo: TipoDato;
  agrupable: boolean;
  agregaciones: Agregacion[];
  agregacionSugerida?: Agregacion | null;
  operadores: Operador[];
  valores: 'libre' | 'lista' | 'sugerencias';
  opciones?: string[] | null;
}

export interface Origen {
  clave: string;
  titulo: string;
  descripcion: string;
  campos: Campo[];
}

export interface Catalogo {
  origenes: Origen[];
  periodo: { desde: string; hasta: string };
}

export interface Ejemplo {
  clave: string;
  nombre: string;
  descripcion: string;
  /** Como llega: sin los valores por omisión (ver <c>normalizar</c>). */
  definicion: Partial<Definicion>;
}

export interface ColumnaDeVista {
  titulo: string;
  tipo: TipoDato;
  numerica: boolean;
}

export interface RenglonDeVista {
  tipo: 'grupo' | 'fila' | 'subtotal' | 'total';
  nivel: number;
  etiqueta?: string | null;
  celdas?: (string | null)[] | null;
}

export interface PuntoDeVista {
  etiqueta: string;
  valor: number;
  texto: string;
  resto: boolean;
}

export interface GraficaDeVista {
  tipo: TipoGrafica;
  titulo: string;
  tituloDeCategoria: string;
  tituloDeMedida: string;
  tipoDeMedida: TipoDato;
  aditiva: boolean;
  puntos: PuntoDeVista[];
  nota?: string | null;
}

export interface SalidaDisponible {
  maximo: number;
  disponible: boolean;
}

export interface VistaPrevia {
  titulo: string;
  subtitulo?: string | null;
  origen: string;
  modo: Modo;
  filtros: string[];
  columnas: ColumnaDeVista[];
  renglones: RenglonDeVista[];
  filas: number;
  filasMostradas: number;
  truncada: boolean;
  grafica?: GraficaDeVista | null;
  pdf: SalidaDisponible;
  excel: SalidaDisponible;
  milisegundos: number;
}
