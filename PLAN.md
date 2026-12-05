# Plan: generador de reportes PDF y Excel

Aplicación web y API en .NET para diseñar reportes sobre datos de ventas y descargarlos en PDF y en Excel. Se eligen las columnas, los filtros, las agrupaciones, los totales y una gráfica; la vista previa muestra lo mismo que después sale en los archivos, porque los tres los arma el mismo motor. Es un proyecto de portafolio: pequeño de mantener y pensado para mostrar SQL generado con seguridad, cálculo correcto de subtotales, exportación de archivos de verdad (con fórmulas y gráficas nativas en Excel y PDF etiquetado), buenas prácticas con .NET y Angular, y pruebas.

> **Nombre de trabajo: Reporteador** (así se le dice en México a un generador de reportes). En tu sitio aparece como "Generador de reportes PDF y Excel". Confirmado el 30 de noviembre de 2026.

> **Datos ficticios.** Las ventas, los clientes y los productos son inventados, de una distribuidora que no existe. La app, el README y cada archivo descargado lo dicen.

Dónde vive cada cosa:

- **Este plan:** `PLAN.md`, en la raíz del repositorio.
- **Código:** `F:\Respaldo\Respaldo\Cursos\Reporteador`, junto a Mediateca y Comprobante.
- **Repositorio:** `https://github.com/RafaelLeonTorres/reporteador` (público desde el 30 de noviembre de 2026).

---

## 1. Alcance

### Incluye (MVP)

- **Cuatro orígenes de datos** de una distribuidora ficticia, de enero de 2025 a noviembre de 2026: ventas (un renglón por partida), pedidos, productos y clientes.
- **Diseñar el reporte:** hasta 12 columnas, 8 filtros, 3 niveles de agrupación y 3 criterios de orden; totales por columna (suma, promedio, mínimo, máximo, conteo y porcentajes ponderados); modo **detalle** (renglón por registro) o **resumen** (un renglón por grupo); una gráfica de barras, líneas o dona; tamaño y orientación de la hoja, título y subtítulo.
- **Vista previa** en pantalla, calculada por el mismo motor que los archivos.
- **PDF:** encabezado, filtros aplicados, gráfica, tabla con encabezado que se repite en cada hoja, grupos con subtotales, total general, "Página X de Y", etiquetado para lectores de pantalla y con las fuentes incrustadas.
- **Excel:** hoja del reporte con números y fechas de verdad (no texto), formatos, subtotales con fórmulas `SUBTOTAL`, esquema para contraer grupos, encabezado fijo, filtro automático, configuración de impresión, una hoja con la gráfica nativa de Excel y otra con la información del reporte.
- **Reportes de ejemplo** listos para cargar y **tus reportes guardados** en el navegador.
- **API REST** documentada con OpenAPI (Scalar).

### No incluye (extensiones posibles)

- Subir datos propios (CSV o Excel) o conectarse a otra base de datos, y consultas SQL libres.
- Usuarios, reportes guardados en el servidor y envío programado por correo (esto último es otro proyecto del portafolio: "Servicio de tareas programadas").
- Tablas cruzadas (pivote) y tablas dinámicas de Excel.
- Exportar a CSV.

---

## 2. Tecnologías

