using System.Text.Json;
using System.Text.Json.Serialization;
using Reporteador.Api;
using Reporteador.Api.Errores;
using Reporteador.Api.Origenes;
using Reporteador.Api.Reportes;
using Reporteador.Api.Seguridad;
using Reporteador.Datos;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(kestrel =>
{
    // Sin "Server: Kestrel". El tope es un respaldo: lo más grande que se envía es una definición de 32 KB.
    kestrel.AddServerHeader = false;
    kestrel.Limits.MaxRequestBodySize = 256 * 1024;
});

var cadenaDeConexion = builder.Configuration.GetConnectionString("Reportes")
    ?? throw new InvalidOperationException("Falta la cadena de conexión ConnectionStrings:Reportes.");
builder.Services.AddDatosDeReportes(cadenaDeConexion);
if (builder.Configuration.GetValue("Datos:SembrarAlIniciar", true))
{
    builder.Services.AddHostedService<SembradoAlIniciar>();
}

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ServicioDeReportes>();
builder.Services.AddSingleton<CupoDeExportaciones>();
builder.Services.AddSingleton<CatalogoPublico>();

builder.Services.ConfigureHttpJsonOptions(opciones =>
{
    opciones.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    // Las opciones como texto ("resumen", "ponderado"), no como números.
    opciones.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
});

// Un JSON mal formado debe dar el mismo 400 en cualquier entorno (por omisión, en Development lanza la excepción).
builder.Services.Configure<RouteHandlerOptions>(opciones => opciones.ThrowOnBadRequest = false);
builder.Services.AddProblemasEnEspanol();
builder.Services.AddExceptionHandler<ManejadorDeErrores>();
builder.Services.AddLimiteDeSolicitudes();
builder.Services.AddOpenApi();

var app = builder.Build();

// Primero el registro, para que vea el estado final; después los errores en español y los límites, antes de leer nada.
app.UseMiddleware<RegistroDeSolicitudes>();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseRateLimiter();
app.UseWhen(LimiteDeCuerpo.Aplica, rama => rama.UseMiddleware<LimiteDeCuerpo>());

// La documentación vive bajo /api para que nginx la sirva junto con el resto de la API.
// Sin la barra de herramientas, el asistente ni el botón del cliente de Scalar: llevan a sus servicios y a publicidad.
// Probar las peticiones desde la propia página sigue disponible.
app.MapOpenApi("/api/openapi/{documentName}.json");
app.MapScalarApiReference("/api/scalar", opciones => opciones
    .WithTitle("Reporteador: API")
    .WithOpenApiRoutePattern("/api/openapi/{documentName}.json")
    .HideDeveloperTools()
    .DisableAgent()
    .HideClientButton());

app.MapGet("/api/health", () => Results.Ok(new { estado = "ok" }))
    .WithTags("Salud")
    .WithSummary("Responde ok cuando la API ya arrancó y los datos están cargados.");
app.MapOrigenes();
app.MapReportes();

app.Run();

// Para que las pruebas de integración arranquen la API con WebApplicationFactory<Program>.
public partial class Program;
