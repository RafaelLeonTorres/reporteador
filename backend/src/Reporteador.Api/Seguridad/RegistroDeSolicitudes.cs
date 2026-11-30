using System.Diagnostics;

namespace Reporteador.Api.Seguridad;

/// <summary>
/// Un renglón por solicitud con lo mínimo para operar la API: método, ruta (sin la consulta), estado y duración. Nunca el
/// cuerpo, las cabeceras, la consulta ni la IP. <c>/api/health</c> no se registra, porque Docker lo consulta cada rato.
/// </summary>
internal sealed class RegistroDeSolicitudes(RequestDelegate siguiente, ILogger<RegistroDeSolicitudes> registro)
{
    public async Task InvokeAsync(HttpContext contexto)
    {
        if (contexto.Request.Path.StartsWithSegments("/api/health"))
        {
            await siguiente(contexto);
            return;
        }

        var inicio = Stopwatch.GetTimestamp();
        try
        {
            await siguiente(contexto);
        }
        finally
        {
            registro.LogInformation(
                "{Metodo} {Ruta} -> {Estado} en {Milisegundos:0} ms",
                contexto.Request.Method,
                contexto.Request.Path.Value,
                contexto.Response.StatusCode,
                Stopwatch.GetElapsedTime(inicio).TotalMilliseconds);
        }
    }
}
