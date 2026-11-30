using Reporteador.Datos.Siembra;

namespace Reporteador.Api;

/// <summary>Antes de atender solicitudes, la base queda migrada y con los datos ficticios.</summary>
internal sealed class SembradoAlIniciar(IServiceScopeFactory ambitos) : IHostedService
{
    public async Task StartAsync(CancellationToken cancelacion)
    {
        await using var ambito = ambitos.CreateAsyncScope();
        await ambito.ServiceProvider.GetRequiredService<Sembrador>().SembrarAsync(cancelacion);
    }

    public Task StopAsync(CancellationToken cancelacion) => Task.CompletedTask;
}
