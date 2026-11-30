namespace Reporteador.Datos.Modelo;

public sealed class Sucursal
{
    public int Id { get; init; }
    public required string Nombre { get; init; }
    public required string Ciudad { get; init; }
    public required string Estado { get; init; }
    public required string Region { get; init; }
}

public sealed class Vendedor
{
    public int Id { get; init; }
    public required string Nombre { get; init; }
    public int SucursalId { get; init; }
}

public sealed class Cliente
{
    public int Id { get; init; }
    public required string Nombre { get; init; }
    public required string Segmento { get; init; }
    public required string Ciudad { get; init; }
    public required string Estado { get; init; }
    public DateOnly Alta { get; init; }
    public int SucursalId { get; init; }
}

public sealed class Categoria
{
    public int Id { get; init; }
    public required string Nombre { get; init; }
    public decimal Iva { get; init; }
}

public sealed class Producto
{
    public int Id { get; init; }
    public required string Sku { get; init; }
    public required string Nombre { get; init; }
    public int CategoriaId { get; init; }
    public decimal Precio { get; init; }
    public decimal Costo { get; init; }
    public int Existencia { get; init; }
    public int Minimo { get; init; }
}

public sealed class Pedido
{
    public int Id { get; init; }
    public required string Folio { get; init; }
    public DateOnly Fecha { get; init; }
    public int ClienteId { get; init; }
    public int VendedorId { get; init; }
    public int SucursalId { get; init; }
    public required string Estatus { get; init; }
    public required string FormaDePago { get; init; }
    public DateOnly? FechaEntrega { get; init; }
}

public sealed class Partida
{
    public int Id { get; init; }
    public int PedidoId { get; init; }
    public int ProductoId { get; init; }
    public int Cantidad { get; init; }
    public decimal PrecioUnitario { get; init; }
    public decimal Descuento { get; init; }
    public decimal ImporteDescuento { get; init; }
    public decimal Subtotal { get; init; }
    public decimal Iva { get; init; }
    public decimal Total { get; init; }
    public decimal Costo { get; init; }
}

/// <summary>Qué versión de los datos ficticios está cargada.</summary>
public sealed class Siembra
{
    public int Id { get; init; }
    public required string Version { get; init; }
    public DateTimeOffset SembradaEn { get; init; }
}
