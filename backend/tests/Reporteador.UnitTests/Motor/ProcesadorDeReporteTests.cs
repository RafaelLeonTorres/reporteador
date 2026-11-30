using Reporteador.Core.Catalogo;
using Reporteador.Core.Definicion;
using Reporteador.UnitTests.Apoyo;
using static Reporteador.UnitTests.Apoyo.Ventas;

namespace Reporteador.UnitTests.Motor;

public sealed class ProcesadorDeReporteTests
{
    private static Bitacora Correr(DefinicionReporte definicion, params Registro[] registros)
    {
        var bitacora = new Bitacora();
        DatosEnMemoria.Ejecutar(DatosEnMemoria.Reporte(definicion), registros, bitacora);
        return bitacora;
    }

    [Fact]
    public void Resumen_con_dos_grupos_abre_cierra_y_suma_cada_nivel()
    {
        var bitacora = Correr(
            Resumen("region", "categoria"),
            Venta("Norte", "Cómputo", 100),
            Venta("Centro", "Cómputo", 10),
            Venta("Centro", "Limpieza", 5),
            Venta("Centro", "Cómputo", 20));

        Assert.Equal(
            [
                "abre 0 Centro",
                "fila Cómputo | 30",
                "fila Limpieza | 5",
                "cierra 0 Centro: - | 35",
                "abre 0 Norte",
                "fila Cómputo | 100",
                "cierra 0 Norte: - | 100",
            ],
            bitacora.Eventos);
        Assert.Equal([null, 135m], bitacora.Total!.Valores);
        Assert.Equal(3, bitacora.Total.Renglones);
    }

    [Fact]
    public void Detalle_con_dos_niveles_cierra_solo_lo_que_cambia()
    {
        var bitacora = Correr(
            Detalle(["region", "sucursal"], new("folio"), new("total", Agregacion.Suma)),
            Venta("Centro", "Cómputo", 1, folio: "A"),
            Venta("Centro", "Cómputo", 2, folio: "B"),
            Venta("Norte", "Cómputo", 4, folio: "C"));

        Assert.Equal(
            [
                "abre 0 Centro",
                "abre 1 Puebla",
                "fila A | 1",
                "fila B | 2",
                "cierra 1 Puebla: - | 3",
                "cierra 0 Centro: - | 3",
                "abre 0 Norte",
                "abre 1 Monterrey",
                "fila C | 4",
                "cierra 1 Monterrey: - | 4",
                "cierra 0 Norte: - | 4",
            ],
            bitacora.Eventos);
        Assert.Equal(7m, bitacora.Total!.Valores[1]);
    }

    [Fact]
    public void El_margen_de_un_grupo_es_ponderado_y_no_el_promedio_de_los_margenes()
    {
        var definicion = Resumen("region") with { Columnas = [new("margen", Agregacion.Ponderado)] };

        // 50 % de 10 y 10 % de 90: el promedio simple daría 30 %, pero el margen real es (5 + 9) / 100 = 14 %.
        var bitacora = Correr(
            definicion,
            Venta("Centro", "A", 10, utilidad: 5, subtotal: 10),
            Venta("Centro", "B", 90, utilidad: 9, subtotal: 90));

        Assert.Equal(["fila Centro | 0.14"], bitacora.Eventos);
        Assert.Equal(0.14m, bitacora.Total!.Valores[1]);
    }

    [Fact]
    public void El_promedio_de_un_grupo_sale_de_sus_registros_y_no_de_los_promedios_de_sus_subgrupos()
    {
        var definicion = Resumen("region", "categoria") with { Columnas = [new("total", Agregacion.Promedio)] };

        var bitacora = Correr(
            definicion,
            Venta("Centro", "A", 10),
            Venta("Centro", "B", 20),
            Venta("Centro", "B", 30),
            Venta("Centro", "B", 40));

        // Los subgrupos promedian 10 y 30; el grupo, (10 + 20 + 30 + 40) / 4 = 25.
        Assert.Contains("cierra 0 Centro: - | 25", bitacora.Eventos);
    }

    [Fact]
    public void Minimo_maximo_y_conteo_se_combinan_entre_subgrupos()
    {
        var definicion = Resumen("region", "categoria") with
        {
            Columnas = [new("total", Agregacion.Minimo), new("total", Agregacion.Maximo), new("folio", Agregacion.Conteo)],
        };

        var bitacora = Correr(
            definicion, Venta("Centro", "A", 8), Venta("Centro", "B", 3), Venta("Centro", "B", 12));

        Assert.Contains("cierra 0 Centro: - | 3 | 12 | 3", bitacora.Eventos);
    }

