using System.Globalization;
using System.Text;
using Reporteador.Core.Catalogo;

namespace Reporteador.Core.Definicion;

/// <summary>El resultado de revisar una definición: el reporte, o los errores por campo (nunca los dos).</summary>
public sealed record ResultadoDeValidacion(Reporte? Reporte, IReadOnlyDictionary<string, string[]> Errores)
{
    public bool EsValido => Reporte is not null;
}

/// <summary>
/// Revisa una <see cref="DefinicionReporte"/> contra el catálogo y arma el <see cref="Core.Definicion.Reporte"/>. Los
/// errores van por campo con la ruta del JSON (<c>columnas[1].agregacion</c>) y en español.
/// </summary>
public static class ValidadorDeDefinicion
{
    public const int ColumnasMaximas = 12;
    public const int GruposMaximos = 3;
    public const int FiltrosMaximos = 8;
    public const int OrdenMaximo = 3;
    public const int ValoresMaximos = 50;
    public const int LargoDeValor = 100;
    public const int LargoDeTitulo = 120;
    public const int LargoDeSubtitulo = 200;
    public const int PuntosDeLineaMaximos = 120;

    public static ResultadoDeValidacion Validar(DefinicionReporte? definicion)
    {
        var errores = new Errores();
        if (definicion is null)
        {
            errores.Agregar("", "Falta la definición del reporte.");
            return errores.Fallar();
        }

        var origen = CatalogoDeOrigenes.Buscar(definicion.Origen);
        if (origen is null)
        {
            errores.Agregar("origen", $"Elige un origen de datos: {string.Join(", ", CatalogoDeOrigenes.Todos.Select(o => o.Clave))}.");
        }

        var titulo = Limpiar(definicion.Titulo);
        if (titulo.Length == 0)
        {
            errores.Agregar("titulo", "Escribe un título para el reporte.");
        }
        else if (titulo.Length > LargoDeTitulo)
        {
            errores.Agregar("titulo", $"El título puede tener hasta {LargoDeTitulo} caracteres.");
        }

        var subtitulo = Limpiar(definicion.Subtitulo);
        if (subtitulo.Length > LargoDeSubtitulo)
        {
            errores.Agregar("subtitulo", $"El subtítulo puede tener hasta {LargoDeSubtitulo} caracteres.");
        }

        if (!Enum.IsDefined(definicion.Modo))
        {
            errores.Agregar("modo", "Elige detalle o resumen.");
        }

        var pagina = definicion.Pagina ?? new PaginaDefinida();
        if (!Enum.IsDefined(pagina.Tamano) || !Enum.IsDefined(pagina.Orientacion))
        {
            errores.Agregar("pagina", "El tamaño o la orientación de la hoja no son válidos.");
        }

        if (origen is null)
        {
            return errores.Fallar();
        }

        var grupos = Grupos(origen, definicion, errores);
        var columnas = Columnas(origen, definicion, errores);
        var filtros = Filtros(origen, definicion, errores);
        var orden = Orden(origen, definicion, grupos, columnas, errores);
        var grafica = Grafica(origen, definicion, grupos, columnas, errores);

        if (errores.Hay)
        {
            return errores.Fallar();
        }

        return new ResultadoDeValidacion(
            new Reporte
            {
                Origen = origen,
                Titulo = titulo,
                Subtitulo = subtitulo.Length == 0 ? null : subtitulo,
                Modo = definicion.Modo,
                Columnas = columnas,
                Grupos = grupos,
                Filtros = filtros,
                Orden = orden,
                Grafica = grafica,
                Pagina = pagina,
            },
            new Dictionary<string, string[]>());
    }

    /// <summary>
    /// Quita lo que no puede ir en un XML ni en una línea de un PDF: saltos de línea, tabuladores, caracteres de control y
    /// sustitutos sueltos. Un título con uno de esos rompería el libro de Excel.
    /// </summary>
    public static string Limpiar(string? texto)
    {
        if (string.IsNullOrEmpty(texto))
        {
            return "";
        }

        var limpio = new StringBuilder(texto.Length);
        for (var i = 0; i < texto.Length; i++)
        {
            var c = texto[i];
            if (char.IsHighSurrogate(c))
            {
                if (i + 1 < texto.Length && char.IsLowSurrogate(texto[i + 1]))
                {
                    limpio.Append(c).Append(texto[++i]);
                }

                continue;
            }

            if (char.IsLowSurrogate(c) || c is '￾' or '￿')
            {
                continue;
            }

            limpio.Append(char.IsControl(c) ? ' ' : c);
        }

        return limpio.ToString().Trim();
    }

