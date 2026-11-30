using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using Reporteador.Core.Catalogo;
using Reporteador.Core.Definicion;
using Reporteador.Core.Motor;
using A = DocumentFormat.OpenXml.Drawing;
using C = DocumentFormat.OpenXml.Drawing.Charts;
using Xdr = DocumentFormat.OpenXml.Drawing.Spreadsheet;

namespace Reporteador.Excel;

/// <summary>
/// La hoja "Gráfica": los datos en celdas y, al lado, una gráfica de Excel (DrawingML) que apunta a ellas, así que se
/// puede cambiar de estilo o editar como cualquier gráfica hecha a mano.
/// </summary>
internal static class HojaDeGrafica
{
    private const uint FilaDeEncabezado = 3;
    private const string Morado = Paleta.Principal;

    public static WorksheetPart Crear(WorkbookPart libro, DatosDeGrafica datos, string nombreDeHoja)
    {
        var parte = libro.AddNewPart<WorksheetPart>();
        var primera = FilaDeEncabezado + 1;
        var ultima = FilaDeEncabezado + (uint)datos.Puntos.Count;

        var filas = new SheetData(
            Fila(1, Celdas.Texto(0, 1, datos.Titulo, Estilos.Titulo)),
            Fila(FilaDeEncabezado,
                Celdas.Texto(0, FilaDeEncabezado, datos.TituloDeCategoria, Estilos.EncabezadoIzquierda),
                Celdas.Texto(1, FilaDeEncabezado, datos.TituloDeMedida, Estilos.EncabezadoDerecha)));

        for (var i = 0; i < datos.Puntos.Count; i++)
        {
            var fila = primera + (uint)i;
            filas.Append(Fila(fila,
                Celdas.Texto(0, fila, datos.Puntos[i].Etiqueta, 0),
                Celdas.Numero(1, fila, datos.Puntos[i].Valor, Estilos.De(ClaseDeRenglon.Normal, datos.TipoDeMedida))));
        }

        if (datos.Nota is { } nota)
        {
            filas.Append(Fila(ultima + 2, Celdas.Texto(0, ultima + 2, nota, Estilos.Nota)));
        }

        var dibujos = parte.AddNewPart<DrawingsPart>();
        var grafica = dibujos.AddNewPart<ChartPart>();
        grafica.ChartSpace = Grafica(datos, nombreDeHoja, primera, ultima);
        var altoEnFilas = datos.Tipo == TipoGrafica.Barras ? Math.Max(18, datos.Puntos.Count + 6) : 20;
        dibujos.WorksheetDrawing = Ancla(dibujos.GetIdOfPart(grafica), datos.Titulo, altoEnFilas);

        parte.Worksheet = new Worksheet(
            new Columns(
                new Column { Min = 1, Max = 1, Width = 30, CustomWidth = true },
                new Column { Min = 2, Max = 2, Width = 18, CustomWidth = true },
                new Column { Min = 3, Max = 3, Width = 3, CustomWidth = true }),
            filas,
            new PageMargins { Left = 0.4, Right = 0.4, Top = 0.6, Bottom = 0.6, Header = 0.3, Footer = 0.3 },
            new PageSetup { Orientation = OrientationValues.Landscape, PaperSize = 1, FitToWidth = 1, FitToHeight = 0 },
            new Drawing { Id = parte.GetIdOfPart(dibujos) });

        return parte;
    }

    private static Row Fila(uint numero, params Cell[] celdas)
    {
        var fila = new Row { RowIndex = numero };
        fila.Append(celdas);
        return fila;
    }

