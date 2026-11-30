// Las reglas de una definición, como funciones puras: cada cambio devuelve una definición nueva que sigue siendo válida
// (`depurar`), para que el diseñador no mande a la API algo que va a rechazar.

import {
  Agregacion,
  Campo,
  Columna,
  Definicion,
  Filtro,
  Grafica,
  Modo,
  Operador,
  Orden,
  Origen,
  TipoDato,
} from './modelos';

export const LIMITES = { columnas: 12, grupos: 3, filtros: 8, orden: 3 } as const;

export const NOMBRE_DE_AGREGACION: Record<Agregacion, string> = {
  suma: 'Suma',
  promedio: 'Promedio',
  minimo: 'Mínimo',
  maximo: 'Máximo',
  conteo: 'Conteo',
  ponderado: 'Ponderado',
};

export function esFecha(tipo: TipoDato): boolean {
  return tipo === 'fecha' || tipo === 'mes';
}

export function nombreDeOperador(operador: Operador, tipo: TipoDato): string {
  const fecha = esFecha(tipo);
  switch (operador) {
    case 'igual':
      return tipo === 'texto' || fecha ? 'es' : 'es igual a';
    case 'distinto':
      return tipo === 'texto' || fecha ? 'no es' : 'es distinto de';
    case 'contiene':
      return 'contiene';
    case 'empiezaCon':
      return 'empieza con';
    case 'enLista':
      return 'es alguno de';
    case 'noEnLista':
      return 'no es ninguno de';
    case 'mayor':
      return fecha ? 'después de' : 'mayor que';
    case 'mayorOIgual':
      return fecha ? 'desde' : 'mayor o igual a';
    case 'menor':
      return fecha ? 'antes de' : 'menor que';
    case 'menorOIgual':
      return fecha ? 'hasta' : 'menor o igual a';
    case 'entre':
      return 'entre';
  }
}

export function buscarCampo(origen: Origen | undefined, clave: string): Campo | undefined {
  return origen?.campos.find((c) => c.clave === clave);
}

/** Completa lo que la API omite (los valores nulos no viajan) o lo que falte en algo guardado. */
export function normalizar(parcial: Partial<Definicion> | null | undefined): Definicion {
  const d = parcial ?? {};
  return {
    titulo: d.titulo ?? '',
    subtitulo: d.subtitulo ?? '',
    origen: d.origen ?? 'ventas',
    modo: d.modo === 'resumen' ? 'resumen' : 'detalle',
    columnas: (d.columnas ?? []).map((c) => ({ campo: c.campo, agregacion: c.agregacion ?? null })),
    grupos: (d.grupos ?? []).map((g) => ({ campo: g.campo, descendente: !!g.descendente })),
    filtros: (d.filtros ?? []).map((f) => ({
      campo: f.campo,
      operador: f.operador,
      valores: [...(f.valores ?? [])],
    })),
    orden: (d.orden ?? []).map((o) => ({
      campo: o.campo,
      agregacion: o.agregacion ?? null,
      descendente: !!o.descendente,
    })),
    grafica: d.grafica ? { ...d.grafica, agregacion: d.grafica.agregacion ?? 'suma' } : null,
    pagina: {
      tamano: d.pagina?.tamano ?? 'carta',
      orientacion: d.pagina?.orientacion ?? 'vertical',
    },
  };
}

/** Con qué empieza el diseñador. */
export function definicionInicial(): Definicion {
  return normalizar({
    titulo: 'Ventas por región',
    subtitulo: 'Sin pedidos cancelados',
    origen: 'ventas',
    modo: 'resumen',
    grupos: [{ campo: 'region', descendente: false }],
    columnas: [
      { campo: 'total', agregacion: 'suma' },
      { campo: 'utilidad', agregacion: 'suma' },
      { campo: 'margen', agregacion: 'ponderado' },
    ],
    filtros: [{ campo: 'estatus', operador: 'noEnLista', valores: ['Cancelado'] }],
    orden: [{ campo: 'total', agregacion: 'suma', descendente: true }],
    grafica: { tipo: 'barras', categoria: 'region', medida: 'total', agregacion: 'suma' },
  });
}

/** Con qué columnas empieza un reporte de cada origen. */
const COLUMNAS_DE_INICIO: Record<string, string[]> = {
  ventas: ['fecha', 'folio', 'cliente', 'producto', 'cantidad', 'total'],
  pedidos: ['fecha', 'folio', 'cliente', 'vendedor', 'piezas', 'total'],
  productos: ['sku', 'producto', 'categoria', 'existencia', 'unidades_vendidas', 'vendido'],
  clientes: ['cliente', 'segmento', 'ciudad', 'ultima_compra', 'pedidos', 'compras'],
};

