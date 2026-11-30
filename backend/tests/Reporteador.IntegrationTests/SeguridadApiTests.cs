using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Options;
using Reporteador.Api.Seguridad;

namespace Reporteador.IntegrationTests;

[Collection(ColeccionDeApi.Nombre)]
public sealed class SeguridadApiTests(ApiFactory api) : IDisposable
{
    private readonly List<WebApplicationFactory<Program>> _copias = [];

    private static readonly object Sencillo = new
    {
        titulo = "Prueba",
        origen = "ventas",
        columnas = new[] { new { campo = "folio" } },
        filtros = new[] { new { campo = "fecha", operador = "igual", valores = new[] { "2026-11-30" } } },
    };

    /// <summary>La misma API (y base) con otra configuración, sin volver a sembrar.</summary>
    private HttpClient Con(params (string Clave, string Valor)[] cambios)
    {
        var copia = api.WithWebHostBuilder(constructor =>
        {
            constructor.UseSetting("Datos:SembrarAlIniciar", "false");
            foreach (var (clave, valor) in cambios)
            {
                constructor.UseSetting($"Limites:{clave}", valor);
            }
        });
        _copias.Add(copia);
        return copia.CreateClient();
    }

    public void Dispose()
    {
        foreach (var copia in _copias)
        {
            copia.Dispose();
        }
    }

    private static async Task<JsonElement> ProblemaAsync(HttpResponseMessage respuesta, HttpStatusCode estado)
    {
        Assert.Equal(estado, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType!.MediaType);
        return await respuesta.Content.ReadFromJsonAsync<JsonElement>();
    }

    [Fact]
    public async Task Una_definicion_incorrecta_se_explica_campo_por_campo()
    {
        using var cliente = api.CreateClient();

        var respuesta = await cliente.PostAsJsonAsync("/api/reportes/vista-previa", new
        {
            titulo = "",
            origen = "ventas",
            columnas = new[] { new { campo = "total; DROP" } },
        });

        var problema = await ProblemaAsync(respuesta, HttpStatusCode.BadRequest);
        Assert.Equal("Revisa la definición del reporte", problema.GetProperty("title").GetString());
        var errores = problema.GetProperty("errors");
        Assert.True(errores.TryGetProperty("titulo", out _));
        Assert.True(errores.TryGetProperty("columnas[0].campo", out _));
    }

    [Theory]
    [InlineData("{\"titulo\": \"x\",", "El cuerpo no es un JSON válido")]
    [InlineData("{\"modo\": \"pivote\"}", "Ese valor no es una de las opciones.")]
    [InlineData("[1, 2]", "El cuerpo debe ser un objeto JSON")]
    public async Task Un_JSON_mal_hecho_se_explica_en_espanol(string json, string mensaje)
    {
        using var cliente = api.CreateClient();

        var respuesta = await cliente.PostAsync(
            "/api/reportes/vista-previa", new StringContent(json, Encoding.UTF8, "application/json"));

        var problema = await ProblemaAsync(respuesta, HttpStatusCode.BadRequest);
        Assert.Contains(mensaje, problema.GetRawText());
    }

