using Reporteador.Core.Catalogo;
using Reporteador.Core.Definicion;

namespace Reporteador.Core.Formato;

/// <summary>Los filtros en palabras, para que el reporte diga qué contiene: "Fecha entre 01/01/2026 y 30/06/2026".</summary>
public static class DescripcionDeFiltros
{
    private const int ValoresQueSeEscriben = 5;

    public static IReadOnlyList<string> Describir(IEnumerable<FiltroReporte> filtros) => [.. filtros.Select(Describir)];

    public static string Describir(FiltroReporte filtro)
    {
        var titulo = filtro.Campo.Titulo;
        var esFecha = filtro.Campo.EsFecha;
        var conArticulo = filtro.Campo.Tipo == TipoDato.Fecha;
        string Texto(object valor) => FormatoEsMx.Valor(valor, filtro.Campo.Tipo);
        var primero = filtro.Valores.Count > 0 ? Texto(filtro.Valores[0]) : "";

        return filtro.Operador switch
        {
            Operador.Igual => $"{titulo}: {primero}",
            Operador.Distinto => $"{titulo} distinto de {primero}",
            Operador.Contiene => $"{titulo} contiene «{primero}»",
            Operador.EmpiezaCon => $"{titulo} empieza con «{primero}»",
            Operador.EnLista => $"{titulo}: {Lista(filtro, Texto)}",
            Operador.NoEnLista => $"{titulo} excepto: {Lista(filtro, Texto)}",
            Operador.Mayor => esFecha
                ? $"{titulo} después {(conArticulo ? "del" : "de")} {primero}"
                : $"{titulo} mayor que {primero}",
            Operador.MayorOIgual => esFecha
                ? $"{titulo} desde {(conArticulo ? "el " : "")}{primero}"
                : $"{titulo} mayor o igual a {primero}",
            Operador.Menor => esFecha
                ? $"{titulo} antes {(conArticulo ? "del" : "de")} {primero}"
                : $"{titulo} menor que {primero}",
            Operador.MenorOIgual => esFecha
                ? $"{titulo} hasta {(conArticulo ? "el " : "")}{primero}"
                : $"{titulo} menor o igual a {primero}",
            Operador.Entre => $"{titulo} entre {primero} y {Texto(filtro.Valores[1])}",
            _ => titulo,
        };
    }

    private static string Lista(FiltroReporte filtro, Func<object, string> texto)
    {
        var visibles = string.Join(", ", filtro.Valores.Take(ValoresQueSeEscriben).Select(texto));
        var restantes = filtro.Valores.Count - ValoresQueSeEscriben;
        return restantes > 0 ? $"{visibles} y {restantes} más" : visibles;
    }
}
