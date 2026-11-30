using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using Reporteador.Core.Catalogo;
using Reporteador.Core.Definicion;
using Reporteador.Core.Formato;
using Reporteador.Core.Motor;

namespace Reporteador.Excel;

/// <summary>
/// El reporte como libro de Excel. La hoja principal se escribe conforme el motor entrega renglones; los subtotales son
/// fórmulas <c>SUBTOTAL</c>, que ignoran los subtotales anidados, así que el total general se calcula sobre todo el
/// bloque y sigue cuadrando si se editan los datos o se filtran.
/// </summary>
public sealed class LibroDeExcel : IEscritorDeReporte, IDisposable
{
    private const string HojaDelReporte = "Reporte";
    private const string NombreDeHojaDeGrafica = "Gráfica";
    private const string HojaDeInformacion = "Información";

    private readonly Stream _destino;
    private readonly DateTimeOffset _generado;
    private SpreadsheetDocument? _documento;
    private WorkbookPart _libro = null!;
    private WorksheetPart _parteDelReporte = null!;
    private OpenXmlWriter _escritor = null!;
    private EstructuraDeReporte _estructura = null!;
    private ColumnaReporte?[] _columnas = [];
    private uint _fila;
    private uint _filaDeEncabezado;
    private uint _ultimaFilaDeDatos;
    private readonly uint[] _inicioDeGrupo = new uint[4];
    private long _renglones;

    public LibroDeExcel(Stream destino, DateTimeOffset generado)
    {
        _destino = destino;
        _generado = generado;
    }

    private int Niveles => _estructura.Reporte.NivelesDeGrupo;

    private bool Resumen => _estructura.Reporte.Modo == ModoReporte.Resumen;

    public void Comenzar(EstructuraDeReporte estructura)
    {
        _estructura = estructura;
        var reporte = estructura.Reporte;

        // En resumen, la primera columna es la clave del grupo y no corresponde a ninguna columna definida.
        _columnas = Resumen ? [null, .. reporte.Columnas] : [.. reporte.Columnas];

        _documento = SpreadsheetDocument.Create(_destino, SpreadsheetDocumentType.Workbook);
        _libro = _documento.AddWorkbookPart();
        var estilos = _libro.AddNewPart<WorkbookStylesPart>();
        estilos.Stylesheet = Estilos.Crear();

        _parteDelReporte = _libro.AddNewPart<WorksheetPart>();
        _escritor = OpenXmlWriter.Create(_parteDelReporte);
        _escritor.WriteStartElement(new Worksheet());
        _escritor.WriteElement(new SheetProperties(
            new OutlineProperties { SummaryBelow = true },
            new PageSetupProperties { FitToPage = true }));

        // Cuatro renglones de título, uno en blanco y el encabezado, que queda fijo al desplazarse.
        _filaDeEncabezado = 6;
        var vista = new SheetView { WorkbookViewId = 0, TabSelected = true };
        vista.Append(new Pane
        {
            VerticalSplit = _filaDeEncabezado,
            TopLeftCell = $"A{_filaDeEncabezado + 1}",
            ActivePane = PaneValues.BottomLeft,
            State = PaneStateValues.Frozen,
        });
        vista.Append(new Selection { Pane = PaneValues.BottomLeft, ActiveCell = $"A{_filaDeEncabezado + 1}" });
        _escritor.WriteElement(new SheetViews(vista));

        var formato = new SheetFormatProperties { DefaultRowHeight = 15 };
        if (Niveles > 0)
        {
            formato.OutlineLevelRow = (byte)Niveles;
        }

        _escritor.WriteElement(formato);
        _escritor.WriteElement(Anchos());
        _escritor.WriteStartElement(new SheetData());
        Titulos();
    }

    public void AbrirGrupo(Grupo grupo)
    {
        var celdas = new List<Cell> { Celdas.Texto(0, _fila + 1, grupo.Encabezado, Estilos.De(ClaseDeRenglon.Grupo, TipoDato.Texto)) };
        for (var i = 1; i < _estructura.Columnas.Count; i++)
        {
            celdas.Add(Celdas.Vacia(i, _fila + 1, Estilos.De(ClaseDeRenglon.Grupo, TipoDato.Texto)));
        }

        Escribir(celdas, (byte)grupo.Nivel);
        _inicioDeGrupo[grupo.Nivel] = _fila + 1;
    }

