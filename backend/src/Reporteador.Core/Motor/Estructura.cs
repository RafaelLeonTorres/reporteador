using Reporteador.Core.Catalogo;
using Reporteador.Core.Definicion;
using Reporteador.Core.Formato;

namespace Reporteador.Core.Motor;

/// <summary>Una columna de la salida: su título y el tipo de los valores de los renglones y de los totales.</summary>
public sealed record ColumnaDeSalida(
    string Titulo, TipoDato Tipo, TipoDato TipoDeTotal, Agregacion? Agregacion, float Ancho)
{
    /// <summary>Los números van alineados a la derecha.</summary>
    public bool EsNumerica => Tipo is TipoDato.Entero or TipoDato.Decimal or TipoDato.Moneda or TipoDato.Porcentaje;
}

/// <summary>Lo que no cambia en todo el reporte: sus columnas y los filtros en palabras.</summary>
public sealed record EstructuraDeReporte(
    Reporte Reporte, IReadOnlyList<ColumnaDeSalida> Columnas, IReadOnlyList<string> Filtros);

/// <summary>Un grupo abierto: de qué campo es y con qué valor.</summary>
public sealed record Grupo(int Nivel, string Campo, TipoDato Tipo, object? Valor)
{
    public const string SinDato = "(sin dato)";

    public string Texto => Valor is null ? SinDato : FormatoEsMx.Valor(Valor, Tipo);

    public string Encabezado => $"{Campo}: {Texto}";

    public string EtiquetaDeTotal => $"Total de {Texto}";
}

/// <summary>Los valores resumidos de un grupo o de todo el reporte (nulo donde la columna no se resume).</summary>
public sealed record Totales(IReadOnlyList<object?> Valores, long Renglones)
{
    public bool TieneValores => Valores.Any(v => v is not null);
}

public sealed record PuntoDeGrafica(string Etiqueta, decimal Valor, bool EsResto = false);

public sealed record DatosDeGrafica(
    TipoGrafica Tipo,
    string TituloDeCategoria,
    string TituloDeMedida,
    TipoDato TipoDeMedida,
    bool Aditiva,
    IReadOnlyList<PuntoDeGrafica> Puntos,
    string? Nota)
{
    public string Titulo => $"{TituloDeMedida} por {TituloDeCategoria.ToLowerInvariant()}";
}

/// <summary>
/// Una salida del reporte. El motor llama a estos métodos en orden, una sola vez por renglón, así que una salida puede
/// escribir conforme recibe (el Excel) o juntar y dibujar al final (el PDF).
/// </summary>
public interface IEscritorDeReporte
{
    void Comenzar(EstructuraDeReporte estructura);

    void AbrirGrupo(Grupo grupo);

    void Renglon(IReadOnlyList<object?> valores);

    void CerrarGrupo(Grupo grupo, Totales totales);

    void Terminar(Totales total, DatosDeGrafica? grafica);
}
