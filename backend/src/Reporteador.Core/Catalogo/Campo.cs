namespace Reporteador.Core.Catalogo;

/// <summary>
/// Una columna que un reporte puede usar. Su nombre en la base de datos sale solo de aquí, nunca de lo que escriba una
/// persona: por eso el SQL que arma la app no se puede inyectar.
/// </summary>
public sealed record Campo
{
    /// <summary>Con la que se pide en una definición; también es el nombre de la columna de la vista.</summary>
    public required string Clave { get; init; }

    public required string Titulo { get; init; }

    public required TipoDato Tipo { get; init; }

    /// <summary>Si se puede agrupar por este campo (una dimensión).</summary>
    public bool Agrupable { get; init; }

    /// <summary>Cómo se puede resumir. Vacío: no se puede resumir (una dimensión como el año).</summary>
    public IReadOnlyList<Agregacion> Agregaciones { get; init; } = [];

    /// <summary>La que se propone al agregarlo como columna.</summary>
    public Agregacion? AgregacionSugerida { get; init; }

    /// <summary>Solo para los porcentajes y promedios ponderados.</summary>
    public Razon? Razon { get; init; }

    public OrigenDeValores Valores { get; init; } = OrigenDeValores.Libre;

    /// <summary>Ancho aproximado en caracteres, para repartir el espacio de una tabla.</summary>
    public float Ancho { get; init; } = 12;

    public bool EsNumerico => Tipo is TipoDato.Entero or TipoDato.Decimal or TipoDato.Moneda or TipoDato.Porcentaje;

    public bool EsFecha => Tipo is TipoDato.Fecha or TipoDato.Mes;

    /// <summary>Los operadores de filtro que tienen sentido para este campo.</summary>
    public IReadOnlyList<Operador> Operadores => Tipo switch
    {
        TipoDato.Texto when Valores == OrigenDeValores.Lista =>
            [Operador.Igual, Operador.Distinto, Operador.EnLista, Operador.NoEnLista],
        TipoDato.Texto =>
            [Operador.Contiene, Operador.EmpiezaCon, Operador.Igual, Operador.Distinto, Operador.EnLista, Operador.NoEnLista],
        _ =>
        [
            Operador.Entre, Operador.Igual, Operador.Distinto, Operador.Mayor, Operador.MayorOIgual,
            Operador.Menor, Operador.MenorOIgual,
        ],
    };

    /// <summary>El tipo del resultado de resumir este campo (un conteo siempre es un entero).</summary>
    public TipoDato TipoDeResultado(Agregacion agregacion) => agregacion switch
    {
        Agregacion.Conteo => TipoDato.Entero,
        Agregacion.Promedio when Tipo == TipoDato.Entero => TipoDato.Decimal,
        _ => Tipo,
    };
}

/// <summary>Un origen de datos de un reporte: una vista de la base de datos y los campos que ofrece.</summary>
public sealed record Origen
{
    public required string Clave { get; init; }

    public required string Titulo { get; init; }

    public required string Descripcion { get; init; }

    /// <summary>La vista de PostgreSQL. Todas tienen una columna <c>id</c> para desempatar el orden.</summary>
    public required string Vista { get; init; }

    public required IReadOnlyList<Campo> Campos { get; init; }

    public Campo? Buscar(string? clave) => Campos.FirstOrDefault(c => c.Clave == clave);
}
