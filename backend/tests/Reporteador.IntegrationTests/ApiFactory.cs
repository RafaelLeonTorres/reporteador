using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Reporteador.IntegrationTests;

/// <summary>La API real contra un PostgreSQL 18 desechable (necesita Docker), sembrado como al arrancar de verdad.</summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18").Build();

    public static JsonSerializerOptions Json { get; } = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public string CadenaDeConexion => _postgres.GetConnectionString();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // UseSetting y no ConfigureAppConfiguration: Program.cs lee la cadena de conexión antes de que se apliquen los
        // cambios de ConfigureAppConfiguration.
        builder.UseSetting("ConnectionStrings:Reportes", _postgres.GetConnectionString());
        builder.UseSetting("Logging:LogLevel:Default", "Warning");

        // Límites altos: las pruebas del 429 los bajan en su propia copia.
        foreach (var cubeta in new[] { "VistaPrevia", "Exportar", "Consultar", "Global" })
        {
            builder.UseSetting($"Limites:Solicitudes:{cubeta}", "1000000");
        }

        builder.UseSetting("FORWARDEDHEADERS_ENABLED", "true");
    }

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        // Arranca la API una vez, con su siembra, antes de las pruebas.
        _ = Server;
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    /// <summary>Un valor de la base, directo con SQL, para comparar con lo que responde la API.</summary>
    public async Task<T> ConsultarAsync<T>(string sql)
    {
        await using var fuente = NpgsqlDataSource.Create(CadenaDeConexion);
        await using var comando = fuente.CreateCommand(sql);
        return (T)(await comando.ExecuteScalarAsync())!;
    }

    public static Task<HttpResponseMessage> PostAsync(HttpClient cliente, string ruta, object cuerpo) =>
        cliente.PostAsJsonAsync(ruta, cuerpo, Json);
}

[CollectionDefinition(Nombre)]
public sealed class ColeccionDeApi : ICollectionFixture<ApiFactory>
{
    public const string Nombre = "api";
}