| Capa | Tecnología |
|---|---|
| Núcleo | .NET 11 (C# 15), sin dependencias: catálogo de orígenes, validación de la definición, consulta SQL parametrizada, motor de cálculo en una pasada y formato es-MX |
| Datos | PostgreSQL 19 con Entity Framework Core 11 (Npgsql): tablas, vistas, migraciones y datos ficticios deterministas cargados con COPY binario |
| PDF | QuestPDF 2026.9 (licencia Community) en `Reporteador.Pdf`, con las fuentes Atkinson Hyperlegible (OFL) incrustadas y gráficas dibujadas en vector |
| Excel | Open XML SDK 3.5 (MIT) en `Reporteador.Excel`: escritura en flujo (`OpenXmlWriter`), fórmulas, estilos y gráfica nativa (DrawingML) |
| API | ASP.NET Core 11 con minimal APIs, OpenAPI y Scalar |
| Frontend | Angular 22 (última 22.x), Angular Material, zoneless, Signal Forms y Vitest |
| Pruebas | xUnit, `WebApplicationFactory` con Testcontainers (un PostgreSQL real y desechable), `OpenXmlValidator`, y solo en pruebas ClosedXML (lee el Excel y evalúa sus fórmulas) y PdfPig (lee el texto del PDF) |
| Infraestructura | Docker Compose (nginx con Angular, la API y PostgreSQL) y GitHub Actions |

Mismas versiones que Comprobante y Mediateca (.NET 11 y Angular 22), para poder mantener los tres juntos.

---

## 3. Arquitectura

La idea central: **una definición, una consulta, una pasada y tres salidas**.

```mermaid
flowchart LR
  subgraph Navegador
    UI[Angular 22: diseñador]
  end
  subgraph Compose["Docker Compose"]
    WEB["web: nginx con el build de Angular"]
    subgraph APIC["api: ASP.NET Core 11"]
      API[Endpoints y límites]
      CORE["Reporteador.Core: catálogo, validación, consulta y motor"]
      PDF["Reporteador.Pdf: QuestPDF"]
      XLSX["Reporteador.Excel: Open XML"]
    end
    DB[("db: PostgreSQL 19, ventas ficticias")]
  end
  UI -- "páginas y /api" --> WEB
  WEB -- "/api" --> API
  API --> CORE
  CORE -- "SQL con parámetros, transacción de solo lectura" --> DB
  CORE -- "eventos: grupo, renglón, subtotal, total" --> PDF
  CORE -- "eventos" --> XLSX
  CORE -- "eventos" --> API
```

El recorrido de un reporte:

1. `ValidadorDeDefinicion` revisa la definición contra el catálogo y devuelve los errores por campo, en español.
2. `ConstructorDeConsulta` arma el SQL. Los nombres de columnas y vistas salen **solo** del catálogo; los valores que escribe el usuario viajan como parámetros.
3. La API lo ejecuta en una transacción de solo lectura con límite de tiempo y entrega los renglones al motor conforme llegan.
4. `ProcesadorDeReporte` recorre los renglones una sola vez, ordenados por los grupos: acumula subtotales y totales, junta los datos de la gráfica y emite eventos (abrir grupo, renglón, cerrar grupo, total).
5. Cada salida es un `IEscritorDeReporte`: la vista previa (JSON), el PDF y el Excel. Así las tres cuadran siempre.

Estructura de carpetas:

```text
Reporteador/
├── PLAN.md                       este plan
├── README.md                     qué hace y cómo levantarlo
├── docker-compose.yml            web, api y db
├── .github/workflows/ci.yml      pruebas y prueba de humo de los tres contenedores
├── docs/                         banner y capturas del README (con el script que las toma)
├── backend/
│   ├── Dockerfile
│   ├── Reporteador.slnx
│   ├── src/
│   │   ├── Reporteador.Core/     catálogo, definición, validación, consulta, motor y formato
│   │   ├── Reporteador.Datos/    EF Core: modelo, vistas, migraciones, datos ficticios y ejecución
│   │   ├── Reporteador.Pdf/      PDF con QuestPDF, gráficas y fuentes
│   │   ├── Reporteador.Excel/    libro de Excel con Open XML, estilos y gráfica nativa
│   │   └── Reporteador.Api/      endpoints, límites y OpenAPI
│   └── tests/
│       ├── Reporteador.UnitTests/
│       └── Reporteador.IntegrationTests/
└── frontend/                     Angular 22
    ├── Dockerfile
    └── nginx.conf
```

---

## 4. Datos

Una distribuidora ficticia que vende papelería, cómputo, mobiliario, limpieza y cafetería desde seis sucursales de México.

| Tabla | Filas aproximadas | Notas |
|---|---|---|
| `sucursales` | 6 | Ciudad, estado y región |
| `vendedores` | 18 | Tres por sucursal |
| `categorias` | 5 | Con su tasa de IVA (cafetería, tasa 0) |
| `productos` | 60 | Precio, costo, existencia y mínimo |
| `clientes` | 240 | Segmento (minorista, mayorista, gobierno), ciudad y fecha de alta |
| `pedidos` | 12,000 | Folio, fecha, vendedor, forma de pago, estatus y fecha de entrega |
| `partidas` | 42,000 | Cantidad, precio, descuento, subtotal, IVA, total y costo |

- **Deterministas.** Un generador con semilla fija produce siempre los mismos datos (hasta el 30 de noviembre de 2026), con temporadas (regreso a clases, fin de año), crecimiento de un año al otro y casos reales: pedidos pendientes y cancelados, clientes que dejaron de comprar y productos bajo el mínimo. Así las pruebas pueden comparar contra totales conocidos.
- **Siembra idempotente.** Al arrancar, la API aplica las migraciones y, si la versión de los datos cambió, los vuelve a cargar con COPY binario dentro de una transacción, con un candado de PostgreSQL por si arrancan dos instancias.
- **Vistas.** `v_ventas`, `v_pedidos`, `v_productos` y `v_clientes` hacen las uniones y las columnas calculadas; el catálogo de la app describe las columnas de cada una.

---

## 5. La definición de un reporte

```jsonc
{
  "titulo": "Ventas por región y categoría",
  "subtitulo": "Enero a junio de 2026",
  "origen": "ventas",                    // ventas | pedidos | productos | clientes
  "modo": "resumen",                     // detalle | resumen
  "grupos": [{ "campo": "region" }, { "campo": "categoria" }],
  "columnas": [
    { "campo": "total", "agregacion": "suma" },
    { "campo": "margen", "agregacion": "ponderado" }
  ],
  "filtros": [
    { "campo": "fecha", "operador": "entre", "valores": ["2026-01-01", "2026-06-30"] },
    { "campo": "estatus", "operador": "noEnLista", "valores": ["Cancelado"] }
  ],
  "orden": [{ "campo": "total", "agregacion": "suma", "descendente": true }],
  "grafica": { "tipo": "barras", "categoria": "region", "medida": "total", "agregacion": "suma" },
  "pagina": { "tamano": "carta", "orientacion": "vertical" }
}
```

Límites: 12 columnas, 3 grupos, 8 filtros, 3 criterios de orden, 50 valores en una lista, 100 caracteres por valor, 120 de título y 200 de subtítulo.

### Reglas de cálculo

- **Los porcentajes no se promedian.** El margen de un grupo es la utilidad del grupo entre su subtotal (ponderado), no el promedio de los márgenes. Lo mismo el descuento y el ticket promedio.
- **El promedio de un grupo** sale de la suma y la cuenta de sus renglones, no del promedio de los promedios de sus subgrupos.
- **Todo con `decimal`.** Los importes no pasan por `double` en el servidor.
- **Valores vacíos** (un cliente sin compras) no cuentan para promedios, mínimos ni máximos, y se muestran como "—".
- En **resumen**, los subtotales salen de los grupos hijos y el nivel más interno son los renglones; en **detalle**, de los registros.

---

## 6. Filtros

| Tipo | Operadores |
|---|---|
| Texto con lista (estatus, región, categoría...) | es, no es, en la lista, fuera de la lista |
| Texto libre (cliente, producto, folio) | es, no es, contiene, empieza con, en la lista |
| Número, moneda y porcentaje | igual, distinto, mayor, mayor o igual, menor, menor o igual, entre |
| Fecha y mes | igual, antes de, hasta, después de, desde, entre |

Los porcentajes se escriben como `15` (por ciento) y se comparan como fracción. "Contiene" y "empieza con" no distinguen mayúsculas, y los caracteres `%` y `_` se buscan como texto.

---

## 7. Salidas

### PDF (`Reporteador.Pdf`)

Hoja carta, A4 u oficio, vertical u horizontal. De arriba abajo: logo y título, subtítulo, los filtros aplicados en palabras, la gráfica (barras con barras reales, líneas y dona dibujadas en vector, con sus valores escritos), la tabla con el encabezado repetido en cada hoja, encabezados de grupo, subtotales y total general, y el pie con "Datos ficticios" y "Página X de Y". Con muchas columnas la letra se achica; los importes no se parten. Idioma `es-MX` y fuentes incrustadas. Hasta **1,000 renglones** va además etiquetado (PDF/UA): etiquetar cada celda multiplica el peso por diez (9.3 MB contra 0.8 MB con 4,000 renglones). Tope: **5,000 renglones**.

### Excel (`Reporteador.Excel`)

- **Hoja "Reporte":** título, filtros y fecha; encabezado fijo con filtro automático; fechas, importes y porcentajes como valores con formato; grupos con esquema (para contraer) y subtotales con fórmulas `SUBTOTAL` (cada fórmula lleva además su valor ya calculado); anchos de columna; área y orientación de impresión, encabezado repetido y número de página.
- **Hoja "Gráfica":** los datos de la gráfica y la gráfica nativa de Excel (se puede editar).
- **Hoja "Información":** origen, modo, filtros, grupos, columnas, renglones y fecha de generación.
- El texto se escribe como cadena en la celda (nunca como fórmula): un nombre que empiece con `=` no ejecuta nada.
- Se escribe en flujo (`OpenXmlWriter`), sin armar el libro completo en memoria. Tope: **100,000 renglones**.

---

## 8. API

| Método y ruta | Para qué |
|---|---|
| `GET /api/health` | Saber si la API responde |
| `GET /api/origenes` | Los orígenes con sus campos, operadores, agregaciones y las opciones de los filtros |
| `GET /api/origenes/{origen}/campos/{campo}/valores?q=` | Sugerencias para filtros de texto libre (hasta 20) |
| `GET /api/ejemplos` | Reportes de ejemplo |
| `POST /api/reportes/vista-previa` | La definición → columnas, renglones (los primeros 200), subtotales, total, gráfica y cuántos renglones hay |
| `POST /api/reportes/pdf` | La definición → `application/pdf` |
| `POST /api/reportes/excel` | La definición → libro `.xlsx` |
| `GET /api/openapi/v1.json` · `GET /api/scalar` | La descripción OpenAPI y la página para probar la API |

Errores con `ProblemDetails` en español: 400 con los errores por campo (`columnas[1].agregacion`), 413 si la definición pesa más de 32 KB, 415 si no es JSON, 422 si el reporte pasa del límite de renglones del PDF o del Excel y 429 con `Retry-After`. Los archivos salen con `Content-Disposition` y `Cache-Control: no-store`.

---

## 9. Frontend (Angular 22)

| Ruta | Pantalla |
|---|---|
| `/` | Qué hace, los ejemplos, tus reportes guardados y el estado del servicio |
| `/disenador` | El diseñador: a la izquierda la configuración (datos, columnas, filtros, grupos, orden, gráfica, hoja) y a la derecha la vista previa con la gráfica, los botones de PDF, Excel y Guardar. En pantallas angostas va en una columna |

Prácticas, las mismas que en Mediateca y Comprobante: componentes standalone, signals, `@if` y `@for`, rutas con carga diferida, Angular Material (Material 3) con claro u oscuro, Signal Forms, la identidad visual de mi sitio (morado y Atkinson Hyperlegible) y diseño adaptable. La vista previa se actualiza sola al cambiar la definición (con una pausa corta) y descarta las respuestas viejas. Las gráficas son SVG propios con su tabla de datos para lectores de pantalla. Los reportes guardados viven en `localStorage`.

---

## 10. Seguridad

- **SQL:** ningún texto del usuario entra al SQL. Identificadores solo del catálogo, valores como parámetros, `ILIKE` con `%`, `_` y `\` escapados.
- **Base de datos:** las consultas de reportes corren en una transacción `READ ONLY` con `statement_timeout`.
- **Límites:** tamaño de la definición, renglones por salida, exportaciones simultáneas (4; sin fila, 429), solicitudes por IP y por minuto (cubetas para vista previa, exportar y consultar, y una global) y límite de tiempo por consulta.
- **Excel:** celdas de texto como texto, sin fórmulas que vengan de los datos.
- **nginx:** `Content-Security-Policy`, `X-Content-Type-Options`, `Referrer-Policy`, `X-Frame-Options`, `Permissions-Policy`, COOP y CORP, `limit_req`, tope de cuerpo y sin `Server`.
- **Registros:** método, ruta, estado, duración y, en los reportes, el origen, el modo y los renglones. Nunca los filtros ni el cuerpo.
- **Sin cuentas ni datos personales:** los datos son inventados y no se guarda nada de lo que se pide.

---

## 11. Pruebas

- **Unitarias (xUnit):** validación de la definición (muchos casos); el SQL y sus parámetros, con intentos de inyección; el motor (grupos, subtotales, promedios, porcentajes ponderados, vacíos, gráfica con "Otros"); el formato es-MX; los datos ficticios (siempre iguales); el Excel con `OpenXmlValidator` sin errores y leído con ClosedXML (valores, fórmulas que recalculan lo mismo, filtro, encabezado fijo, esquema); el PDF leído con PdfPig (texto, encabezados repetidos, paginación) y casos extremos.
- **Integración (WebApplicationFactory + Testcontainers):** la siembra en un PostgreSQL desechable, los totales de la vista previa contra SQL directo, cada ejemplo en las tres salidas, y los límites (400, 413, 415, 422, 429).
- **Frontend (Vitest):** la definición y sus operaciones, los componentes del diseñador, la vista previa, la gráfica, los servicios y los reportes guardados.
- **A mano y automatizado:** los libros se abren en Microsoft Excel sin reparación; los PDF se revisan hoja por hoja como imagen.
- **CI (GitHub Actions):** compilar y probar el backend, probar y compilar Angular, y una prueba de humo con los tres contenedores.

---

## 12. Configuración

```jsonc
// appsettings.json: sin secretos (la base de desarrollo es local y sus datos son inventados)
{
  "ConnectionStrings": {
    "Reportes": "Host=localhost;Port=5436;Database=reporteador;Username=reporteador;Password=reporteador-dev"
  },
  "Datos": { "SembrarAlIniciar": true },
  "Limites": {
    "DefinicionMaximaBytes": 32768,
    "FilasVistaPrevia": 200,
    "FilasPdf": 5000,
    "FilasExcel": 100000,
    "ExportacionesSimultaneas": 4,
    "SegundosPorConsulta": 15,
    "Solicitudes": { "VistaPrevia": 120, "Exportar": 20, "Consultar": 300, "Global": 600 }
  }
}
```

En Docker, los puertos y la contraseña se cambian con un archivo `.env` (no va a git): `WEB_PORT=8082`, `API_PORT=5082` y `DB_PORT=5436` por omisión, distintos a los de Mediateca (8080, 5080, 5433) y Comprobante (8081, 5081, 5435) para correr los tres a la vez.

---

## 13. Fases

Cada fase entrega algo que funciona, con pruebas. El trabajo va en la rama `implementacion`, que sale de `main`, y se une con un pull request.

**Dónde vamos (30 de noviembre de 2026).** Hechas las fases 0 a 7: los cuatro orígenes, el motor, la vista previa, el PDF, el Excel, el diseñador en Angular, los límites, la CI y el README. 106 pruebas unitarias y 44 de integración en el backend, y 65 en Angular. Los libros de los siete ejemplos abren en Microsoft Excel sin reparación y sus fórmulas recalculan igual; los PDF se revisaron como imagen; la app se auditó en 375 px y en escritorio, en claro y oscuro, sin fallas de contraste, desbordes ni controles sin nombre; la consola no tiene errores ni violaciones de la CSP. El repositorio ya es público: `implementacion` se unió a `main` y la CI salió en verde en GitHub, con las pruebas de integración en Linux y los tres contenedores. El artículo está publicado en el sitio, en español e inglés, y se revisó ahí junto con sus enlaces. Después, en la rama `retoques`: el diagrama del README se reacomodó para que se lea en GitHub y a la documentación de la API se le quitaron la barra de herramientas, el asistente y el botón de cliente de Scalar. Falta: probar con un lector de pantalla (una persona) y decidir si habrá demo pública.

### Fase 0. Base
- [x] Repositorio con `main`, `.gitignore`, `.editorconfig`, licencia MIT y este plan.
- [x] Solución .NET 11 y proyectos; app de Angular 22; Docker Compose con `web`, `api` y `db`.

### Fase 1. Datos y catálogo
- [x] Modelo, migraciones y vistas con EF Core; generador determinista y siembra con COPY (58,288 filas en unos 2 s).
- [x] Catálogo de orígenes y campos, y `GET /api/origenes`.

### Fase 2. Motor y vista previa
- [x] Definición, validación, constructor de SQL y motor de una pasada.
- [x] `POST /api/reportes/vista-previa` y siete ejemplos.

### Fase 3. Excel
- [x] Libro con formatos, subtotales con fórmulas, esquema, encabezado fijo, filtro, impresión y gráfica nativa.
- [x] `POST /api/reportes/excel`; pruebas y apertura en Excel.

### Fase 4. PDF
- [x] Plantilla, gráficas y accesibilidad; `POST /api/reportes/pdf`; pruebas y revisión visual.

### Fase 5. Frontend
- [x] Diseñador, vista previa, descargas, ejemplos y reportes guardados; pruebas con Vitest.

### Fase 6. Seguridad, CI y pulido
- [x] Límites, cabeceras y registros; prueba de humo en Docker (CI en verde en GitHub); accesibilidad y pantallas angostas.
- [ ] Probar con un lector de pantalla (lo tiene que hacer una persona).

### Fase 7. Cierre para el portafolio
- [x] README con banner, capturas, diagrama, decisiones y cómo correrlo.
- [ ] Decidir si hay demo pública (decisión del dueño del proyecto).

### Fase 8. Ponerlo en mi sitio
- [x] Artículo en español e inglés con capturas, y el proyecto como terminado en `_data/projects.yml`, en la rama `proyecto-reporteador` de `MiSitio2`, que sale de `origin/main`. Revisados con el build de Jekyll y en el navegador, y con `npm run check` y `npm test` del sitio.
- [x] Subir la rama, unirla a `main` y revisar el sitio publicado, después de publicar el repositorio.

### Extensiones
- [ ] Subir un CSV o Excel propio como origen.
- [ ] Reportes guardados en el servidor, con usuarios, y envío programado.
- [ ] Tabla cruzada (pivote) y exportación a CSV.

---

## 14. Decisiones

Confirmadas el 30 de noviembre de 2026:

1. **Alcance:** un diseñador de reportes sobre datos de ventas ficticios en PostgreSQL (no subir archivos propios ni solo una librería).
2. **Nombre y repositorio:** Reporteador, en `RafaelLeonTorres/reporteador`.
3. **Alcance de la entrega:** la app y también su publicación en el sitio (fase 8). Las ramas las crea el dueño del proyecto y los commits los hace Claude.

Tomadas al planear (se pueden cambiar):

4. **Un motor y tres salidas** (`IEscritorDeReporte`): la vista previa, el PDF y el Excel no pueden discrepar porque no hay tres cálculos.
5. **Excel con Open XML SDK y no ClosedXML:** para escribir en flujo y dibujar gráficas nativas, que ClosedXML no hace. ClosedXML se usa solo en las pruebas, como lector independiente.
6. **PDF con QuestPDF**, como Comprobante (ya probado dentro de Docker).
7. **Reportes guardados en el navegador**, no en el servidor: sin cuentas, nada de lo que escribe una persona se guarda ni se comparte con otra.
8. **Sin consultas libres:** el usuario elige de un catálogo; nunca escribe SQL.
9. **PDF etiquetado solo hasta 1,000 renglones** (tomada al medir): en listados largos el etiquetado pesaba más que el contenido.
10. **Sin `.env.example`:** las variables se documentan en `docker-compose.yml` y en el README (los permisos de Claude no dejan escribir archivos `.env`).

---

## 15. Criterios de aceptación del MVP

1. `docker compose up -d --build --wait` levanta la web, la API y la base con los datos cargados, sin configurar nada.
2. Cada reporte de ejemplo se ve en la vista previa y se descarga en PDF y Excel, y los tres muestran los mismos totales.
3. Los totales de un reporte coinciden con una consulta SQL directa a la base.
4. El Excel abre en Microsoft Excel sin pedir reparación; sus subtotales se recalculan al editar y la gráfica es una gráfica de Excel.
5. El PDF repite el encabezado en cada hoja y numera las páginas.
6. Los intentos de inyección de SQL se rechazan con un 400 y la base no cambia.
7. Las pruebas de backend y frontend pasan en GitHub Actions.

---

## 16. Riesgos

| Riesgo | Cómo se mitiga |
|---|---|
| Un Excel generado a mano puede pedir "reparar" al abrirse | `OpenXmlValidator` en las pruebas, lectura con ClosedXML y apertura real en Excel |
| Reportes enormes tumban la memoria o tardan | Topes de renglones por salida, conteo antes de generar, escritura en flujo, límite de tiempo y de exportaciones simultáneas |
| Los totales de las tres salidas no cuadran | Un solo motor, con pruebas contra SQL directo |
| Inyección de SQL desde el constructor | Identificadores solo del catálogo, parámetros, transacción de solo lectura y pruebas con intentos de inyección |
| Licencia de QuestPDF | La Community es gratuita para este proyecto (individuo y código abierto); el README lo explica |
| Diferencias de formato entre Windows y el contenedor | Formato es-MX definido en código, sin depender de la cultura del sistema |

---

## 17. Fuentes

- Estándar Office Open XML (ECMA-376), hojas de cálculo y gráficas DrawingML: <https://ecma-international.org/publications-and-standards/standards/ecma-376/>
- Open XML SDK: <https://github.com/dotnet/Open-XML-SDK>
- Función `SUBTOTAL` de Excel (ignora los subtotales anidados): <https://support.microsoft.com/es-es/office/subtotales-funci%C3%B3n-subtotales-7b027003-f060-4ade-9040-e478765b9939>
- QuestPDF: <https://www.questpdf.com/> y su licencia Community: <https://www.questpdf.com/license/community.html>
- PostgreSQL 19, `COPY` y transacciones de solo lectura: <https://www.postgresql.org/docs/19/>
