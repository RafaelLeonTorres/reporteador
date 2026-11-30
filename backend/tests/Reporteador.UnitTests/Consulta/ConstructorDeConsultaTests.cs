using Reporteador.Core.Catalogo;
using Reporteador.Core.Consulta;
using Reporteador.Core.Definicion;
using Reporteador.UnitTests.Apoyo;
using static Reporteador.UnitTests.Apoyo.Ventas;

namespace Reporteador.UnitTests.Consulta;

public sealed class ConstructorDeConsultaTests
{
    private static PlanDeConsulta Plan(DefinicionReporte definicion) =>
        ConstructorDeConsulta.Construir(DatosEnMemoria.Reporte(definicion));

    private static DefinicionReporte ConFiltro(string campo, Operador operador, params string[] valores) =>
        Detalle([], new ColumnaDefinida("folio")) with { Filtros = [new(campo, operador, valores)] };

    [Fact]
    public void En_detalle_ordena_por_grupos_criterios_y_el_identificador()
    {
        var plan = Plan(Detalle(["region"], new("folio"), new("total")) with { Orden = [new("total", Descendente: true)] });

        Assert.Equal(
            """SELECT "region", "folio", "total" FROM "v_ventas" ORDER BY "region" ASC NULLS LAST, "total" DESC NULLS LAST, "id" ASC NULLS LAST""",
            plan.Sql);
        Assert.Equal("""SELECT count(*) FROM "v_ventas" """.Trim(), plan.SqlDeConteo);
        Assert.Empty(plan.Parametros);
    }

    [Fact]
    public void En_resumen_agrupa_y_ordena_dentro_de_cada_grupo_por_la_medida()
    {
        var definicion = Resumen("region", "categoria") with
        {
            Columnas = [new("total", Agregacion.Suma), new("margen", Agregacion.Ponderado)],
            Orden = [new("total", Agregacion.Suma, true)],
        };

        var plan = Plan(definicion);

        Assert.Equal(
            "SELECT \"region\", \"categoria\", sum(\"total\"), count(\"total\"), sum(\"utilidad\"), sum(\"subtotal\") " +
            "FROM \"v_ventas\" GROUP BY \"region\", \"categoria\" " +
            "ORDER BY \"region\" ASC NULLS LAST, sum(\"total\") DESC NULLS LAST, \"categoria\" ASC NULLS LAST",
            plan.Sql);
        Assert.Equal(
            "SELECT count(*) FROM (SELECT 1 FROM \"v_ventas\" GROUP BY \"region\", \"categoria\") AS grupos",
            plan.SqlDeConteo);
        Assert.Equal([0, 1], plan.Grupos);
        Assert.Equal(2, plan.Columnas[0].Suma);
        Assert.Equal((4, 5), (plan.Columnas[1].Numerador, plan.Columnas[1].Denominador));
    }

    [Fact]
    public void No_repite_en_el_select_la_medida_de_la_grafica_si_ya_es_columna()
    {
        var definicion = Resumen("region") with { Grafica = new(TipoGrafica.Barras, "region", "total", Agregacion.Suma) };

        var plan = Plan(definicion);

        Assert.Equal(plan.Columnas[0].Suma, plan.MedidaDeGrafica!.Suma);
        Assert.Equal(plan.Grupos[0], plan.CategoriaDeGrafica);
    }

    [Theory]
    [InlineData("cliente", Operador.Contiene, "50%_\\", "\"cliente\" ILIKE @p0 ESCAPE '\\'", "%50\\%\\_\\\\%")]
    [InlineData("cliente", Operador.EmpiezaCon, "Gru", "\"cliente\" ILIKE @p0 ESCAPE '\\'", "Gru%")]
    [InlineData("region", Operador.Igual, "Centro", "\"region\" = @p0", "Centro")]
    [InlineData("region", Operador.Distinto, "Centro", "\"region\" IS DISTINCT FROM @p0", "Centro")]
    public void Los_valores_de_texto_van_como_parametros(
        string campo, Operador operador, string valor, string condicion, string parametro)
    {
        var plan = Plan(ConFiltro(campo, operador, valor));

        Assert.Contains($" WHERE {condicion} ", plan.Sql);
        Assert.Equal(parametro, Assert.Single(plan.Parametros).Valor);
    }

    [Fact]
    public void Un_intento_de_inyeccion_queda_como_valor_y_no_toca_el_SQL()
    {
        const string ataque = "x'; DROP VIEW v_ventas; --";

        var plan = Plan(ConFiltro("cliente", Operador.Igual, ataque));

        Assert.DoesNotContain("DROP", plan.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(ataque, plan.Parametros[0].Valor);
    }

    [Fact]
    public void Las_listas_van_como_arreglos_y_fuera_de_la_lista_incluye_los_vacios()
    {
        var plan = Plan(ConFiltro("estatus", Operador.NoEnLista, "Cancelado", "Pendiente"));

        Assert.Contains("""("estatus" IS NULL OR NOT ("estatus" = ANY(@p0)))""", plan.Sql);
        Assert.Equal(new[] { "Cancelado", "Pendiente" }, plan.Parametros[0].Valor);
    }

    [Fact]
    public void Los_numeros_las_fechas_y_los_porcentajes_llevan_su_tipo()
    {
        var definicion = Detalle([], new ColumnaDefinida("folio")) with
        {
            Filtros =
            [
                new("fecha", Operador.Entre, ["2026-01-01", "2026-03-31"]),
                new("margen", Operador.Mayor, ["15"]),
                new("cantidad", Operador.MenorOIgual, ["5"]),
                new("mes", Operador.Igual, ["2026-02"]),
            ],
        };

        var plan = Plan(definicion);

        Assert.Contains("\"fecha\" >= @p0 AND \"fecha\" <= @p1", plan.Sql);
        Assert.Equal(new DateOnly(2026, 1, 1), plan.Parametros[0].Valor);
        Assert.Equal(0.15m, plan.Parametros[2].Valor);
        Assert.Equal(5m, plan.Parametros[3].Valor);
        Assert.Equal(new DateOnly(2026, 2, 1), plan.Parametros[4].Valor);
        Assert.Contains("\"mes\" = @p4", plan.Sql);
    }
}
