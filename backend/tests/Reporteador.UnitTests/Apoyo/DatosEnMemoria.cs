using System.Text.RegularExpressions;
using Reporteador.Core.Consulta;
using Reporteador.Core.Definicion;
using Reporteador.Core.Motor;

namespace Reporteador.UnitTests.Apoyo;

/// <summary>Un registro de prueba: columna de la vista y valor (decimal, string, DateOnly o nulo).</summary>
public sealed class Registro : Dictionary<string, object?>
{
    public Registro(params (string Columna, object? Valor)[] valores)
    {
        foreach (var (columna, valor) in valores)
        {
            this[columna] = valor is int entero ? (decimal)entero : valor is double doble ? (decimal)doble : valor;
        }
    }
}

/// <summary>
/// Hace de base de datos en las pruebas del motor: ordena, agrupa y agrega los registros como lo haría PostgreSQL con el
/// SELECT del plan (sin los filtros, que se prueban con el SQL y contra la base real en las pruebas de integración).
/// </summary>
public static partial class DatosEnMemoria
{
    public static Reporte Reporte(DefinicionReporte definicion)
    {
        var resultado = ValidadorDeDefinicion.Validar(definicion);
        Assert.True(resultado.EsValido, string.Join("; ", resultado.Errores.Select(e => $"{e.Key}: {e.Value[0]}")));
        return resultado.Reporte!;
    }

    public static ProcesadorDeReporte Ejecutar(
        Reporte reporte, IEnumerable<Registro> registros, params IEscritorDeReporte[] salidas)
    {
        var plan = ConstructorDeConsulta.Construir(reporte);
        var procesador = new ProcesadorDeReporte(reporte, plan, salidas);
        foreach (var fila in Filas(reporte, plan, registros))
        {
            procesador.Agregar(fila);
        }

        procesador.Terminar();
        return procesador;
    }

    public static IEnumerable<object?[]> Filas(Reporte reporte, PlanDeConsulta plan, IEnumerable<Registro> registros)
    {
        var expresiones = SelectDe(plan.Sql);
        var datos = registros.ToList();

        if (reporte.Modo == ModoReporte.Resumen)
        {
            var claves = reporte.Grupos.Select(g => g.Campo.Clave).ToList();
            var grupos = datos
                .GroupBy(r => string.Join('\u001f', claves.Select(c => Convert.ToString(r.GetValueOrDefault(c)))))
                .Select(g => g.ToList())
                .ToList();
            var filas = grupos.Select(g => expresiones.Select(e => Evaluar(e, g)).ToArray()).ToList();
            return Ordenar(reporte, filas, plan, grupos);
        }

        var ordenados = datos.AsEnumerable();
        IOrderedEnumerable<Registro>? orden = null;
        foreach (var grupo in reporte.Grupos)
        {
            orden = Encadenar(ordenados, orden, r => r.GetValueOrDefault(grupo.Campo.Clave), grupo.Descendente);
        }

        foreach (var criterio in reporte.Orden)
        {
            orden = Encadenar(ordenados, orden, r => r.GetValueOrDefault(criterio.Campo.Clave), criterio.Descendente);
        }

        return (orden ?? ordenados).Select(r => expresiones.Select(e => Evaluar(e, [r])).ToArray()).ToList();
    }

