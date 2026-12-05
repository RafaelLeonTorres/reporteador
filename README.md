<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/banner-oscuro.png">
    <img src="docs/banner-claro.png" alt="Reporteador: reportes en PDF y Excel, con subtotales y gráficas" width="100%">
  </picture>
</p>

# Reporteador

[![CI](https://github.com/RafaelLeonTorres/reporteador/actions/workflows/ci.yml/badge.svg)](https://github.com/RafaelLeonTorres/reporteador/actions/workflows/ci.yml)

Generador de reportes **PDF y Excel**: eliges columnas, filtros, agrupaciones, totales y una gráfica sobre las ventas de una distribuidora, ves la vista previa y descargas el archivo. La vista previa, el PDF y el Excel salen del mismo motor, así que los tres dicen lo mismo.

Proyecto de portafolio con **.NET 11**, **EF Core 11**, **PostgreSQL 19** y **Angular 22**, en tres contenedores de Docker. Su diseño visual es el de [mi sitio](https://rafaelleontorres.github.io/mi-sitio2/) y su estructura la de [Comprobante](https://github.com/RafaelLeonTorres/comprobante) y [Mediateca](https://github.com/RafaelLeonTorres/mediateca).

> **Datos ficticios.** La distribuidora, sus clientes, sus productos y sus ventas son inventados. Lo dicen la pantalla, este README y cada archivo descargado.

## Capturas

Un recorrido de medio minuto: el ejemplo de ventas por región y categoría, con su gráfica y sus subtotales; la gráfica cambia a dona y a categorías sin recargar, y el PDF se descarga con lo mismo que se ve en pantalla. El mismo recorrido, en video y con más resolución, está en el [artículo de mi sitio](https://rafaelleontorres.github.io/mi-sitio2/blog/como-funciona-reporteador/).

![Recorrido animado por el ejemplo de ventas: la tabla con subtotales, la gráfica que cambia a dona y la descarga del PDF](docs/capturas/demo.gif)

| | |
|---|---|
| [![Diseñador: la configuración a la izquierda y, a la derecha, la gráfica de barras y la tabla con subtotales](docs/capturas/disenador.png)](docs/capturas/disenador.png) | [![La gráfica de líneas de ventas por mes, en tema oscuro](docs/capturas/disenador-oscuro.png)](docs/capturas/disenador-oscuro.png) |
| [![Filtros y grupos abiertos con un detalle por sucursal y vendedor](docs/capturas/detalle.png)](docs/capturas/detalle.png) | [![Inicio: qué hace y los reportes de ejemplo](docs/capturas/inicio.png)](docs/capturas/inicio.png) |

**Lo que se descarga.** A la izquierda la primera hoja del PDF; a la derecha, el libro abierto en Excel con su filtro y sus subtotales, y su gráfica nativa.

| | |
|---|---|
| [![PDF: título, filtros, gráfica de barras y tabla con subtotales por región](docs/capturas/pdf-resumen.png)](docs/capturas/pdf-resumen.png) | [![Excel: encabezado fijo con filtros y subtotales por región](docs/capturas/excel.png)](docs/capturas/excel.png) |
| [![PDF de detalle, en hoja horizontal, agrupado por sucursal y vendedor](docs/capturas/pdf-detalle.png)](docs/capturas/pdf-detalle.png) | [![La gráfica nativa de Excel](docs/capturas/excel-grafica.png)](docs/capturas/excel-grafica.png) |

Cómo se toman: [docs/capturas/LEEME.md](docs/capturas/LEEME.md).

## Qué hace

- **Cuatro orígenes:** ventas (un renglón por partida), pedidos, productos y clientes, de enero de 2025 a noviembre de 2026.
- **Diseñar:** hasta 12 columnas, 8 filtros, 3 niveles de grupo y 3 criterios de orden; suma, promedio, mínimo, máximo, conteo y porcentajes **ponderados**; modo detalle o resumen; gráfica de barras, líneas o dona; carta, A4 u oficio, vertical u horizontal.
- **Vista previa** en pantalla, que se actualiza sola, con errores explicados junto al filtro que los causa.
- **PDF** con encabezado de tabla repetido, grupos, subtotales, gráfica en vector, «Página X de Y» y fuentes incrustadas; etiquetado para lectores de pantalla (PDF/UA) hasta 1,000 renglones.
- **Excel** con números y fechas de verdad, subtotales con fórmulas `SUBTOTAL`, esquema para contraer grupos, encabezado fijo, filtro automático, configuración de impresión y gráfica **nativa** (editable).
- **Reportes de ejemplo** y **tus reportes guardados** en el navegador.
- **API REST** con OpenAPI y [Scalar](https://scalar.com/) en `/api/scalar`.

## Estado

Terminado el MVP (30 de noviembre de 2026). 106 pruebas unitarias y 44 de integración en el backend y 65 en Angular; los libros se abrieron en Microsoft Excel sin pedir reparación y sus fórmulas recalculan lo mismo que calculó el motor. Falta probarlo con un lector de pantalla (lo tiene que hacer una persona) y decidir si habrá demo pública: por ahora se corre en local con Docker. El detalle y las fases están en [PLAN.md](PLAN.md).

## Cómo está armado

```mermaid
flowchart TB
  subgraph entrada["Una definición"]
    direction LR
    UI["Angular 22<br/>diseñador"] -- "/api" --> N["web: nginx"] --> API["api: ASP.NET Core 11"]
  end
  subgraph consulta["Una consulta"]
    direction LR
    V["ValidadorDeDefinicion"] --> Q["ConstructorDeConsulta<br/>(SQL con parámetros)"] --> DB[("PostgreSQL 19<br/>vistas")]
  end
  subgraph salida["Una pasada y tres salidas"]
    direction LR
    M["ProcesadorDeReporte"] --> P["Vista previa (JSON)"] & PDF["PDF (QuestPDF)"] & X["Excel (Open XML)"]
  end
  entrada --> consulta
  consulta -- "renglones" --> salida
```

**Una definición, una consulta, una pasada y tres salidas.** El navegador manda una *definición* (qué columnas, qué filtros, qué grupos). La API la revisa contra un catálogo de campos, arma el SQL, y el motor recorre los renglones una sola vez: abre y cierra grupos, acumula subtotales, junta los datos de la gráfica y avisa a la salida elegida. El PDF y el Excel no calculan nada por su cuenta.

```jsonc
{
  "titulo": "Ventas por región y categoría",
  "origen": "ventas",
  "modo": "resumen",
  "grupos": [{ "campo": "region" }, { "campo": "categoria" }],
  "columnas": [
    { "campo": "total", "agregacion": "suma" },
    { "campo": "margen", "agregacion": "ponderado" }
  ],
  "filtros": [
    { "campo": "fecha", "operador": "entre", "valores": ["2026-01-01", "2026-11-30"] },
    { "campo": "estatus", "operador": "noEnLista", "valores": ["Cancelado"] }
  ],
  "orden": [{ "campo": "total", "agregacion": "suma", "descendente": true }],
  "grafica": { "tipo": "barras", "categoria": "region", "medida": "total", "agregacion": "suma" },
  "pagina": { "tamano": "carta", "orientacion": "vertical" }
}
```

## Decisiones técnicas

- **Los porcentajes no se promedian.** El margen de un grupo es su utilidad entre su subtotal; el descuento y el ticket promedio, igual. El promedio de un grupo sale de la suma y la cuenta de sus renglones, no de los promedios de sus subgrupos. «Otros» en una gráfica junta los acumuladores, no los valores.
- **SQL sin inyección posible.** Los nombres de columnas y vistas salen solo del catálogo; lo que escribe una persona viaja como parámetro, `%` y `_` se buscan como texto, y la consulta corre en una transacción `READ ONLY` con `statement_timeout`.
- **Excel con Open XML SDK.** Se escribe en flujo y permite gráficas nativas (DrawingML), que otras librerías no hacen. Las fórmulas de subtotal usan `SUBTOTAL`, que ignora los subtotales anidados: el total general se calcula sobre todo el bloque. Cada fórmula lleva además su valor, y una prueba compara que ClosedXML (un lector independiente) recalcule lo mismo.
- **Texto que parece fórmula, como texto.** Las celdas de texto son cadenas en la celda: un cliente llamado `=HYPERLINK(...)` no ejecuta nada.
- **PDF con QuestPDF y gráficas SVG** propias, con las fuentes Atkinson Hyperlegible incrustadas, así sale igual en Windows, Linux y el contenedor.
- **Etiquetado hasta 1,000 renglones.** Etiquetar cada celda multiplica el peso del PDF por diez (9.3 MB contra 0.8 MB con 4,000 renglones): los listados largos van sin etiquetas.
- **Formato es-MX en el código** (`$1,234.50`, `12.3 %`, `nov 2026`), sin depender de la cultura del sistema.
- **Datos deterministas.** Un generador con semilla fija produce siempre las mismas filas, así las pruebas comparan contra totales conocidos y contra SQL directo.
- **Nada se guarda en el servidor.** No hay cuentas; los reportes guardados viven en `localStorage`.

## Levantar todo por primera vez

Requisitos: Docker Desktop (o Docker Engine con Compose).

```powershell
git clone https://github.com/RafaelLeonTorres/reporteador.git
```

```powershell
cd reporteador
```

```powershell
docker compose up -d --build --wait
```

Abre <http://localhost:8082>. La API de Scalar está en <http://localhost:8082/api/scalar>.

### Qué pasa en el primer arranque

La API aplica las migraciones y carga los datos ficticios (11,729 pedidos, 46,230 partidas, 240 clientes y 60 productos) con `COPY` binario, en unos 2 s. Con las imágenes ya construidas, `docker compose up --wait` tarda unos 22 s en frío; con la base al día no carga nada.

### Si algo falla

- `docker compose ps` dice qué contenedor no está sano y `docker compose logs api` explica por qué.
- Si el puerto 8082, 5082 o 5436 está ocupado, cámbialo en un archivo `.env` (abajo).
- `docker compose down -v` borra la base: al volver a levantar se siembra de nuevo.
- Si ya habías levantado una versión anterior (con PostgreSQL 18), hazlo: la imagen de la 19 no arranca sobre una base creada con la 18 (el contenedor `db` se detiene con un error que dice que hay datos en `/var/lib/postgresql/18/docker`).

## Uso diario

```powershell
docker compose up -d --wait
```

```powershell
docker compose watch
```

`watch` recompila la imagen cuando cambia el código.

## Configuración

Docker Compose funciona sin configurar nada. Para cambiar la contraseña de la base o los puertos, crea un archivo `.env` junto a `docker-compose.yml` (no va a git):

```ini
POSTGRES_PASSWORD=otra-contrasena
WEB_PORT=8082
API_PORT=5082
DB_PORT=5436
```

Los límites de la API están en `backend/src/Reporteador.Api/appsettings.json`:

| Clave de `Limites` | Valor | Qué limita |
|---|---|---|
| `DefinicionMaximaBytes` | 32,768 | Tamaño del JSON de una definición |
| `FilasVistaPrevia` | 200 | Renglones que se mandan a la pantalla (los totales son de todos) |
| `FilasPdf` / `FilasExcel` | 5,000 / 100,000 | Renglones por archivo (422 si se pasan) |
| `ExportacionesSimultaneas` | 4 | Archivos generándose a la vez (429 si no hay lugar) |
| `SegundosPorConsulta` | 15 | `statement_timeout` de cada consulta |
| `Solicitudes:*` | 120, 20, 300 y 600 | Vista previa, exportar, consultar y total, por IP y por minuto |

## API

| Método y ruta | Para qué |
|---|---|
| `GET /api/health` | Saber si la API responde |
| `GET /api/origenes` | Orígenes, campos, operadores, agregaciones, opciones de los filtros y el periodo de los datos |
| `GET /api/origenes/{origen}/campos/{campo}/valores?q=` | Sugerencias para filtros de texto (hasta 20) |
| `GET /api/ejemplos` | Reportes de ejemplo |
| `POST /api/reportes/vista-previa` | Columnas, primeros renglones, subtotales, total, gráfica y cuántos renglones hay |
| `POST /api/reportes/pdf` · `POST /api/reportes/excel` | El archivo, con `Content-Disposition` y `Cache-Control: no-store` |

Errores en `ProblemDetails` en español: 400 por campo (`columnas[1].agregacion`), 413, 415, 422 (demasiados renglones o consulta demasiado lenta) y 429 con `Retry-After`.

```bash
curl -X POST http://localhost:8082/api/reportes/excel \
  -H 'Content-Type: application/json' \
  -d '{"titulo":"Ventas por región","origen":"ventas","modo":"resumen","grupos":[{"campo":"region"}],"columnas":[{"campo":"total","agregacion":"suma"}]}' \
  -o ventas.xlsx
```

### Tiempos medidos

En Docker, en mi computadora (la primera llamada de cada tipo es la más lenta): vista previa de las 46,230 partidas en 0.2 s; un Excel con todas ellas y 8 columnas (2.6 MB) en 1.2 a 2.5 s; un PDF de 3,940 renglones (1.5 MB) en 1.3 a 1.8 s.

## Seguridad

- SQL con identificadores del catálogo y parámetros; transacción de solo lectura con límite de tiempo.
- Límites de tamaño (nginx y API), de renglones, de exportaciones simultáneas y de solicitudes por IP.
- nginx: `Content-Security-Policy`, `X-Content-Type-Options`, `Referrer-Policy`, `X-Frame-Options`, `Permissions-Policy`, COOP y CORP, `server_tokens off`; la API no dice qué servidor es.
- Los registros llevan método, ruta, estado, duración y, en los reportes, origen, modo y renglones. Nunca filtros ni cuerpos; nginx no registra IP.
- La API y la base solo se publican en `127.0.0.1`.

## Desarrollo

Requisitos: SDK de .NET 11, Node 24 y Docker (para la base y las pruebas de integración).

```powershell
docker compose up -d --wait db
```

```powershell
dotnet run --project backend/src/Reporteador.Api
```

```powershell
npm --prefix frontend ci
```

```powershell
npm --prefix frontend start
```

La API queda en <http://localhost:5082> y la app en <http://localhost:4200>, que pasa `/api` a la API (`proxy.conf.json`). Para crear una migración: `dotnet tool restore` y `dotnet ef migrations add Nombre --project backend/src/Reporteador.Datos --startup-project backend/src/Reporteador.Datos --output-dir Migraciones`.

## Pruebas

```powershell
dotnet test backend/Reporteador.slnx
```

```powershell
npm --prefix frontend test -- --watch=false
```

Las unitarias cubren el motor, el SQL (con intentos de inyección), la validación, el formato, los datos ficticios, el Excel (con `OpenXmlValidator` y ClosedXML) y el PDF (leído con PdfPig). Las de integración levantan un PostgreSQL 19 desechable con Testcontainers y revisan totales contra SQL directo, cada ejemplo en las tres salidas y los límites. Con la variable de entorno `MUESTRAS=<carpeta>` algunas pruebas guardan sus archivos para revisarlos. En cada pull request, la CI además levanta los tres contenedores y prueba cabeceras, límites y archivos a través de nginx.

## Estructura

```text
reporteador/
├── PLAN.md                  alcance, diseño, fases y decisiones
├── docker-compose.yml       web, api y db
├── docs/                    banner y capturas, con los scripts que los hacen
├── backend/
│   ├── Dockerfile
│   ├── src/
│   │   ├── Reporteador.Core/    catálogo, definición, SQL, motor y formato (sin paquetes)
│   │   ├── Reporteador.Datos/   EF Core, vistas, datos ficticios y lectura
│   │   ├── Reporteador.Excel/   libro de Excel con Open XML y gráfica nativa
│   │   ├── Reporteador.Pdf/     PDF con QuestPDF, gráficas SVG y fuentes
│   │   └── Reporteador.Api/     endpoints, límites y errores
│   └── tests/
└── frontend/                Angular 22 y nginx
```

## Licencia

El código es [MIT](LICENSE). Componentes de terceros: [QuestPDF](https://www.questpdf.com/license/community.html) bajo su licencia **Community** (gratuita para personas, proyectos de código abierto y organizaciones chicas; no es una licencia de código abierto), [Open XML SDK](https://github.com/dotnet/Open-XML-SDK) (MIT), [Npgsql](https://www.npgsql.org/) (PostgreSQL License) y las fuentes [Atkinson Hyperlegible](https://www.brailleinstitute.org/freefont/) (SIL OFL 1.1, ver `backend/src/Reporteador.Pdf/Fuentes/`).
