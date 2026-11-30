using Microsoft.AspNetCore.Diagnostics;
using Npgsql;
using Reporteador.Api.Reportes;
using Reporteador.Pdf;

namespace Reporteador.Api.Errores;

/// <summary>Los errores esperables de un reporte, explicados: demasiados renglones, una consulta lenta, la base caída.</summary>
internal sealed class ManejadorDeErrores(IProblemDetailsService problemas, ILogger<ManejadorDeErrores> registro)
    : IExceptionHandler
{
    private const string TiempoAgotado = "57014";

    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception excepcion, CancellationToken cancelacion)
    {
        (int Estado, string Detalle)? respuesta = excepcion switch
        {
            DemasiadosRenglonesException => (StatusCodes.Status422UnprocessableEntity, excepcion.Message),
            PdfNoGenerableException => (StatusCodes.Status422UnprocessableEntity,
                "El diseño no pudo acomodar este reporte en un PDF. Quita columnas, usa la hoja horizontal o descárgalo en Excel."),
            PostgresException { SqlState: TiempoAgotado } => (StatusCodes.Status422UnprocessableEntity,
                "La consulta tardó demasiado. Agrega filtros para reducir los datos."),
            NpgsqlException and not PostgresException => (StatusCodes.Status503ServiceUnavailable,
                "La base de datos no responde. Inténtalo en unos segundos."),
            _ => null,
        };

        if (respuesta is not { } conocida)
        {
            return false;
        }

        if (conocida.Estado == StatusCodes.Status503ServiceUnavailable)
        {
            registro.LogError(excepcion, "La base de datos no respondió");
        }

        http.Response.StatusCode = conocida.Estado;
        return await problemas.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            ProblemDetails = { Status = conocida.Estado, Detail = conocida.Detalle },
        });
    }
}
