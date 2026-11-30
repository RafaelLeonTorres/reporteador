using Reporteador.Core.Catalogo;
using Reporteador.Core.Definicion;

namespace Reporteador.Core.Ejemplos;

public sealed record EjemploDeReporte(string Clave, string Nombre, string Descripcion, DefinicionReporte Definicion);

/// <summary>Reportes listos para cargar. Una prueba revisa que todos sean válidos y den renglones.</summary>
public static class EjemplosDeReporte
{
    private static FiltroDefinido Filtro(string campo, Operador operador, params string[] valores) =>
        new(campo, operador, valores);

    private static FiltroDefinido SinCancelados() => Filtro("estatus", Operador.NoEnLista, "Cancelado");

    public static IReadOnlyList<EjemploDeReporte> Todos { get; } =
    [
        new("ventas-por-region", "Ventas por región y categoría",
            "Resumen de 2026 con subtotales por región, margen ponderado y gráfica de barras.",
            new DefinicionReporte
            {
                Titulo = "Ventas por región y categoría",
                Subtitulo = "Enero a noviembre de 2026, sin pedidos cancelados",
                Origen = "ventas",
                Modo = ModoReporte.Resumen,
                Grupos = [new("region"), new("categoria")],
                Columnas = [new("total", Agregacion.Suma), new("utilidad", Agregacion.Suma), new("margen", Agregacion.Ponderado)],
                Filtros = [Filtro("fecha", Operador.Entre, "2026-01-01", "2026-11-30"), SinCancelados()],
                Orden = [new("total", Agregacion.Suma, Descendente: true)],
                Grafica = new(TipoGrafica.Barras, "region", "total", Agregacion.Suma),
            }),

        new("tendencia-mensual", "Tendencia mensual de ventas",
            "23 meses de ventas con su utilidad y su gráfica de líneas.",
            new DefinicionReporte
            {
                Titulo = "Tendencia mensual de ventas",
                Subtitulo = "Enero de 2025 a noviembre de 2026, sin pedidos cancelados",
                Origen = "ventas",
                Modo = ModoReporte.Resumen,
                Grupos = [new("mes")],
                Columnas =
                [
                    new("cantidad", Agregacion.Suma), new("total", Agregacion.Suma),
                    new("utilidad", Agregacion.Suma), new("margen", Agregacion.Ponderado),
                ],
                Filtros = [SinCancelados()],
                Grafica = new(TipoGrafica.Lineas, "mes", "total", Agregacion.Suma),
            }),

        new("categorias", "Participación por categoría",
            "Cuánto pesa cada categoría en las ventas de 2026, con una gráfica de dona.",
            new DefinicionReporte
            {
                Titulo = "Participación por categoría",
                Subtitulo = "Ventas de 2026",
                Origen = "ventas",
                Modo = ModoReporte.Resumen,
                Grupos = [new("categoria")],
                Columnas =
                [
                    new("total", Agregacion.Suma), new("cantidad", Agregacion.Suma),
                    new("descuento", Agregacion.Ponderado), new("margen", Agregacion.Ponderado),
                ],
                Filtros = [Filtro("anio", Operador.Igual, "2026"), SinCancelados()],
                Orden = [new("total", Agregacion.Suma, Descendente: true)],
                Grafica = new(TipoGrafica.Dona, "categoria", "total", Agregacion.Suma),
            }),

        new("octubre-por-vendedor", "Ventas de octubre por vendedor",
            "Cada partida vendida en octubre de 2026, agrupada por sucursal y vendedor.",
            new DefinicionReporte
            {
                Titulo = "Ventas de octubre por vendedor",
                Subtitulo = "Detalle de partidas del 1 al 31 de octubre de 2026",
                Origen = "ventas",
                Modo = ModoReporte.Detalle,
                Grupos = [new("sucursal"), new("vendedor")],
                Columnas =
                [
                    new("fecha"), new("folio"), new("cliente"), new("producto"),
                    new("cantidad", Agregacion.Suma), new("total", Agregacion.Suma),
                ],
                Filtros = [Filtro("fecha", Operador.Entre, "2026-10-01", "2026-10-31"), SinCancelados()],
                Orden = [new("fecha"), new("folio")],
                Pagina = new(TamanoHoja.Carta, Orientacion.Horizontal),
            }),

        new("pedidos-pendientes", "Pedidos pendientes de entrega",
            "Lo que falta por surtir en cada sucursal.",
            new DefinicionReporte
            {
                Titulo = "Pedidos pendientes de entrega",
                Origen = "pedidos",
                Modo = ModoReporte.Detalle,
                Grupos = [new("sucursal")],
                Columnas =
                [
                    new("folio"), new("fecha"), new("cliente"), new("vendedor"),
                    new("piezas", Agregacion.Suma), new("total", Agregacion.Suma),
                ],
                Filtros = [Filtro("estatus", Operador.Igual, "Pendiente")],
                Orden = [new("fecha")],
                Pagina = new(TamanoHoja.Carta, Orientacion.Horizontal),
            }),

        new("productos-bajo-minimo", "Productos bajo el mínimo",
            "Lo que hay que resurtir, con lo que ha vendido cada producto.",
            new DefinicionReporte
            {
                Titulo = "Productos bajo el mínimo",
                Origen = "productos",
                Modo = ModoReporte.Detalle,
                Grupos = [new("categoria")],
                Columnas =
                [
                    new("sku"), new("producto"), new("existencia", Agregacion.Suma), new("minimo", Agregacion.Suma),
                    new("unidades_vendidas", Agregacion.Suma), new("vendido", Agregacion.Suma),
                ],
                Filtros = [Filtro("bajo_minimo", Operador.Igual, "Sí")],
                Orden = [new("existencia")],
            }),

        new("clientes-inactivos", "Clientes que dejaron de comprar",
            "Más de 120 días sin un pedido, ordenados por lo que han comprado.",
            new DefinicionReporte
            {
                Titulo = "Clientes que dejaron de comprar",
                Subtitulo = "Sin pedidos en más de 120 días al 30 de noviembre de 2026",
                Origen = "clientes",
                Modo = ModoReporte.Detalle,
                Columnas =
                [
                    new("cliente"), new("segmento"), new("ciudad"), new("ultima_compra"),
                    new("dias_sin_comprar", Agregacion.Promedio), new("compras", Agregacion.Suma),
                ],
                Filtros = [Filtro("dias_sin_comprar", Operador.Mayor, "120")],
                Orden = [new("compras", Descendente: true)],
                Pagina = new(TamanoHoja.Carta, Orientacion.Horizontal),
            }),
    ];

    public static EjemploDeReporte? Buscar(string clave) => Todos.FirstOrDefault(e => e.Clave == clave);
}