    private static IEnumerable<object?[]> Ordenar(
        Reporte reporte, List<object?[]> filas, PlanDeConsulta plan, List<List<Registro>> grupos)
    {
        var pares = filas.Zip(grupos).ToList();
        IOrderedEnumerable<(object?[] First, List<Registro> Second)>? orden = null;
        var criterios = new List<(Func<(object?[] First, List<Registro> Second), object?> Clave, bool Descendente)>();
        for (var i = 0; i < reporte.NivelesDeGrupo; i++)
        {
            var posicion = plan.Grupos[i];
            criterios.Add((p => p.First[posicion], reporte.Grupos[i].Descendente));
        }

        foreach (var criterio in reporte.Orden)
        {
            if (criterio.Agregacion is null)
            {
                var posicion = plan.Grupos[reporte.Grupos.ToList().FindIndex(g => g.Campo == criterio.Campo)];
                criterios.Add((p => p.First[posicion], criterio.Descendente));
            }
            else
            {
                criterios.Add((p => p.Second.Sum(r => (decimal?)r.GetValueOrDefault(criterio.Campo.Clave) ?? 0), criterio.Descendente));
            }
        }

        for (var i = 0; i < reporte.Grupos.Count; i++)
        {
            var posicion = plan.Grupos[i];
            criterios.Add((p => p.First[posicion], reporte.Grupos[i].Descendente));
        }

        foreach (var (clave, descendente) in criterios)
        {
            orden = orden is null
                ? descendente ? pares.OrderByDescending(clave) : pares.OrderBy(clave)
                : descendente ? orden.ThenByDescending(clave) : orden.ThenBy(clave);
        }

        return (orden?.AsEnumerable() ?? pares).Select(p => p.First).ToList();
    }

    private static IOrderedEnumerable<Registro> Encadenar(
        IEnumerable<Registro> origen, IOrderedEnumerable<Registro>? previo, Func<Registro, object?> clave, bool descendente) =>
        previo is null
            ? descendente ? origen.OrderByDescending(clave) : origen.OrderBy(clave)
            : descendente ? previo.ThenByDescending(clave) : previo.ThenBy(clave);

    private static List<string> SelectDe(string sql)
    {
        var desde = sql.IndexOf(" FROM ", StringComparison.Ordinal);
        return [.. sql["SELECT ".Length..desde].Split(", ")];
    }

    private static object? Evaluar(string expresion, List<Registro> grupo)
    {
        var agregado = Agregado().Match(expresion);
        if (!agregado.Success)
        {
            var columna = expresion.Trim('"');
            return grupo[0].TryGetValue(columna, out var valor)
                ? valor
                : throw new InvalidOperationException($"El registro de prueba no tiene la columna {columna}.");
        }

        var nombre = agregado.Groups["columna"].Value;
        var valores = grupo.Select(r => r.GetValueOrDefault(nombre)).Where(v => v is not null).ToList();
        return agregado.Groups["funcion"].Value switch
        {
            "count" => (decimal)valores.Count,
            "sum" => valores.Count == 0 ? null : valores.Sum(v => (decimal)v!),
            "min" => valores.Count == 0 ? null : valores.Min(),
            "max" => valores.Count == 0 ? null : valores.Max(),
            var otra => throw new InvalidOperationException($"Función no esperada: {otra}"),
        };
    }

    [GeneratedRegex("""^(?<funcion>sum|count|min|max)\("(?<columna>[a-z_]+)"\)$""")]
    private static partial Regex Agregado();
}

/// <summary>Anota lo que le entrega el motor, en orden, como texto: así las pruebas comparan la secuencia completa.</summary>
public sealed class Bitacora : IEscritorDeReporte
{
    public List<string> Eventos { get; } = [];

    public Totales? Total { get; private set; }

    public DatosDeGrafica? Grafica { get; private set; }

    public EstructuraDeReporte? Estructura { get; private set; }

    public void Comenzar(EstructuraDeReporte estructura) => Estructura = estructura;

    public void AbrirGrupo(Grupo grupo) => Eventos.Add($"abre {grupo.Nivel} {grupo.Texto}");

    public void Renglon(IReadOnlyList<object?> valores) => Eventos.Add("fila " + string.Join(" | ", valores.Select(Texto)));

    public void CerrarGrupo(Grupo grupo, Totales totales) =>
        Eventos.Add($"cierra {grupo.Nivel} {grupo.Texto}: " + string.Join(" | ", totales.Valores.Select(Texto)));

    public void Terminar(Totales total, DatosDeGrafica? grafica)
    {
        Total = total;
        Grafica = grafica;
    }

    public static string Texto(object? valor) => valor switch
    {
        null => "-",
        decimal numero => numero.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture),
        DateOnly fecha => fecha.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
        _ => valor.ToString()!,
    };
}
