using System.Globalization;
using System.Text;
using Reporteador.Core.Catalogo;
using Reporteador.Core.Definicion;

namespace Reporteador.Core.Consulta;

/// <summary>
/// Arma el SQL de un <see cref="Reporte"/> para PostgreSQL. Los nombres de columnas y vistas salen solo del catálogo y
/// los valores de los filtros viajan como parámetros: ningún texto del usuario forma parte del SQL.
/// </summary>
public sealed class ConstructorDeConsulta
{
    private readonly Reporte _reporte;
    private readonly List<string> _seleccion = [];
    private readonly Dictionary<string, int> _posiciones = [];
    private readonly List<ParametroSql> _parametros = [];

    private ConstructorDeConsulta(Reporte reporte) => _reporte = reporte;

    public static PlanDeConsulta Construir(Reporte reporte) => new ConstructorDeConsulta(reporte).Armar();

    private PlanDeConsulta Armar()
    {
        var resumen = _reporte.Modo == ModoReporte.Resumen;
        var grupos = _reporte.Grupos.Select(g => Seleccionar(Columna(g.Campo.Clave))).ToList();

        // En resumen, la columna del grupo más interno la pone el procesador a partir de su clave.
        var columnas = _reporte.Columnas
            .Select(c => resumen ? Agregada(c.Campo, c.Agregacion!.Value) : Cruda(c.Campo, c.Agregacion))
            .ToList();

        int? categoria = null;
        PlanDeMedida? medida = null;
        if (_reporte.Grafica is { } grafica)
        {
            categoria = Seleccionar(Columna(grafica.Categoria.Clave));
            medida = resumen ? Agregada(grafica.Medida, grafica.Agregacion) : Cruda(grafica.Medida, grafica.Agregacion);
        }

        var filtros = Where();
        var agrupacion = resumen
            ? " GROUP BY " + string.Join(", ", _reporte.Grupos.Select(g => Columna(g.Campo.Clave)))
            : "";
        var desde = $" FROM {Columna(_reporte.Origen.Vista)}{filtros}";

        var sql = new StringBuilder("SELECT ")
            .AppendJoin(", ", _seleccion)
            .Append(desde)
            .Append(agrupacion)
            .Append(" ORDER BY ")
            .AppendJoin(", ", Orden())
            .ToString();

        var conteo = resumen
            ? $"SELECT count(*) FROM (SELECT 1{desde}{agrupacion}) AS grupos"
            : $"SELECT count(*){desde}";

        return new PlanDeConsulta
        {
            Sql = sql,
            SqlDeConteo = conteo,
            Parametros = _parametros,
            Grupos = grupos,
            Columnas = columnas,
            CategoriaDeGrafica = categoria,
            MedidaDeGrafica = medida,
        };
    }

    private static string Columna(string nombre) => $"\"{nombre}\"";

    /// <summary>Agrega la expresión al SELECT (una sola vez) y devuelve su posición.</summary>
    private int Seleccionar(string expresion)
    {
        if (!_posiciones.TryGetValue(expresion, out var posicion))
        {
            posicion = _seleccion.Count;
            _seleccion.Add(expresion);
            _posiciones[expresion] = posicion;
        }

        return posicion;
    }

    /// <summary>Una columna del modo detalle: el valor de cada registro (y numerador y denominador si es un cociente).</summary>
    private PlanDeMedida Cruda(Campo campo, Agregacion? agregacion) => new()
    {
        Campo = campo,
        Agregacion = agregacion,
        Valor = Seleccionar(Columna(campo.Clave)),
        Numerador = campo.Razon is { } r1 ? Seleccionar(Columna(r1.Numerador)) : null,
        Denominador = campo.Razon is { } r2 ? Seleccionar(Columna(r2.Denominador)) : null,
    };

    /// <summary>Una medida del modo resumen: la base calcula los parciales de cada grupo.</summary>
    private PlanDeMedida Agregada(Campo campo, Agregacion agregacion)
    {
        if (campo.Razon is { } razon)
        {
            return new PlanDeMedida
            {
                Campo = campo,
                Agregacion = agregacion,
                Numerador = Seleccionar($"sum({Columna(razon.Numerador)})"),
                Denominador = Seleccionar($"sum({Columna(razon.Denominador)})"),
            };
        }

        var columna = Columna(campo.Clave);
        return new PlanDeMedida
        {
            Campo = campo,
            Agregacion = agregacion,
            Suma = agregacion is Agregacion.Suma or Agregacion.Promedio ? Seleccionar($"sum({columna})") : null,
            Cuenta = Seleccionar($"count({columna})"),
            Minimo = agregacion == Agregacion.Minimo ? Seleccionar($"min({columna})") : null,
            Maximo = agregacion == Agregacion.Maximo ? Seleccionar($"max({columna})") : null,
        };
    }

