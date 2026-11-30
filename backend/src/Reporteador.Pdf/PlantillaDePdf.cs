using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Reporteador.Core.Catalogo;
using Reporteador.Core.Definicion;
using Reporteador.Core.Formato;
using Reporteador.Core.Motor;

namespace Reporteador.Pdf;

/// <summary>
/// La plantilla: encabezado con título y filtros, la gráfica y la tabla, que repite su encabezado en cada hoja. El PDF va
/// etiquetado (PDF/UA) para que un lector de pantalla lo recorra en orden; lo que se repite en cada hoja va como
/// artefacto.
/// </summary>
internal sealed class PlantillaDePdf
{
    private const Unit Mm = Unit.Millimetre;
    private const float Margen = 12;

    private const string Tinta = "#1b1733";
    private const string Gris = "#5e5878"; // 6.7:1 sobre blanco
    private const string Linea = "#e4e0ef";
    private const string Borde = "#9c97ad";
    private const string Morado = "#512bd4"; // 7.9:1 sobre blanco
    private const string Tinte = "#ede7ff";
    private const string Fondo = "#f4f2fa";

    private const string Logo =
        """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 40 40"><rect width="40" height="40" rx="9" fill="#512bd4"/><rect x="9" y="22" width="5.5" height="9" rx="1" fill="#fff"/><rect x="17.25" y="15" width="5.5" height="16" rx="1" fill="#fff"/><rect x="25.5" y="9" width="5.5" height="22" rx="1" fill="#fff"/></svg>""";

    private readonly EstructuraDeReporte _estructura;
    private readonly IReadOnlyList<Elemento> _elementos;
    private readonly Totales _total;
    private readonly DatosDeGrafica? _grafica;
    private readonly DateTimeOffset _generado;
    private readonly Medidas _medidas;

    public PlantillaDePdf(
        EstructuraDeReporte estructura,
        IReadOnlyList<Elemento> elementos,
        Totales total,
        DatosDeGrafica? grafica,
        DateTimeOffset generado)
    {
        _estructura = estructura;
        _elementos = elementos;
        _total = total;
        _grafica = grafica;
        _generado = generado;
        _medidas = Medir();
    }

    private Reporte Reporte => _estructura.Reporte;

    private PageSize Hoja
    {
        get
        {
            var hoja = Reporte.Pagina.Tamano switch
            {
                TamanoHoja.A4 => PageSizes.A4,
                TamanoHoja.Oficio => PageSizes.Legal,
                _ => PageSizes.Letter,
            };
            return Reporte.Pagina.Orientacion == Orientacion.Horizontal ? hoja.Landscape() : hoja.Portrait();
        }
    }

    private float AnchoUtil => Hoja.Width - 2 * Margen * 72f / 25.4f;

    private int Renglones => _elementos.Count(e => e is ElementoDeRenglon);

    public byte[] Generar()
    {
        try
        {
            return Documento().GeneratePdf();
        }
        catch (Exception excepcion) when (EsDeQuestPdf(excepcion))
        {
            throw new PdfNoGenerableException("No se pudo dibujar el PDF de este reporte.", excepcion);
        }
    }

    /// <summary>Las hojas como imagen PNG, para revisarlas a ojo.</summary>
    internal IEnumerable<byte[]> GenerarImagenes(int puntosPorPulgada) =>
        Documento().GenerateImages(new ImageGenerationSettings { RasterDpi = puntosPorPulgada });

    private static bool EsDeQuestPdf(Exception excepcion) =>
        excepcion.GetType().Namespace?.StartsWith("QuestPDF", StringComparison.Ordinal) == true;

    private Document Documento()
    {
        var documento = Document.Create(Componer)
            .WithMetadata(new DocumentMetadata
            {
                Title = Reporte.Titulo,
                Author = "Reporteador",
                Creator = "Reporteador",
                Subject = "Reporte con datos ficticios",
                Language = "es-MX",
                CreationDate = _generado,
                ModifiedDate = _generado,
            });

        // El etiquetado anota cada celda por separado y multiplica el peso por diez: se aplica a los reportes que se leen
        // en pantalla; los listados largos, pensados para imprimir o archivar, van sin etiquetas.
        return Renglones <= DocumentoPdf.MaximoDeRenglonesEtiquetados
            ? documento.WithSettings(new DocumentSettings { PDFUA_Conformance = PDFUA_Conformance.PDFUA_1 })
            : documento;
    }

