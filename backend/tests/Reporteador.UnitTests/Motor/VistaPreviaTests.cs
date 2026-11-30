using Reporteador.Core.Catalogo;
using Reporteador.Core.Definicion;
using Reporteador.Core.Motor;
using Reporteador.UnitTests.Apoyo;
using static Reporteador.UnitTests.Apoyo.Ventas;

namespace Reporteador.UnitTests.Motor;

public sealed class VistaPreviaTests
{
    [Fact]
    public void Muestra_los_primeros_renglones_pero_los_totales_son_de_todos()
    {
        var definicion = Detalle(["region"], new("folio"), new("total", Agregacion.Suma));
        var vista = new VistaPrevia(2);

        DatosEnMemoria.Ejecutar(
            DatosEnMemoria.Reporte(definicion),
            [
                Venta("Centro", "A", 1, folio: "A"), Venta("Centro", "A", 2, folio: "B"),
                Venta("Centro", "A", 3, folio: "C"), Venta("Norte", "A", 4, folio: "D"),
            ],
            vista);

        Assert.True(vista.Truncada);
        Assert.Equal(4, vista.TotalDeFilas);
        Assert.Equal(2, vista.FilasMostradas);
        Assert.Equal(
            [TipoDeRenglon.Grupo, TipoDeRenglon.Fila, TipoDeRenglon.Fila, TipoDeRenglon.Subtotal, TipoDeRenglon.Total],
            vista.Renglones.Select(r => r.Tipo));

        // El subtotal de Centro incluye la fila que ya no se mostró; el total, las de Norte.
        Assert.Equal("$6.00", vista.Renglones[3].Celdas![1]);
        Assert.Equal("Total general", vista.Renglones[4].Etiqueta);
        Assert.Equal("$10.00", vista.Renglones[4].Celdas![1]);
    }

    [Fact]
    public void Formatea_los_valores_y_la_grafica_en_es_MX()
    {
        var definicion = Resumen("mes") with
        {
            Columnas = [new("total", Agregacion.Suma), new("margen", Agregacion.Ponderado)],
            Grafica = new(TipoGrafica.Lineas, "mes", "total", Agregacion.Suma),
        };
        var vista = new VistaPrevia(100);

        DatosEnMemoria.Ejecutar(
            DatosEnMemoria.Reporte(definicion),
            [Venta("Centro", "A", 1234.5m, utilidad: 123.45m, fecha: new DateOnly(2026, 2, 1))],
            vista);

        Assert.Equal(["feb 2026", "$1,234.50", "10.0 %"], vista.Renglones[0].Celdas);
        Assert.Equal("$1,234.50", Assert.Single(vista.Grafica!.Puntos).Texto);
        Assert.False(vista.Truncada);
    }

    [Fact]
    public void Un_reporte_vacio_no_tiene_total()
    {
        var vista = new VistaPrevia(10);

        DatosEnMemoria.Ejecutar(DatosEnMemoria.Reporte(Resumen("region")), [], vista);

        Assert.Empty(vista.Renglones);
        Assert.Equal(0, vista.TotalDeFilas);
    }
}
