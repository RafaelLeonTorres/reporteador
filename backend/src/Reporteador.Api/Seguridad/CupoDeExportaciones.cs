using Microsoft.Extensions.Options;

namespace Reporteador.Api.Seguridad;

/// <summary>
/// Generar un archivo gasta procesador y memoria: a lo más <c>Limites:ExportacionesSimultaneas</c> a la vez en toda la
/// API. Con todos los lugares ocupados la solicitud no espera en fila: recibe 429 y el cliente reintenta.
/// </summary>
internal sealed class CupoDeExportaciones(IOptions<LimitesOptions> opciones) : IDisposable
{
    private readonly SemaphoreSlim _lugares = new(Math.Max(1, opciones.Value.ExportacionesSimultaneas));

    /// <summary>El lugar, para soltarlo con <c>using</c>; nulo si no hay.</summary>
    public IDisposable? Tomar() => _lugares.Wait(0) ? new Lugar(_lugares) : null;

    public void Dispose() => _lugares.Dispose();

    private sealed class Lugar(SemaphoreSlim lugares) : IDisposable
    {
        private bool _suelto;

        public void Dispose()
        {
            if (!_suelto)
            {
                _suelto = true;
                lugares.Release();
            }
        }
    }
}
