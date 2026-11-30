using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Spreadsheet;
using Reporteador.Core.Catalogo;

namespace Reporteador.Excel;

/// <summary>El tipo de renglón de la hoja, que decide la letra y el fondo.</summary>
internal enum ClaseDeRenglon
{
    Normal,
    Grupo,
    Subtotal,
    TotalGeneral,
}

/// <summary>
/// La hoja de estilos: un formato por cada combinación de renglón y tipo de dato, más los del título y el encabezado.
/// Los colores son los de la app (tinta, morado y su tinte).
/// </summary>
internal static class Estilos
{
    private const string Tinta = "FF1B1733";
    private const string Morado = "FF512BD4";
    private const string Gris = "FF5E5878";
    private const string Tinte = "FFEDE7FF";
    private const string Fondo = "FFF4F2FA";
    private const string Linea = "FF9C97AD";

    // Los formatos propios empiezan en 164; el 3 (#,##0) y el 4 (#,##0.00) vienen incluidos en Excel.
    private const uint FormatoMoneda = 164;
    private const uint FormatoPorcentaje = 165;
    private const uint FormatoFecha = 166;
    private const uint FormatoMes = 167;

    private static readonly TipoDato[] Tipos = Enum.GetValues<TipoDato>();
    private static readonly ClaseDeRenglon[] Clases = Enum.GetValues<ClaseDeRenglon>();

    // El orden de CellFormats: 0 el normal de Excel; luego, por clase y tipo; y al final los sueltos.
    private static readonly uint Sueltos = 1 + (uint)(Tipos.Length * Clases.Length);

    public static uint Titulo => Sueltos;

    public static uint Nota => Sueltos + 1;

    public static uint EncabezadoIzquierda => Sueltos + 2;

    public static uint EncabezadoDerecha => Sueltos + 3;

    public static uint Rotulo => Sueltos + 4;

    public static uint De(ClaseDeRenglon clase, TipoDato tipo) => 1 + (uint)((int)clase * Tipos.Length + (int)tipo);

    public static uint FormatoNumerico(TipoDato tipo) => tipo switch
    {
        TipoDato.Entero => 3,
        TipoDato.Decimal => 4,
        TipoDato.Moneda => FormatoMoneda,
        TipoDato.Porcentaje => FormatoPorcentaje,
        TipoDato.Fecha => FormatoFecha,
        TipoDato.Mes => FormatoMes,
        _ => 0,
    };

    /// <summary>El código del formato, para las etiquetas de la gráfica.</summary>
    public static string Codigo(TipoDato tipo) => tipo switch
    {
        TipoDato.Entero => "#,##0",
        TipoDato.Decimal => "#,##0.00",
        TipoDato.Moneda => "\"$\"#,##0",
        TipoDato.Porcentaje => "0%",
        _ => "General",
    };

    /// <summary>
    /// El del eje de valores: en millones o miles cuando las cifras son grandes, para que las marcas no se encimen. En un
    /// formato de Excel, cada coma al final divide entre mil.
    /// </summary>
    public static string CodigoDeEje(TipoDato tipo, decimal maximo)
    {
        var simbolo = tipo == TipoDato.Moneda ? "\"$\"" : "";
        return tipo == TipoDato.Porcentaje ? "0%"
            : maximo >= 5_000_000m ? $"{simbolo}#,##0,,\" M\""
            : maximo >= 1_000_000m ? $"{simbolo}#,##0.0,,\" M\""
            : maximo >= 10_000m ? $"{simbolo}#,##0,\" k\""
            : Codigo(tipo);
    }