    [Fact]
    public async Task Sin_JSON_responde_415()
    {
        using var cliente = api.CreateClient();

        var respuesta = await cliente.PostAsync("/api/reportes/pdf", new StringContent("<a/>", Encoding.UTF8, "application/xml"));

        await ProblemaAsync(respuesta, HttpStatusCode.UnsupportedMediaType);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Una_definicion_enorme_responde_413_con_o_sin_longitud(bool conLongitud)
    {
        using var cliente = api.CreateClient();
        var grande = "{\"titulo\":\"" + new string('a', 40_000) + "\"}";
        HttpContent contenido = conLongitud
            ? new StringContent(grande, Encoding.UTF8, "application/json")
            : new StreamContent(new SinLongitud(Encoding.UTF8.GetBytes(grande)))
            {
                Headers = { ContentType = new MediaTypeHeaderValue("application/json") },
            };

        var respuesta = await cliente.PostAsync("/api/reportes/vista-previa", contenido);

        var problema = await ProblemaAsync(respuesta, HttpStatusCode.RequestEntityTooLarge);
        Assert.Contains("32 KB", problema.GetProperty("detail").GetString());
    }

    [Theory]
    [InlineData("pdf", "FilasPdf", "el PDF")]
    [InlineData("excel", "FilasExcel", "el Excel")]
    public async Task Un_reporte_con_demasiados_renglones_responde_422(string salida, string limite, string nombre)
    {
        using var cliente = Con((limite, "2"));

        var respuesta = await cliente.PostAsJsonAsync($"/api/reportes/{salida}", Sencillo);

        var problema = await ProblemaAsync(respuesta, HttpStatusCode.UnprocessableEntity);
        var detalle = problema.GetProperty("detail").GetString()!;
        Assert.Contains($"{nombre} admite hasta 2", detalle);
        Assert.Equal("No se puede generar ese reporte", problema.GetProperty("title").GetString());
    }

    [Fact]
    public async Task Al_pasarse_del_limite_responde_429_con_Retry_After()
    {
        using var cliente = Con(("Solicitudes:Exportar", "2"));

        for (var i = 0; i < 2; i++)
        {
            Assert.Equal(HttpStatusCode.OK, (await cliente.PostAsJsonAsync("/api/reportes/excel", Sencillo)).StatusCode);
        }

        var respuesta = await cliente.PostAsJsonAsync("/api/reportes/excel", Sencillo);
        var problema = await ProblemaAsync(respuesta, HttpStatusCode.TooManyRequests);
        Assert.True(respuesta.Headers.RetryAfter!.Delta > TimeSpan.Zero);
        Assert.Equal("Demasiadas solicitudes", problema.GetProperty("title").GetString());

        // La vista previa tiene su propia cubeta.
        Assert.Equal(HttpStatusCode.OK, (await cliente.PostAsJsonAsync("/api/reportes/vista-previa", Sencillo)).StatusCode);
    }

    [Fact]
    public void El_cupo_de_exportaciones_no_hace_fila()
    {
        using var cupo = new CupoDeExportaciones(Options.Create(new LimitesOptions { ExportacionesSimultaneas = 1 }));

        var primero = cupo.Tomar();
        Assert.NotNull(primero);
        Assert.Null(cupo.Tomar());

        primero.Dispose();
        primero.Dispose();
        using var segundo = cupo.Tomar();
        Assert.NotNull(segundo);
        Assert.Null(cupo.Tomar());
    }

    [Theory]
    [InlineData("10.1.2.3", "10.1.2.3")]
    [InlineData("::ffff:10.1.2.3", "10.1.2.3")]
    [InlineData("2001:db8:1:2:aaaa:bbbb:cccc:dddd", "2001:db8:1:2::/64")]
    public void La_clave_del_limite_agrupa_IPv6_por_su_prefijo(string ip, string clave) =>
        Assert.Equal(clave, LimiteDeSolicitudes.ClaveDeCliente(IPAddress.Parse(ip)));

    [Fact]
    public async Task La_documentacion_de_la_API_responde()
    {
        using var cliente = api.CreateClient();

        var openapi = await cliente.GetStringAsync("/api/openapi/v1.json");

        Assert.Contains("/api/reportes/vista-previa", openapi);
        Assert.Contains("/api/origenes/{origen}/campos/{campo}/valores", openapi);
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/api/scalar")).StatusCode);
    }

    [Fact]
    public async Task Los_origenes_traen_opciones_periodo_y_sugerencias()
    {
        using var cliente = api.CreateClient();

        var catalogo = await cliente.GetFromJsonAsync<JsonElement>("/api/origenes");
        var ventas = catalogo.GetProperty("origenes")[0];
        var estatus = ventas.GetProperty("campos").EnumerateArray().Single(c => c.GetProperty("clave").GetString() == "estatus");
        Assert.Equal(
            ["Cancelado", "Entregado", "Pendiente"],
            estatus.GetProperty("opciones").EnumerateArray().Select(o => o.GetString()));
        Assert.Equal("2025-01-02", catalogo.GetProperty("periodo").GetProperty("desde").GetString());

        var sugerencias = await cliente.GetFromJsonAsync<string[]>("/api/origenes/ventas/campos/producto/valores?q=papel");
        Assert.NotEmpty(sugerencias!);
        Assert.All(sugerencias!, s => Assert.Contains("papel", s, StringComparison.OrdinalIgnoreCase));

        var comodines = await cliente.GetFromJsonAsync<string[]>("/api/origenes/ventas/campos/producto/valores?q=%25%25");
        Assert.Empty(comodines!);

        await ProblemaAsync(await cliente.GetAsync("/api/origenes/ventas/campos/total/valores"), HttpStatusCode.NotFound);
        await ProblemaAsync(await cliente.GetAsync("/api/no-existe"), HttpStatusCode.NotFound);
    }

    /// <summary>Un cuerpo que no dice cuánto mide, como un envío en trozos.</summary>
    private sealed class SinLongitud(byte[] datos) : MemoryStream(datos)
    {
        public override bool CanSeek => false;

        public override long Length => throw new NotSupportedException();
    }
}
