using System.Globalization;
using System.Text;
using Reporteador.Core.Definicion;
using Reporteador.Core.Formato;
using Reporteador.Core.Motor;

namespace Reporteador.Pdf;

/// <summary>
/// La gráfica del PDF como SVG del ancho que se le pide, en puntos: en vector, nítida a cualquier tamaño, y con los
/// valores escritos para que se lea sin adivinar.
/// </summary>
internal static class GraficaSvg
{
    public sealed record Dibujo(string Svg, float Ancho, float Alto);

    private const float Letra = 8f;
    private const string Tinta = "#1b1733";
    private const string Gris = "#5e5878";
    private const string Linea = "#e4e0ef";

    public static Dibujo Dibujar(DatosDeGrafica datos, float ancho) => datos.Tipo switch
    {
        TipoGrafica.Lineas => Lineas(datos, ancho),
        TipoGrafica.Dona => Dona(datos, ancho),
        _ => Barras(datos, ancho),
    };

    /// <summary>La gráfica en palabras, para quien no puede verla (texto alternativo del PDF).</summary>
    public static string Describir(DatosDeGrafica datos)
    {
        var puntos = string.Join("; ", datos.Puntos.Take(12).Select(p => $"{p.Etiqueta}: {Valor(datos, p.Valor)}"));
        var mas = datos.Puntos.Count > 12 ? $"; y {datos.Puntos.Count - 12} más en la tabla" : "";
        return $"Gráfica de {datos.Titulo}. {puntos}{mas}.";
    }

    private static Dibujo Barras(DatosDeGrafica datos, float ancho)
    {
        const float altoDeFila = 13.5f;
        var alto = datos.Puntos.Count * altoDeFila + 6;
        var anchoDeEtiqueta = Math.Clamp(datos.Puntos.Max(p => Medir(p.Etiqueta, Letra)), 30, ancho * 0.32f);
        var anchoDeValor = datos.Puntos.Max(p => Medir(Valor(datos, p.Valor), Letra)) + 6;
        var inicio = anchoDeEtiqueta + 6;
        var maximoDeBarra = Math.Max(20, ancho - inicio - anchoDeValor - 4);
        var maximo = Math.Max(datos.Puntos.Max(p => p.Valor), 0);

        var svg = Abrir(ancho, alto);
        for (var i = 0; i < datos.Puntos.Count; i++)
        {
            var punto = datos.Puntos[i];
            var y = 3 + i * altoDeFila;
            var largo = punto.Valor > 0 && maximo > 0 ? (float)(punto.Valor / maximo) * maximoDeBarra : 0;
            Texto(svg, anchoDeEtiqueta, y + 10, Recortar(punto.Etiqueta, anchoDeEtiqueta, Letra), "end", Tinta);
            if (largo > 0)
            {
                Rectangulo(svg, inicio, y + 2.5f, Math.Max(largo, 0.8f), altoDeFila - 5, "#" + (punto.EsResto ? Paleta.Resto : Paleta.Principal));
            }

            Texto(svg, inicio + largo + 4, y + 10, Valor(datos, punto.Valor), "start", Gris);
        }

        svg.Append(Invariante($"<line x1=\"{inicio}\" y1=\"0\" x2=\"{inicio}\" y2=\"{alto}\" stroke=\"#9c97ad\" stroke-width=\"0.6\"/>"));
        return Cerrar(svg, ancho, alto);
    }

