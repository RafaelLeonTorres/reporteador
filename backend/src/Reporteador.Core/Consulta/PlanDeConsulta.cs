using Reporteador.Core.Catalogo;

namespace Reporteador.Core.Consulta;

/// <summary>Un valor del usuario: viaja aparte del SQL, como parámetro.</summary>
public sealed record ParametroSql(string Nombre, object Valor);

/// <summary>
/// De qué columnas del resultado sale una medida. En detalle es el valor del registro; en resumen, sus parciales
/// (suma, cuenta, mínimo y máximo) ya calculados por la base para cada grupo. Un cociente guarda numerador y denominador.
/// </summary>
public sealed record PlanDeMedida
{
    public required Campo Campo { get; init; }

    public Agregacion? Agregacion { get; init; }

    public int? Valor { get; init; }

    public int? Suma { get; init; }

    public int? Cuenta { get; init; }

    public int? Minimo { get; init; }

    public int? Maximo { get; init; }

    public int? Numerador { get; init; }

    public int? Denominador { get; init; }
}

/// <summary>El SQL de un reporte y cómo leer lo que devuelve. Las posiciones son las columnas del <c>SELECT</c>.</summary>
public sealed record PlanDeConsulta
{
    public required string Sql { get; init; }

    /// <summary>Cuántos renglones saldrán, antes de traerlos (para los topes del PDF y del Excel).</summary>
    public required string SqlDeConteo { get; init; }

    public required IReadOnlyList<ParametroSql> Parametros { get; init; }

    /// <summary>La columna con la clave de cada grupo, del más externo al más interno.</summary>
    public required IReadOnlyList<int> Grupos { get; init; }

    /// <summary>Las medidas visibles del reporte, en orden. En resumen, no incluye la columna del grupo más interno.</summary>
    public required IReadOnlyList<PlanDeMedida> Columnas { get; init; }

    public int? CategoriaDeGrafica { get; init; }

    public PlanDeMedida? MedidaDeGrafica { get; init; }
}
