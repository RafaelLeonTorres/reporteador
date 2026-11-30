using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Reporteador.Core.Catalogo;
using Reporteador.Core.Consulta;
using Reporteador.Datos.Consultas;
using Reporteador.Datos.Generacion;
using Reporteador.Datos.Siembra;

namespace Reporteador.IntegrationTests;

[Collection(ColeccionDeApi.Nombre)]
public sealed class DatosTests(ApiFactory api)
{
    [Fact]
    public async Task La_siembra_carga_los_datos_del_generador()
    {
        var datos = GeneradorDeDatos.Generar();

        Assert.Equal(datos.Pedidos.Count, await api.ConsultarAsync<long>("SELECT count(*) FROM pedidos"));
        Assert.Equal(datos.Partidas.Count, await api.ConsultarAsync<long>("SELECT count(*) FROM partidas"));
        Assert.Equal(datos.Partidas.Sum(p => p.Total), await api.ConsultarAsync<decimal>("SELECT sum(total) FROM v_ventas"));
        Assert.Equal(GeneradorDeDatos.Version, await api.ConsultarAsync<string>("SELECT version FROM siembra"));
    }

    [Fact]
    public async Task Sembrar_otra_vez_no_hace_nada()
    {
        await using var ambito = api.Services.CreateAsyncScope();
        var sembrador = ambito.ServiceProvider.GetRequiredService<Sembrador>();

        Assert.False(await sembrador.SembrarAsync());
    }

    [Fact]
    public async Task Las_vistas_tienen_todas_las_columnas_del_catalogo_con_un_tipo_compatible()
    {
        await using var fuente = NpgsqlDataSource.Create(api.CadenaDeConexion);
        foreach (var origen in CatalogoDeOrigenes.Todos)
        {
            await using var comando = fuente.CreateCommand($"SELECT * FROM {origen.Vista} LIMIT 0");
            await using var lector = await comando.ExecuteReaderAsync();
            var columnas = Enumerable.Range(0, lector.FieldCount).ToDictionary(lector.GetName, lector.GetDataTypeName);

            Assert.Contains("id", columnas.Keys);
            foreach (var campo in origen.Campos)
            {
                Assert.True(columnas.TryGetValue(campo.Clave, out var tipo), $"{origen.Vista} no tiene {campo.Clave}");
                var compatible = campo.Tipo switch
                {
                    TipoDato.Texto => tipo == "text",
                    TipoDato.Fecha or TipoDato.Mes => tipo == "date",
                    TipoDato.Entero => tipo is "integer" or "bigint",
                    // Npgsql escribe la precisión cuando la columna la tiene: "numeric(12, 2)".
                    _ => tipo.StartsWith("numeric", StringComparison.Ordinal),
                };
                Assert.True(compatible, $"{origen.Vista}.{campo.Clave} es {tipo} y el catálogo dice {campo.Tipo}");

                if (campo.Razon is { } razon)
                {
                    Assert.Contains(razon.Numerador, columnas.Keys);
                    Assert.Contains(razon.Denominador, columnas.Keys);
                }
            }
        }
    }

    [Fact]
    public async Task Los_dias_sin_comprar_se_cuentan_desde_la_fecha_de_corte_de_los_datos()
    {
        var corte = await api.ConsultarAsync<object>("SELECT max(ultima_compra + dias_sin_comprar) FROM v_clientes");

        Assert.Equal(GeneradorDeDatos.FechaDeCorte, corte is DateOnly fecha ? fecha : DateOnly.FromDateTime((DateTime)corte));
    }

    [Fact]
    public async Task La_transaccion_de_los_reportes_es_de_solo_lectura()
    {
        var lector = api.Services.GetRequiredService<LectorDeReportes>();
        await using var sesion = await lector.AbrirAsync(5, CancellationToken.None);
        var malicioso = new PlanDeConsulta
        {
            Sql = "DELETE FROM partidas RETURNING id",
            SqlDeConteo = "SELECT 1",
            Parametros = [],
            Grupos = [],
            Columnas = [],
        };

        var error = await Assert.ThrowsAsync<PostgresException>(async () =>
        {
            await foreach (var _ in sesion.LeerAsync(malicioso, CancellationToken.None))
            {
            }
        });

        // 25006: read_only_sql_transaction.
        Assert.Equal("25006", error.SqlState);
        Assert.True(await api.ConsultarAsync<long>("SELECT count(*) FROM partidas") > 0);
    }

    [Fact]
    public async Task Una_consulta_que_tarda_demasiado_se_cancela()
    {
        var lector = api.Services.GetRequiredService<LectorDeReportes>();
        await using var sesion = await lector.AbrirAsync(1, CancellationToken.None);
        var lenta = new PlanDeConsulta
        {
            Sql = "SELECT pg_sleep(3)::text",
            SqlDeConteo = "SELECT 1",
            Parametros = [],
            Grupos = [],
            Columnas = [],
        };

        var error = await Assert.ThrowsAsync<PostgresException>(async () =>
        {
            await foreach (var _ in sesion.LeerAsync(lenta, CancellationToken.None))
            {
            }
        });

        // 57014: query_canceled (statement_timeout).
        Assert.Equal("57014", error.SqlState);
    }
}