    private void Componer(IDocumentContainer documento) =>
        documento.Page(pagina =>
        {
            pagina.Size(Hoja);
            pagina.MarginHorizontal(Margen, Mm);
            pagina.MarginVertical(9, Mm);
            pagina.DefaultTextStyle(x => x.FontFamily(MotorPdf.Familia).FontSize(9).FontColor(Tinta));
            pagina.Header().SkipOnce().SemanticIgnore().Element(EncabezadoCompacto);
            pagina.Content().Element(Contenido);
            pagina.Footer().SemanticIgnore().Element(Pie);
        });

    private void EncabezadoCompacto(IContainer c) =>
        c.PaddingBottom(2, Mm).BorderBottom(0.5f).BorderColor(Linea).PaddingBottom(1, Mm).Row(fila =>
        {
            fila.RelativeItem().Text(Reporte.Titulo).FontSize(8.5f).Bold().FontColor(Morado);
            fila.AutoItem().Text(Reporte.Subtitulo ?? Reporte.Origen.Titulo).FontSize(7.5f).FontColor(Gris);
        });

    private void Pie(IContainer c) =>
        c.PaddingTop(2, Mm).Row(fila =>
        {
            fila.RelativeItem()
                .Text($"Reporteador · datos ficticios · generado el {FormatoEsMx.FechaYHora(_generado)}")
                .FontSize(7).FontColor(Gris);
            fila.AutoItem().Text(texto =>
            {
                texto.DefaultTextStyle(x => x.FontSize(7).FontColor(Gris));
                texto.Span("Página ");
                texto.CurrentPageNumber();
                texto.Span(" de ");
                texto.TotalPages();
            });
        });

    private void Contenido(IContainer c) =>
        c.Column(columna =>
        {
            columna.Spacing(3, Mm);
            columna.Item().Element(Encabezado);

            if (_grafica is { Puntos.Count: > 0 } grafica)
            {
                columna.Item().ShowEntire().Element(x => Grafica(x, grafica));
            }

            if (Renglones == 0)
            {
                columna.Item().PaddingVertical(8, Mm).AlignCenter().Text("No hay datos con esos filtros.").FontColor(Gris);
                return;
            }

            columna.Item().Column(tabla =>
            {
                tabla.Spacing(1.5f, Mm);
                tabla.Item().Row(fila =>
                {
                    fila.RelativeItem().SemanticHeading2()
                        .Text(Reporte.Modo == ModoReporte.Resumen ? "Resumen" : "Detalle")
                        .FontSize(11).Bold().FontColor(Morado);
                    fila.AutoItem().AlignBottom()
                        .Text($"{Renglones.ToString("N0", CultureInfo.InvariantCulture)} {(Renglones == 1 ? "renglón" : "renglones")}")
                        .FontSize(7.5f).FontColor(Gris);
                });
                tabla.Item().Element(Tabla);
            });
        });

    private void Encabezado(IContainer c) =>
        c.Column(columna =>
        {
            columna.Item().Row(fila =>
            {
                fila.ConstantItem(34).Height(34).SemanticImage("Logotipo de Reporteador").Svg(SvgImage.FromText(Logo));
                fila.RelativeItem().PaddingLeft(10).AlignMiddle().Column(titulo =>
                {
                    titulo.Item().SemanticHeading1().Text(Reporte.Titulo).FontSize(16).ExtraBold().LineHeight(1.1f);
                    titulo.Item().Text(Reporte.Subtitulo ?? Reporte.Origen.Titulo).FontSize(9).FontColor(Gris);
                });
            });

            columna.Item().PaddingTop(2, Mm).BorderTop(1).BorderColor(Tinta).PaddingTop(1.5f, Mm).Text(texto =>
            {
                texto.DefaultTextStyle(x => x.FontSize(8).FontColor(Gris));
                texto.Span("Filtros: ").SemiBold().FontColor(Tinta);
                texto.Span(_estructura.Filtros.Count == 0 ? "ninguno" : string.Join("  ·  ", _estructura.Filtros));
            });
        });

