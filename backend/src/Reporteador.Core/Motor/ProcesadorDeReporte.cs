using Reporteador.Core.Catalogo;
using Reporteador.Core.Consulta;
using Reporteador.Core.Definicion;
using Reporteador.Core.Formato;

namespace Reporteador.Core.Motor;

/// <summary>
/// El corazón del reporte. Recorre una sola vez los renglones, que llegan ordenados por los grupos, abre y cierra grupos,
/// acumula subtotales y el total general, junta los datos de la gráfica y avisa a cada salida. La vista previa, el PDF y
/// el Excel reciben lo mismo, así que no pueden discrepar.
/// </summary>
public sealed class ProcesadorDeReporte
{
    private readonly Reporte _reporte;
    private readonly PlanDeConsulta _plan;
    private readonly IReadOnlyList<IEscritorDeReporte> _escritores;
    private readonly bool _resumen;
    private readonly int _niveles;

    /// <summary>La clave de cada nivel de grupo abierto.</summary>
    private readonly object?[] _claves;

    /// <summary>Un arreglo de acumuladores por nivel: el 0 es el total general y el último, el grupo más interno.</summary>
    private readonly Acumulador[][] _acumuladores;

    private readonly long[] _renglonesPorNivel;
    private readonly Dictionary<ClaveDeGrafica, Acumulador> _grafica = [];
    private bool _hayGruposAbiertos;
    private bool _terminado;

    public ProcesadorDeReporte(Reporte reporte, PlanDeConsulta plan, params IReadOnlyList<IEscritorDeReporte> escritores)
    {
        _reporte = reporte;
        _plan = plan;
        _escritores = escritores;
        _resumen = reporte.Modo == ModoReporte.Resumen;
        _niveles = reporte.NivelesDeGrupo;
        _claves = new object?[_niveles];
        _acumuladores = new Acumulador[_niveles + 1][];
        for (var nivel = 0; nivel <= _niveles; nivel++)
        {
            _acumuladores[nivel] = [.. plan.Columnas.Select(_ => new Acumulador())];
        }

        _renglonesPorNivel = new long[_niveles + 1];
        Estructura = new EstructuraDeReporte(
            reporte, CrearColumnas(reporte), DescripcionDeFiltros.Describir(reporte.Filtros));

        foreach (var escritor in _escritores)
        {
            escritor.Comenzar(Estructura);
        }
    }

    public EstructuraDeReporte Estructura { get; }

    /// <summary>Cuántos renglones se han recibido (en resumen, cuántos grupos de los más internos).</summary>
    public long Renglones => _renglonesPorNivel[0] + _renglonesPorNivel.Skip(1).Sum();

    public static IReadOnlyList<ColumnaDeSalida> CrearColumnas(Reporte reporte)
    {
        var columnas = new List<ColumnaDeSalida>();
        var resumen = reporte.Modo == ModoReporte.Resumen;
        if (resumen)
        {
            var hoja = reporte.Grupos[^1].Campo;
            columnas.Add(new ColumnaDeSalida(hoja.Titulo, hoja.Tipo, hoja.Tipo, null, hoja.Ancho));
        }

        foreach (var columna in reporte.Columnas)
        {
            var campo = columna.Campo;
            var total = columna.Agregacion is { } agregacion ? campo.TipoDeResultado(agregacion) : campo.Tipo;
            var tipo = resumen ? total : campo.Tipo;
            columnas.Add(new ColumnaDeSalida(
                TituloDeColumna(campo, columna.Agregacion),
                tipo,
                total,
                columna.Agregacion,
                resumen && campo.Tipo == TipoDato.Texto ? 10 : campo.Ancho));
        }

        return columnas;
    }

    /// <summary>El título de una columna dice cómo se resume cuando no es una suma: "Precio unitario (prom.)".</summary>
    public static string TituloDeColumna(Campo campo, Agregacion? agregacion) => agregacion switch
    {
        Agregacion.Promedio => $"{campo.Titulo} (prom.)",
        Agregacion.Minimo => $"{campo.Titulo} (mín.)",
        Agregacion.Maximo => $"{campo.Titulo} (máx.)",
        Agregacion.Conteo => $"{campo.Titulo} (conteo)",
        _ => campo.Titulo,
    };