    private static List<GrupoReporte> Grupos(Origen origen, DefinicionReporte definicion, Errores errores)
    {
        var grupos = new List<GrupoReporte>();
        var definidos = definicion.Grupos ?? [];

        if (definidos.Count > GruposMaximos)
        {
            errores.Agregar("grupos", $"Agrupa por {GruposMaximos} campos como máximo.");
            return grupos;
        }

        if (definicion.Modo == ModoReporte.Resumen && definidos.Count == 0)
        {
            errores.Agregar("grupos", "En un resumen, agrupa por al menos un campo.");
        }

        for (var i = 0; i < definidos.Count; i++)
        {
            var ruta = $"grupos[{i}].campo";
            if (definidos[i] is not { } grupo || origen.Buscar(grupo.Campo) is not { } campo)
            {
                errores.Agregar(ruta, "Ese campo no existe en el origen.");
                continue;
            }

            if (!campo.Agrupable)
            {
                errores.Agregar(ruta, $"No se puede agrupar por «{campo.Titulo}».");
            }
            else if (grupos.Any(g => g.Campo == campo))
            {
                errores.Agregar(ruta, $"Ya se agrupa por «{campo.Titulo}».");
            }
            else
            {
                grupos.Add(new GrupoReporte(campo, grupo.Descendente));
            }
        }

        return grupos;
    }

    private static List<ColumnaReporte> Columnas(Origen origen, DefinicionReporte definicion, Errores errores)
    {
        var columnas = new List<ColumnaReporte>();
        var definidas = definicion.Columnas ?? [];
        if (definidas.Count == 0)
        {
            errores.Agregar("columnas", "Agrega al menos una columna.");
        }
        else if (definidas.Count > ColumnasMaximas)
        {
            errores.Agregar("columnas", $"Un reporte puede tener hasta {ColumnasMaximas} columnas.");
            return columnas;
        }

        var resumen = definicion.Modo == ModoReporte.Resumen;
        for (var i = 0; i < definidas.Count; i++)
        {
            if (definidas[i] is not { } definida || origen.Buscar(definida.Campo) is not { } campo)
            {
                errores.Agregar($"columnas[{i}].campo", "Ese campo no existe en el origen.");
                continue;
            }

            var agregacion = definida.Agregacion ?? (resumen ? campo.AgregacionSugerida : null);
            if (agregacion is { } elegida && !campo.Agregaciones.Contains(elegida))
            {
                errores.Agregar($"columnas[{i}].agregacion", $"«{campo.Titulo}» no se puede resumir así.");
                continue;
            }

            if (resumen && agregacion is null)
            {
                errores.Agregar(
                    $"columnas[{i}].agregacion",
                    campo.Agregaciones.Count == 0
                        ? $"«{campo.Titulo}» no es una medida: úsalo como grupo."
                        : $"Elige cómo resumir «{campo.Titulo}».");
                continue;
            }

            if (columnas.Any(c => c.Campo == campo && (!resumen || c.Agregacion == agregacion)))
            {
                errores.Agregar($"columnas[{i}].campo", $"La columna «{campo.Titulo}» ya está en el reporte.");
                continue;
            }

            columnas.Add(new ColumnaReporte(campo, agregacion));
        }

        return columnas;
    }