    private void Grafica(IContainer c, DatosDeGrafica grafica) =>
        c.Column(columna =>
        {
            columna.Spacing(1.5f, Mm);
            columna.Item().SemanticHeading2().Text(grafica.Titulo).FontSize(11).Bold().FontColor(Morado);

            // En una hoja muy ancha la gráfica no se estira a todo: se lee mejor con hasta 560 puntos.
            var dibujo = GraficaSvg.Dibujar(grafica, Math.Min(AnchoUtil, 560));
            columna.Item().Width(dibujo.Ancho).Height(dibujo.Alto)
                .SemanticFigure(GraficaSvg.Describir(grafica))
                .Svg(SvgImage.FromText(dibujo.Svg));

            if (grafica.Nota is { } nota)
            {
                columna.Item().Text(nota).FontSize(7.5f).Italic().FontColor(Gris);
            }
        });

    private void Tabla(IContainer c) =>
        c.SemanticTable().Table(tabla =>
        {
            var columnas = _estructura.Columnas;
            tabla.ColumnsDefinition(definicion =>
            {
                for (var i = 0; i < columnas.Count; i++)
                {
                    if (_medidas.Fijas[i] is { } ancho)
                    {
                        definicion.ConstantColumn(ancho);
                    }
                    else
                    {
                        definicion.RelativeColumn(_medidas.Pesos[i]);
                    }
                }
            });

            tabla.Header(encabezado =>
            {
                for (var i = 0; i < columnas.Count; i++)
                {
                    var celda = encabezado.Cell().SemanticHorizontalHeader()
                        .Background(Tinte).BorderBottom(1).BorderColor(Morado)
                        .PaddingVertical(2.5f).PaddingHorizontal(3).AlignBottom();
                    if (columnas[i].EsNumerica)
                    {
                        celda = celda.AlignRight();
                    }

                    celda.Text(columnas[i].Titulo).FontSize(_medidas.Letra - 0.5f).SemiBold();
                }
            });

            foreach (var elemento in _elementos)
            {
                switch (elemento)
                {
                    case ElementoDeGrupo(var grupo):
                        tabla.Cell().ColumnSpan((uint)columnas.Count)
                            .Background(Fondo).PaddingTop(3).PaddingBottom(2).PaddingLeft(3 + grupo.Nivel * 10)
                            .Text(grupo.Encabezado).FontSize(_medidas.Letra).SemiBold().FontColor(Morado);
                        break;

                    case ElementoDeRenglon(var valores):
                        for (var i = 0; i < columnas.Count; i++)
                        {
                            var celda = tabla.Cell().BorderBottom(0.5f).BorderColor(Linea)
                                .PaddingVertical(1.4f).PaddingHorizontal(3);
                            if (columnas[i].EsNumerica)
                            {
                                celda = celda.AlignRight();
                            }

                            celda.Text(FormatoEsMx.Valor(valores[i], columnas[i].Tipo)).FontSize(_medidas.Letra);
                        }

                        break;

                    case ElementoDeSubtotal(var grupo, var totales):
                        FilaDeTotales(tabla, grupo.EtiquetaDeTotal, totales, grupo.Nivel, general: false);
                        break;
                }
            }

            if (_total.TieneValores)
            {
                FilaDeTotales(tabla, "Total general", _total, 0, general: true);
            }
        });