    private static Dibujo Lineas(DatosDeGrafica datos, float ancho)
    {
        const float alto = 170f;
        var minimo = Math.Min(0, datos.Puntos.Min(p => p.Valor));
        var maximo = Math.Max(0, datos.Puntos.Max(p => p.Valor));
        if (maximo == minimo)
        {
            maximo = minimo + 1;
        }

        var paso = PasoRedondo((maximo - minimo) / 4);
        var techo = Math.Ceiling(maximo / paso) * paso;
        var piso = Math.Floor(minimo / paso) * paso;

        var marcas = new List<decimal>();
        for (var marca = piso; marca <= techo; marca += paso)
        {
            marcas.Add(marca);
        }

        var anchoDeEje = marcas.Max(m => Medir(FormatoEsMx.Compacto(m, datos.TipoDeMedida), Letra));
        var izquierda = anchoDeEje + 8;
        var derecha = ancho - 8;
        const float arriba = 12;
        const float abajo = alto - 18;
        float Y(decimal v) => abajo - (float)((v - piso) / (techo - piso)) * (abajo - arriba);

        var svg = Abrir(ancho, alto);
        foreach (var marca in marcas)
        {
            var y = Y(marca);
            svg.Append(Invariante($"<line x1=\"{izquierda}\" y1=\"{y}\" x2=\"{derecha}\" y2=\"{y}\" stroke=\"{Linea}\" stroke-width=\"0.7\"/>"));
            Texto(svg, izquierda - 4, y + 2.8f, FormatoEsMx.Compacto(marca, datos.TipoDeMedida), "end", Gris);
        }

        var ranura = (derecha - izquierda) / datos.Puntos.Count;
        float X(int i) => izquierda + ranura * (i + 0.5f);

        var trazo = new StringBuilder();
        for (var i = 0; i < datos.Puntos.Count; i++)
        {
            trazo.Append(Invariante($"{(i == 0 ? "M" : " L")} {X(i)} {Y(datos.Puntos[i].Valor)}"));
        }

        svg.Append(Invariante($"<path d=\"{trazo}\" fill=\"none\" stroke=\"#{Paleta.Principal}\" stroke-width=\"1.8\" stroke-linejoin=\"round\"/>"));

        // Con pocos puntos se escribe cada valor; con muchos, se escribe la etiqueta de uno de cada varios.
        var anchoDeEtiqueta = datos.Puntos.Max(p => Medir(p.Etiqueta, 7)) + 6;
        var cada = Math.Max(1, (int)Math.Ceiling(anchoDeEtiqueta / ranura));
        for (var i = 0; i < datos.Puntos.Count; i++)
        {
            var punto = datos.Puntos[i];
            if (datos.Puntos.Count <= 40)
            {
                svg.Append(Invariante($"<circle cx=\"{X(i)}\" cy=\"{Y(punto.Valor)}\" r=\"2.2\" fill=\"#{Paleta.Principal}\"/>"));
            }

            if (datos.Puntos.Count <= 12)
            {
                Texto(svg, X(i), Y(punto.Valor) - 5, FormatoEsMx.Compacto(punto.Valor, datos.TipoDeMedida), "middle", Tinta, 7);
            }

            if ((datos.Puntos.Count - 1 - i) % cada == 0)
            {
                Texto(svg, X(i), alto - 5, punto.Etiqueta, "middle", Gris, 7);
            }
        }

        return Cerrar(svg, ancho, alto);
    }

    private static Dibujo Dona(DatosDeGrafica datos, float ancho)
    {
        const float radio = 66;
        const float hueco = 40;
        const float altoDeFila = 14;
        var alto = Math.Max(150, datos.Puntos.Count * altoDeFila + 12);
        const float cx = 72;
        var cy = alto / 2;
        var total = datos.Puntos.Sum(p => p.Valor);

        var svg = Abrir(ancho, alto);
        var inicio = -Math.PI / 2;
        for (var i = 0; i < datos.Puntos.Count; i++)
        {
            var punto = datos.Puntos[i];
            var fraccion = total > 0 ? (double)(punto.Valor / total) : 0;
            var fin = inicio + fraccion * Math.PI * 2;
            var color = "#" + Paleta.De(punto, i);

            if (fraccion >= 0.9999)
            {
                svg.Append(Invariante($"<circle cx=\"{cx}\" cy=\"{cy}\" r=\"{(radio + hueco) / 2}\" fill=\"none\" stroke=\"{color}\" stroke-width=\"{radio - hueco}\"/>"));
            }
            else if (fraccion > 0)
            {
                (float X, float Y) Punto(double angulo, float r) =>
                    (cx + (float)(r * Math.Cos(angulo)), cy + (float)(r * Math.Sin(angulo)));

                var a = Punto(inicio, radio);
                var b = Punto(fin, radio);
                var c = Punto(fin, hueco);
                var d = Punto(inicio, hueco);
                var grande = fraccion > 0.5 ? 1 : 0;
                svg.Append(Invariante(
                    $"<path d=\"M {a.X} {a.Y} A {radio} {radio} 0 {grande} 1 {b.X} {b.Y} L {c.X} {c.Y} A {hueco} {hueco} 0 {grande} 0 {d.X} {d.Y} Z\" fill=\"{color}\" stroke=\"#ffffff\" stroke-width=\"1\"/>"));
            }

            inicio = fin;
        }

        if (datos.Aditiva)
        {
            Texto(svg, cx, cy - 1, FormatoEsMx.Compacto(total, datos.TipoDeMedida), "middle", Tinta, 11, "bold");
            Texto(svg, cx, cy + 11, "Total", "middle", Gris, 7.5f);
        }

        // La leyenda: color, categoría, valor y porcentaje.
        const float leyenda = 156;
        var valores = datos.Puntos.Select(p => Valor(datos, p.Valor)).ToList();
        var anchoDeValor = valores.Max(v => Medir(v, Letra));
        var columnaDeValor = Math.Min(ancho - 40, leyenda + 14 + 150 + anchoDeValor);
        var arriba = (alto - datos.Puntos.Count * altoDeFila) / 2;
        for (var i = 0; i < datos.Puntos.Count; i++)
        {
            var punto = datos.Puntos[i];
            var y = arriba + i * altoDeFila;
            Rectangulo(svg, leyenda, y + 3, 8, 8, "#" + Paleta.De(punto, i));
            Texto(svg, leyenda + 14, y + 10, Recortar(punto.Etiqueta, columnaDeValor - leyenda - 24 - anchoDeValor, Letra), "start", Tinta);
            Texto(svg, columnaDeValor, y + 10, valores[i], "end", Tinta);
            if (total > 0)
            {
                Texto(svg, columnaDeValor + 36, y + 10, FormatoEsMx.Numero(punto.Valor / total, Core.Catalogo.TipoDato.Porcentaje), "end", Gris);
            }
        }

        return Cerrar(svg, ancho, alto);
    }

