using Reporteador.Core.Motor;

namespace Reporteador.Pdf;

/// <summary>El PDF no se pudo dibujar: algo tan largo o raro que no cabe en el diseño.</summary>
public sealed class PdfNoGenerableException(string mensaje, Exception? interna = null) : Exception(mensaje, interna);

/// <summary>Lo que se va a imprimir, en orden: encabezados de grupo, renglones y subtotales.</summary>
internal abstract record Elemento;

internal sealed record ElementoDeGrupo(Grupo Grupo) : Elemento;

internal sealed record ElementoDeRenglon(IReadOnlyList<object?> Valores) : Elemento;

internal sealed record ElementoDeSubtotal(Grupo Grupo, Totales Totales) : Elemento;

/// <summary>
/// Junta lo que entrega el motor y, al terminar, dibuja el PDF. QuestPDF necesita el documento completo para paginar,
/// por eso la API limita los renglones de un PDF.
/// </summary>
public sealed class DocumentoPdf(DateTimeOffset generado) : IEscritorDeReporte
{
    /// <summary>Hasta este número de renglones el PDF va etiquetado para lectores de pantalla (PDF/UA).</summary>
    public const int MaximoDeRenglonesEtiquetados = 1_000;

    private readonly List<Elemento> _elementos = [];
    private EstructuraDeReporte? _estructura;
    private Totales? _total;
    private DatosDeGrafica? _grafica;

    public void Comenzar(EstructuraDeReporte estructura) => _estructura = estructura;

    public void AbrirGrupo(Grupo grupo) => _elementos.Add(new ElementoDeGrupo(grupo));

    public void Renglon(IReadOnlyList<object?> valores) => _elementos.Add(new ElementoDeRenglon(valores));

    public void CerrarGrupo(Grupo grupo, Totales totales) => _elementos.Add(new ElementoDeSubtotal(grupo, totales));

    public void Terminar(Totales total, DatosDeGrafica? grafica)
    {
        _total = total;
        _grafica = grafica;
    }

    /// <summary>El PDF, etiquetado para lectores de pantalla y con las fuentes incrustadas.</summary>
    /// <exception cref="PdfNoGenerableException">El diseño no pudo dibujar este reporte.</exception>
    public byte[] Generar() => Plantilla().Generar();

    internal PlantillaDePdf Plantilla()
    {
        if (_estructura is null || _total is null)
        {
            throw new InvalidOperationException("El motor todavía no termina el reporte.");
        }

        MotorPdf.Iniciar();
        return new PlantillaDePdf(_estructura, _elementos, _total, _grafica, generado);
    }
}