    private void FilaDeTotales(TableDescriptor tabla, string etiqueta, Totales totales, int nivel, bool general)
    {
        IContainer Estilo(IContainer celda) => general
            ? celda.Background(Fondo).BorderTop(1.2f).BorderColor(Tinta).PaddingVertical(3).PaddingHorizontal(3)
            : celda.BorderTop(0.7f).BorderColor(Borde).PaddingVertical(2).PaddingHorizontal(3);

        var columnas = _estructura.Columnas;

        // La etiqueta abarca las primeras columnas sin total, para que no se parta en una columna angosta. Si la primera
        // ya tiene total, va en su propio renglón.
        var vacias = totales.Valores.TakeWhile(v => v is null).Count();
        tabla.Cell().ColumnSpan((uint)(vacias > 0 ? vacias : columnas.Count)).Element(Estilo).PaddingLeft(nivel * 10)
            .Text(etiqueta).FontSize(_medidas.Letra).Bold();

        for (var i = vacias; i < columnas.Count; i++)
        {
            var celda = tabla.Cell().Element(Estilo);
            if (columnas[i].EsNumerica || columnas[i].TipoDeTotal is TipoDato.Entero or TipoDato.Decimal)
            {
                celda = celda.AlignRight();
            }

            var texto = totales.Valores[i] is null ? "" : FormatoEsMx.Valor(totales.Valores[i], columnas[i].TipoDeTotal);
            celda.Text(texto).FontSize(_medidas.Letra).Bold();
        }
    }

    private sealed record Medidas(float Letra, float?[] Fijas, float[] Pesos);

    /// <summary>
    /// Reparte el ancho: las columnas de cifras y fechas miden lo que necesitan (un importe no se parte en dos
    /// renglones) y el texto se reparte lo que sobra. Si no cabe, la letra se achica hasta 6 puntos.
    /// </summary>
    private Medidas Medir()
    {
        var columnas = _estructura.Columnas;
        var largos = new int[columnas.Count];
        var palabras = columnas.Select(c => c.Titulo.Split(' ').Max(p => p.Length)).ToArray();

        void Anotar(IReadOnlyList<object?> valores, bool deTotales)
        {
            for (var i = 0; i < valores.Count; i++)
            {
                var tipo = deTotales ? columnas[i].TipoDeTotal : columnas[i].Tipo;
                largos[i] = Math.Max(largos[i], FormatoEsMx.Valor(valores[i], tipo).Length);
            }
        }

        foreach (var elemento in _elementos)
        {
            if (elemento is ElementoDeRenglon renglon)
            {
                Anotar(renglon.Valores, deTotales: false);
            }
            else if (elemento is ElementoDeSubtotal subtotal)
            {
                Anotar(subtotal.Totales.Valores, deTotales: true);
            }
        }

        Anotar(_total.Valores, deTotales: true);

        var fija = columnas.Select(c => c.EsNumerica || c.Tipo is TipoDato.Fecha or TipoDato.Mes).ToArray();
        var disponible = AnchoUtil;
        var letra = 8.5f;
        float[] necesarias;
        while (true)
        {
            // Una columna de cifras procura además que su título quepa en dos renglones a lo más.
            necesarias = [.. columnas.Select((c, i) => fija[i]
                ? Math.Max(Math.Max(largos[i], palabras[i]), Math.Min(c.Titulo.Length, 14)) * 0.6f * letra + 8
                : Math.Max(palabras[i], Math.Min(largos[i], 12)) * 0.57f * letra + 8)];
            if (necesarias.Sum() <= disponible || letra <= 6)
            {
                break;
            }

            letra -= 0.5f;
        }

        var cabe = necesarias.Sum() <= disponible;
        var hayTexto = fija.Any(f => !f);
        var anchosFijos = new float?[columnas.Count];
        var pesos = new float[columnas.Count];
        for (var i = 0; i < columnas.Count; i++)
        {
            if (fija[i] && hayTexto && cabe)
            {
                anchosFijos[i] = necesarias[i];
            }
            else
            {
                // Sin columnas de texto (o si no cabe), todo se reparte en proporción a lo que cada una necesita.
                pesos[i] = !hayTexto || !cabe ? necesarias[i] : Math.Clamp(largos[i], 8, 36);
            }
        }

        return new Medidas(letra, anchosFijos, pesos);
    }
}
