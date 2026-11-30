using System.Globalization;
using Reporteador.Core.Catalogo;
using Reporteador.Core.Definicion;
using Reporteador.Core.Formato;

namespace Reporteador.UnitTests.Formato;

public sealed class FormatoTests
{
    [Theory]
    [InlineData("1234.5", TipoDato.Moneda, "$1,234.50")]
    [InlineData("-1234.505", TipoDato.Moneda, "-$1,234.51")]
    [InlineData("1000000", TipoDato.Entero, "1,000,000")]
    [InlineData("0.1234", TipoDato.Porcentaje, "12.3 %")]
    [InlineData("2.5", TipoDato.Decimal, "2.50")]
    public void Numeros_en_es_MX(string numero, TipoDato tipo, string esperado)
    {
        var anterior = CultureInfo.CurrentCulture;
        try
        {
            // El formato no depende de la cultura del equipo.
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            Assert.Equal(esperado, FormatoEsMx.Valor(decimal.Parse(numero, CultureInfo.InvariantCulture), tipo));
        }
        finally
        {
            CultureInfo.CurrentCulture = anterior;
        }
    }

    [Fact]
    public void Fechas_meses_y_vacios()
    {
        Assert.Equal("05/03/2026", FormatoEsMx.Valor(new DateOnly(2026, 3, 5), TipoDato.Fecha));
        Assert.Equal("ene 2025", FormatoEsMx.Valor(new DateOnly(2025, 1, 1), TipoDato.Mes));
        Assert.Equal("—", FormatoEsMx.Valor(null, TipoDato.Moneda));
    }

    [Theory]
    [InlineData("44683108", TipoDato.Moneda, "$44.7 M")]
    [InlineData("35000", TipoDato.Moneda, "$35 k")]
    [InlineData("9999.5", TipoDato.Moneda, "$9,999.5")]
    [InlineData("-1500000", TipoDato.Entero, "-1.5 M")]
    [InlineData("0.25", TipoDato.Porcentaje, "25 %")]
    public void Cifras_compactas_para_los_ejes(string numero, TipoDato tipo, string esperado) =>
        Assert.Equal(esperado, FormatoEsMx.Compacto(decimal.Parse(numero, CultureInfo.InvariantCulture), tipo));

    [Theory]
    [InlineData("Ventas por región: ¿cuánto?", "ventas-por-region-cuanto_2026-11-30.pdf")]
    [InlineData("  ...  ", "reporte_2026-11-30.pdf")]
    [InlineData("../../etc/passwd", "etc-passwd_2026-11-30.pdf")]
    public void Nombres_de_archivo_seguros(string titulo, string esperado) =>
        Assert.Equal(esperado, FormatoEsMx.NombreDeArchivo(titulo, new DateOnly(2026, 11, 30), "pdf"));

    [Fact]
    public void Los_filtros_se_describen_en_palabras()
    {
        var resultado = ValidadorDeDefinicion.Validar(new DefinicionReporte
        {
            Titulo = "x",
            Origen = "ventas",
            Columnas = [new("folio")],
            Filtros =
            [
                new("fecha", Operador.Entre, ["2026-01-01", "2026-06-30"]),
                new("fecha", Operador.MayorOIgual, ["2026-02-01"]),
                new("mes", Operador.Menor, ["2026-05"]),
                new("estatus", Operador.NoEnLista, ["Cancelado"]),
                new("margen", Operador.Mayor, ["20"]),
                new("cliente", Operador.Contiene, ["grupo"]),
                new("cliente", Operador.EnLista, ["a", "b", "c", "d", "e", "f", "g"]),
            ],
        });

        Assert.Equal(
            [
                "Fecha entre 01/01/2026 y 30/06/2026",
                "Fecha desde el 01/02/2026",
                "Mes antes de may 2026",
                "Estatus excepto: Cancelado",
                "Margen mayor que 20.0 %",
                "Cliente contiene «grupo»",
                "Cliente: a, b, c, d, e y 2 más",
            ],
            DescripcionDeFiltros.Describir(resultado.Reporte!.Filtros));
    }
}