    public void Renglon(IReadOnlyList<object?> valores)
    {
        var fila = _fila + 1;
        var celdas = new List<Cell>(valores.Count);
        for (var i = 0; i < valores.Count; i++)
        {
            // Un valor vacío no se escribe: así no cuenta en los conteos ni en los promedios.
            if (valores[i] is not null)
            {
                var estilo = Estilos.De(ClaseDeRenglon.Normal, _estructura.Columnas[i].Tipo);
                celdas.Add(Celdas.Valor(i, fila, valores[i], estilo));
            }
        }

        Escribir(celdas, (byte)Niveles);
        _renglones++;
        _ultimaFilaDeDatos = _fila;
    }

    public void CerrarGrupo(Grupo grupo, Totales totales)
    {
        EscribirTotales(grupo.EtiquetaDeTotal, totales, _inicioDeGrupo[grupo.Nivel], _fila, ClaseDeRenglon.Subtotal, (byte)grupo.Nivel);
        _ultimaFilaDeDatos = _fila;
    }

    public void Terminar(Totales total, DatosDeGrafica? grafica)
    {
        var ultimaDeDatos = Math.Max(_ultimaFilaDeDatos, _filaDeEncabezado);
        if (_renglones > 0 && total.TieneValores)
        {
            EscribirTotales("Total general", total, _filaDeEncabezado + 1, _fila, ClaseDeRenglon.TotalGeneral, 0);
        }

        if (_renglones == 0)
        {
            Escribir([Celdas.Texto(0, _fila + 1, "No hay datos con esos filtros.", Estilos.Nota)], 0);
        }

        _escritor.WriteEndElement(); // sheetData

        var ultimaColumna = Celdas.Columna(_estructura.Columnas.Count - 1);
        _escritor.WriteElement(new AutoFilter { Reference = $"A{_filaDeEncabezado}:{ultimaColumna}{ultimaDeDatos}" });
        _escritor.WriteElement(new PageMargins { Left = 0.4, Right = 0.4, Top = 0.6, Bottom = 0.6, Header = 0.3, Footer = 0.3 });
        _escritor.WriteElement(ConfiguracionDeImpresion());
        _escritor.WriteElement(new HeaderFooter(new OddFooter("&L&8Reporteador · datos ficticios&R&8Página &P de &N")));
        _escritor.WriteEndElement(); // worksheet
        _escritor.Close();

        var hojas = new List<(string Nombre, WorksheetPart Parte)> { (HojaDelReporte, _parteDelReporte) };
        if (grafica is { Puntos.Count: > 0 })
        {
            hojas.Add((NombreDeHojaDeGrafica, HojaDeGrafica.Crear(_libro, grafica, NombreDeHojaDeGrafica)));
        }

        hojas.Add((HojaDeInformacion, Informacion()));
        GuardarLibro(hojas, ultimaColumna, ultimaDeDatos);

        _documento!.Dispose();
        _documento = null;
    }

    public void Dispose()
    {
        // Si algo falló a la mitad, se suelta el paquete; en el camino normal ya se cerró en Terminar.
        if (_documento is not null)
        {
            _escritor?.Dispose();
            _documento.Dispose();
            _documento = null;
        }
    }

    private void Escribir(IReadOnlyList<Cell> celdas, byte nivel, double? alto = null)
    {
        var fila = new Row { RowIndex = ++_fila };
        if (nivel > 0)
        {
            fila.OutlineLevel = nivel;
        }

        if (alto is { } puntos)
        {
            fila.Height = puntos;
            fila.CustomHeight = true;
        }

        _escritor.WriteStartElement(fila);
        foreach (var celda in celdas)
        {
            _escritor.WriteElement(celda);
        }

        _escritor.WriteEndElement();
    }

    private Columns Anchos()
    {
        var columnas = new Columns();
        for (var i = 0; i < _estructura.Columnas.Count; i++)
        {
            var columna = _estructura.Columnas[i];
            var minimo = columna.Tipo switch
            {
                TipoDato.Moneda => 17,
                TipoDato.Entero => 11,
                TipoDato.Decimal => 12,
                TipoDato.Porcentaje => 10,
                TipoDato.Fecha => 12,
                TipoDato.Mes => 11,
                _ => columna.Ancho * 1.1,
            };

            // Espacio para el título y el botón del filtro; la primera columna lleva además los encabezados de grupo.
            var ancho = Math.Max(minimo, columna.Titulo.Length + 4);
            if (i == 0)
            {
                ancho = Math.Max(ancho, Niveles > 0 ? 24 : 14);
            }

            var indice = (uint)(i + 1);
            columnas.Append(new Column { Min = indice, Max = indice, Width = Math.Min(ancho, 60), CustomWidth = true });
        }

        return columnas;
    }