    public static Stylesheet Crear()
    {
        var formatos = new NumberingFormats(
            new NumberingFormat { NumberFormatId = FormatoMoneda, FormatCode = "\"$\"#,##0.00;-\"$\"#,##0.00" },
            new NumberingFormat { NumberFormatId = FormatoPorcentaje, FormatCode = "0.0%" },
            new NumberingFormat { NumberFormatId = FormatoFecha, FormatCode = "dd/mm/yyyy" },
            new NumberingFormat { NumberFormatId = FormatoMes, FormatCode = "mmm yyyy" })
        { Count = 4 };

        var fuentes = new Fonts(
            Letra(11, Tinta),                       // 0 normal
            Letra(11, Tinta, negrita: true),        // 1 negrita
            Letra(11, "FFFFFFFF", negrita: true),   // 2 encabezado
            Letra(16, Morado, negrita: true),       // 3 título
            Letra(9, Gris, cursiva: true),          // 4 nota
            Letra(11, Morado, negrita: true))       // 5 grupo
        { Count = 6 };

        var rellenos = new Fills(
            new Fill(new PatternFill { PatternType = PatternValues.None }),
            new Fill(new PatternFill { PatternType = PatternValues.Gray125 }),
            Relleno(Morado),
            Relleno(Tinte),
            Relleno(Fondo))
        { Count = 5 };

        var bordes = new Borders(
            new Border(new LeftBorder(), new RightBorder(), new TopBorder(), new BottomBorder(), new DiagonalBorder()),
            new Border(
                new LeftBorder(), new RightBorder(),
                new TopBorder(new Color { Rgb = Linea }) { Style = BorderStyleValues.Thin },
                new BottomBorder(), new DiagonalBorder()),
            new Border(
                new LeftBorder(), new RightBorder(),
                new TopBorder(new Color { Rgb = Tinta }) { Style = BorderStyleValues.Medium },
                new BottomBorder(new Color { Rgb = Tinta }) { Style = BorderStyleValues.Double },
                new DiagonalBorder()))
        { Count = 3 };

        var formatosDeCelda = new CellFormats();
        formatosDeCelda.Append(new CellFormat { NumberFormatId = 0, FontId = 0, FillId = 0, BorderId = 0 });
        foreach (var clase in Clases)
        {
            var (fuente, relleno, borde) = clase switch
            {
                ClaseDeRenglon.Grupo => (5u, 3u, 0u),
                ClaseDeRenglon.Subtotal => (1u, 0u, 1u),
                ClaseDeRenglon.TotalGeneral => (1u, 4u, 2u),
                _ => (0u, 0u, 0u),
            };

            foreach (var tipo in Tipos)
            {
                formatosDeCelda.Append(Formato(FormatoNumerico(tipo), fuente, relleno, borde));
            }
        }

        formatosDeCelda.Append(Formato(0, 3, 0, 0));
        formatosDeCelda.Append(Formato(0, 4, 0, 0));
        formatosDeCelda.Append(Alineado(2, 2, HorizontalAlignmentValues.Left));
        // La sangría deja libre la orilla derecha, donde Excel pone el botón del filtro: si no, tapa el título.
        formatosDeCelda.Append(Alineado(2, 2, HorizontalAlignmentValues.Right, sangria: 2));
        formatosDeCelda.Append(Formato(0, 1, 0, 0));
        formatosDeCelda.Count = (uint)formatosDeCelda.ChildElements.Count;

        return new Stylesheet(
            formatos,
            fuentes,
            rellenos,
            bordes,
            new CellStyleFormats(new CellFormat { NumberFormatId = 0, FontId = 0, FillId = 0, BorderId = 0 }) { Count = 1 },
            formatosDeCelda,
            new CellStyles(new CellStyle { Name = "Normal", FormatId = 0, BuiltinId = 0 }) { Count = 1 });
    }

    private static Font Letra(double tamano, string color, bool negrita = false, bool cursiva = false)
    {
        var fuente = new Font();
        if (negrita)
        {
            fuente.Append(new Bold());
        }

        if (cursiva)
        {
            fuente.Append(new Italic());
        }

        fuente.Append(new FontSize { Val = tamano });
        fuente.Append(new Color { Rgb = HexBinaryValue.FromString(color) });
        fuente.Append(new FontName { Val = "Calibri" });
        fuente.Append(new FontFamilyNumbering { Val = 2 });
        return fuente;
    }

    private static Fill Relleno(string color) => new(new PatternFill(
        new ForegroundColor { Rgb = color },
        new BackgroundColor { Indexed = 64 })
    { PatternType = PatternValues.Solid });

    private static CellFormat Formato(uint numero, uint fuente, uint relleno, uint borde) => new()
    {
        NumberFormatId = numero,
        FontId = fuente,
        FillId = relleno,
        BorderId = borde,
        FormatId = 0,
        ApplyNumberFormat = numero != 0,
        ApplyFont = fuente != 0,
        ApplyFill = relleno != 0,
        ApplyBorder = borde != 0,
    };

    private static CellFormat Alineado(
        uint fuente, uint relleno, HorizontalAlignmentValues horizontal, uint sangria = 0)
    {
        var formato = Formato(0, fuente, relleno, 0);
        formato.ApplyAlignment = true;
        formato.Alignment = new Alignment { Horizontal = horizontal, Vertical = VerticalAlignmentValues.Center };
        if (sangria > 0)
        {
            formato.Alignment.Indent = sangria;
        }

        return formato;
    }
}
