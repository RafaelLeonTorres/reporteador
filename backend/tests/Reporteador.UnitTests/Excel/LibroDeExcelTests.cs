using ClosedXML.Excel;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using Reporteador.Core.Catalogo;
using Reporteador.Core.Definicion;
using Reporteador.Excel;
using Reporteador.UnitTests.Apoyo;
using static Reporteador.UnitTests.Apoyo.Ventas;

namespace Reporteador.UnitTests.Excel;

public sealed class LibroDeExcelTests
{
    private static readonly DateTimeOffset Generado = new(2026, 11, 30, 10, 15, 0, TimeSpan.FromHours(-6));

    private static readonly Registro[] Datos =
    [
        Venta("Centro", "Cómputo", 100, utilidad: 30, subtotal: 86, folio: "A", cantidad: 2, fecha: new DateOnly(2026, 1, 5)),
        Venta("Centro", "Limpieza", 40, utilidad: 5, subtotal: 34, folio: "B", cantidad: 3, fecha: new DateOnly(2026, 2, 6)),
        Venta("Norte", "Cómputo", 60, utilidad: 20, subtotal: 52, folio: "C", cantidad: 1, fecha: new DateOnly(2026, 3, 7)),
        Venta("Norte", "Cómputo", 10, utilidad: 2, subtotal: 9, folio: "D", cantidad: 5, fecha: new DateOnly(2026, 4, 8)),
    ];

    private static byte[] Libro(DefinicionReporte definicion, params Registro[] registros)
    {
        using var memoria = new MemoryStream();
        using (var libro = new LibroDeExcel(memoria, Generado))
        {
            DatosEnMemoria.Ejecutar(DatosEnMemoria.Reporte(definicion), registros, libro);
        }

        return memoria.ToArray();
    }

    private static IReadOnlyList<ValidationErrorInfo> Errores(byte[] libro)
    {
        using var memoria = new MemoryStream(libro);
        using var documento = SpreadsheetDocument.Open(memoria, false);
        return [.. new OpenXmlValidator(FileFormatVersions.Microsoft365).Validate(documento)];
    }

    private static XLWorkbook Abrir(byte[] libro) => new(new MemoryStream(libro));

    private static DefinicionReporte DetalleAgrupado => Detalle(
        ["region"], new("folio"), new("fecha"), new("cantidad", Agregacion.Suma), new("total", Agregacion.Suma),
        new("utilidad", Agregacion.Suma), new("subtotal", Agregacion.Suma), new("margen", Agregacion.Ponderado));

    private static DefinicionReporte ResumenConGrafica(TipoGrafica tipo) => Resumen("region", "categoria") with
    {
        Subtitulo = "Subtítulo de prueba",
        Columnas =
        [
            new("total", Agregacion.Suma), new("utilidad", Agregacion.Suma), new("subtotal", Agregacion.Suma),
            new("margen", Agregacion.Ponderado), new("total", Agregacion.Promedio), new("folio", Agregacion.Conteo),
        ],
        Grafica = new(tipo, "region", "total", Agregacion.Suma),
    };

    [Theory]
    [InlineData(TipoGrafica.Barras)]
    [InlineData(TipoGrafica.Lineas)]
    [InlineData(TipoGrafica.Dona)]
    public void Un_resumen_con_grafica_cumple_el_esquema(TipoGrafica tipo)
    {
        var errores = Errores(Libro(ResumenConGrafica(tipo), Datos));

        Assert.Empty(errores.Select(e => $"{e.Part?.Uri} {e.Path?.XPath}: {e.Description}"));
    }

    [Fact]
    public void Un_detalle_agrupado_un_vacio_y_doce_columnas_cumplen_el_esquema()
    {
        var doce = Detalle(
            [], new("fecha"), new("folio"), new("cliente"), new("region"), new("categoria"), new("sucursal"),
            new("estatus"), new("cantidad"), new("precio_unitario", Agregacion.Promedio), new("total", Agregacion.Maximo),
            new("utilidad", Agregacion.Minimo), new("mes", Agregacion.Conteo));

        Assert.Empty(Errores(Libro(DetalleAgrupado, Datos)));
        Assert.Empty(Errores(Libro(DetalleAgrupado)));
        Assert.Empty(Errores(Libro(doce, Datos)));
    }

    [Fact]
    public void Las_celdas_llevan_numeros_y_fechas_de_verdad_con_su_formato()
    {
        using var libro = Abrir(Libro(DetalleAgrupado, Datos));
        var hoja = libro.Worksheet("Reporte");

        Assert.Equal("Prueba", hoja.Cell("A1").GetString());
        Assert.Equal("Folio", hoja.Cell("A6").GetString());
        Assert.Equal("Margen", hoja.Cell("G6").GetString());
        Assert.Equal("Región: Centro", hoja.Cell("A7").GetString());
        Assert.Equal("A", hoja.Cell("A8").GetString());
        Assert.Equal(new DateTime(2026, 1, 5), hoja.Cell("B8").GetDateTime());
        Assert.Equal("dd/mm/yyyy", hoja.Cell("B8").Style.DateFormat.Format);
        Assert.Equal(100d, hoja.Cell("D8").GetDouble());
        Assert.Contains("$", hoja.Cell("D8").Style.NumberFormat.Format);
        Assert.Equal(30d / 86d, hoja.Cell("G8").GetDouble(), 10);
        Assert.Equal("0.0%", hoja.Cell("G8").Style.NumberFormat.Format);
    }

