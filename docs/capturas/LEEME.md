# Capturas del README

Salen de la app corriendo, no de un montaje. Con `docker compose up -d --build --wait` (la app en `http://localhost:8082`):

```bash
node docs/capturas/tomar-capturas.mjs                 # inicio, disenador, disenador-oscuro y detalle
```

```powershell
powershell -File docs/capturas/tomar-archivos.ps1     # pdf-resumen, pdf-detalle, excel y excel-grafica
```

- `tomar-capturas.mjs` usa Edge o Chrome sin interfaz y le habla por el protocolo DevTools; solo necesita Node 22 o
  más reciente. Abre los ejemplos de la app, así que todo sale siempre igual. Acepta otra dirección, otra carpeta y el
  formato: `node docs/capturas/tomar-capturas.mjs http://localhost:4200 salida webp`. Si no encuentra el navegador,
  dile cuál con la variable `NAVEGADOR`.
- `tomar-archivos.ps1` (Windows) baja el PDF y el Excel de dos ejemplos, convierte la primera hoja del PDF con el motor
  de Windows y fotografía la hoja y la gráfica del libro en Excel (necesita Excel instalado).

Lo único que cambia entre corridas es la fecha de «generado el» y el tiempo de cálculo.

Los banners del README (`docs/banner-claro.png` y `docs/banner-oscuro.png`) los dibuja `dotnet run docs/banner.cs`.

## El recorrido (`demo.gif`)

Lo graba el repositorio de [mi sitio](https://github.com/RafaelLeonTorres/mi-sitio2), porque de la misma grabación salen el video del artículo y este GIF (800 px de ancho y 10 cuadros por segundo). Igual que `tomar-capturas.mjs`, maneja Edge o Chrome sin interfaz por el protocolo DevTools; el video y el GIF los arma ffmpeg. Con la app en `http://localhost:8082`, desde la carpeta del sitio:

```bash
node scripts/videos/grabar-demos.mjs reporteador /tmp/gif   # deja /tmp/gif/reporteador.gif, que aquí se llama demo.gif
```