    private static Xdr.WorksheetDrawing Ancla(string idDeGrafica, string descripcion, int altoEnFilas)
    {
        var marco = new Xdr.GraphicFrame(
            new Xdr.NonVisualGraphicFrameProperties(
                new Xdr.NonVisualDrawingProperties { Id = 2, Name = "Gráfica", Description = descripcion },
                new Xdr.NonVisualGraphicFrameDrawingProperties()),
            new Xdr.Transform(new A.Offset { X = 0, Y = 0 }, new A.Extents { Cx = 0, Cy = 0 }),
            new A.Graphic(new A.GraphicData(new C.ChartReference { Id = idDeGrafica })
            {
                Uri = "http://schemas.openxmlformats.org/drawingml/2006/chart",
            }))
        { Macro = "" };

        var ancla = new Xdr.TwoCellAnchor(
            new Xdr.FromMarker(
                new Xdr.ColumnId("3"), new Xdr.ColumnOffset("0"), new Xdr.RowId("2"), new Xdr.RowOffset("0")),
            new Xdr.ToMarker(
                new Xdr.ColumnId("13"), new Xdr.ColumnOffset("0"),
                new Xdr.RowId((2 + altoEnFilas).ToString(CultureInfo.InvariantCulture)), new Xdr.RowOffset("0")),
            marco,
            new Xdr.ClientData());

        return new Xdr.WorksheetDrawing(ancla);
    }

    private static C.ChartSpace Grafica(DatosDeGrafica datos, string hoja, uint primera, uint ultima)
    {
        var area = new C.PlotArea(new C.Layout());
        const uint ejeDeCategorias = 50010;
        const uint ejeDeValores = 50020;

        switch (datos.Tipo)
        {
            case TipoGrafica.Lineas:
                var lineas = new C.LineChart(
                    new C.Grouping { Val = C.GroupingValues.Standard },
                    new C.VaryColors { Val = false },
                    SerieDeLineas(datos, hoja, primera, ultima),
                    new C.ShowMarker { Val = true },
                    new C.AxisId { Val = ejeDeCategorias },
                    new C.AxisId { Val = ejeDeValores });
                area.Append(lineas);
                break;

            case TipoGrafica.Dona:
                var dona = new C.DoughnutChart(
                    new C.VaryColors { Val = true },
                    SerieDeDona(datos, hoja, primera, ultima),
                    new C.FirstSliceAngle { Val = 0 },
                    new C.HoleSize { Val = 55 });
                area.Append(dona);
                break;

            default:
                var barras = new C.BarChart(
                    new C.BarDirection { Val = C.BarDirectionValues.Bar },
                    new C.BarGrouping { Val = C.BarGroupingValues.Clustered },
                    new C.VaryColors { Val = false },
                    SerieDeBarras(datos, hoja, primera, ultima),
                    new C.GapWidth { Val = 60 },
                    new C.AxisId { Val = ejeDeCategorias },
                    new C.AxisId { Val = ejeDeValores });
                area.Append(barras);
                break;
        }

        if (datos.Tipo != TipoGrafica.Dona)
        {
            // En las barras, la primera categoría (la mayor) va arriba y el eje de valores queda abajo.
            var enBarras = datos.Tipo == TipoGrafica.Barras;
            area.Append(
                new C.CategoryAxis(
                    new C.AxisId { Val = ejeDeCategorias },
                    new C.Scaling(new C.Orientation
                    {
                        Val = enBarras ? C.OrientationValues.MaxMin : C.OrientationValues.MinMax,
                    }),
                    new C.Delete { Val = false },
                    new C.AxisPosition { Val = enBarras ? C.AxisPositionValues.Left : C.AxisPositionValues.Bottom },
                    new C.NumberingFormat { FormatCode = "General", SourceLinked = false },
                    new C.MajorTickMark { Val = C.TickMarkValues.None },
                    new C.MinorTickMark { Val = C.TickMarkValues.None },
                    new C.TickLabelPosition { Val = C.TickLabelPositionValues.NextTo },
                    new C.CrossingAxis { Val = ejeDeValores },
                    new C.Crosses { Val = C.CrossesValues.AutoZero },
                    new C.AutoLabeled { Val = true },
                    new C.LabelAlignment { Val = C.LabelAlignmentValues.Center },
                    new C.LabelOffset { Val = 100 },
                    new C.NoMultiLevelLabels { Val = false }),
                new C.ValueAxis(
                    new C.AxisId { Val = ejeDeValores },
                    new C.Scaling(new C.Orientation { Val = C.OrientationValues.MinMax }),
                    new C.Delete { Val = false },
                    new C.AxisPosition { Val = enBarras ? C.AxisPositionValues.Bottom : C.AxisPositionValues.Left },
                    new C.MajorGridlines(new C.ChartShapeProperties(Linea("E4E0EF", 9525))),
                    new C.NumberingFormat
                    {
                        FormatCode = Estilos.CodigoDeEje(datos.TipoDeMedida, datos.Puntos.Max(p => p.Valor)),
                        SourceLinked = false,
                    },
                    new C.MajorTickMark { Val = C.TickMarkValues.None },
                    new C.MinorTickMark { Val = C.TickMarkValues.None },
                    new C.TickLabelPosition { Val = C.TickLabelPositionValues.NextTo },
                    new C.CrossingAxis { Val = ejeDeCategorias },
                    new C.Crosses { Val = enBarras ? C.CrossesValues.Maximum : C.CrossesValues.AutoZero },
                    new C.CrossBetween { Val = C.CrossBetweenValues.Between }));
        }

        var contenido = new C.Chart(
            Titulo(datos.Titulo),
            new C.AutoTitleDeleted { Val = false },
            area);
        if (datos.Tipo == TipoGrafica.Dona)
        {
            contenido.Append(new C.Legend(
                new C.LegendPosition { Val = C.LegendPositionValues.Right },
                new C.Overlay { Val = false }));
        }

        contenido.Append(new C.PlotVisibleOnly { Val = true });
        contenido.Append(new C.DisplayBlanksAs { Val = C.DisplayBlanksAsValues.Gap });

        var espacio = new C.ChartSpace(new C.Date1904 { Val = false }, new C.RoundedCorners { Val = false }, contenido);
        espacio.AddNamespaceDeclaration("c", "http://schemas.openxmlformats.org/drawingml/2006/chart");
        espacio.AddNamespaceDeclaration("a", "http://schemas.openxmlformats.org/drawingml/2006/main");
        return espacio;
    }

