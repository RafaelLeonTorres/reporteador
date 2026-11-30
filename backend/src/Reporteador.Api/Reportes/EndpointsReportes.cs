using Reporteador.Api.Seguridad;
using Reporteador.Core.Definicion;

namespace Reporteador.Api.Reportes;

internal static class EndpointsReportes
{
    public static void MapReportes(this IEndpointRouteBuilder rutas)
    {
        var grupo = rutas.MapGroup("/api/reportes").WithTags("Reportes");

        grupo.MapPost("/vista-previa", VistaPreviaAsync)
            .RequireRateLimiting(LimiteDeSolicitudes.VistaPrevia)
            .WithSummary("Calcula el reporte y devuelve los primeros renglones, sus subtotales, el total y la gráfica.")
            .Produces<VistaPreviaDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        grupo.MapPost("/pdf", (DefinicionReporte? definicion, ServicioDeReportes servicio, CupoDeExportaciones cupo, HttpContext http) =>
                ExportarAsync(definicion, cupo, http, servicio.PdfAsync))
            .RequireRateLimiting(LimiteDeSolicitudes.Exportar)
            .WithSummary("El reporte en PDF.")
            .Produces(StatusCodes.Status200OK, contentType: "application/pdf")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        grupo.MapPost("/excel", (DefinicionReporte? definicion, ServicioDeReportes servicio, CupoDeExportaciones cupo, HttpContext http) =>
                ExportarAsync(definicion, cupo, http, servicio.ExcelAsync))
            .RequireRateLimiting(LimiteDeSolicitudes.Exportar)
            .WithSummary("El reporte en un libro de Excel (.xlsx).")
            .Produces(StatusCodes.Status200OK, contentType: "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
    }

    private static async Task<IResult> VistaPreviaAsync(
        DefinicionReporte? definicion, ServicioDeReportes servicio, CancellationToken cancelacion)
    {
        var resultado = ValidadorDeDefinicion.Validar(definicion);
        return resultado.Reporte is { } reporte
            ? Results.Ok(await servicio.VistaPreviaAsync(reporte, cancelacion))
            : NoValida(resultado);
    }

    private static async Task<IResult> ExportarAsync(
        DefinicionReporte? definicion,
        CupoDeExportaciones cupo,
        HttpContext http,
        Func<Reporte, CancellationToken, Task<Archivo>> exportar)
    {
        var resultado = ValidadorDeDefinicion.Validar(definicion);
        if (resultado.Reporte is not { } reporte)
        {
            return NoValida(resultado);
        }

        using var lugar = cupo.Tomar();
        if (lugar is null)
        {
            http.Response.Headers.RetryAfter = "3";
            return Results.Problem(
                detail: "Se están generando todos los archivos que se permiten a la vez. Inténtalo en unos segundos.",
                statusCode: StatusCodes.Status429TooManyRequests);
        }

        var archivo = await exportar(reporte, http.RequestAborted);
        http.Response.Headers.CacheControl = "no-store";
        return Results.File(archivo.Contenido, archivo.Tipo, archivo.Nombre);
    }

    private static IResult NoValida(ResultadoDeValidacion resultado) =>
        Results.ValidationProblem(
            new Dictionary<string, string[]>(resultado.Errores),
            title: "Revisa la definición del reporte",
            detail: resultado.Errores.Values.FirstOrDefault()?.FirstOrDefault());
}
