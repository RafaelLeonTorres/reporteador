import { CLIENTES, VENTAS } from '../testing/datos';
import {
  agregarColumna,
  agregarFiltro,
  agregarOrden,
  cambiarColumna,
  cambiarModo,
  cambiarOperador,
  definicionInicial,
  definicionPara,
  depurar,
  filtroCompleto,
  graficaPara,
  mover,
  nombreDeOperador,
  normalizar,
  paraLaApi,
  quitar,
} from './definicion';
import { Definicion } from './modelos';

const inicial = () => depurar(definicionInicial(), VENTAS);

describe('definición', () => {
  it('completa lo que la API omite en un ejemplo', () => {
    const definicion = normalizar({ titulo: 'x', origen: 'ventas', modo: 'resumen', grupos: [{ campo: 'region' }] as never });

    expect(definicion.filtros).toEqual([]);
    expect(definicion.grafica).toBeNull();
    expect(definicion.grupos).toEqual([{ campo: 'region', descendente: false }]);
    expect(definicion.pagina).toEqual({ tamano: 'carta', orientacion: 'vertical' });
  });

  it('cada origen empieza con sus columnas útiles', () => {
    const clientes = definicionPara(CLIENTES, inicial());

    expect(clientes.origen).toBe('clientes');
    expect(clientes.modo).toBe('detalle');
    expect(clientes.columnas.map((c) => c.campo)).toEqual(['cliente', 'segmento', 'ciudad', 'ultima_compra', 'pedidos', 'compras']);
    expect(clientes.columnas.at(-1)?.agregacion).toBe('suma');
    expect(clientes.filtros).toEqual([]);
    expect(clientes.grafica).toBeNull();
  });

  it('en resumen la misma medida puede ir con otra agregación, sin repetir', () => {
    const una = agregarColumna(inicial(), VENTAS, 'total');
    const otra = agregarColumna(una, VENTAS, 'total');

    expect(una.columnas.at(-1)).toEqual({ campo: 'total', agregacion: 'promedio' });
    expect(otra.columnas.at(-1)).toEqual({ campo: 'total', agregacion: 'minimo' });
  });

  it('al cambiar la agregación de una medida, el orden que la usa la sigue', () => {
    const definicion = cambiarColumna(inicial(), VENTAS, 0, 'promedio');

    expect(definicion.orden).toEqual([{ campo: 'total', agregacion: 'promedio', descendente: true }]);
  });

  it('al quitar una columna o un grupo, se quita lo que dependía de ellos', () => {
    const sinTotal = quitar(inicial(), VENTAS, 'columnas', 0);
    expect(sinTotal.orden).toEqual([]);

    const dosGrupos = depurar({ ...inicial(), grupos: [{ campo: 'region', descendente: false }, { campo: 'categoria', descendente: false }] }, VENTAS);
    const sinRegion = quitar(dosGrupos, VENTAS, 'grupos', 0);
    // La gráfica pasa a usar el grupo que queda.
    expect(sinRegion.grafica?.categoria).toBe('categoria');
  });

  it('en resumen siempre queda un grupo y las columnas son medidas', () => {
    const sinGrupos = depurar({ ...inicial(), grupos: [], columnas: [{ campo: 'region', agregacion: null }] }, VENTAS);

    expect(sinGrupos.grupos.length).toBe(1);
    expect(sinGrupos.columnas.every((c) => !!c.agregacion)).toBe(true);
  });

  it('al pasar a detalle se agregan columnas descriptivas, y de vuelta solo quedan las medidas', () => {
    const detalle = cambiarModo(inicial(), VENTAS, 'detalle');
    expect(detalle.columnas.map((c) => c.campo)).toEqual(['fecha', 'folio', 'cliente', 'total', 'utilidad', 'margen']);

    const resumen = cambiarModo(detalle, VENTAS, 'resumen');
    expect(resumen.columnas.map((c) => c.campo)).toEqual(['total', 'utilidad', 'margen']);
    expect(resumen.grupos.length).toBeGreaterThan(0);
  });

  it('en resumen no se puede ordenar por algo que no está en el reporte', () => {
    const definicion = depurar({ ...inicial(), orden: [{ campo: 'cliente', agregacion: null, descendente: false }] }, VENTAS);

    expect(definicion.orden).toEqual([]);
    expect(agregarOrden(definicion, VENTAS).orden).toEqual([{ campo: 'region', agregacion: null, descendente: false }]);
  });

  it('un filtro nuevo trae su operador y, al cambiarlo, conserva lo escrito', () => {
    const conFecha = agregarFiltro(inicial(), VENTAS, 'fecha');
    const indice = conFecha.filtros.length - 1;
    expect(conFecha.filtros[indice]).toEqual({ campo: 'fecha', operador: 'entre', valores: ['', ''] });

    const escrito: Definicion = {
      ...conFecha,
      filtros: conFecha.filtros.map((f, i) => (i === indice ? { ...f, valores: ['2026-01-01', ''] } : f)),
    };
    expect(cambiarOperador(escrito, indice, 'mayor').filtros[indice]?.valores).toEqual(['2026-01-01']);

    const texto = agregarFiltro(inicial(), VENTAS, 'cliente');
    const i = texto.filtros.length - 1;
    expect(texto.filtros[i]?.operador).toBe('contiene');
    expect(cambiarOperador(texto, i, 'enLista').filtros[i]?.valores).toEqual([]);
  });

  it('solo se mandan los filtros completos y sin subtítulo vacío', () => {
    expect(filtroCompleto({ campo: 'total', operador: 'entre', valores: ['1', ' '] })).toBe(false);
    expect(filtroCompleto({ campo: 'region', operador: 'enLista', valores: [] })).toBe(false);
    expect(filtroCompleto({ campo: 'total', operador: 'mayor', valores: ['0'] })).toBe(true);

    const enviado = paraLaApi({ ...agregarFiltro(inicial(), VENTAS, 'fecha'), subtitulo: '  ' }) as Definicion;
    expect(enviado.filtros.map((f) => f.campo)).toEqual(['estatus']);
    expect(enviado.subtitulo).toBeUndefined();
  });

  it('propone una gráfica de líneas si la categoría es una fecha', () => {
    const porMes = depurar({ ...inicial(), grupos: [{ campo: 'mes', descendente: false }], grafica: null }, VENTAS);

    expect(graficaPara(porMes, VENTAS).grafica).toEqual(
      expect.objectContaining({ tipo: 'lineas', categoria: 'mes', medida: 'total', agregacion: 'suma' }),
    );
  });

  it('mueve elementos sin salirse de la lista', () => {
    expect(mover(['a', 'b', 'c'], 0, 2)).toEqual(['b', 'c', 'a']);
    expect(mover(['a', 'b'], 0, 5)).toEqual(['a', 'b']);
  });

  it('nombra los operadores según el tipo de dato', () => {
    expect(nombreDeOperador('mayor', 'fecha')).toBe('después de');
    expect(nombreDeOperador('mayor', 'moneda')).toBe('mayor que');
    expect(nombreDeOperador('igual', 'texto')).toBe('es');
  });
});