function columnasDeInicio(origen: Origen): Columna[] {
  const claves = COLUMNAS_DE_INICIO[origen.clave] ?? origen.campos.slice(0, 6).map((c) => c.clave);
  return claves
    .map((clave) => buscarCampo(origen, clave))
    .filter((campo): campo is Campo => !!campo)
    .map((campo) => ({ campo: campo.clave, agregacion: campo.agregacionSugerida ?? null }));
}

/** Un reporte nuevo para un origen: en detalle, con sus columnas más útiles. */
export function definicionPara(origen: Origen, previa: Definicion): Definicion {
  const columnas = columnasDeInicio(origen);
  return depurar(
    {
      ...previa,
      titulo: `Reporte de ${origen.titulo.toLowerCase()}`,
      subtitulo: '',
      origen: origen.clave,
      modo: 'detalle',
      columnas,
      grupos: [],
      filtros: [],
      orden: [],
      grafica: null,
    },
    origen,
  );
}

/** Las agregaciones que dan un número (para la medida de una gráfica). */
export function agregacionesNumericas(campo: Campo): Agregacion[] {
  const numerico = !esFecha(campo.tipo) && campo.tipo !== 'texto';
  return campo.agregaciones.filter((a) => numerico || a === 'conteo');
}

export function medidasDeGrafica(origen: Origen): Campo[] {
  return origen.campos.filter((c) => agregacionesNumericas(c).length > 0);
}

export function categoriasDeGrafica(definicion: Definicion, origen: Origen): Campo[] {
  if (definicion.modo === 'resumen') {
    return definicion.grupos
      .map((g) => buscarCampo(origen, g.campo))
      .filter((c): c is Campo => !!c);
  }

  return origen.campos.filter((c) => c.agrupable);
}

/** Qué se puede usar como columna: en resumen, solo lo que se puede resumir; en detalle, lo que falte. */
export function columnasDisponibles(definicion: Definicion, origen: Origen): Campo[] {
  if (definicion.modo === 'resumen') {
    return origen.campos.filter((c) => c.agregaciones.length > 0);
  }

  return origen.campos.filter((c) => !definicion.columnas.some((col) => col.campo === c.clave));
}

export function gruposDisponibles(definicion: Definicion, origen: Origen): Campo[] {
  return origen.campos.filter((c) => c.agrupable && !definicion.grupos.some((g) => g.campo === c.clave));
}

/** Los criterios por los que se puede ordenar, con su texto. */
export function opcionesDeOrden(
  definicion: Definicion,
  origen: Origen,
): { valor: string; campo: string; agregacion: Agregacion | null; titulo: string }[] {
  const opcion = (campo: string, agregacion: Agregacion | null) => {
    const titulo = buscarCampo(origen, campo)?.titulo ?? campo;
    const sufijo =
      agregacion && agregacion !== 'suma' && agregacion !== 'ponderado'
        ? ` (${NOMBRE_DE_AGREGACION[agregacion].toLowerCase()})`
        : '';
    return { valor: `${campo}|${agregacion ?? ''}`, campo, agregacion, titulo: titulo + sufijo };
  };

  if (definicion.modo === 'resumen') {
    return [
      ...definicion.grupos.map((g) => opcion(g.campo, null)),
      ...definicion.columnas.map((c) => opcion(c.campo, c.agregacion ?? null)),
    ];
  }

  return origen.campos.map((c) => opcion(c.clave, null));
}

/**
 * Deja la definición coherente con el origen y el modo: quita lo que ya no aplica y completa lo obligatorio. Se aplica
 * después de cada cambio.
 */
export function depurar(definicion: Definicion, origen: Origen): Definicion {
  const campo = (clave: string) => buscarCampo(origen, clave);
  const resumen = definicion.modo === 'resumen';

  let grupos = unicos(
    definicion.grupos.filter((g) => campo(g.campo)?.agrupable),
    (g) => g.campo,
  ).slice(0, LIMITES.grupos);
  if (resumen && grupos.length === 0) {
    const porOmision = origen.campos.find((c) => c.agrupable && c.valores === 'lista');
    if (porOmision) {
      grupos = [{ campo: porOmision.clave, descendente: false }];
    }
  }

  let columnas: Columna[] = definicion.columnas
    .filter((c) => campo(c.campo))
    .map((c) => {
      const datos = campo(c.campo)!;
      let agregacion = c.agregacion ?? null;
      if (agregacion && !datos.agregaciones.includes(agregacion)) {
        agregacion = null;
      }

      if (resumen && !agregacion) {
        agregacion = datos.agregacionSugerida ?? datos.agregaciones[0] ?? null;
      }

      return { campo: c.campo, agregacion };
    })
    .filter((c) => !resumen || c.agregacion);
  columnas = unicos(columnas, (c) => (resumen ? `${c.campo}|${c.agregacion}` : c.campo)).slice(
    0,
    LIMITES.columnas,
  );
  if (columnas.length === 0) {
    const medida = origen.campos.find((c) => c.agregacionSugerida === 'suma') ?? origen.campos[0]!;
    columnas = [{ campo: medida.clave, agregacion: resumen ? (medida.agregacionSugerida ?? 'conteo') : null }];
  }

  const filtros = definicion.filtros
    .filter((f) => campo(f.campo)?.operadores.includes(f.operador))
    .slice(0, LIMITES.filtros);

  const orden = unicos(
    definicion.orden.filter((o) => {
      if (!campo(o.campo)) {
        return false;
      }

      if (!resumen) {
        return true;
      }

      return o.agregacion
        ? columnas.some((c) => c.campo === o.campo && c.agregacion === o.agregacion)
        : grupos.some((g) => g.campo === o.campo);
    }),
    (o) => `${o.campo}|${resumen ? (o.agregacion ?? '') : ''}`,
  )
    .map((o) => (resumen ? o : { ...o, agregacion: null }))
    .slice(0, LIMITES.orden);

  const base: Definicion = { ...definicion, grupos, columnas, filtros, orden };
  return { ...base, grafica: depurarGrafica(base, origen) };
}