    private string Where()
    {
        var condiciones = new List<string>();
        foreach (var filtro in _reporte.Filtros)
        {
            var columna = Columna(filtro.Campo.Clave);
            var condicion = filtro.Operador switch
            {
                Operador.Igual => $"{columna} = {Parametro(filtro.Valores[0])}",
                Operador.Distinto => $"{columna} IS DISTINCT FROM {Parametro(filtro.Valores[0])}",
                Operador.Contiene => $"{columna} ILIKE {Parametro("%" + Escapar(filtro.Valores[0]) + "%")} ESCAPE '\\'",
                Operador.EmpiezaCon => $"{columna} ILIKE {Parametro(Escapar(filtro.Valores[0]) + "%")} ESCAPE '\\'",
                // Solo los campos de texto admiten listas (Campo.Operadores): van como text[].
                Operador.EnLista => $"{columna} = ANY({Parametro(Lista(filtro))})",
                Operador.NoEnLista => $"({columna} IS NULL OR NOT ({columna} = ANY({Parametro(Lista(filtro))})))",
                Operador.Mayor => $"{columna} > {Parametro(filtro.Valores[0])}",
                Operador.MayorOIgual => $"{columna} >= {Parametro(filtro.Valores[0])}",
                Operador.Menor => $"{columna} < {Parametro(filtro.Valores[0])}",
                Operador.MenorOIgual => $"{columna} <= {Parametro(filtro.Valores[0])}",
                Operador.Entre => $"{columna} >= {Parametro(filtro.Valores[0])} AND {columna} <= {Parametro(filtro.Valores[1])}",
                _ => throw new InvalidOperationException($"Operador desconocido: {filtro.Operador}"),
            };
            condiciones.Add(condicion);
        }

        return condiciones.Count == 0 ? "" : " WHERE " + string.Join(" AND ", condiciones);
    }

    private string Parametro(object valor)
    {
        var nombre = "p" + _parametros.Count.ToString(CultureInfo.InvariantCulture);
        _parametros.Add(new ParametroSql(nombre, valor));
        return "@" + nombre;
    }

    /// <summary>El comodín de ILIKE y la barra se buscan como texto: "50%" encuentra "50%", no cualquier cosa.</summary>
    private static string Escapar(object valor) =>
        ((string)valor).Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    private static string[] Lista(FiltroReporte filtro) => [.. filtro.Valores.Cast<string>()];

    private List<string> Orden()
    {
        var criterios = new List<string>();
        var usadas = new HashSet<string>();

        void Agregar(string expresion, bool descendente)
        {
            if (usadas.Add(expresion))
            {
                criterios.Add($"{expresion} {(descendente ? "DESC" : "ASC")} NULLS LAST");
            }
        }

        var resumen = _reporte.Modo == ModoReporte.Resumen;

        // Los grupos que llevan encabezado van primero, para que sus renglones queden juntos.
        foreach (var grupo in _reporte.Grupos.Take(_reporte.NivelesDeGrupo))
        {
            Agregar(Columna(grupo.Campo.Clave), grupo.Descendente);
        }

        foreach (var orden in _reporte.Orden)
        {
            Agregar(Expresion(orden), orden.Descendente);
        }

        if (resumen)
        {
            foreach (var grupo in _reporte.Grupos)
            {
                Agregar(Columna(grupo.Campo.Clave), grupo.Descendente);
            }
        }
        else
        {
            // Un desempate estable: dos consultas iguales devuelven los renglones en el mismo orden.
            Agregar(Columna("id"), false);
        }

        return criterios;
    }

    private string Expresion(OrdenReporte orden)
    {
        var columna = Columna(orden.Campo.Clave);
        if (orden.Agregacion is not { } agregacion)
        {
            return columna;
        }

        return agregacion switch
        {
            Agregacion.Suma => $"sum({columna})",
            Agregacion.Promedio => $"avg({columna})",
            Agregacion.Minimo => $"min({columna})",
            Agregacion.Maximo => $"max({columna})",
            Agregacion.Conteo => $"count({columna})",
            Agregacion.Ponderado when orden.Campo.Razon is { } razon =>
                $"sum({Columna(razon.Numerador)}) / nullif(sum({Columna(razon.Denominador)}), 0)",
            _ => columna,
        };
    }
}
