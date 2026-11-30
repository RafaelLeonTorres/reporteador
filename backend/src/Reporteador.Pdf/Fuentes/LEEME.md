# Fuentes del PDF

El PDF usa **Atkinson Hyperlegible Next**, del [Braille Institute](https://www.brailleinstitute.org/freefont/), la misma
de mi sitio: sus letras se distinguen unas de otras (la `l`, la `I` y el `1`; el `0` con diagonal), y eso ayuda a leer
columnas de cifras.

| Archivo | Uso |
|---|---|
| `AtkinsonHyperlegibleNext-Regular.ttf` | texto normal |
| `AtkinsonHyperlegibleNext-SemiBold.ttf` | encabezados de tabla y grupos |
| `AtkinsonHyperlegibleNext-Bold.ttf` | subtotales y totales |
| `AtkinsonHyperlegibleNext-ExtraBold.ttf` | el título |

Licencia: **SIL Open Font License 1.1** (`OFL-Atkinson-Hyperlegible-Next.txt`). Se pueden usar, copiar y redistribuir,
también dentro de un producto, siempre que se conserve el aviso de licencia y no se vendan por separado.

Van **incrustadas como recursos del ensamblado** (`fuentes/<archivo>`, ver `Reporteador.Pdf.csproj`) y `MotorPdf` las
registra al primer uso. QuestPDF está configurado con `UseSystemFonts = false`: el PDF sale igual en Windows, Linux y el
contenedor, y cada PDF lleva solo los glifos que usa. Un carácter que la fuente no tiene sale como un cuadrito en lugar
de detener la generación.
