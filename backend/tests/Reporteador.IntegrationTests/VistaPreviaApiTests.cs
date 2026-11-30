using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Reporteador.Core.Catalogo;
using Reporteador.Core.Definicion;
using Reporteador.Core.Ejemplos;
using Reporteador.Core.Formato;

namespace Reporteador.IntegrationTests;

[Collection(ColeccionDeApi.Nombre)]
public sealed class VistaPreviaApiTests(ApiFactory api)
{
    private async Task<JsonElement> VistaPreviaAsync(DefinicionReporte definicion)
    {
        using var cliente = api.CreateClient();
        var respuesta = await ApiFactory.PostAsync(cliente, "/api/reportes/vista-previa", definicion);
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        return await respuesta.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static string?[] Total(JsonElement vista) =>
    [
        .. vista.GetProperty("renglones").EnumerateArray()
            .Last(r => r.GetProperty("tipo").GetString() == "total")
            .GetProperty("celdas").EnumerateArray()
            .Select(c => c.GetString()),
    ];

    private static string Moneda(decimal valor) => FormatoEsMx.Numero(valor, TipoDato.Moneda);

    [Fact]
    public async Task Los_totales_del_resumen_coinciden_con_SQL_directo()
    {
        var vista = await VistaPreviaAsync(EjemplosDeReporte.Buscar("ventas-por-region")!.Definicion);

        const string desde = "FROM v_ventas WHERE fecha BETWEEN '2026-01-01' AND '2026-11-30' AND estatus <> 'Cancelado'";
        var total = await api.ConsultarAsync<decimal>($"SELECT sum(total) {desde}");
        var utilidad = await api.ConsultarAsync<decimal>($"SELECT sum(utilidad) {desde}");
        var margen = await api.ConsultarAsync<decimal>($"SELECT round(sum(utilidad) / sum(subtotal), 10) {desde}");

        var esperado = new string?[] { null, Moneda(total), Moneda(utilidad), FormatoEsMx.Numero(margen, TipoDato.Porcentaje) };
        Assert.Equal(esperado, Total(vista));
        Assert.Equal(25, vista.GetProperty("filas").GetInt32());
        Assert.Equal(5, vista.GetProperty("grafica").GetProperty("puntos").GetArrayLength());
        Assert.True(vista.GetProperty("pdf").GetProperty("disponible").GetBoolean());
    }

    [Fact]
    public async Task El_detalle_se_trunca_pero_los_totales_son_de_todos_los_renglones()
    {
        var definicion = new DefinicionReporte
        {
            Titulo = "Todo",
            Origen = "ventas",
            Columnas = [new("folio"), new("total", Agregacion.Suma)],
        };

        var vista = await VistaPreviaAsync(definicion);

        Assert.Equal(await api.ConsultarAsync<long>("SELECT count(*) FROM v_ventas"), vista.GetProperty("filas").GetInt64());
        Assert.Equal(200, vista.GetProperty("filasMostradas").GetInt32());
        Assert.True(vista.GetProperty("truncada").GetBoolean());
        Assert.False(vista.GetProperty("pdf").GetProperty("disponible").GetBoolean());
        Assert.True(vista.GetProperty("excel").GetProperty("disponible").GetBoolean());
        Assert.Equal(Moneda(await api.ConsultarAsync<decimal>("SELECT sum(total) FROM v_ventas")), Total(vista)[1]);
    }

    [Theory]
    [InlineData("productos", "existencia")]
    [InlineData("clientes", "compras")]
    [InlineData("pedidos", "total")]
    public async Task Cada_origen_suma_igual_que_la_base(string origen, string campo)
    {
        var vista = await VistaPreviaAsync(new DefinicionReporte
        {
            Titulo = "Suma",
            Origen = origen,
            Columnas = [new(campo, Agregacion.Suma)],
        });

        var suma = Convert.ToDecimal(
            await api.ConsultarAsync<object>($"SELECT sum({campo}) FROM v_{origen}"), CultureInfo.InvariantCulture);
        var tipo = CatalogoDeOrigenes.Buscar(origen)!.Buscar(campo)!.Tipo;
        Assert.Equal(FormatoEsMx.Numero(suma, tipo), Total(vista)[0]);
    }

    [Fact]
    public async Task Los_comodines_y_las_comillas_del_filtro_se_buscan_como_texto()
    {
        var definicion = new DefinicionReporte
        {
            Titulo = "Búsqueda",
            Origen = "ventas",
            Columnas = [new("cliente")],
            Filtros = [new("cliente", Operador.Contiene, ["%"])],
        };

        Assert.Equal(0, (await VistaPreviaAsync(definicion)).GetProperty("filas").GetInt32());

        var inyeccion = definicion with { Filtros = [new("cliente", Operador.Igual, ["x' OR '1'='1'; DELETE FROM partidas; --"])] };
        Assert.Equal(0, (await VistaPreviaAsync(inyeccion)).GetProperty("filas").GetInt32());
        Assert.True(await api.ConsultarAsync<long>("SELECT count(*) FROM partidas") > 30_000);
    }

    [Fact]
    public async Task Filtrar_por_lista_numero_y_fecha_cuenta_igual_que_la_base()
    {
        var definicion = new DefinicionReporte
        {
            Titulo = "Filtros",
            Origen = "ventas",
            Columnas = [new("folio")],
            Filtros =
            [
                new("region", Operador.EnLista, ["Centro", "Sureste"]),
                new("margen", Operador.MayorOIgual, ["35"]),
                new("cantidad", Operador.Entre, ["2", "10"]),
                new("mes", Operador.Igual, ["2026-03"]),
                new("producto", Operador.EmpiezaCon, ["papel"]),
            ],
        };

        var vista = await VistaPreviaAsync(definicion);

        var esperado = await api.ConsultarAsync<long>(
            "SELECT count(*) FROM v_ventas WHERE region IN ('Centro', 'Sureste') AND margen >= 0.35 " +
            "AND cantidad BETWEEN 2 AND 10 AND mes = '2026-03-01' AND producto ILIKE 'papel%'");
        Assert.Equal(esperado, vista.GetProperty("filas").GetInt64());
        Assert.True(esperado > 0, "El filtro de la prueba debe encontrar algo.");
    }
}
