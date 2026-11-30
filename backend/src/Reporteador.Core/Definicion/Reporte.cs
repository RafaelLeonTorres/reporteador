using Reporteador.Core.Catalogo;

namespace Reporteador.Core.Definicion;

public sealed record ColumnaReporte(Campo Campo, Agregacion? Agregacion);

public sealed record GrupoReporte(Campo Campo, bool Descendente);

/// <summary>Un filtro ya revisado: sus valores en su tipo (texto, decimal o fecha), listos para ir como parámetros.</summary>
public sealed record FiltroReporte(Campo Campo, Operador Operador, IReadOnlyList<object> Valores);

public sealed record OrdenReporte(Campo Campo, Agregacion? Agregacion, bool Descendente);

public sealed record GraficaReporte(TipoGrafica Tipo, Campo Categoria, Campo Medida, Agregacion Agregacion, int Limite);

/// <summary>
/// Una definición revisada contra el catálogo: solo <see cref="ValidadorDeDefinicion"/> la construye, así que quien la
/// recibe ya puede confiar en ella.
/// </summary>
public sealed record Reporte
{
    public required Origen Origen { get; init; }

    public required string Titulo { get; init; }

    public string? Subtitulo { get; init; }

    public required ModoReporte Modo { get; init; }

    public required IReadOnlyList<ColumnaReporte> Columnas { get; init; }

    public required IReadOnlyList<GrupoReporte> Grupos { get; init; }

    public required IReadOnlyList<FiltroReporte> Filtros { get; init; }

    public required IReadOnlyList<OrdenReporte> Orden { get; init; }

    public GraficaReporte? Grafica { get; init; }

    public required PaginaDefinida Pagina { get; init; }

    /// <summary>
    /// Cuántos niveles de grupo tienen encabezado y subtotal. En resumen, el grupo más interno son los renglones.
    /// </summary>
    public int NivelesDeGrupo => Modo == ModoReporte.Resumen ? Math.Max(0, Grupos.Count - 1) : Grupos.Count;
}
