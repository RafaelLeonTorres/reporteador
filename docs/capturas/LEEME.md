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
