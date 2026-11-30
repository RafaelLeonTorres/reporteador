using Reporteador.Core.Definicion;
using Reporteador.Core.Motor;

namespace Reporteador.Api.Reportes;

/// <summary>Hasta cuántos renglones admite una salida y si este reporte cabe.</summary>
public sealed record SalidaDisponible(int Maximo, bool Disponible);

public sealed record VistaPreviaDto(
    string Titulo,
    string? Subtitulo,
    string Origen,
    ModoReporte Modo,
    IReadOnlyList<string> Filtros,
    IReadOnlyList<ColumnaDeVista> Columnas,
    IReadOnlyList<RenglonDeVista> Renglones,
    long Filas,
    int FilasMostradas,
    bool Truncada,
    GraficaDeVista? Grafica,
    SalidaDisponible Pdf,
    SalidaDisponible Excel,
    long Milisegundos);