    public void Agregar(object?[] fila)
    {
        ObjectDisposedException.ThrowIf(_terminado, this);

        if (_niveles > 0)
        {
            var cambio = PrimerNivelQueCambia(fila);
            if (cambio < _niveles)
            {
                if (_hayGruposAbiertos)
                {
                    CerrarDesde(cambio);
                }

                AbrirDesde(cambio, fila);
            }
        }

        var valores = Valores(fila);
        var acumuladores = _acumuladores[_niveles];
        for (var i = 0; i < _plan.Columnas.Count; i++)
        {
            if (_plan.Columnas[i].Agregacion is not null)
            {
                acumuladores[i].Agregar(_plan.Columnas[i], fila);
            }
        }

        _renglonesPorNivel[_niveles]++;
        AgregarALaGrafica(fila);

        foreach (var escritor in _escritores)
        {
            escritor.Renglon(valores);
        }
    }

    public void Terminar()
    {
        ObjectDisposedException.ThrowIf(_terminado, this);
        _terminado = true;

        if (_hayGruposAbiertos)
        {
            CerrarDesde(0);
        }

        var total = new Totales(ValoresDeTotal(0), _renglonesPorNivel[0]);
        var grafica = ArmarGrafica();
        foreach (var escritor in _escritores)
        {
            escritor.Terminar(total, grafica);
        }
    }

    private int PrimerNivelQueCambia(object?[] fila)
    {
        if (!_hayGruposAbiertos)
        {
            return 0;
        }

        for (var nivel = 0; nivel < _niveles; nivel++)
        {
            if (!Equals(_claves[nivel], fila[_plan.Grupos[nivel]]))
            {
                return nivel;
            }
        }

        return _niveles;
    }

    private void AbrirDesde(int desde, object?[] fila)
    {
        for (var nivel = desde; nivel < _niveles; nivel++)
        {
            _claves[nivel] = fila[_plan.Grupos[nivel]];
            var grupo = CrearGrupo(nivel);
            foreach (var escritor in _escritores)
            {
                escritor.AbrirGrupo(grupo);
            }
        }

        _hayGruposAbiertos = true;
    }

    private void CerrarDesde(int desde)
    {
        for (var nivel = _niveles - 1; nivel >= desde; nivel--)
        {
            var indice = nivel + 1;
            var totales = new Totales(ValoresDeTotal(indice), _renglonesPorNivel[indice]);
            var grupo = CrearGrupo(nivel);
            foreach (var escritor in _escritores)
            {
                escritor.CerrarGrupo(grupo, totales);
            }

            // El subtotal sube al nivel de arriba y este queda limpio para el siguiente grupo.
            for (var i = 0; i < _acumuladores[indice].Length; i++)
            {
                _acumuladores[nivel][i].Fusionar(_acumuladores[indice][i]);
                _acumuladores[indice][i].Reiniciar();
            }

            _renglonesPorNivel[nivel] += _renglonesPorNivel[indice];
            _renglonesPorNivel[indice] = 0;
        }
    }

    private Grupo CrearGrupo(int nivel)
    {
        var campo = _reporte.Grupos[nivel].Campo;
        return new Grupo(nivel, campo.Titulo, campo.Tipo, _claves[nivel]);
    }

    private object?[] Valores(object?[] fila)
    {
        var inicio = _resumen ? 1 : 0;
        var valores = new object?[_plan.Columnas.Count + inicio];
        if (_resumen)
        {
            valores[0] = fila[_plan.Grupos[^1]];
        }

        for (var i = 0; i < _plan.Columnas.Count; i++)
        {
            var medida = _plan.Columnas[i];
            if (_resumen)
            {
                var acumulador = new Acumulador();
                acumulador.Agregar(medida, fila);
                valores[inicio + i] = acumulador.Resultado(medida.Agregacion!.Value);
            }
            else
            {
                valores[i] = fila[medida.Valor!.Value];
            }
        }

        return valores;
    }

    private object?[] ValoresDeTotal(int nivel)
    {
        var inicio = _resumen ? 1 : 0;
        var valores = new object?[_plan.Columnas.Count + inicio];
        for (var i = 0; i < _plan.Columnas.Count; i++)
        {
            if (_plan.Columnas[i].Agregacion is { } agregacion)
            {
                valores[inicio + i] = _acumuladores[nivel][i].Resultado(agregacion);
            }
        }