    private static string Valor(DatosDeGrafica datos, decimal valor) => FormatoEsMx.Numero(valor, datos.TipoDeMedida);

    /// <summary>Un paso de eje "redondo": 1, 2, 2.5 o 5 por una potencia de diez.</summary>
    internal static decimal PasoRedondo(decimal minimo)
    {
        if (minimo <= 0)
        {
            return 1;
        }

        var potencia = (decimal)Math.Pow(10, Math.Floor(Math.Log10((double)minimo)));
        var resto = minimo / potencia;
        var factor = resto <= 1 ? 1m : resto <= 2 ? 2m : resto <= 2.5m ? 2.5m : resto <= 5 ? 5m : 10m;
        return factor * potencia;
    }

    /// <summary>Ancho aproximado de un texto con Atkinson (unos 0.56 del tamaño por carácter).</summary>
    private static float Medir(string texto, float tamano) => texto.Length * tamano * 0.56f;

    private static string Recortar(string texto, float ancho, float tamano)
    {
        if (Medir(texto, tamano) <= ancho)
        {
            return texto;
        }

        var caracteres = Math.Max(1, (int)(ancho / (tamano * 0.56f)) - 1);
        return texto[..Math.Min(caracteres, texto.Length)].TrimEnd() + "…";
    }

    private static string Invariante(FormattableString texto) => FormattableString.Invariant(texto);

    private static StringBuilder Abrir(float ancho, float alto) => new(Invariante(
        $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{ancho}\" height=\"{alto}\" viewBox=\"0 0 {ancho} {alto}\">"));

    private static Dibujo Cerrar(StringBuilder svg, float ancho, float alto) => new(svg.Append("</svg>").ToString(), ancho, alto);

    private static void Texto(
        StringBuilder svg, float x, float y, string texto, string ancla, string color, float tamano = Letra, string peso = "normal") =>
        svg.Append(Invariante(
            $"<text x=\"{x}\" y=\"{y}\" font-family=\"{MotorPdf.Familia}\" font-size=\"{tamano}\" font-weight=\"{peso}\" fill=\"{color}\" text-anchor=\"{ancla}\">{Escapar(texto)}</text>"));

    private static void Rectangulo(StringBuilder svg, float x, float y, float ancho, float alto, string color) =>
        svg.Append(Invariante($"<rect x=\"{x}\" y=\"{y}\" width=\"{ancho}\" height=\"{alto}\" rx=\"1.5\" fill=\"{color}\"/>"));

    private static string Escapar(string texto) => texto
        .Replace("&", "&amp;")
        .Replace("<", "&lt;")
        .Replace(">", "&gt;")
        .Replace("\"", "&quot;");
}
