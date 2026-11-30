using System.Net;
using System.Net.Http.Json;
using System.Text;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.Validation;
using Reporteador.Core.Ejemplos;

namespace Reporteador.IntegrationTests;

[Collection(ColeccionDeApi.Nombre)]
public sealed class ExportacionApiTests(ApiFactory api)
{
    public static TheoryData<string> Ejemplos() => [.. EjemplosDeReporte.Todos.Select(e => e.Clave)];

    [Theory]
    [MemberData(nameof(Ejemplos))]
    public async Task Cada_ejemplo_sale_en_PDF(string clave)
    {
        using var cliente = api.CreateClient();

        var respuesta = await ApiFactory.PostAsync(cliente, "/api/reportes/pdf", EjemplosDeReporte.Buscar(clave)!.Definicion);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("application/pdf", respuesta.Content.Headers.ContentType!.MediaType);
        Assert.Equal("attachment", respuesta.Content.Headers.ContentDisposition!.DispositionType);
        Assert.EndsWith(".pdf", respuesta.Content.Headers.ContentDisposition.FileName!.Trim('"'));
        Assert.True(respuesta.Headers.CacheControl!.NoStore);
        var contenido = await respuesta.Content.ReadAsByteArrayAsync();
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(contenido, 0, 5));
        Assert.True(contenido.Length > 10_000);
    }

    [Theory]
    [MemberData(nameof(Ejemplos))]
    public async Task Cada_ejemplo_sale_en_un_Excel_valido(string clave)
    {
        using var cliente = api.CreateClient();

        var respuesta = await ApiFactory.PostAsync(cliente, "/api/reportes/excel", EjemplosDeReporte.Buscar(clave)!.Definicion);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal(
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            respuesta.Content.Headers.ContentType!.MediaType);
        Assert.EndsWith(".xlsx", respuesta.Content.Headers.ContentDisposition!.FileName!.Trim('"'));
        using var memoria = new MemoryStream(await respuesta.Content.ReadAsByteArrayAsync());
        using var libro = SpreadsheetDocument.Open(memoria, false);
        Assert.Empty(new OpenXmlValidator(FileFormatVersions.Microsoft365).Validate(libro));
        Assert.Contains(libro.WorkbookPart!.Workbook!.Descendants<Sheet>(), h => h.Name == "Reporte");
    }

    [Fact]
    public async Task El_Excel_completo_de_ventas_se_escribe_y_cumple_el_esquema()
    {
        using var cliente = api.CreateClient();
        cliente.Timeout = TimeSpan.FromMinutes(2);
        var definicion = new
        {
            titulo = "Todas las ventas",
            origen = "ventas",
            grupos = new[] { new { campo = "sucursal" } },
            columnas = new object[]
            {
                new { campo = "fecha" }, new { campo = "folio" }, new { campo = "producto" },
                new { campo = "cantidad", agregacion = "suma" }, new { campo = "total", agregacion = "suma" },
            },
        };

        var respuesta = await cliente.PostAsJsonAsync("/api/reportes/excel", definicion);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        using var memoria = new MemoryStream(await respuesta.Content.ReadAsByteArrayAsync());
        using var libro = SpreadsheetDocument.Open(memoria, false);
        var hoja = libro.WorkbookPart!.WorksheetParts.First(p => p.Worksheet!.Descendants<AutoFilter>().Any());
        var filas = hoja.Worksheet!.Descendants<Row>().Count();
        Assert.True(filas > await api.ConsultarAsync<long>("SELECT count(*) FROM v_ventas"));
        Assert.Empty(new OpenXmlValidator(FileFormatVersions.Microsoft365).Validate(libro).Take(3));
    }
}
