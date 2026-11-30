using Reporteador.Core.Catalogo;

namespace Reporteador.Core.Definicion;

public enum ModoReporte
{
    /// <summary>Un renglón por registro, con subtotales por grupo.</summary>
    Detalle,

    /// <summary>Un renglón por cada combinación de los grupos, con sus medidas.</summary>
    Resumen,
}

public enum TipoGrafica
{
    Barras,
    Lineas,
    Dona,
}

public enum TamanoHoja
{
    Carta,
    A4,
    Oficio,
}

public enum Orientacion
{
    Vertical,
    Horizontal,
}

/// <summary>Una columna del reporte. En resumen es una medida; en detalle, la agregación es la de sus subtotales.</summary>
public sealed record ColumnaDefinida(string? Campo, Agregacion? Agregacion = null);

public sealed record GrupoDefinido(string? Campo, bool Descendente = false);

public sealed record FiltroDefinido(string? Campo, Operador? Operador, IReadOnlyList<string?>? Valores);

/// <summary>
/// Un criterio de orden. En resumen, <c>campo</c> con su <c>agregacion</c> ordena por una medida del reporte; sin
/// agregación, por un grupo.
/// </summary>
public sealed record OrdenDefinido(string? Campo, Agregacion? Agregacion = null, bool Descendente = false);

public sealed record GraficaDefinida(
    TipoGrafica Tipo, string? Categoria, string? Medida, Agregacion? Agregacion = null, int? Limite = null);

public sealed record PaginaDefinida(TamanoHoja Tamano = TamanoHoja.Carta, Orientacion Orientacion = Orientacion.Vertical);

/// <summary>Lo que una persona pide: la forma del reporte, tal como llega en el JSON y antes de revisarla.</summary>
public sealed record DefinicionReporte
{
    public string? Titulo { get; init; }

    public string? Subtitulo { get; init; }

    public string? Origen { get; init; }

    public ModoReporte Modo { get; init; } = ModoReporte.Detalle;

    public IReadOnlyList<ColumnaDefinida?>? Columnas { get; init; }

    public IReadOnlyList<GrupoDefinido?>? Grupos { get; init; }

    public IReadOnlyList<FiltroDefinido?>? Filtros { get; init; }

    public IReadOnlyList<OrdenDefinido?>? Orden { get; init; }

    public GraficaDefinida? Grafica { get; init; }

    public PaginaDefinida? Pagina { get; init; }
}