    private static C.Title Titulo(string texto) => new(
        new C.ChartText(new C.RichText(
            new A.BodyProperties(),
            new A.ListStyle(),
            new A.Paragraph(
                new A.ParagraphProperties(new A.DefaultRunProperties { FontSize = 1400, Bold = true }),
                new A.Run(new A.RunProperties { Language = "es-MX", FontSize = 1400, Bold = true }, new A.Text(texto))))),
        new C.Overlay { Val = false });

    private static C.BarChartSeries SerieDeBarras(DatosDeGrafica datos, string hoja, uint primera, uint ultima)
    {
        var serie = new C.BarChartSeries(
            new C.Index { Val = 0 },
            new C.Order { Val = 0 },
            NombreDeSerie(datos, hoja),
            new C.ChartShapeProperties(new A.SolidFill(new A.RgbColorModelHex { Val = Morado })),
            new C.InvertIfNegative { Val = false });

        // "Otros" en gris, para que no parezca una categoría más.
        for (var i = 0; i < datos.Puntos.Count; i++)
        {
            if (datos.Puntos[i].EsResto)
            {
                serie.Append(new C.DataPoint(
                    new C.Index { Val = (uint)i },
                    new C.InvertIfNegative { Val = false },
                    new C.Bubble3D { Val = false },
                    new C.ChartShapeProperties(new A.SolidFill(new A.RgbColorModelHex { Val = Paleta.Resto }))));
            }
        }

        serie.Append(Etiquetas(datos.TipoDeMedida, mostrarValor: true, mostrarPorciento: false));
        serie.Append(Categorias(datos, hoja, primera, ultima), Valores(datos, hoja, primera, ultima));
        return serie;
    }

    private static C.LineChartSeries SerieDeLineas(DatosDeGrafica datos, string hoja, uint primera, uint ultima) => new(
        new C.Index { Val = 0 },
        new C.Order { Val = 0 },
        NombreDeSerie(datos, hoja),
        new C.ChartShapeProperties(Linea(Morado, 28575)),
        new C.Marker(
            new C.Symbol { Val = C.MarkerStyleValues.Circle },
            new C.Size { Val = 5 },
            new C.ChartShapeProperties(
                new A.SolidFill(new A.RgbColorModelHex { Val = Morado }),
                Linea(Morado, 9525))),
        Categorias(datos, hoja, primera, ultima),
        Valores(datos, hoja, primera, ultima),
        new C.Smooth { Val = false });