    private static List<FiltroReporte> Filtros(Origen origen, DefinicionReporte definicion, Errores errores)
    {
        var filtros = new List<FiltroReporte>();
        var definidos = definicion.Filtros ?? [];
        if (definidos.Count > FiltrosMaximos)
        {
            errores.Agregar("filtros", $"Un reporte puede tener hasta {FiltrosMaximos} filtros.");
            return filtros;
        }

        for (var i = 0; i < definidos.Count; i++)
        {
            if (definidos[i] is not { } definido || origen.Buscar(definido.Campo) is not { } campo)
            {
                errores.Agregar($"filtros[{i}].campo", "Ese campo no existe en el origen.");
                continue;
            }

            if (definido.Operador is not { } operador || !campo.Operadores.Contains(operador))
            {
                errores.Agregar($"filtros[{i}].operador", $"Ese operador no sirve para «{campo.Titulo}».");
                continue;
            }

            var valores = definido.Valores ?? [];
            var ruta = $"filtros[{i}].valores";
            var esperados = operador switch
            {
                Operador.Entre => (2, 2),
                Operador.EnLista or Operador.NoEnLista => (1, ValoresMaximos),
                _ => (1, 1),
            };

            if (valores.Count < esperados.Item1 || valores.Count > esperados.Item2)
            {
                errores.Agregar(ruta, operador switch
                {
                    Operador.Entre => "Escribe el valor inicial y el final.",
                    Operador.EnLista or Operador.NoEnLista => $"Elige de 1 a {ValoresMaximos} valores.",
                    _ => "Escribe un valor.",
                });
                continue;
            }

            var convertidos = new List<object>(valores.Count);
            var fallo = false;
            foreach (var texto in valores)
            {
                var (valor, error) = Convertir(campo, texto);
                if (error is not null)
                {
                    errores.Agregar(ruta, error);
                    fallo = true;
                    break;
                }

                convertidos.Add(valor!);
            }

            if (fallo)
            {
                continue;
            }

            if (operador == Operador.Entre && Comparer<object>.Default.Compare(convertidos[0], convertidos[1]) > 0)
            {
                errores.Agregar(ruta, "El primer valor debe ser menor o igual que el segundo.");
                continue;
            }

            filtros.Add(new FiltroReporte(campo, operador, convertidos));
        }

        return filtros;
    }

    /// <summary>El valor de un filtro en el tipo del campo, o el mensaje de por qué no sirve.</summary>
    private static (object? Valor, string? Error) Convertir(Campo campo, string? texto)
    {
        var limpio = Limpiar(texto);
        if (limpio.Length == 0)
        {
            return (null, "Hay un valor vacío.");
        }

        if (limpio.Length > LargoDeValor)
        {
            return (null, $"Cada valor puede tener hasta {LargoDeValor} caracteres.");
        }

        var invariante = CultureInfo.InvariantCulture;
        const NumberStyles estilos = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
        switch (campo.Tipo)
        {
            case TipoDato.Texto:
                return (limpio, null);

            case TipoDato.Entero:
                return decimal.TryParse(limpio, NumberStyles.AllowLeadingSign, invariante, out var entero)
                    && Math.Abs(entero) <= 1_000_000_000m
                        ? (entero, null)
                        : (null, $"«{limpio}» no es un número entero.");

            case TipoDato.Decimal or TipoDato.Moneda or TipoDato.Porcentaje:
                if (!decimal.TryParse(limpio, estilos, invariante, out var numero) || Math.Abs(numero) > 1_000_000_000_000m)
                {
                    return (null, $"«{limpio}» no es un número. Usa punto decimal y no pongas comas.");
                }

                // Un porcentaje se escribe como 15 y la base lo guarda como 0.15.
                return (campo.Tipo == TipoDato.Porcentaje ? numero / 100m : numero, null);

            case TipoDato.Fecha:
                return DateOnly.TryParseExact(limpio, "yyyy-MM-dd", invariante, DateTimeStyles.None, out var fecha)
                    ? (fecha, null)
                    : (null, $"«{limpio}» no es una fecha (aaaa-mm-dd).");

            case TipoDato.Mes:
                return DateOnly.TryParseExact(limpio + "-01", "yyyy-MM-dd", invariante, DateTimeStyles.None, out var mes)
                    ? (mes, null)
                    : (null, $"«{limpio}» no es un mes (aaaa-mm).");

            default:
                return (null, "Ese campo no se puede filtrar.");
        }
    }

