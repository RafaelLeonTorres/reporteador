namespace Reporteador.Core.Motor;

/// <summary>Los colores de las gráficas, los mismos en el PDF y en el Excel (sin el <c>#</c>).</summary>
public static class Paleta
{
    public const string Principal = "512BD4";

    /// <summary>Para "Otros": gris, para que no parezca una categoría más.</summary>
    public const string Resto = "9C97AD";

    public static readonly IReadOnlyList<string> Colores =
        ["512BD4", "0E6B84", "0F7B5F", "A85400", "C2417C", "A794FF", "3D1FAE", "2F9EB8", "7BC8A4", "E0A458"];

    public static string De(PuntoDeGrafica punto, int indice) => punto.EsResto ? Resto : Colores[indice % Colores.Count];
}