    private void Titulos()
    {
        var reporte = _estructura.Reporte;
        Escribir([Celdas.Texto(0, _fila + 1, reporte.Titulo, Estilos.Titulo)], 0, 24);
        Escribir([Celdas.Texto(0, _fila + 1, reporte.Subtitulo ?? reporte.Origen.Titulo, Estilos.Rotulo)], 0);
        var filtros = _estructura.Filtros.Count == 0 ? "Sin filtros" : "Filtros: " + string.Join(" · ", _estructura.Filtros);
        Escribir([Celdas.Texto(0, _fila + 1, filtros, Estilos.Nota)], 0);
        Escribir(
            [Celdas.Texto(0, _fila + 1, $"Datos ficticios · generado el {FormatoEsMx.FechaYHora(_generado)}", Estilos.Nota)], 0);
        Escribir([], 0);

        var encabezado = _estructura.Columnas
            .Select((c, i) => Celdas.Texto(
                i, _fila + 1, c.Titulo, c.EsNumerica ? Estilos.EncabezadoDerecha : Estilos.EncabezadoIzquierda))
            .ToList();
        Escribir(encabezado, 0, 18);
        _filaDeEncabezado = _fila;
        _ultimaFilaDeDatos = _fila;
    }

    private void EscribirTotales(
        string etiqueta, Totales totales, uint desde, uint hasta, ClaseDeRenglon clase, byte nivel)
    {
        var etiquetaEnLaPrimera = totales.Valores.Count == 0 || totales.Valores[0] is null;
        if (!etiquetaEnLaPrimera)
        {
            // La primera columna ya tiene un total: la etiqueta va en su propio renglón, arriba.
            Escribir([Celdas.Texto(0, _fila + 1, etiqueta, Estilos.De(clase, TipoDato.Texto))], nivel);
        }

        var fila = _fila + 1;
        var celdas = new List<Cell>(totales.Valores.Count);
        for (var i = 0; i < _estructura.Columnas.Count; i++)
        {
            var columna = _estructura.Columnas[i];
            var estilo = Estilos.De(clase, columna.TipoDeTotal);
            if (i == 0 && etiquetaEnLaPrimera)
            {
                celdas.Add(Celdas.Texto(0, fila, etiqueta, Estilos.De(clase, TipoDato.Texto)));
                continue;
            }

            var valor = totales.Valores[i];
            if (valor is null)
            {
                celdas.Add(Celdas.Vacia(i, fila, estilo));
            }
            else if (hasta >= desde && Formula(i, desde, hasta, fila) is { } formula)
            {
                celdas.Add(Celdas.Formula(i, fila, formula, valor, estilo));
            }
            else
            {
                celdas.Add(Celdas.Valor(i, fila, valor, estilo));
            }
        }

        Escribir(celdas, nivel);
    }

    /// <summary>
    /// La fórmula de un total, o nulo si Excel no la puede calcular igual que el motor (entonces va el valor). En resumen
    /// los renglones ya vienen agregados: un conteo se suma y un promedio no se puede reconstruir.
    /// </summary>
    private string? Formula(int indice, uint desde, uint hasta, uint fila)
    {
        if (_columnas[indice] is not { Agregacion: { } agregacion } columna)
        {
            return null;
        }

        var rango = $"{Celdas.Columna(indice)}{desde}:{Celdas.Columna(indice)}{hasta}";
        if (agregacion == Agregacion.Ponderado)
        {
            return Cociente(columna.Campo, fila);
        }

        int? funcion = (Resumen, agregacion) switch
        {
            (true, Agregacion.Suma or Agregacion.Conteo) => 9,
            (true, Agregacion.Promedio) => null,
            (false, Agregacion.Suma) => 9,
            (false, Agregacion.Promedio) => 1,
            (_, Agregacion.Minimo) => 5,
            (_, Agregacion.Maximo) => 4,
            // COUNTA contaría también los encabezados de grupo, que están en la primera columna.
            (false, Agregacion.Conteo) when columna.Campo.Tipo == TipoDato.Texto => indice == 0 ? null : 3,
            (false, Agregacion.Conteo) => 2,
            _ => null,
        };

        return funcion is { } numero ? $"SUBTOTAL({numero.ToString(CultureInfo.InvariantCulture)},{rango})" : null;
    }

