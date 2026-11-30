using System.Reflection;
using QuestPDF.Drawing;
using QuestPDF.Infrastructure;

namespace Reporteador.Pdf;

/// <summary>
/// La configuración de QuestPDF, que se hace una sola vez al primer uso: la licencia Community y las fuentes que viajan en
/// el ensamblado. Se apaga el uso de las fuentes del sistema para que el PDF salga igual en cualquier equipo y dentro del
/// contenedor, que no trae ninguna.
/// </summary>
internal static class MotorPdf
{
    public const string Familia = "Atkinson Hyperlegible Next";

    private static readonly Assembly Ensamblado = typeof(MotorPdf).Assembly;

    static MotorPdf()
    {
        // QuestPDF Community: gratis para personas, proyectos de código abierto y organizaciones chicas. Ver el README.
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.UseSystemFonts = false;
        QuestPDF.Settings.FontDiscoveryPath = null;

        // Un carácter que la fuente no tiene (un emoji) sale como un cuadrito en vez de tirar todo el PDF.
        QuestPDF.Settings.ThrowOnMissingTextGlyphs = false;

        foreach (var nombre in Ensamblado.GetManifestResourceNames().Where(n => n.StartsWith("fuentes/", StringComparison.Ordinal)))
        {
            using var flujo = Ensamblado.GetManifestResourceStream(nombre)!;
            FontManager.RegisterFontFromStream(flujo);
        }
    }

    /// <summary>Llamarlo antes de armar un documento: asegura que la configuración ya se hizo.</summary>
    public static void Iniciar()
    {
    }
}