    private static C.PieChartSeries SerieDeDona(DatosDeGrafica datos, string hoja, uint primera, uint ultima)
    {
        var serie = new C.PieChartSeries(new C.Index { Val = 0 }, new C.Order { Val = 0 }, NombreDeSerie(datos, hoja));
        for (var i = 0; i < datos.Puntos.Count; i++)
        {
            var color = Paleta.De(datos.Puntos[i], i);
            serie.Append(new C.DataPoint(
                new C.Index { Val = (uint)i },
                new C.Bubble3D { Val = false },
                new C.ChartShapeProperties(new A.SolidFill(new A.RgbColorModelHex { Val = color }))));
        }

        serie.Append(Etiquetas(datos.TipoDeMedida, mostrarValor: false, mostrarPorciento: true));
        serie.Append(Categorias(datos, hoja, primera, ultima), Valores(datos, hoja, primera, ultima));
        return serie;
    }

    private static C.DataLabels Etiquetas(TipoDato tipo, bool mostrarValor, bool mostrarPorciento)
    {
        var etiquetas = new C.DataLabels(
            new C.NumberingFormat { FormatCode = mostrarPorciento ? "0%" : Estilos.Codigo(tipo), SourceLinked = false },
            new C.ChartShapeProperties(new A.NoFill(), new A.Outline(new A.NoFill())));

        if (mostrarPorciento)
        {
            etiquetas.Append(new C.TextProperties(
                new A.BodyProperties(),
                new A.ListStyle(),
                new A.Paragraph(new A.ParagraphProperties(new A.DefaultRunProperties(
                    new A.SolidFill(new A.RgbColorModelHex { Val = "FFFFFF" })) { FontSize = 1000, Bold = true }),
                    new A.EndParagraphRunProperties { Language = "es-MX" })));
        }

        etiquetas.Append(
            new C.ShowLegendKey { Val = false },
            new C.ShowValue { Val = mostrarValor },
            new C.ShowCategoryName { Val = false },
            new C.ShowSeriesName { Val = false },
            new C.ShowPercent { Val = mostrarPorciento },
            new C.ShowBubbleSize { Val = false });
        return etiquetas;
    }

    private static C.SeriesText NombreDeSerie(DatosDeGrafica datos, string hoja) => new(
        new C.StringReference(
            new C.Formula($"'{hoja}'!$B${FilaDeEncabezado}"),
            new C.StringCache(
                new C.PointCount { Val = 1 },
                new C.StringPoint(new C.NumericValue(datos.TituloDeMedida)) { Index = 0 })));

    private static C.CategoryAxisData Categorias(DatosDeGrafica datos, string hoja, uint primera, uint ultima)
    {
        var cache = new C.StringCache(new C.PointCount { Val = (uint)datos.Puntos.Count });
        for (var i = 0; i < datos.Puntos.Count; i++)
        {
            cache.Append(new C.StringPoint(new C.NumericValue(datos.Puntos[i].Etiqueta)) { Index = (uint)i });
        }

        return new C.CategoryAxisData(new C.StringReference(
            new C.Formula($"'{hoja}'!$A${primera}:$A${ultima}"), cache));
    }

    private static C.Values Valores(DatosDeGrafica datos, string hoja, uint primera, uint ultima)
    {
        var cache = new C.NumberingCache(
            new C.FormatCode("General"),
            new C.PointCount { Val = (uint)datos.Puntos.Count });
        for (var i = 0; i < datos.Puntos.Count; i++)
        {
            var valor = datos.Puntos[i].Valor.ToString(CultureInfo.InvariantCulture);
            cache.Append(new C.NumericPoint(new C.NumericValue(valor)) { Index = (uint)i });
        }

        return new C.Values(new C.NumberReference(new C.Formula($"'{hoja}'!$B${primera}:$B${ultima}"), cache));
    }

    private static A.Outline Linea(string color, int ancho) =>
        new(new A.SolidFill(new A.RgbColorModelHex { Val = color })) { Width = ancho };
}
