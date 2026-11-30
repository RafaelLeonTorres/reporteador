using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Spreadsheet;

namespace Reporteador.Excel;

/// <summary>Las celdas de una hoja: referencias como <c>C7</c> y valores con su tipo.</summary>
internal static class Celdas
{
    private static readonly DateOnly InicioDeExcel = new(1899, 12, 30);

    /// <summary>La letra de una columna: 0 es A y 26 es AA.</summary>
    public static string Columna(int indice)
    {
        var letras = "";
        for (var n = indice + 1; n > 0; n = (n - 1) / 26)
        {
            letras = (char)('A' + (n - 1) % 26) + letras;
        }

        return letras;
    }

    public static string Referencia(int columna, uint fila) => $"{Columna(columna)}{fila}";

    public static Cell Texto(int columna, uint fila, string texto, uint estilo) => new()
    {
        CellReference = Referencia(columna, fila),
        StyleIndex = estilo,
        DataType = CellValues.InlineString,
        // El texto va como cadena en la celda, nunca como fórmula: "=1+1" se ve tal cual y no se calcula.
        InlineString = new InlineString(new Text(texto) { Space = SpaceProcessingModeValues.Preserve }),
    };

    public static Cell Numero(int columna, uint fila, decimal numero, uint estilo) => new()
    {
        CellReference = Referencia(columna, fila),
        StyleIndex = estilo,
        CellValue = new CellValue(numero),
    };

    public static Cell Vacia(int columna, uint fila, uint estilo) =>
        new() { CellReference = Referencia(columna, fila), StyleIndex = estilo };

    /// <summary>La celda de un valor del reporte: las fechas como número de serie de Excel.</summary>
    public static Cell Valor(int columna, uint fila, object? valor, uint estilo) => valor switch
    {
        null => Vacia(columna, fila, estilo),
        decimal numero => Numero(columna, fila, numero, estilo),
        DateOnly fecha => Numero(columna, fila, Serie(fecha), estilo),
        _ => Texto(columna, fila, valor.ToString() ?? "", estilo),
    };

    public static Cell Formula(int columna, uint fila, string formula, object? valorCalculado, uint estilo)
    {
        var celda = new Cell
        {
            CellReference = Referencia(columna, fila),
            StyleIndex = estilo,
            CellFormula = new CellFormula(formula),
        };

        // El valor ya calculado va junto a la fórmula, para los visores que no recalculan.
        celda.CellValue = valorCalculado switch
        {
            decimal numero => new CellValue(numero),
            DateOnly fecha => new CellValue((decimal)Serie(fecha)),
            _ => null,
        };
        return celda;
    }

    public static int Serie(DateOnly fecha) => fecha.DayNumber - InicioDeExcel.DayNumber;
}
