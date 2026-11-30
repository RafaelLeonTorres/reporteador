namespace Reporteador.Api.Seguridad;

/// <summary>La sección <c>Limites</c> de la configuración.</summary>
public sealed class LimitesOptions
{
    public const string Seccion = "Limites";

    /// <summary>Cuánto puede pesar el JSON de una definición.</summary>
    public int DefinicionMaximaBytes { get; set; } = 32 * 1024;

    /// <summary>Cuántos renglones se mandan a la pantalla (los totales se calculan sobre todos).</summary>
    public int FilasVistaPrevia { get; set; } = 200;

    public int FilasPdf { get; set; } = 5_000;

    public int FilasExcel { get; set; } = 100_000;

    /// <summary>Cuántos PDF y Excel se generan a la vez en toda la API; si no hay lugar, 429.</summary>
    public int ExportacionesSimultaneas { get; set; } = 4;

    public int SegundosPorConsulta { get; set; } = 15;

    public SolicitudesPorMinuto Solicitudes { get; set; } = new();
}

/// <summary>Solicitudes por IP y por minuto, por tipo de operación.</summary>
public sealed class SolicitudesPorMinuto
{
    public int VistaPrevia { get; set; } = 120;

    public int Exportar { get; set; } = 20;

    public int Consultar { get; set; } = 300;

    public int Global { get; set; } = 600;
}
