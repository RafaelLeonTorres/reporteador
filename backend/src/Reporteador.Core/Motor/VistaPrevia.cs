using Reporteador.Core.Catalogo;
using Reporteador.Core.Formato;

namespace Reporteador.Core.Motor;

public enum TipoDeRenglon
{
    Grupo,
    Fila,
    Subtotal,
    Total,
}

/// <summary>
/// Un renglón de la vista previa, con los textos ya formateados. En un grupo va <see cref="Etiqueta"/>; en subtotales y
/// totales, la etiqueta y las celdas (nulas donde la columna no se resume).
/// </summary>
public sealed record RenglonDeVista(TipoDeRenglon Tipo, int Nivel, string? Etiqueta, IReadOnlyList<string?>? Celdas);

public sealed record ColumnaDeVista(string Titulo, TipoDato Tipo, bool Numerica);

public sealed record PuntoDeVista(string Etiqueta, decimal Valor, string Texto, bool Resto);

public sealed record GraficaDeVista(
    Definicion.TipoGrafica Tipo,
    string Titulo,
    string TituloDeCategoria,
    string TituloDeMedida,
    TipoDato TipoDeMedida,
    bool Aditiva,
    IReadOnlyList<PuntoDeVista> Puntos,
    string? Nota);

/// <summary>
/// La salida para la pantalla: muestra los primeros renglones, pero sus subtotales y el total se calculan sobre todos.
/// </summary>
public sealed class VistaPrevia(int filasVisibles) : IEscritorDeReporte
{
    private readonly List<RenglonDeVista> _renglones = [];
    private readonly Stack<bool> _gruposVisibles = new();
    private EstructuraDeReporte? _estructura;
    private GraficaDeVista? _grafica;

    public IReadOnlyList<RenglonDeVista> Renglones => _renglones;

    public GraficaDeVista? Grafica => _grafica;

    public IReadOnlyList<ColumnaDeVista> Columnas =>
        [.. Estructura.Columnas.Select(c => new ColumnaDeVista(c.Titulo, c.Tipo, c.EsNumerica))];

    public IReadOnlyList<string> Filtros => Estructura.Filtros;

    public long TotalDeFilas { get; private set; }

    public int FilasMostradas { get; private set; }

    public bool Truncada => TotalDeFilas > FilasMostradas;

    private EstructuraDeReporte Estructura =>
        _estructura ?? throw new InvalidOperationException("El motor todavía no empieza el reporte.");

    public void Comenzar(EstructuraDeReporte estructura) => _estructura = estructura;

    public void AbrirGrupo(Grupo grupo)
    {
        var visible = FilasMostradas < filasVisibles;
        _gruposVisibles.Push(visible);
        if (visible)
        {
            _renglones.Add(new RenglonDeVista(TipoDeRenglon.Grupo, grupo.Nivel, grupo.Encabezado, null));
        }
    }

    public void Renglon(IReadOnlyList<object?> valores)
    {
        TotalDeFilas++;
        if (FilasMostradas >= filasVisibles)
        {
            return;
        }

        FilasMostradas++;
        var celdas = new string?[valores.Count];
        for (var i = 0; i < valores.Count; i++)
        {
            celdas[i] = FormatoEsMx.Valor(valores[i], Estructura.Columnas[i].Tipo);
        }

        _renglones.Add(new RenglonDeVista(TipoDeRenglon.Fila, Estructura.Reporte.NivelesDeGrupo, null, celdas));
    }

    public void CerrarGrupo(Grupo grupo, Totales totales)
    {
        // El subtotal de un grupo visible se muestra aunque sus últimos renglones ya no hayan cabido.
        if (_gruposVisibles.Pop())
        {
            _renglones.Add(new RenglonDeVista(TipoDeRenglon.Subtotal, grupo.Nivel, grupo.EtiquetaDeTotal, Celdas(totales)));
        }
    }

    public void Terminar(Totales total, DatosDeGrafica? grafica)
    {
        if (TotalDeFilas > 0 && total.TieneValores)
        {
            _renglones.Add(new RenglonDeVista(TipoDeRenglon.Total, 0, "Total general", Celdas(total)));
        }

        if (grafica is { Puntos.Count: > 0 })
        {
            _grafica = new GraficaDeVista(
                grafica.Tipo,
                grafica.Titulo,
                grafica.TituloDeCategoria,
                grafica.TituloDeMedida,
                grafica.TipoDeMedida,
                grafica.Aditiva,
                [.. grafica.Puntos.Select(p => new PuntoDeVista(
                    p.Etiqueta, p.Valor, FormatoEsMx.Numero(p.Valor, grafica.TipoDeMedida), p.EsResto))],
                grafica.Nota);
        }
    }

    private string?[] Celdas(Totales totales) =>
        [.. totales.Valores.Select((v, i) => v is null ? null : FormatoEsMx.Valor(v, Estructura.Columnas[i].TipoDeTotal))];
}
