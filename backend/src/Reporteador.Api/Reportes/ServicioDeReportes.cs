using Microsoft.Extensions.Options;
using Reporteador.Api.Seguridad;
using Reporteador.Core.Consulta;
using Reporteador.Core.Definicion;
using Reporteador.Core.Formato;
using Reporteador.Core.Motor;
using Reporteador.Datos.Consultas;
using Reporteador.Excel;
using Reporteador.Pdf;

namespace Reporteador.Api.Reportes;

/// <summary>El reporte no cabe en la salida pedida.</summary>
internal sealed class DemasiadosRenglonesException(long renglones, int maximo, string salida)
    : Exception(
        $"Este reporte tiene {renglones:N0} renglones y {salida} admite hasta {maximo:N0}. Agrega filtros o usa el modo resumen" +
        (salida == "el PDF" ? "; o descárgalo en Excel." : "."));

internal sealed record Archivo(byte[] Contenido, string Tipo, string Nombre);

/// <summary>
/// Ejecuta un reporte ya revisado: arma el SQL, lee en una transacción de solo lectura y pasa cada renglón por el motor
/// hacia la salida pedida.
/// </summary>
internal sealed class ServicioDeReportes(
    LectorDeReportes lector,
    IOptions<LimitesOptions> opciones,
    TimeProvider reloj,
    ILogger<ServicioDeReportes> registro)
{
    private const string TipoDeExcel = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private LimitesOptions Limites => opciones.Value;

    public async Task<VistaPreviaDto> VistaPreviaAsync(Reporte reporte, CancellationToken cancelacion)
    {
        var inicio = reloj.GetTimestamp();
        var vista = new VistaPrevia(Limites.FilasVistaPrevia);
        await EjecutarAsync(reporte, vista, null, "vista previa", cancelacion);

        return new VistaPreviaDto(
            reporte.Titulo,
            reporte.Subtitulo,
            reporte.Origen.Clave,
            reporte.Modo,
            vista.Filtros,
            vista.Columnas,
            vista.Renglones,
            vista.TotalDeFilas,
            vista.FilasMostradas,
            vista.Truncada,
            vista.Grafica,
            new SalidaDisponible(Limites.FilasPdf, vista.TotalDeFilas <= Limites.FilasPdf),
            new SalidaDisponible(Limites.FilasExcel, vista.TotalDeFilas <= Limites.FilasExcel),
            (long)reloj.GetElapsedTime(inicio).TotalMilliseconds);
    }

    public async Task<Archivo> PdfAsync(Reporte reporte, CancellationToken cancelacion)
    {
        var generado = reloj.GetLocalNow();
        var documento = new DocumentoPdf(generado);
        await EjecutarAsync(reporte, documento, (Limites.FilasPdf, "el PDF"), "PDF", cancelacion);
        return new Archivo(documento.Generar(), "application/pdf", Nombre(reporte, generado, "pdf"));
    }

    public async Task<Archivo> ExcelAsync(Reporte reporte, CancellationToken cancelacion)
    {
        var generado = reloj.GetLocalNow();
        using var memoria = new MemoryStream();
        using (var libro = new LibroDeExcel(memoria, generado))
        {
            await EjecutarAsync(reporte, libro, (Limites.FilasExcel, "el Excel"), "Excel", cancelacion);
        }

        return new Archivo(memoria.ToArray(), TipoDeExcel, Nombre(reporte, generado, "xlsx"));
    }

    private static string Nombre(Reporte reporte, DateTimeOffset generado, string extension) =>
        FormatoEsMx.NombreDeArchivo(reporte.Titulo, DateOnly.FromDateTime(generado.DateTime), extension);

    private async Task EjecutarAsync(
        Reporte reporte,
        IEscritorDeReporte salida,
        (int Maximo, string Nombre)? tope,
        string formato,
        CancellationToken cancelacion)
    {
        var inicio = reloj.GetTimestamp();
        var plan = ConstructorDeConsulta.Construir(reporte);
        await using var sesion = await lector.AbrirAsync(Limites.SegundosPorConsulta, cancelacion);

        // El PDF y el Excel cuentan antes de generar, para no gastar memoria en algo que se va a rechazar.
        if (tope is { } limite)
        {
            var renglones = await sesion.ContarAsync(plan, cancelacion);
            if (renglones > limite.Maximo)
            {
                throw new DemasiadosRenglonesException(renglones, limite.Maximo, limite.Nombre);
            }
        }

        var procesador = new ProcesadorDeReporte(reporte, plan, salida);
        await foreach (var fila in sesion.LeerAsync(plan, cancelacion))
        {
            procesador.Agregar(fila);
        }

        procesador.Terminar();

        // Nunca los filtros ni los valores: solo qué clase de reporte fue.
        registro.LogInformation(
            "{Formato} de {Origen} en modo {Modo}: {Renglones} renglones en {Milisegundos:0} ms",
            formato, reporte.Origen.Clave, reporte.Modo, procesador.Renglones, reloj.GetElapsedTime(inicio).TotalMilliseconds);
    }
}
