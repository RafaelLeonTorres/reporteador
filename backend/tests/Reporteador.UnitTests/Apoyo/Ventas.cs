using Reporteador.Core.Catalogo;
using Reporteador.Core.Definicion;

namespace Reporteador.UnitTests.Apoyo;

/// <summary>Ventas inventadas para las pruebas: pocas y con cifras fáciles de sumar a mano.</summary>
internal static class Ventas
{
    public static Registro Venta(
        string region,
        string categoria,
        decimal total,
        decimal utilidad = 0,
        decimal subtotal = 0,
        int cantidad = 1,
        string cliente = "Cliente Uno",
        string folio = "P-000001",
        DateOnly? fecha = null,
        string estatus = "Entregado",
        decimal precio = 10)
    {
        var base_ = subtotal == 0 ? total : subtotal;
        var dia = fecha ?? new DateOnly(2026, 3, 5);
        return new Registro(
            ("region", region),
            ("categoria", categoria),
            ("total", total),
            ("utilidad", utilidad),
            ("subtotal", base_),
            ("margen", base_ == 0 ? null : utilidad / base_),
            ("cantidad", cantidad),
            ("precio_unitario", precio),
            ("importe_descuento", 0m),
            ("importe_bruto", base_),
            ("descuento", 0m),
            ("cliente", cliente),
            ("folio", folio),
            ("fecha", dia),
            ("mes", new DateOnly(dia.Year, dia.Month, 1)),
            ("sucursal", region == "Centro" ? "Puebla" : "Monterrey"),
            ("estatus", estatus));
    }

    public static DefinicionReporte Resumen(params string[] grupos) => new()
    {
        Titulo = "Prueba",
        Origen = "ventas",
        Modo = ModoReporte.Resumen,
        Grupos = [.. grupos.Select(g => new GrupoDefinido(g))],
        Columnas = [new("total", Agregacion.Suma)],
    };

    public static DefinicionReporte Detalle(string[] grupos, params ColumnaDefinida[] columnas) => new()
    {
        Titulo = "Prueba",
        Origen = "ventas",
        Modo = ModoReporte.Detalle,
        Grupos = [.. grupos.Select(g => new GrupoDefinido(g))],
        Columnas = columnas,
    };
}
