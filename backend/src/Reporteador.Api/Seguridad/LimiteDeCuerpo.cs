using Microsoft.Extensions.Options;

namespace Reporteador.Api.Seguridad;

/// <summary>
/// Tope del JSON de una definición: 413 si pesa más de <c>Limites:DefinicionMaximaBytes</c>. Con <c>Content-Length</c> se
/// decide sin leer nada; un cuerpo sin longitud se lee hasta el tope y se rechaza si lo pasa.
/// </summary>
internal sealed class LimiteDeCuerpo(RequestDelegate siguiente)
{
    public static bool Aplica(HttpContext contexto) =>
        HttpMethods.IsPost(contexto.Request.Method) && contexto.Request.Path.StartsWithSegments("/api/reportes");

    public async Task InvokeAsync(HttpContext contexto, IOptions<LimitesOptions> opciones)
    {
        var limite = opciones.Value.DefinicionMaximaBytes;
        var peticion = contexto.Request;

        if (peticion.ContentLength > limite)
        {
            await DemasiadoGrande(contexto, limite);
            return;
        }

        if (peticion.ContentLength is null)
        {
            var cuerpo = await LeerConTopeAsync(peticion.Body, limite, contexto.RequestAborted);
            if (cuerpo is null)
            {
                await DemasiadoGrande(contexto, limite);
                return;
            }

            peticion.Body = cuerpo;
        }

        await siguiente(contexto);
    }

    private static async Task<MemoryStream?> LeerConTopeAsync(Stream origen, int limite, CancellationToken cancelacion)
    {
        var memoria = new MemoryStream();
        var buffer = new byte[4 * 1024];
        int leidos;
        while ((leidos = await origen.ReadAsync(buffer, cancelacion)) > 0)
        {
            if (memoria.Length + leidos > limite)
            {
                await memoria.DisposeAsync();
                return null;
            }

            memoria.Write(buffer, 0, leidos);
        }

        memoria.Position = 0;
        return memoria;
    }

    private static Task DemasiadoGrande(HttpContext contexto, int limite) =>
        Results.Problem(
                title: "El contenido es demasiado grande",
                detail: $"La definición pesa más de {limite / 1024} KB: un reporte normal ocupa menos de 2 KB.",
                statusCode: StatusCodes.Status413PayloadTooLarge)
            .ExecuteAsync(contexto);
}
