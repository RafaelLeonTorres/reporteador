// Datos para las pruebas: una versión corta del catálogo que entrega la API y una vista previa.
import { Campo, Catalogo, Origen, TipoDato, VistaPrevia } from '../core/modelos';

function campo(clave: string, titulo: string, tipo: TipoDato, extra: Partial<Campo> = {}): Campo {
  const texto = tipo === 'texto';
  return {
    clave,
    titulo,
    tipo,
    agrupable: texto || tipo === 'fecha' || tipo === 'mes',
    agregaciones: texto
      ? ['conteo']
      : tipo === 'fecha' || tipo === 'mes'
        ? ['minimo', 'maximo', 'conteo']
        : ['suma', 'promedio', 'minimo', 'maximo', 'conteo'],
    agregacionSugerida: tipo === 'moneda' || tipo === 'entero' ? 'suma' : null,
    operadores: texto
      ? ['contiene', 'empiezaCon', 'igual', 'distinto', 'enLista', 'noEnLista']
      : ['entre', 'igual', 'distinto', 'mayor', 'mayorOIgual', 'menor', 'menorOIgual'],
    valores: 'libre',
    ...extra,
  };
}

const lista = (opciones: string[]): Partial<Campo> => ({
  valores: 'lista',
  opciones,
  operadores: ['igual', 'distinto', 'enLista', 'noEnLista'],
});

const ponderado: Partial<Campo> = { agregaciones: ['ponderado'], agregacionSugerida: 'ponderado' };

export const VENTAS: Origen = {
  clave: 'ventas',
  titulo: 'Ventas',
  descripcion: 'Un renglón por partida.',
  campos: [
    campo('fecha', 'Fecha', 'fecha'),
    campo('mes', 'Mes', 'mes'),
    campo('folio', 'Folio', 'texto', { valores: 'sugerencias' }),
    campo('cliente', 'Cliente', 'texto', { valores: 'sugerencias' }),
    campo('region', 'Región', 'texto', lista(['Centro', 'Noreste'])),
    campo('categoria', 'Categoría', 'texto', lista(['Cómputo', 'Limpieza'])),
    campo('estatus', 'Estatus', 'texto', lista(['Cancelado', 'Entregado'])),
    campo('producto', 'Producto', 'texto', { valores: 'sugerencias' }),
    campo('cantidad', 'Cantidad', 'entero'),
    campo('precio_unitario', 'Precio unitario', 'moneda', {
      agregaciones: ['promedio', 'minimo', 'maximo', 'conteo'],
      agregacionSugerida: null,
    }),
    campo('total', 'Total', 'moneda'),
    campo('utilidad', 'Utilidad', 'moneda'),
    campo('margen', 'Margen', 'porcentaje', ponderado),
  ],
};

export const CLIENTES: Origen = {
  clave: 'clientes',
  titulo: 'Clientes',
  descripcion: 'Un renglón por cliente.',
  campos: [
    campo('cliente', 'Cliente', 'texto'),
    campo('segmento', 'Segmento', 'texto', lista(['Mayorista', 'Minorista'])),
    campo('ciudad', 'Ciudad', 'texto'),
    campo('ultima_compra', 'Última compra', 'fecha'),
    campo('pedidos', 'Pedidos', 'entero'),
    campo('compras', 'Compras', 'moneda'),
  ],
};

export const CATALOGO: Catalogo = {
  origenes: [VENTAS, CLIENTES],
  periodo: { desde: '2025-01-02', hasta: '2026-11-30' },
};

export function vistaDePrueba(cambios: Partial<VistaPrevia> = {}): VistaPrevia {
  return {
    titulo: 'Ventas por región',
    subtitulo: 'Sin pedidos cancelados',
    origen: 'ventas',
    modo: 'resumen',
    filtros: ['Estatus excepto: Cancelado'],
    columnas: [
      { titulo: 'Región', tipo: 'texto', numerica: false },
      { titulo: 'Total', tipo: 'moneda', numerica: true },
    ],
    renglones: [
      { tipo: 'fila', nivel: 0, celdas: ['Centro', '$100.00'] },
      { tipo: 'total', nivel: 0, etiqueta: 'Total general', celdas: [null, '$100.00'] },
    ],
    filas: 1,
    filasMostradas: 1,
    truncada: false,
    grafica: null,
    pdf: { maximo: 5000, disponible: true },
    excel: { maximo: 100000, disponible: true },
    milisegundos: 12,
    ...cambios,
  };
}
