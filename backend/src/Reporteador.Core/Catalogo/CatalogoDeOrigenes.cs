namespace Reporteador.Core.Catalogo;

/// <summary>
/// Lo que se puede reportar. Cada origen corresponde a una vista de la base de datos (<c>Reporteador.Datos</c>) con las
/// mismas columnas; una prueba de integración revisa que no se desfasen.
/// </summary>
public static class CatalogoDeOrigenes
{
    private static readonly Agregacion[] Aditivas =
        [Agregacion.Suma, Agregacion.Promedio, Agregacion.Minimo, Agregacion.Maximo, Agregacion.Conteo];

    private static readonly Agregacion[] NoAditivas =
        [Agregacion.Promedio, Agregacion.Minimo, Agregacion.Maximo, Agregacion.Conteo];

    private static readonly Agregacion[] DeFecha = [Agregacion.Minimo, Agregacion.Maximo, Agregacion.Conteo];

    public static IReadOnlyList<Origen> Todos { get; } = [Ventas(), Pedidos(), Productos(), Clientes()];

    public static Origen? Buscar(string? clave) => Todos.FirstOrDefault(o => o.Clave == clave);

    private static Origen Ventas() => new()
    {
        Clave = "ventas",
        Titulo = "Ventas",
        Descripcion = "Un renglón por cada partida de cada pedido: qué se vendió, a quién y con qué utilidad.",
        Vista = "v_ventas",
        Campos =
        [
            .. Calendario(),
            Texto("folio", "Folio", 11, OrigenDeValores.Sugerencias),
            .. Cliente(),
            Lista("region", "Región", 11),
            Lista("sucursal", "Sucursal", 14),
            Lista("vendedor", "Vendedor", 18),
            Lista("categoria", "Categoría", 13),
            Texto("producto", "Producto", 28, OrigenDeValores.Sugerencias),
            Texto("sku", "SKU", 9, OrigenDeValores.Sugerencias),
            Entero("cantidad", "Cantidad"),
            Moneda("precio_unitario", "Precio unitario", aditiva: false),
            Porcentaje("descuento", "Descuento", "importe_descuento", "importe_bruto"),
            Moneda("importe_descuento", "Importe descontado"),
            Moneda("subtotal", "Subtotal"),
            Moneda("iva", "IVA"),
            Moneda("total", "Total"),
            Moneda("costo", "Costo"),
            Moneda("utilidad", "Utilidad"),
            Porcentaje("margen", "Margen", "utilidad", "subtotal"),
            Lista("forma_pago", "Forma de pago", 15),
            Lista("estatus", "Estatus", 11),
        ],
    };

    private static Origen Pedidos() => new()
    {
        Clave = "pedidos",
        Titulo = "Pedidos",
        Descripcion = "Un renglón por pedido: su importe, cuántas piezas lleva y cuánto tardó en entregarse.",
        Vista = "v_pedidos",
        Campos =
        [
            .. Calendario(),
            Texto("folio", "Folio", 11, OrigenDeValores.Sugerencias),
            .. Cliente(),
            Lista("region", "Región", 11),
            Lista("sucursal", "Sucursal", 14),
            Lista("vendedor", "Vendedor", 18),
            Lista("forma_pago", "Forma de pago", 15),
            Lista("estatus", "Estatus", 11),
            Entero("partidas", "Partidas"),
            Entero("piezas", "Piezas"),
            Moneda("subtotal", "Subtotal"),
            Moneda("iva", "IVA"),
            Moneda("total", "Total"),
            Moneda("utilidad", "Utilidad"),
            Porcentaje("margen", "Margen", "utilidad", "subtotal"),
            Entero("dias_entrega", "Días de entrega", aditiva: false, sugerida: Agregacion.Promedio),
        ],
    };

