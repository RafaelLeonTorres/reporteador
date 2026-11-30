using Reporteador.Api.Seguridad;
using Reporteador.Core.Catalogo;
using Reporteador.Core.Definicion;
using Reporteador.Core.Ejemplos;
using Reporteador.Datos.Consultas;

namespace Reporteador.Api.Origenes;

internal static class EndpointsOrigenes
{
    private const int SugerenciasMaximas = 20;

    public static void MapOrigenes(this IEndpointRouteBuilder rutas)
    {
        var grupo = rutas.MapGroup("/api").WithTags("Catálogo").RequireRateLimiting(LimiteDeSolicitudes.Consultar);

        grupo.MapGet("/origenes", async (CatalogoPublico catalogo, CancellationToken cancelacion) =>
                await catalogo.ObtenerAsync(cancelacion))
            .WithSummary("Los orígenes de datos con sus campos, agregaciones, operadores y las opciones de los filtros.");

        grupo.MapGet("/origenes/{origen}/campos/{campo}/valores", SugerenciasAsync)
            .WithSummary("Hasta 20 valores de un campo que contienen el texto, para escribir filtros.")
            .Produces<IReadOnlyList<string>>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        grupo.MapGet("/ejemplos", () => EjemplosDeReporte.Todos)
            .WithSummary("Reportes de ejemplo listos para cargar.");
    }

    private static async Task<IResult> SugerenciasAsync(
        string origen, string campo, string? q, LectorDeReportes lector, CancellationToken cancelacion)
    {
        var encontrado = CatalogoDeOrigenes.Buscar(origen);
        var columna = encontrado?.Buscar(campo);
        if (encontrado is null || columna is null || columna.Tipo != TipoDato.Texto)
        {
            return Results.Problem(detail: "Ese campo no existe o no es de texto.", statusCode: StatusCodes.Status404NotFound);
        }

        var texto = ValidadorDeDefinicion.Limpiar(q);
        if (texto.Length > ValidadorDeDefinicion.LargoDeValor)
        {
            return Results.ValidationProblem(
                new Dictionary<string, string[]> { ["q"] = [$"Escribe hasta {ValidadorDeDefinicion.LargoDeValor} caracteres."] },
                title: "La búsqueda es demasiado larga");
        }

        return Results.Ok(await lector.SugerenciasAsync(encontrado, columna, texto, SugerenciasMaximas, cancelacion));
    }
}
