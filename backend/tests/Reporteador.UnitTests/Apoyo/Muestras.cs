namespace Reporteador.UnitTests.Apoyo;

/// <summary>
/// Con la variable de entorno <c>MUESTRAS</c> (una carpeta), las pruebas guardan ahí los PDF y Excel que generan, para
/// revisarlos a ojo. Sin ella no escriben nada.
/// </summary>
internal static class Muestras
{
    public static byte[] Guardar(string nombre, byte[] contenido)
    {
        if (Environment.GetEnvironmentVariable("MUESTRAS") is { Length: > 0 } carpeta)
        {
            Directory.CreateDirectory(carpeta);
            File.WriteAllBytes(Path.Combine(carpeta, nombre), contenido);
        }

        return contenido;
    }
}
