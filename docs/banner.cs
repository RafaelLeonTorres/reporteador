#:package QuestPDF@2026.9.2
#:property PublishAot=false
// Dibuja los banners del README (claro y oscuro) con las fuentes del proyecto:
//   dotnet run docs/banner.cs
using System.Runtime.CompilerServices;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

var carpeta = Path.GetDirectoryName(EsteArchivo())!;
QuestPDF.Settings.License = LicenseType.Community;
QuestPDF.Settings.UseSystemFonts = false;
foreach (var fuente in Directory.GetFiles(Path.Combine(carpeta, "..", "backend", "src", "Reporteador.Pdf", "Fuentes"), "*.ttf"))
{
    using var flujo = File.OpenRead(fuente);
    FontManager.RegisterFontFromStream(flujo);
}

foreach (var (nombre, tema) in new[]
{
    ("banner-claro", new Tema("#fbfbfd", "#1b1733", "#5d5875", "#512bd4", "#ffffff", "#e4e0ef", "#ede7ff")),
    ("banner-oscuro", new Tema("#14131f", "#ecebf6", "#aaa6c3", "#a794ff", "#1d1b2c", "#2e2c44", "#2a2450")),
})
{
    var svg = Banner(tema);
    Document.Create(d => d.Page(p =>
    {
        p.Size(1200, 360);
        p.Content().Svg(SvgImage.FromText(svg));
    })).GenerateImages(_ => Path.Combine(carpeta, $"{nombre}.png"), new ImageGenerationSettings { RasterDpi = 108 });
    Console.WriteLine($"{nombre}.png");
}

static string Banner(Tema t)
{
    var barras = string.Concat(new[] { 150, 108, 80, 62, 50 }.Select((ancho, i) =>
        $"""<rect x="806" y="{112 + i * 14}" width="{ancho}" height="9" rx="2" fill="{t.Acento}"/>"""));
    var filasPdf = string.Concat(Enumerable.Range(0, 7).Select(i =>
        $"""<rect x="786" y="{206 + i * 15}" width="190" height="1" fill="{t.Linea}"/><rect x="786" y="{197 + i * 15}" width="{60 + i * 7 % 40}" height="5" rx="2" fill="{t.Tenue}"/><rect x="{936 + i % 3 * 6}" y="{197 + i * 15}" width="{40 - i % 3 * 6}" height="5" rx="2" fill="{t.Tenue}"/>"""));
    var celdas = string.Concat(Enumerable.Range(0, 8).Select(i =>
        $"""<rect x="944" y="{150 + i * 20}" width="188" height="1" fill="{t.Linea}"/><rect x="954" y="{136 + i * 20}" width="{38 + i * 11 % 30}" height="6" rx="2" fill="{t.Tenue}"/><rect x="1030" y="{136 + i * 20}" width="36" height="6" rx="2" fill="{t.Tenue}"/><rect x="1084" y="{136 + i * 20}" width="38" height="6" rx="2" fill="{t.Tenue}"/>"""));

    return $"""
        <svg xmlns="http://www.w3.org/2000/svg" width="1200" height="360" viewBox="0 0 1200 360">
          <rect width="1200" height="360" fill="{t.Fondo}"/>
          <rect x="72" y="96" width="84" height="84" rx="19" fill="{t.Acento}"/>
          <rect x="91" y="140" width="12" height="20" rx="2" fill="{t.Fondo}"/>
          <rect x="108" y="126" width="12" height="34" rx="2" fill="{t.Fondo}"/>
          <rect x="125" y="113" width="12" height="47" rx="2" fill="{t.Fondo}"/>
          <text x="180" y="163" font-family="Atkinson Hyperlegible Next" font-weight="800" font-size="76" fill="{t.Tinta}">Reporteador</text>
          <text x="72" y="236" font-family="Atkinson Hyperlegible Next" font-size="29" fill="{t.Tinta}">Reportes en PDF y Excel, con subtotales y gráficas</text>
          <text x="72" y="278" font-family="Atkinson Hyperlegible Next" font-size="22" fill="{t.Segunda}">.NET 11 · Angular 22 · PostgreSQL 19 · Docker</text>

          <rect x="766" y="40" width="230" height="290" rx="10" fill="{t.Hoja}" stroke="{t.Linea}" stroke-width="1.5"/>
          <rect x="786" y="62" width="26" height="26" rx="6" fill="{t.Acento}"/>
          <rect x="822" y="64" width="110" height="9" rx="3" fill="{t.Tinta}"/>
          <rect x="822" y="79" width="80" height="5" rx="2" fill="{t.Tenue}"/>
          <rect x="786" y="98" width="190" height="1.5" fill="{t.Tinta}"/>
          <rect x="801" y="108" width="1.5" height="74" fill="{t.Segunda}"/>
          {barras}
          <rect x="786" y="184" width="190" height="10" fill="{t.Suave}"/>
          {filasPdf}

          <rect x="934" y="94" width="208" height="236" rx="10" fill="{t.Hoja}" stroke="{t.Linea}" stroke-width="1.5"/>
          <rect x="944" y="108" width="188" height="20" rx="3" fill="{t.Acento}"/>
          <rect x="954" y="115" width="44" height="6" rx="2" fill="{t.Fondo}"/>
          <rect x="1040" y="115" width="26" height="6" rx="2" fill="{t.Fondo}"/>
          <rect x="1094" y="115" width="28" height="6" rx="2" fill="{t.Fondo}"/>
          {celdas}
          <rect x="1020" y="128" width="1" height="162" fill="{t.Linea}"/>
          <rect x="1076" y="128" width="1" height="162" fill="{t.Linea}"/>
          <rect x="944" y="300" width="188" height="18" rx="3" fill="{t.Suave}"/>
          <text x="954" y="314" font-family="Atkinson Hyperlegible Next" font-weight="700" font-size="12" fill="{t.Tinta}">=SUBTOTAL(9, …)</text>
        </svg>
        """;
}

static string EsteArchivo([CallerFilePath] string ruta = "") => ruta;

internal sealed record Tema(string Fondo, string Tinta, string Segunda, string Acento, string Hoja, string Linea, string Suave)
{
    public string Tenue => Linea;
}