function depurarGrafica(definicion: Definicion, origen: Origen): Grafica | null {
  const grafica = definicion.grafica;
  if (!grafica) {
    return null;
  }

  const categorias = categoriasDeGrafica(definicion, origen);
  const categoria = categorias.some((c) => c.clave === grafica.categoria)
    ? grafica.categoria
    : categorias[0]?.clave;
  const medidas = medidasDeGrafica(origen);
  const medida = medidas.find((c) => c.clave === grafica.medida) ?? medidas[0];
  if (!categoria || !medida) {
    return null;
  }

  const permitidas = agregacionesNumericas(medida);
  const agregacion = permitidas.includes(grafica.agregacion) ? grafica.agregacion : permitidas[0]!;
  const maximo = grafica.tipo === 'lineas' ? 120 : 25;
  const limite = grafica.limite && grafica.limite >= 3 && grafica.limite <= maximo ? grafica.limite : null;
  return { ...grafica, categoria, medida: medida.clave, agregacion, limite };
}

export function cambiarModo(definicion: Definicion, origen: Origen, modo: Modo): Definicion {
  if (modo === definicion.modo) {
    return definicion;
  }

  if (modo === 'resumen') {
    // Las columnas que se pueden resumir pasan como medidas; las de texto y fecha dejan de tener sentido.
    const medidas = definicion.columnas.filter((c) => {
      const campo = buscarCampo(origen, c.campo);
      return !!campo && (c.agregacion || campo.agregacionSugerida);
    });
    return depurar({ ...definicion, modo, columnas: medidas }, origen);
  }

  const descriptivas = columnasDeInicio(origen)
    .filter((c) => !c.agregacion)
    .slice(0, 3);
  return depurar({ ...definicion, modo, columnas: [...descriptivas, ...definicion.columnas] }, origen);
}

export function agregarColumna(definicion: Definicion, origen: Origen, clave: string): Definicion {
  const campo = buscarCampo(origen, clave);
  if (!campo || definicion.columnas.length >= LIMITES.columnas) {
    return definicion;
  }

  let agregacion: Agregacion | null = campo.agregacionSugerida ?? null;
  if (definicion.modo === 'resumen') {
    // En resumen la misma medida puede ir dos veces con distinta agregación (suma y promedio).
    const usadas = definicion.columnas.filter((c) => c.campo === clave).map((c) => c.agregacion);
    agregacion =
      [campo.agregacionSugerida, ...campo.agregaciones].find((a) => !!a && !usadas.includes(a)) ?? null;
    if (!agregacion) {
      return definicion;
    }
  }

  return depurar({ ...definicion, columnas: [...definicion.columnas, { campo: clave, agregacion }] }, origen);
}

export function cambiarColumna(
  definicion: Definicion,
  origen: Origen,
  indice: number,
  agregacion: Agregacion | null,
): Definicion {
  const anterior = definicion.columnas[indice];
  if (!anterior) {
    return definicion;
  }

  const columnas = definicion.columnas.map((c, i) => (i === indice ? { ...c, agregacion } : c));
  const orden = definicion.orden.map((o) =>
    definicion.modo === 'resumen' && o.campo === anterior.campo && o.agregacion === anterior.agregacion
      ? { ...o, agregacion }
      : o,
  );
  return depurar({ ...definicion, columnas, orden }, origen);
}

export function quitar<K extends 'columnas' | 'grupos' | 'filtros' | 'orden'>(
  definicion: Definicion,
  origen: Origen,
  lista: K,
  indice: number,
): Definicion {
  return depurar(
    { ...definicion, [lista]: definicion[lista].filter((_, i) => i !== indice) },
    origen,
  );
}

