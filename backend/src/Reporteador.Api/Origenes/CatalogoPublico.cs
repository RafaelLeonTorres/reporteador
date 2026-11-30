using Reporteador.Core.Catalogo;
using Reporteador.Datos.Consultas;

namespace Reporteador.Api.Origenes;

public sealed record CampoPublico(
    string Clave,
    string Titulo,
    TipoDato Tipo,
    bool Agrupable,
    IReadOnlyList<Agregacion> Agregaciones,
    Agregacion? AgregacionSugerida,
    IReadOnlyList<Operador> Operadores,
    OrigenDeValores Valores,
    IReadOnlyList<string>? Opciones);

public sealed record OrigenPublico(string Clave, string Titulo, string Descripcion, IReadOnlyList<CampoPublico> Campos);

/// <summary>El periodo que cubren los datos.</summary>
public sealed record PeriodoDeDatos(DateOnly Desde, DateOnly Hasta);

public sealed record CatalogoDto(IReadOnlyList<OrigenPublico> Origenes, PeriodoDeDatos Periodo);

/// <summary>
/// El catálogo con las opciones de cada filtro de lista. Los datos no cambian después de sembrarse, así que se lee una vez
/// y se guarda.
/// </summary>
internal sealed class CatalogoPublico(LectorDeReportes lector) : IDisposable
{
    private readonly SemaphoreSlim _candado = new(1);
    private CatalogoDto? _catalogo;

    public async Task<CatalogoDto> ObtenerAsync(CancellationToken cancelacion)
    {
        if (_catalogo is { } listo)
        {
            return listo;
        }

        await _candado.WaitAsync(cancelacion);
        try
        {
            return _catalogo ??= await LeerAsync(cancelacion);
        }
        finally
        {
            _candado.Release();
        }
    }

    public void Dispose() => _candado.Dispose();

    private async Task<CatalogoDto> LeerAsync(CancellationToken cancelacion)
    {
        var origenes = new List<OrigenPublico>();
        foreach (var origen in CatalogoDeOrigenes.Todos)
        {
            var campos = new List<CampoPublico>();
            foreach (var campo in origen.Campos)
            {
                var opciones = campo.Valores == OrigenDeValores.Lista
                    ? await lector.OpcionesAsync(origen, campo, cancelacion)
                    : null;
                campos.Add(new CampoPublico(
                    campo.Clave, campo.Titulo, campo.Tipo, campo.Agrupable, campo.Agregaciones, campo.AgregacionSugerida,
                    campo.Operadores, campo.Valores, opciones));
            }

            origenes.Add(new OrigenPublico(origen.Clave, origen.Titulo, origen.Descripcion, campos));
        }

        var (desde, hasta) = await lector.RangoDeFechasAsync(cancelacion);
        return new CatalogoDto(origenes, new PeriodoDeDatos(desde, hasta));
    }
}