    [Fact]
    public void En_detalle_la_columna_sin_agregacion_no_tiene_total_y_los_vacios_no_cuentan()
    {
        var conVacio = Venta("Centro", "A", 30, precio: 4);
        conVacio["total"] = null;

        var bitacora = Correr(
            Detalle([], new("precio_unitario"), new("total", Agregacion.Promedio)),
            Venta("Centro", "A", 10, precio: 5),
            conVacio);

        Assert.Null(bitacora.Total!.Valores[0]);
        Assert.Equal(10m, bitacora.Total.Valores[1]);
    }

    [Fact]
    public void Sin_registros_no_hay_grupos_y_la_suma_queda_vacia()
    {
        var bitacora = Correr(Resumen("region", "categoria"));

        Assert.Empty(bitacora.Eventos);
        Assert.Equal([null, null], bitacora.Total!.Valores);
        Assert.Equal(0, bitacora.Total.Renglones);
    }

    [Fact]
    public void La_grafica_junta_las_categorias_que_sobran_en_Otros_con_su_valor_exacto()
    {
        var definicion = Resumen("categoria") with
        {
            Grafica = new(TipoGrafica.Barras, "categoria", "total", Agregacion.Suma, 3),
        };

        var bitacora = Correr(
            definicion,
            Venta("Centro", "A", 50), Venta("Centro", "B", 40), Venta("Centro", "C", 5),
            Venta("Centro", "D", 3), Venta("Centro", "E", 2));

        var puntos = bitacora.Grafica!.Puntos;
        Assert.Equal(["A", "B", "Otros (3)"], puntos.Select(p => p.Etiqueta));
        Assert.Equal([50m, 40m, 10m], puntos.Select(p => p.Valor));
        Assert.True(puntos[^1].EsResto);
        Assert.True(bitacora.Grafica.Aditiva);
    }

    [Fact]
    public void Una_grafica_de_lineas_va_en_orden_y_conserva_las_ultimas_categorias()
    {
        var definicion = Resumen("mes") with
        {
            Grafica = new(TipoGrafica.Lineas, "mes", "total", Agregacion.Suma, 3),
        };

        var registros = Enumerable.Range(1, 5)
            .Select(mes => Venta("Centro", "A", mes * 10, fecha: new DateOnly(2026, mes, 3)))
            .Reverse()
            .ToArray();
        var bitacora = Correr(definicion, registros);

        Assert.Equal(["mar 2026", "abr 2026", "may 2026"], bitacora.Grafica!.Puntos.Select(p => p.Etiqueta));
        Assert.Equal("Se muestran las últimas 3 categorías de 5.", bitacora.Grafica.Nota);
    }

    [Fact]
    public void La_dona_no_dibuja_categorias_en_cero_o_negativas()
    {
        var definicion = Resumen("categoria") with
        {
            Columnas = [new("utilidad", Agregacion.Suma)],
            Grafica = new(TipoGrafica.Dona, "categoria", "utilidad", Agregacion.Suma),
        };

        var bitacora = Correr(
            definicion,
            Venta("Centro", "A", 1, utilidad: 5), Venta("Centro", "B", 1, utilidad: 0), Venta("Centro", "C", 1, utilidad: -2));

        Assert.Equal(["A"], bitacora.Grafica!.Puntos.Select(p => p.Etiqueta));
        Assert.Equal("2 categorías con valor cero o negativo no aparecen en la dona.", bitacora.Grafica.Nota);
    }

    [Fact]
    public void La_grafica_en_detalle_agrupa_por_una_categoria_que_no_es_columna()
    {
        var definicion = Detalle([], new("folio"), new("total", Agregacion.Suma)) with
        {
            Grafica = new(TipoGrafica.Barras, "region", "total", Agregacion.Promedio),
        };

        var bitacora = Correr(definicion, Venta("Norte", "A", 10), Venta("Centro", "A", 20), Venta("Norte", "A", 20));

        Assert.Equal(["Centro", "Norte"], bitacora.Grafica!.Puntos.Select(p => p.Etiqueta));
        Assert.Equal([20m, 15m], bitacora.Grafica.Puntos.Select(p => p.Valor));
        Assert.Equal("Total (prom.) por región", bitacora.Grafica.Titulo);
        Assert.False(bitacora.Grafica.Aditiva);
    }

    [Fact]
    public void Los_titulos_dicen_como_se_resume_cada_columna()
    {
        var bitacora = Correr(
            Resumen("categoria") with
            {
                Columnas =
                [
                    new("total", Agregacion.Suma), new("total", Agregacion.Promedio),
                    new("folio", Agregacion.Conteo), new("margen", Agregacion.Ponderado),
                ],
            });

        Assert.Equal(
            ["Categoría", "Total", "Total (prom.)", "Folio (conteo)", "Margen"],
            bitacora.Estructura!.Columnas.Select(c => c.Titulo));
        Assert.Equal(TipoDato.Entero, bitacora.Estructura.Columnas[3].Tipo);
    }
}
