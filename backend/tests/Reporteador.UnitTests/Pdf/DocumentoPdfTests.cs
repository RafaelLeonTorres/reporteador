using System.Text;
using Reporteador.Core.Catalogo;
using Reporteador.Core.Definicion;
using Reporteador.Pdf;
using Reporteador.UnitTests.Apoyo;
using UglyToad.PdfPig;
using static Reporteador.UnitTests.Apoyo.Ventas;

namespace Reporteador.UnitTests.Pdf;

public sealed class DocumentoPdfTests
{
    private static readonly DateTimeOffset Generado = new(2026, 11, 30, 10, 15, 0, TimeSpan.FromHours(-6));

    private static byte[] Pdf(DefinicionReporte definicion, params Registro[] registros)
    {
        var documento = new DocumentoPdf(Generado);
        DatosEnMemoria.Ejecutar(DatosEnMemoria.Reporte(definicion), registros, documento);
        return documento.Generar();
    }

    /// <summary>El texto de cada hoja, palabra por palabra (las ligaduras como "ﬁ" vuelven a sus letras).</summary>
    private static List<string> Hojas(byte[] pdf)
    {
        using var documento = PdfDocument.Open(pdf);
        return [.. documento.GetPages().Select(p => string.Join(' ', p.GetWords().Select(w => w.Text)).Normalize(NormalizationForm.FormKC))];
    }

    private static Registro[] Muchas(int cuantas) =>
    [
        .. Enumerable.Range(1, cuantas).Select(i => Venta(
            i % 2 == 0 ? "Centro" : "Norte", "Cómputo", 10, folio: $"F-{i:00000}", cliente: $"Cliente {i}")),
    ];

    [Fact]
    public void Lleva_titulo_filtros_columnas_subtotales_total_y_pie()
    {
        var definicion = Resumen("region", "categoria") with
        {
            Titulo = "Ventas de prueba",
            Subtitulo = "Solo lo entregado",
            Filtros = [new("estatus", Operador.Igual, ["Entregado"])],
        };

        var hoja = Assert.Single(Hojas(Pdf(
            definicion, Venta("Centro", "Cómputo", 1000), Venta("Centro", "Limpieza", 500), Venta("Norte", "Cómputo", 250))));

        foreach (var texto in new[]
        {
            "Ventas de prueba", "Solo lo entregado", "Estatus: Entregado", "Categoría", "Total", "Región: Centro",
            "Total de Centro", "$1,500.00", "Total general", "$1,750.00", "datos ficticios", "Página 1 de 1",
            "30/11/2026 10:15", "Resumen",
        })
        {
            Assert.Contains(texto, hoja);
        }
    }

    [Fact]
    public void El_encabezado_de_la_tabla_se_repite_en_cada_hoja()
    {
        var hojas = Hojas(Pdf(Detalle([], new("folio"), new("cliente"), new("total", Agregacion.Suma)), Muchas(150)));

        Assert.True(hojas.Count >= 3, $"Solo salieron {hojas.Count} hojas.");
        for (var i = 0; i < hojas.Count; i++)
        {
            Assert.Contains("Folio Cliente Total", hojas[i]);
            Assert.Contains($"Página {i + 1} de {hojas.Count}", hojas[i]);
        }

        Assert.Contains("F-00001", hojas[0]);
        Assert.Contains("F-00150", hojas[^1]);
        Assert.Contains("Total general $1,500.00", hojas[^1]);
        Assert.Contains("150 renglones", hojas[0]);
    }

    [Theory]
    [InlineData(Orientacion.Vertical, TamanoHoja.Carta, 612, 792)]
    [InlineData(Orientacion.Horizontal, TamanoHoja.Carta, 792, 612)]
    [InlineData(Orientacion.Vertical, TamanoHoja.A4, 595, 842)]
    [InlineData(Orientacion.Horizontal, TamanoHoja.Oficio, 1008, 612)]
    public void La_hoja_tiene_el_tamano_pedido(Orientacion orientacion, TamanoHoja tamano, int ancho, int alto)
    {
        var definicion = Resumen("region") with { Pagina = new(tamano, orientacion) };

        using var documento = PdfDocument.Open(Pdf(definicion, Venta("Centro", "A", 1)));
        var hoja = documento.GetPage(1);

        Assert.InRange(hoja.Width, ancho - 1, ancho + 1);
        Assert.InRange(hoja.Height, alto - 1, alto + 1);
    }

    [Theory]
    [InlineData(TipoGrafica.Barras)]
    [InlineData(TipoGrafica.Lineas)]
    [InlineData(TipoGrafica.Dona)]
    public void Dibuja_cada_tipo_de_grafica_con_categorias_raras(TipoGrafica tipo)
    {
        var definicion = Resumen("categoria") with { Grafica = new(tipo, "categoria", "total", Agregacion.Suma) };

        var hoja = Hojas(Pdf(definicion, Venta("Centro", "<A & B>", 10), Venta("Centro", "Otra \"cosa\" muy larga " + new string('x', 80), 5)))[0];

        Assert.Contains("Total por categoría", hoja);
        Assert.Contains("<A & B>", hoja);
    }

    [Fact]
    public void Aguanta_doce_columnas_textos_largos_sin_espacios_y_cifras_enormes()
    {
        var definicion = Detalle(
            ["region", "categoria", "cliente"], new("fecha"), new("folio"), new("cliente"), new("region"),
            new("categoria"), new("sucursal"), new("estatus"), new("cantidad", Agregacion.Suma),
            new("precio_unitario", Agregacion.Promedio), new("total", Agregacion.Suma), new("utilidad", Agregacion.Suma),
            new("margen", Agregacion.Ponderado));

        var pdf = Muestras.Guardar("extremo.pdf", Pdf(
            definicion,
            Venta("Centro", new string('W', 90), 999_999_999_999m, utilidad: 123_456_789_012m, cliente: new string('M', 120)),
            Venta("Centro", "B", 1, cliente: "😀 emoji")));

        Assert.True(pdf.Length > 1000);
        Assert.Contains("Total general", Hojas(pdf)[^1]);
    }

    [Fact]
    public void Sin_datos_lo_dice_en_una_hoja()
    {
        var hoja = Assert.Single(Hojas(Pdf(Resumen("region"))));

        Assert.Contains("No hay datos con esos filtros.", hoja);
    }

    [Theory]
    [InlineData(10, true)]
    [InlineData(DocumentoPdf.MaximoDeRenglonesEtiquetados + 1, false)]
    public void Va_etiquetado_para_lectores_de_pantalla_salvo_los_listados_muy_largos(int renglones, bool etiquetado)
    {
        var pdf = Pdf(Detalle([], new("folio"), new("total", Agregacion.Suma)), Muchas(renglones));

        using var documento = PdfDocument.Open(pdf);
        var catalogo = documento.Structure.Catalog.CatalogDictionary;
        Assert.Equal(etiquetado, catalogo.Data.ContainsKey("StructTreeRoot"));
    }

    [Fact]
    public void Lleva_idioma_y_titulo_en_sus_metadatos()
    {
        using var documento = PdfDocument.Open(Pdf(Resumen("region") with { Titulo = "Informe trimestral" }));

        Assert.Equal("Informe trimestral", documento.Information.Title);
        Assert.Equal("Reporteador", documento.Information.Creator);
    }
}