    private static List<OrdenReporte> Orden(
        Origen origen,
        DefinicionReporte definicion,
        List<GrupoReporte> grupos,
        List<ColumnaReporte> columnas,
        Errores errores)
    {
        var orden = new List<OrdenReporte>();
        var definidos = definicion.Orden ?? [];
        if (definidos.Count > OrdenMaximo)
        {
            errores.Agregar("orden", $"Puedes ordenar por {OrdenMaximo} criterios como máximo.");
            return orden;
        }

        for (var i = 0; i < definidos.Count; i++)
        {
            var ruta = $"orden[{i}].campo";
            if (definidos[i] is not { } definido || origen.Buscar(definido.Campo) is not { } campo)
            {
                errores.Agregar(ruta, "Ese campo no existe en el origen.");
                continue;
            }

            Agregacion? agregacion = null;
            if (definicion.Modo == ModoReporte.Resumen)
            {
                var medidas = columnas.Where(c => c.Campo == campo).ToList();
                if (definido.Agregacion is { } pedida)
                {
                    if (!medidas.Any(m => m.Agregacion == pedida))
                    {
                        errores.Agregar(ruta, "En un resumen se ordena por un grupo o por una columna del reporte.");
                        continue;
                    }

                    agregacion = pedida;
                }
                else if (grupos.All(g => g.Campo != campo))
                {
                    if (medidas.Count == 0)
                    {
                        errores.Agregar(ruta, "En un resumen se ordena por un grupo o por una columna del reporte.");
                        continue;
                    }

                    agregacion = medidas[0].Agregacion;
                }
            }

            if (orden.Any(o => o.Campo == campo && o.Agregacion == agregacion))
            {
                errores.Agregar(ruta, "Ese criterio de orden está repetido.");
                continue;
            }

            orden.Add(new OrdenReporte(campo, agregacion, definido.Descendente));
        }

        return orden;
    }

    private static GraficaReporte? Grafica(
        Origen origen,
        DefinicionReporte definicion,
        List<GrupoReporte> grupos,
        List<ColumnaReporte> columnas,
        Errores errores)
    {
        if (definicion.Grafica is not { } definida)
        {
            return null;
        }

        if (!Enum.IsDefined(definida.Tipo))
        {
            errores.Agregar("grafica.tipo", "Elige barras, líneas o dona.");
            return null;
        }

        var categoria = origen.Buscar(definida.Categoria);
        if (categoria is null)
        {
            errores.Agregar("grafica.categoria", "Elige el campo de las categorías.");
        }
        else if (!categoria.Agrupable)
        {
            errores.Agregar("grafica.categoria", $"No se puede usar «{categoria.Titulo}» como categoría.");
            categoria = null;
        }
        else if (definicion.Modo == ModoReporte.Resumen && grupos.All(g => g.Campo != categoria))
        {
            errores.Agregar("grafica.categoria", "En un resumen, la categoría de la gráfica debe ser uno de los grupos.");
            categoria = null;
        }

        var medida = origen.Buscar(definida.Medida);
        if (medida is null)
        {
            errores.Agregar("grafica.medida", "Elige qué mide la gráfica.");
            return null;
        }

        var agregacion = definida.Agregacion
            ?? columnas.FirstOrDefault(c => c.Campo == medida && c.Agregacion is not null)?.Agregacion
            ?? medida.AgregacionSugerida;
        if (agregacion is not { } elegida || !medida.Agregaciones.Contains(elegida))
        {
            errores.Agregar("grafica.agregacion", $"Elige cómo resumir «{medida.Titulo}».");
            return null;
        }

        if (medida.TipoDeResultado(elegida) is TipoDato.Fecha or TipoDato.Mes or TipoDato.Texto)
        {
            errores.Agregar("grafica.medida", "La medida de la gráfica debe ser un número.");
            return null;
        }

        var maximo = definida.Tipo == TipoGrafica.Lineas ? PuntosDeLineaMaximos : 25;
        var limite = definida.Limite ?? (definida.Tipo == TipoGrafica.Lineas ? 60 : 10);
        if (limite < 3 || limite > maximo)
        {
            errores.Agregar("grafica.limite", $"El número de categorías va de 3 a {maximo}.");
            return null;
        }

        return categoria is null ? null : new GraficaReporte(definida.Tipo, categoria, medida, elegida, limite);
    }

    private sealed class Errores
    {
        private readonly Dictionary<string, List<string>> _porCampo = [];

        public bool Hay => _porCampo.Count > 0;

        public void Agregar(string campo, string mensaje)
        {
            if (!_porCampo.TryGetValue(campo, out var mensajes))
            {
                _porCampo[campo] = mensajes = [];
            }

            mensajes.Add(mensaje);
        }

        public ResultadoDeValidacion Fallar() =>
            new(null, _porCampo.ToDictionary(par => par.Key, par => par.Value.ToArray()));
    }
}
