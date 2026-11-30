namespace Reporteador.Core.Catalogo;

/// <summary>Cómo se interpreta y se presenta el valor de un campo.</summary>
public enum TipoDato
{
    Texto,
    Entero,
    Decimal,
    Moneda,
    /// <summary>Una fracción: 0.15 se muestra como 15 %.</summary>
    Porcentaje,
    Fecha,
    /// <summary>El primer día de un mes; se muestra como "mar 2026".</summary>
    Mes,
}

/// <summary>Cómo se resumen los valores de un grupo.</summary>
public enum Agregacion
{
    Suma,
    Promedio,
    Minimo,
    Maximo,
    Conteo,
    /// <summary>
    /// Para porcentajes y promedios calculados (margen, descuento, ticket): la suma del numerador entre la suma del
    /// denominador. Promediar los porcentajes de los renglones daría otro resultado, y equivocado.
    /// </summary>
    Ponderado,
}

public enum Operador
{
    Igual,
    Distinto,
    Contiene,
    EmpiezaCon,
    EnLista,
    NoEnLista,
    Mayor,
    MayorOIgual,
    Menor,
    MenorOIgual,
    Entre,
}

/// <summary>Cómo ayuda la app a escribir el valor de un filtro.</summary>
public enum OrigenDeValores
{
    /// <summary>Se escribe a mano.</summary>
    Libre,
    /// <summary>Una lista corta y completa de opciones (estatus, región, categoría).</summary>
    Lista,
    /// <summary>Muchos valores distintos: se sugieren mientras se escribe (cliente, producto).</summary>
    Sugerencias,
}

/// <summary>Las columnas de la vista que forman un porcentaje o promedio ponderado.</summary>
public sealed record Razon(string Numerador, string Denominador);