    /// <summary>Un porcentaje ponderado como fórmula solo si su numerador y su denominador están como sumas en la hoja.</summary>
    private string? Cociente(Campo campo, uint fila)
    {
        if (campo.Razon is not { } razon)
        {
            return null;
        }

        int Buscar(string clave) => Array.FindIndex(
            _columnas, c => c is { Agregacion: Agregacion.Suma } && c.Campo.Clave == clave);

        var numerador = Buscar(razon.Numerador);
        var denominador = Buscar(razon.Denominador);
        return numerador < 0 || denominador < 0
            ? null
            : $"IFERROR({Celdas.Referencia(numerador, fila)}/{Celdas.Referencia(denominador, fila)},0)";
    }

    private PageSetup ConfiguracionDeImpresion()
    {
        var pagina = _estructura.Reporte.Pagina;
        return new PageSetup
        {
            // 1: carta, 9: A4 y 5: oficio (legal).
            PaperSize = pagina.Tamano switch { TamanoHoja.A4 => 9u, TamanoHoja.Oficio => 5u, _ => 1u },
            Orientation = pagina.Orientacion == Orientacion.Horizontal ? OrientationValues.Landscape : OrientationValues.Portrait,
            FitToWidth = 1,
            FitToHeight = 0,
        };
    }

    private WorksheetPart Informacion()
    {
        var reporte = _estructura.Reporte;
        var datos = new List<(string Rotulo, string Valor)>
        {
            ("Reporte", reporte.Titulo),
            ("Origen", reporte.Origen.Titulo),
            ("Modo", reporte.Modo == ModoReporte.Resumen ? "Resumen" : "Detalle"),
            ("Agrupado por", reporte.Grupos.Count == 0 ? "—" : string.Join(", ", reporte.Grupos.Select(g => g.Campo.Titulo))),
            ("Columnas", string.Join(", ", _estructura.Columnas.Select(c => c.Titulo))),
        };
        datos.AddRange(_estructura.Filtros.Count == 0
            ? [("Filtros", "Sin filtros")]
            : _estructura.Filtros.Select((f, i) => (i == 0 ? "Filtros" : "", f)));
        datos.Add(("Renglones", _renglones.ToString("N0", CultureInfo.InvariantCulture)));
        datos.Add(("Generado", FormatoEsMx.FechaYHora(_generado)));
        datos.Add(("Datos", "Ficticios, de una distribuidora inventada para este proyecto."));

        var filas = new SheetData();
        uint numero = 0;
        foreach (var (rotulo, valor) in datos)
        {
            numero++;
            var fila = new Row { RowIndex = numero };
            fila.Append(Celdas.Texto(0, numero, rotulo, Estilos.Rotulo), Celdas.Texto(1, numero, valor, 0));
            filas.Append(fila);
        }

        var parte = _libro.AddNewPart<WorksheetPart>();
        parte.Worksheet = new Worksheet(
            new Columns(
                new Column { Min = 1, Max = 1, Width = 16, CustomWidth = true },
                new Column { Min = 2, Max = 2, Width = 90, CustomWidth = true }),
            filas);
        return parte;
    }

    private void GuardarLibro(List<(string Nombre, WorksheetPart Parte)> hojas, string ultimaColumna, uint ultimaDeDatos)
    {
        var lista = new Sheets();
        for (var i = 0; i < hojas.Count; i++)
        {
            lista.Append(new Sheet
            {
                Name = hojas[i].Nombre,
                SheetId = (uint)(i + 1),
                Id = _libro.GetIdOfPart(hojas[i].Parte),
            });
        }

        var nombres = new DefinedNames(
            new DefinedName($"'{HojaDelReporte}'!$A${_filaDeEncabezado}:${ultimaColumna}${ultimaDeDatos}")
            {
                Name = "_xlnm._FilterDatabase",
                LocalSheetId = 0,
                Hidden = true,
            },
            // El encabezado de la tabla se repite en cada hoja impresa.
            new DefinedName($"'{HojaDelReporte}'!${_filaDeEncabezado}:${_filaDeEncabezado}")
            {
                Name = "_xlnm.Print_Titles",
                LocalSheetId = 0,
            });

        _libro.Workbook = new Workbook(new BookViews(new WorkbookView()), lista, nombres);

        var propiedades = _documento!.PackageProperties;
        propiedades.Title = _estructura.Reporte.Titulo;
        propiedades.Creator = "Reporteador";
        propiedades.Created = _generado.UtcDateTime;
    }
}