    [Fact]
    public void Los_subtotales_son_formulas_que_dan_lo_mismo_que_calculo_el_motor()
    {
        using var libro = Abrir(Libro(DetalleAgrupado, Datos));
        var hoja = libro.Worksheet("Reporte");
        var formulas = hoja.CellsUsed(c => c.HasFormula).ToList();

        // Centro (filas 8 y 9), subtotal en la 10; Norte (12 y 13), subtotal en la 14; total general en la 15.
        Assert.Equal("SUBTOTAL(9,C8:C9)", hoja.Cell("C10").FormulaA1);
        Assert.Equal("SUBTOTAL(9,D12:D13)", hoja.Cell("D14").FormulaA1);
        Assert.Equal("SUBTOTAL(9,D7:D14)", hoja.Cell("D15").FormulaA1);
        Assert.Equal("IFERROR(E15/F15,0)", hoja.Cell("G15").FormulaA1);
        Assert.Equal("Total general", hoja.Cell("A15").GetString());

        var guardados = formulas.ToDictionary(c => c.Address.ToString()!, c => c.CachedValue.GetNumber());
        libro.RecalculateAllFormulas();
        foreach (var celda in formulas)
        {
            Assert.Equal(guardados[celda.Address.ToString()!], celda.Value.GetNumber(), 8);
        }

        Assert.Equal(210d, hoja.Cell("D15").Value.GetNumber(), 8);
    }

    [Fact]
    public void En_resumen_los_conteos_se_suman_y_el_promedio_va_como_valor()
    {
        using var libro = Abrir(Libro(ResumenConGrafica(TipoGrafica.Barras), Datos));
        var hoja = libro.Worksheet("Reporte");

        // Columnas: Categoría, Total, Utilidad, Subtotal, Margen, Total (prom.), Folio (conteo).
        var subtotalDeCentro = hoja.CellsUsed(c => c.GetString() == "Total de Centro").Single().Address.RowNumber;
        Assert.StartsWith("SUBTOTAL(9,", hoja.Cell(subtotalDeCentro, 7).FormulaA1);
        Assert.False(hoja.Cell(subtotalDeCentro, 6).HasFormula);
        Assert.Equal(70d, hoja.Cell(subtotalDeCentro, 6).GetDouble(), 8);
        Assert.StartsWith("IFERROR(", hoja.Cell(subtotalDeCentro, 5).FormulaA1);
    }

    [Fact]
    public void Encabezado_fijo_filtro_esquema_e_impresion()
    {
        using var libro = Abrir(Libro(DetalleAgrupado, Datos));
        var hoja = libro.Worksheet("Reporte");

        Assert.Equal(6, hoja.SheetView.SplitRow);
        Assert.True(hoja.AutoFilter.IsEnabled);
        Assert.Equal("A6:G14", hoja.AutoFilter.Range.RangeAddress.ToString());
        Assert.Equal(1, hoja.Row(8).OutlineLevel);
        Assert.Equal(0, hoja.Row(10).OutlineLevel);
        Assert.Equal(6, hoja.PageSetup.FirstRowToRepeatAtTop);
        Assert.Equal(XLPaperSize.LetterPaper, hoja.PageSetup.PaperSize);
        Assert.Equal(XLPageOrientation.Portrait, hoja.PageSetup.PageOrientation);
    }

    [Fact]
    public void Un_texto_que_parece_formula_se_queda_como_texto()
    {
        var datos = Venta("Centro", "A", 1, cliente: "=HYPERLINK(\"http://ejemplo.mx\")", folio: "+1+1");
        using var libro = Abrir(Libro(Detalle([], new("folio"), new("cliente")), datos));
        var hoja = libro.Worksheet("Reporte");

        Assert.False(hoja.Cell("B7").HasFormula);
        Assert.Equal("=HYPERLINK(\"http://ejemplo.mx\")", hoja.Cell("B7").GetString());
        Assert.False(hoja.Cell("A7").HasFormula);
        Assert.Equal("+1+1", hoja.Cell("A7").GetString());
    }

    [Fact]
    public void Con_grafica_hay_hoja_con_sus_datos_y_una_grafica_nativa()
    {
        var bytes = Libro(ResumenConGrafica(TipoGrafica.Barras), Datos);
        using var libro = Abrir(bytes);

        Assert.Equal(["Reporte", "Gráfica", "Información"], libro.Worksheets.Select(h => h.Name));
        var hoja = libro.Worksheet("Gráfica");
        Assert.Equal("Total por región", hoja.Cell("A1").GetString());
        Assert.Equal("Centro", hoja.Cell("A4").GetString());
        Assert.Equal(140d, hoja.Cell("B4").GetDouble());

        using var memoria = new MemoryStream(bytes);
        using var documento = SpreadsheetDocument.Open(memoria, false);
        var grafica = Assert.Single(documento.WorkbookPart!.WorksheetParts
            .Where(p => p.DrawingsPart is not null)
            .SelectMany(p => p.DrawingsPart!.ChartParts));
        var referencias = grafica.ChartSpace!.Descendants<DocumentFormat.OpenXml.Drawing.Charts.Formula>().Select(f => f.Text);
        Assert.Equal(["'Gráfica'!$B$3", "'Gráfica'!$A$4:$A$5", "'Gráfica'!$B$4:$B$5"], referencias);
    }

    [Fact]
    public void Sin_grafica_no_hay_hoja_de_grafica_y_un_reporte_vacio_lo_dice()
    {
        using var libro = Abrir(Libro(Detalle([], new("folio"), new("total", Agregacion.Suma))));

        Assert.Equal(["Reporte", "Información"], libro.Worksheets.Select(h => h.Name));
        Assert.Equal("No hay datos con esos filtros.", libro.Worksheet("Reporte").Cell("A7").GetString());
        Assert.Equal("Origen", libro.Worksheet("Información").Cell("A2").GetString());
        Assert.Equal("Ventas", libro.Worksheet("Información").Cell("B2").GetString());
    }
}
