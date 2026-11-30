# Capturas que salen de los archivos: la primera hoja del PDF (con el motor de PDF de Windows) y el libro abierto en
# Excel (necesita Excel instalado). Baja los reportes de ejemplo de la app que ya está corriendo.
#
#   powershell -File docs/capturas/tomar-archivos.ps1 [-Url http://localhost:8082]
param([string]$Url = 'http://localhost:8082', [string]$Carpeta = $PSScriptRoot)

$ErrorActionPreference = 'Stop'
$temporal = Join-Path ([IO.Path]::GetTempPath()) "reporteador-$([guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory $temporal | Out-Null
$ejemplos = Invoke-RestMethod "$Url/api/ejemplos"

function Save-Reporte($clave, $salida, $destino) {
    $definicion = ($ejemplos | Where-Object { $_.clave -eq $clave }).definicion | ConvertTo-Json -Depth 8
    Invoke-WebRequest "$Url/api/reportes/$salida" -Method Post -UseBasicParsing -ContentType 'application/json; charset=utf-8' `
        -Body ([Text.Encoding]::UTF8.GetBytes($definicion)) -OutFile $destino
}

# --- La primera hoja del PDF, a 1200 px de ancho ---
Add-Type -AssemblyName System.Runtime.WindowsRuntime
$null = [Windows.Storage.StorageFile, Windows.Storage, ContentType = WindowsRuntime]
$null = [Windows.Data.Pdf.PdfDocument, Windows.Data.Pdf, ContentType = WindowsRuntime]
$null = [Windows.Storage.Streams.InMemoryRandomAccessStream, Windows.Storage.Streams, ContentType = WindowsRuntime]
$metodos = [System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 }
$conResultado = ($metodos | Where-Object { $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' })[0]
$sinResultado = ($metodos | Where-Object { $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncAction' })[0]
function Wait-Operacion($operacion, $tipo) { $t = $conResultado.MakeGenericMethod($tipo).Invoke($null, @($operacion)); $t.Wait(-1) | Out-Null; $t.Result }
function Wait-Accion($operacion) { $t = $sinResultado.Invoke($null, @($operacion)); $t.Wait(-1) | Out-Null }

foreach ($par in @(@('ventas-por-region', 'pdf-resumen'), @('octubre-por-vendedor', 'pdf-detalle'))) {
    $pdf = Join-Path $temporal "$($par[1]).pdf"
    Save-Reporte $par[0] 'pdf' $pdf
    $archivo = Wait-Operacion ([Windows.Storage.StorageFile]::GetFileFromPathAsync($pdf)) ([Windows.Storage.StorageFile])
    $documento = Wait-Operacion ([Windows.Data.Pdf.PdfDocument]::LoadFromFileAsync($archivo)) ([Windows.Data.Pdf.PdfDocument])
    $hoja = $documento.GetPage(0)
    $flujo = New-Object Windows.Storage.Streams.InMemoryRandomAccessStream
    $opciones = New-Object Windows.Data.Pdf.PdfPageRenderOptions
    $opciones.DestinationWidth = 1200
    Wait-Accion ($hoja.RenderToStreamAsync($flujo, $opciones))
    $lectura = [System.IO.WindowsRuntimeStreamExtensions]::AsStreamForRead($flujo.GetInputStreamAt(0))
    $destino = [IO.File]::Create((Join-Path $Carpeta "$($par[1]).png"))
    $lectura.CopyTo($destino)
    $destino.Close()
    $hoja.Dispose()
    "$($par[1]).png"
}

# --- El libro en Excel: la hoja del reporte y la gráfica nativa ---
$xlsx = Join-Path $temporal 'ventas-por-region.xlsx'
Save-Reporte 'ventas-por-region' 'excel' $xlsx
$excel = New-Object -ComObject Excel.Application
try {
    $excel.DisplayAlerts = $false
    $libro = $excel.Workbooks.Open($xlsx)
    $hoja = $libro.Worksheets.Item('Reporte')
    $hoja.Activate() | Out-Null
    $rango = $hoja.Range('A1:D24')
    $rango.CopyPicture(1, -4147) | Out-Null   # xlScreen, xlPicture: en vector, así se puede ampliar sin perder nitidez
    $lienzo = $hoja.ChartObjects().Add(0, 0, 2 * $rango.Width, 2 * $rango.Height)
    $lienzo.Activate() | Out-Null
    $lienzo.Chart.Paste() | Out-Null
    $foto = $lienzo.Chart.Shapes().Item(1)
    $foto.LockAspectRatio = 0
    $foto.Left = 0
    $foto.Top = 0
    $foto.Width = $lienzo.Chart.ChartArea.Width
    $foto.Height = $lienzo.Chart.ChartArea.Height
    $lienzo.Chart.Export((Join-Path $Carpeta 'excel.png'), 'PNG') | Out-Null
    $lienzo.Delete() | Out-Null
    'excel.png'

    $marco = $libro.Worksheets.Item('Gr' + [char]0x00E1 + 'fica').ChartObjects(1)
    $marco.Width = 1.6 * $marco.Width     # solo para la foto: el libro se cierra sin guardar
    $marco.Height = 1.6 * $marco.Height
    $marco.Chart.Export((Join-Path $Carpeta 'excel-grafica.png'), 'PNG') | Out-Null
    'excel-grafica.png'
    $libro.Close($false)
}
finally {
    $excel.Quit()
    [System.Runtime.InteropServices.Marshal]::ReleaseComObject($excel) | Out-Null
}