        return valores;
    }

    private void AgregarALaGrafica(object?[] fila)
    {
        if (_plan.CategoriaDeGrafica is not { } posicion || _plan.MedidaDeGrafica is not { } medida)
        {
            return;
        }

        var clave = new ClaveDeGrafica(fila[posicion]);
        if (!_grafica.TryGetValue(clave, out var acumulador))
        {
            _grafica[clave] = acumulador = new Acumulador();
        }

        acumulador.Agregar(medida, fila);
    }

    private DatosDeGrafica? ArmarGrafica()
    {
        if (_reporte.Grafica is not { } grafica)
        {
            return null;
        }

        var puntos = _grafica
            .Select(par => (Clave: par.Key.Valor, Acumulador: par.Value, Valor: ValorDeGrafica(par.Value, grafica.Agregacion)))
            .Where(p => p.Valor is not null)
            .ToList();

        string? nota = null;
        var excluidos = 0;
        if (grafica.Tipo == TipoGrafica.Dona)
        {
            excluidos = puntos.RemoveAll(p => p.Valor <= 0);
        }

        var salida = new List<PuntoDeGrafica>();
        var tipoDeCategoria = grafica.Categoria.Tipo;
        string Etiqueta(object? clave) => clave is null ? Grupo.SinDato : FormatoEsMx.Valor(clave, tipoDeCategoria);

        if (grafica.Tipo == TipoGrafica.Lineas)
        {
            // Una línea sigue el orden natural de las categorías (las fechas, los meses); si sobran, quedan las últimas.
            puntos.Sort((a, b) => CompararClaves(a.Clave, b.Clave));
            if (puntos.Count > grafica.Limite)
            {
                nota = $"Se muestran las últimas {grafica.Limite} categorías de {puntos.Count}.";
                puntos.RemoveRange(0, puntos.Count - grafica.Limite);
            }

            salida.AddRange(puntos.Select(p => new PuntoDeGrafica(Etiqueta(p.Clave), p.Valor!.Value)));
        }
        else
        {
            puntos = [.. puntos.OrderByDescending(p => p.Valor).ThenBy(p => Etiqueta(p.Clave), StringComparer.Ordinal)];
            var visibles = puntos.Count > grafica.Limite ? grafica.Limite - 1 : puntos.Count;
            salida.AddRange(puntos.Take(visibles).Select(p => new PuntoDeGrafica(Etiqueta(p.Clave), p.Valor!.Value)));

            if (puntos.Count > visibles)
            {
                // "Otros" junta los acumuladores, no los valores: así un promedio o un margen de "Otros" es el correcto.
                var resto = new Acumulador();
                foreach (var punto in puntos.Skip(visibles))
                {
                    resto.Fusionar(punto.Acumulador);
                }

                if (ValorDeGrafica(resto, grafica.Agregacion) is { } valor)
                {
                    salida.Add(new PuntoDeGrafica($"Otros ({puntos.Count - visibles})", valor, true));
                }
            }
        }

        if (excluidos > 0)
        {
            nota = excluidos == 1
                ? "Una categoría con valor cero o negativo no aparece en la dona."
                : $"{excluidos} categorías con valor cero o negativo no aparecen en la dona.";
        }

        var campo = grafica.Medida;
        return new DatosDeGrafica(
            grafica.Tipo,
            grafica.Categoria.Titulo,
            TituloDeColumna(campo, grafica.Agregacion),
            campo.TipoDeResultado(grafica.Agregacion),
            grafica.Agregacion is Agregacion.Suma or Agregacion.Conteo,
            salida,
            nota);
    }

    private static decimal? ValorDeGrafica(Acumulador acumulador, Agregacion agregacion) =>
        acumulador.Resultado(agregacion) is decimal numero ? numero : null;

    private static int CompararClaves(object? a, object? b) => (a, b) switch
    {
        (null, null) => 0,
        (null, _) => 1,
        (_, null) => -1,
        (string x, string y) => StringComparer.Ordinal.Compare(x, y),
        _ => Comparer<object>.Default.Compare(a, b),
    };

    private readonly record struct ClaveDeGrafica(object? Valor);
}
