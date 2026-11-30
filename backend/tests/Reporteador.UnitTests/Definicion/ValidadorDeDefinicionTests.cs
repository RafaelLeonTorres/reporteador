using Reporteador.Core.Catalogo;
using Reporteador.Core.Definicion;
using Reporteador.Core.Ejemplos;
using static Reporteador.UnitTests.Apoyo.Ventas;

namespace Reporteador.UnitTests.Definicion;

public sealed class ValidadorDeDefinicionTests
{
    private static IReadOnlyDictionary<string, string[]> Errores(DefinicionReporte? definicion)
    {
        var resultado = ValidadorDeDefinicion.Validar(definicion);
        Assert.False(resultado.EsValido);
        return resultado.Errores;
    }

    private static DefinicionReporte Base => Detalle([], new("folio"), new("total", Agregacion.Suma));

    [Fact]
    public void Una_definicion_correcta_resuelve_campos_y_valores()
    {
        var resultado = ValidadorDeDefinicion.Validar(Base with
        {
            Titulo = "  Ventas  ",
            Filtros = [new("total", Operador.Mayor, ["1500.50"])],
        });

        Assert.True(resultado.EsValido);
        Assert.Equal("Ventas", resultado.Reporte!.Titulo);
        Assert.Equal(1500.50m, resultado.Reporte.Filtros[0].Valores[0]);
        Assert.Equal(new PaginaDefinida(), resultado.Reporte.Pagina);
    }

    [Theory]
    [MemberData(nameof(Ejemplos))]
    public void Los_ejemplos_son_validos(string clave)
    {
        var resultado = ValidadorDeDefinicion.Validar(EjemplosDeReporte.Buscar(clave)!.Definicion);

        Assert.True(resultado.EsValido, string.Join("; ", resultado.Errores.Select(e => $"{e.Key}: {e.Value[0]}")));
    }

    public static TheoryData<string> Ejemplos() => [.. EjemplosDeReporte.Todos.Select(e => e.Clave)];

    [Fact]
    public void Sin_definicion_se_explica() => Assert.Contains("", Errores(null).Keys);

    [Fact]
    public void Junta_los_errores_de_varios_campos_a_la_vez()
    {
        var errores = Errores(new DefinicionReporte { Origen = "ventas", Titulo = " " });

        Assert.Equal(["columnas", "titulo"], errores.Keys.Order());
    }

    [Theory]
    [InlineData("nada", "origen")]
    [InlineData(null, "origen")]
    public void El_origen_debe_existir(string? origen, string campo) =>
        Assert.Contains(campo, Errores(Base with { Origen = origen }).Keys);

    [Fact]
    public void Titulos_y_subtitulos_largos_no_pasan()
    {
        var errores = Errores(Base with { Titulo = new string('a', 121), Subtitulo = new string('b', 201) });

        Assert.Equal(["subtitulo", "titulo"], errores.Keys.Order());
    }

    [Theory]
    [InlineData("una \"comilla\"\ttab\ny salto", "una \"comilla\" tab y salto")]
    [InlineData("nulo\u0000y\u0007campana", "nulo y campana")]
    [InlineData("emoji 😀 completo", "emoji 😀 completo")]
    public void Limpia_lo_que_no_puede_ir_en_un_XML(string entrada, string esperado) =>
        Assert.Equal(esperado, ValidadorDeDefinicion.Limpiar(entrada));

    [Fact]
    public void Quita_los_sustitutos_sueltos()
    {
        // En un atributo de xUnit no se puede escribir: el nombre de la prueba lo cambiaría por U+FFFD.
        var suelto = new string(['a', '\ud800', 'b', '\udc00', 'c']);

        Assert.Equal("abc", ValidadorDeDefinicion.Limpiar(suelto));
    }

    [Fact]
    public void Las_columnas_deben_existir_ser_unicas_y_no_pasar_de_doce()
    {
        Assert.Contains("columnas[0].campo", Errores(Base with { Columnas = [new("inventado")] }).Keys);
        Assert.Contains("columnas[1].campo", Errores(Base with { Columnas = [new("folio"), new("folio")] }).Keys);
        Assert.Contains("columnas[0].campo", Errores(Base with { Columnas = [null] }).Keys);
        Assert.Contains(
            "columnas",
            Errores(Base with { Columnas = [.. Enumerable.Repeat(new ColumnaDefinida("folio"), 13)] }).Keys);
    }

