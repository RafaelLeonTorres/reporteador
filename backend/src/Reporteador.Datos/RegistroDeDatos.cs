using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Reporteador.Datos.Consultas;
using Reporteador.Datos.Modelo;
using Reporteador.Datos.Siembra;

namespace Reporteador.Datos;

public static class RegistroDeDatos
{
    public static IServiceCollection AddDatosDeReportes(this IServiceCollection servicios, string cadenaDeConexion)
    {
        servicios.AddSingleton(_ => NpgsqlDataSource.Create(cadenaDeConexion));
        servicios.AddDbContext<ReportesDbContext>((proveedor, opciones) =>
            opciones.UseNpgsql(proveedor.GetRequiredService<NpgsqlDataSource>()));
        servicios.AddScoped<Sembrador>();
        servicios.AddSingleton<LectorDeReportes>();
        return servicios;
    }
}
