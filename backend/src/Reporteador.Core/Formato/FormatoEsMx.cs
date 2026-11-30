using System.Globalization;
using System.Text;
using Reporteador.Core.Catalogo;

namespace Reporteador.Core.Formato;

/// <summary>
/// Cómo se escriben los valores en México: <c>$1,234.50</c>, <c>12.3 %</c>, <c>30/11/2026</c> y <c>nov 2026</c>. Se
/// define aquí, sin depender de la cultura del sistema, para que salga igual en Windows, en Linux y en el contenedor.
/// </summary>
public static class FormatoEsMx
{
    private static readonly CultureInfo Invariante = CultureInfo.InvariantCulture;

    private static readonly string[] Meses =
        ["ene", "feb", "mar", "abr", "may", "jun", "jul", "ago", "sep", "oct", "nov", "dic"];

    public const string Vacio = "—";

    public static string Valor(object? valor, TipoDato tipo) => valor switch
    {
        null => Vacio,
        DateOnly fecha => tipo == TipoDato.Mes ? Mes(fecha) : Fecha(fecha),
        decimal numero => Numero(numero, tipo),
        string texto => texto,
        _ => Convert.ToString(valor, Invariante) ?? Vacio,
    };

    public static string Numero(decimal numero, TipoDato tipo) => tipo switch
    {
        TipoDato.Moneda => (numero < 0 ? "-$" : "$") + Math.Abs(numero).ToString("N2", Invariante),
        TipoDato.Porcentaje => (numero * 100m).ToString("N1", Invariante) + " %",
        TipoDato.Entero => numero.ToString("N0", Invariante),
        _ => numero.ToString("N2", Invariante),
    };

    /// <summary>Para los ejes de una gráfica: <c>$1.2 M</c>, <c>$350 k</c>, <c>25 %</c>.</summary>
    public static string Compacto(decimal numero, TipoDato tipo)
    {
        if (tipo == TipoDato.Porcentaje)
        {
            return (numero * 100m).ToString("0.#", Invariante) + " %";
        }

        var signo = numero < 0 ? "-" : "";
        var absoluto = Math.Abs(numero);
        var simbolo = tipo == TipoDato.Moneda ? "$" : "";
        return absoluto switch
        {
            >= 1_000_000m => $"{signo}{simbolo}{(absoluto / 1_000_000m).ToString("0.#", Invariante)} M",
            >= 10_000m => $"{signo}{simbolo}{(absoluto / 1_000m).ToString("0.#", Invariante)} k",
            _ => $"{signo}{simbolo}{absoluto.ToString("#,##0.##", Invariante)}",
        };
    }

    public static string Fecha(DateOnly fecha) => fecha.ToString("dd'/'MM'/'yyyy", Invariante);

    public static string Mes(DateOnly fecha) => $"{Meses[fecha.Month - 1]} {fecha.Year.ToString(Invariante)}";

    public static string FechaYHora(DateTimeOffset momento) => momento.ToString("dd'/'MM'/'yyyy HH':'mm", Invariante);

    /// <summary>Un nombre de archivo con el título: sin acentos ni símbolos, y la fecha.</summary>
    public static string NombreDeArchivo(string titulo, DateOnly fecha, string extension)
    {
        var normalizado = titulo.Normalize(NormalizationForm.FormD);
        var nombre = new StringBuilder(normalizado.Length);
        foreach (var caracter in normalizado)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caracter) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            var minuscula = char.ToLowerInvariant(caracter);
            if (minuscula is >= 'a' and <= 'z' or >= '0' and <= '9')
            {
                nombre.Append(minuscula);
            }
            else if (nombre.Length > 0 && nombre[^1] != '-')
            {
                nombre.Append('-');
            }
        }

        var recortado = nombre.Length > 60 ? nombre.ToString(0, 60) : nombre.ToString();
        recortado = recortado.Trim('-');
        if (recortado.Length == 0)
        {
            recortado = "reporte";
        }

        return $"{recortado}_{fecha.ToString("yyyy-MM-dd", Invariante)}.{extension}";
    }
}