    private static Origen Productos() => new()
    {
        Clave = "productos",
        Titulo = "Productos",
        Descripcion = "El catálogo con su precio, su existencia y lo que ha vendido en pedidos no cancelados.",
        Vista = "v_productos",
        Campos =
        [
            Texto("sku", "SKU", 9, OrigenDeValores.Sugerencias),
            Texto("producto", "Producto", 30, OrigenDeValores.Sugerencias),
            Lista("categoria", "Categoría", 13),
            Moneda("precio", "Precio de lista", aditiva: false),
            Moneda("costo", "Costo unitario", aditiva: false),
            Porcentaje("margen_lista", "Margen de lista", "utilidad_lista", "precio"),
            Entero("existencia", "Existencia"),
            Entero("minimo", "Mínimo"),
            Lista("bajo_minimo", "Bajo el mínimo", 10),
            Entero("unidades_vendidas", "Unidades vendidas"),
            Moneda("vendido", "Ventas sin IVA"),
            Fecha("ultima_venta", "Última venta"),
        ],
    };

    private static Origen Clientes() => new()
    {
        Clave = "clientes",
        Titulo = "Clientes",
        Descripcion = "Un renglón por cliente: cuánto ha comprado, su ticket promedio y cuándo compró por última vez.",
        Vista = "v_clientes",
        Campos =
        [
            .. Cliente(),
            Lista("sucursal", "Sucursal", 14),
            Lista("region", "Región", 11),
            Fecha("alta", "Cliente desde"),
            Entero("pedidos", "Pedidos"),
            Moneda("compras", "Compras"),
            Ponderado("ticket_promedio", "Ticket promedio", TipoDato.Moneda, 13, "compras", "pedidos"),
            Fecha("ultima_compra", "Última compra"),
            Entero("dias_sin_comprar", "Días sin comprar", aditiva: false, sugerida: Agregacion.Promedio),
        ],
    };

    private static Campo[] Calendario() =>
    [
        Fecha("fecha", "Fecha"),
        Lista("anio", "Año", 6),
        Lista("trimestre", "Trimestre", 9),
        new Campo { Clave = "mes", Titulo = "Mes", Tipo = TipoDato.Mes, Agrupable = true, Agregaciones = DeFecha, Ancho = 9 },
    ];

    private static Campo[] Cliente() =>
    [
        Texto("cliente", "Cliente", 28, OrigenDeValores.Sugerencias),
        Lista("segmento", "Segmento", 11),
        Lista("ciudad", "Ciudad", 16),
        Lista("estado", "Estado", 16),
    ];

    private static Campo Texto(string clave, string titulo, float ancho, OrigenDeValores valores) => new()
    {
        Clave = clave,
        Titulo = titulo,
        Tipo = TipoDato.Texto,
        Agrupable = true,
        Agregaciones = [Agregacion.Conteo],
        Valores = valores,
        Ancho = ancho,
    };

    private static Campo Lista(string clave, string titulo, float ancho) => Texto(clave, titulo, ancho, OrigenDeValores.Lista);

    private static Campo Fecha(string clave, string titulo) =>
        new() { Clave = clave, Titulo = titulo, Tipo = TipoDato.Fecha, Agrupable = true, Agregaciones = DeFecha, Ancho = 11 };

    private static Campo Moneda(string clave, string titulo, bool aditiva = true) => new()
    {
        Clave = clave,
        Titulo = titulo,
        Tipo = TipoDato.Moneda,
        Agregaciones = aditiva ? Aditivas : NoAditivas,
        AgregacionSugerida = aditiva ? Agregacion.Suma : null,
        Ancho = 13,
    };

    private static Campo Entero(string clave, string titulo, bool aditiva = true, Agregacion? sugerida = null) => new()
    {
        Clave = clave,
        Titulo = titulo,
        Tipo = TipoDato.Entero,
        Agregaciones = aditiva ? Aditivas : NoAditivas,
        AgregacionSugerida = sugerida ?? (aditiva ? Agregacion.Suma : null),
        Ancho = 10,
    };

    private static Campo Porcentaje(string clave, string titulo, string numerador, string denominador) =>
        Ponderado(clave, titulo, TipoDato.Porcentaje, 9, numerador, denominador);

    /// <summary>Un cociente: el de un grupo es la suma del numerador entre la del denominador.</summary>
    private static Campo Ponderado(
        string clave, string titulo, TipoDato tipo, float ancho, string numerador, string denominador) => new()
        {
            Clave = clave,
            Titulo = titulo,
            Tipo = tipo,
            Agregaciones = [Agregacion.Ponderado],
            AgregacionSugerida = Agregacion.Ponderado,
            Razon = new Razon(numerador, denominador),
            Ancho = ancho,
        };
}