export function mover<T>(lista: readonly T[], desde: number, hasta: number): T[] {
  const nueva = [...lista];
  if (desde < 0 || desde >= nueva.length || hasta < 0 || hasta >= nueva.length) {
    return nueva;
  }

  const [elemento] = nueva.splice(desde, 1);
  nueva.splice(hasta, 0, elemento!);
  return nueva;
}

export function agregarGrupo(definicion: Definicion, origen: Origen, clave: string): Definicion {
  return depurar({ ...definicion, grupos: [...definicion.grupos, { campo: clave, descendente: false }] }, origen);
}

/** Los valores de un filtro recién puesto, según su operador. */
export function valoresIniciales(operador: Operador): string[] {
  if (operador === 'enLista' || operador === 'noEnLista') {
    return [];
  }

  return operador === 'entre' ? ['', ''] : [''];
}

export function nuevoFiltro(campo: Campo): Filtro {
  const operador = campo.operadores[0]!;
  return { campo: campo.clave, operador, valores: valoresIniciales(operador) };
}

export function agregarFiltro(definicion: Definicion, origen: Origen, clave: string): Definicion {
  const campo = buscarCampo(origen, clave);
  if (!campo || definicion.filtros.length >= LIMITES.filtros) {
    return definicion;
  }

  return { ...definicion, filtros: [...definicion.filtros, nuevoFiltro(campo)] };
}

export function cambiarOperador(definicion: Definicion, indice: number, operador: Operador): Definicion {
  const filtros = definicion.filtros.map((f, i) => {
    if (i !== indice) {
      return f;
    }

    const lista = (o: Operador) => o === 'enLista' || o === 'noEnLista';
    const iniciales = valoresIniciales(operador);
    // Se conserva lo que ya estaba escrito cuando tiene sentido.
    const valores = lista(operador)
      ? lista(f.operador)
        ? f.valores
        : f.valores.filter((v) => v !== '')
      : iniciales.map((_, j) => f.valores[j] ?? '');
    return { ...f, operador, valores };
  });
  return { ...definicion, filtros };
}

export function cambiarValores(definicion: Definicion, indice: number, valores: string[]): Definicion {
  return {
    ...definicion,
    filtros: definicion.filtros.map((f, i) => (i === indice ? { ...f, valores } : f)),
  };
}

/** Un filtro a medio escribir no se manda: se manda cuando tiene todos sus valores. */
export function filtroCompleto(filtro: Filtro): boolean {
  if (filtro.operador === 'enLista' || filtro.operador === 'noEnLista') {
    return filtro.valores.length > 0;
  }

  const esperados = filtro.operador === 'entre' ? 2 : 1;
  return filtro.valores.length === esperados && filtro.valores.every((v) => v.trim() !== '');
}

export function agregarOrden(definicion: Definicion, origen: Origen): Definicion {
  const libre = opcionesDeOrden(definicion, origen).find(
    (o) => !definicion.orden.some((x) => x.campo === o.campo && (x.agregacion ?? null) === o.agregacion),
  );
  if (!libre || definicion.orden.length >= LIMITES.orden) {
    return definicion;
  }

  const nuevo: Orden = { campo: libre.campo, agregacion: libre.agregacion, descendente: false };
  return depurar({ ...definicion, orden: [...definicion.orden, nuevo] }, origen);
}

export function graficaPara(definicion: Definicion, origen: Origen): Definicion {
  const categoria = categoriasDeGrafica(definicion, origen)[0];
  const columna = definicion.columnas.find((c) => c.agregacion && c.agregacion !== 'ponderado');
  const medida =
    buscarCampo(origen, columna?.campo ?? '') ?? medidasDeGrafica(origen).find((c) => c.agregacionSugerida === 'suma');
  if (!categoria || !medida) {
    return definicion;
  }

  const grafica: Grafica = {
    tipo: esFecha(categoria.tipo) ? 'lineas' : 'barras',
    categoria: categoria.clave,
    medida: medida.clave,
    agregacion: columna?.agregacion ?? medida.agregacionSugerida ?? 'conteo',
  };
  return depurar({ ...definicion, grafica }, origen);
}

/** Lo que se manda a la API: sin filtros a medias ni textos vacíos. */
export function paraLaApi(definicion: Definicion): object {
  return {
    ...definicion,
    titulo: definicion.titulo.trim(),
    subtitulo: definicion.subtitulo.trim() || undefined,
    filtros: definicion.filtros.filter(filtroCompleto),
    grafica: definicion.grafica ?? undefined,
  };
}

function unicos<T>(lista: T[], clave: (elemento: T) => string): T[] {
  const vistos = new Set<string>();
  return lista.filter((elemento) => {
    const k = clave(elemento);
    if (vistos.has(k)) {
      return false;
    }

    vistos.add(k);
    return true;
  });
}