    [Fact]
    public void Cada_campo_se_resume_solo_como_se_puede()
    {
        Assert.Contains(
            "columnas[0].agregacion",
            Errores(Base with { Columnas = [new("precio_unitario", Agregacion.Suma)] }).Keys);
        Assert.Contains("columnas[0].agregacion", Errores(Base with { Columnas = [new("margen", Agregacion.Promedio)] }).Keys);
        Assert.Contains("columnas[0].agregacion", Errores(Resumen("region") with { Columnas = [new("cliente")] }).Keys);
    }

    [Fact]
    public void Un_resumen_necesita_un_grupo_y_en_el_se_aplica_la_agregacion_sugerida()
    {
        Assert.Contains("grupos", Errores(Resumen() with { Grupos = [] }).Keys);

        var resultado = ValidadorDeDefinicion.Validar(Resumen("region") with { Columnas = [new("total")] });

        Assert.Equal(Agregacion.Suma, resultado.Reporte!.Columnas[0].Agregacion);
    }

    [Fact]
    public void No_se_agrupa_por_numeros_ni_dos_veces_por_lo_mismo()
    {
        Assert.Contains("grupos[0].campo", Errores(Resumen("total")).Keys);
        Assert.Contains("grupos[1].campo", Errores(Resumen("region", "region")).Keys);
        Assert.Contains("grupos", Errores(Resumen("region", "sucursal", "vendedor", "cliente")).Keys);
    }

    [Theory]
    [InlineData("region", Operador.Contiene, new[] { "a" }, "filtros[0].operador")]
    [InlineData("total", Operador.Igual, new string[0], "filtros[0].valores")]
    [InlineData("total", Operador.Entre, new[] { "1" }, "filtros[0].valores")]
    [InlineData("total", Operador.Entre, new[] { "5", "1" }, "filtros[0].valores")]
    [InlineData("total", Operador.Igual, new[] { "1,000" }, "filtros[0].valores")]
    [InlineData("cantidad", Operador.Igual, new[] { "1.5" }, "filtros[0].valores")]
    [InlineData("fecha", Operador.Igual, new[] { "31/12/2026" }, "filtros[0].valores")]
    [InlineData("mes", Operador.Igual, new[] { "2026-13" }, "filtros[0].valores")]
    [InlineData("cliente", Operador.Igual, new[] { "   " }, "filtros[0].valores")]
    [InlineData("desconocido", Operador.Igual, new[] { "1" }, "filtros[0].campo")]
    public void Los_filtros_se_revisan_por_tipo(string campo, Operador operador, string[] valores, string error) =>
        Assert.Contains(error, Errores(Base with { Filtros = [new(campo, operador, valores)] }).Keys);

    [Fact]
    public void Las_listas_de_valores_tienen_tope()
    {
        var muchos = Enumerable.Range(0, 51).Select(i => $"c{i}").ToArray();

        Assert.Contains(
            "filtros[0].valores", Errores(Base with { Filtros = [new("cliente", Operador.EnLista, muchos)] }).Keys);
    }

    [Fact]
    public void En_resumen_se_ordena_por_un_grupo_o_por_una_medida_del_reporte()
    {
        var porGrupo = ValidadorDeDefinicion.Validar(Resumen("region") with { Orden = [new("region", Descendente: true)] });
        var porMedida = ValidadorDeDefinicion.Validar(Resumen("region") with { Orden = [new("total")] });

        Assert.Null(porGrupo.Reporte!.Orden[0].Agregacion);
        Assert.Equal(Agregacion.Suma, porMedida.Reporte!.Orden[0].Agregacion);
        Assert.Contains("orden[0].campo", Errores(Resumen("region") with { Orden = [new("utilidad")] }).Keys);
        Assert.Contains(
            "orden[0].campo", Errores(Resumen("region") with { Orden = [new("total", Agregacion.Maximo)] }).Keys);
    }

    [Fact]
    public void La_grafica_necesita_categoria_y_una_medida_numerica()
    {
        Assert.Contains(
            "grafica.categoria",
            Errores(Resumen("region") with { Grafica = new(TipoGrafica.Barras, "categoria", "total") }).Keys);
        Assert.Contains(
            "grafica.medida",
            Errores(Base with { Grafica = new(TipoGrafica.Barras, "region", "fecha", Agregacion.Maximo) }).Keys);
        Assert.Contains(
            "grafica.limite",
            Errores(Base with { Grafica = new(TipoGrafica.Dona, "region", "total", Limite: 26) }).Keys);
        Assert.Contains(
            "grafica.agregacion",
            Errores(Base with { Grafica = new(TipoGrafica.Barras, "region", "precio_unitario") }).Keys);
    }
}
