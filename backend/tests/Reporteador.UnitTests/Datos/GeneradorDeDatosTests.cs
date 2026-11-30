using Reporteador.Datos.Generacion;

namespace Reporteador.UnitTests.Datos;

public sealed class GeneradorDeDatosTests
{
    private static readonly DatosFicticios Datos = GeneradorDeDatos.Generar();

    [Fact]
    public void Con_la_misma_semilla_salen_siempre_los_mismos_datos()
    {
        var otra = GeneradorDeDatos.Generar();

        Assert.Equal(Datos.Partidas.Count, otra.Partidas.Count);
        Assert.Equal(Datos.Partidas.Sum(p => p.Total), otra.Partidas.Sum(p => p.Total));
        Assert.Equal(Datos.Pedidos.Select(p => p.Estatus), otra.Pedidos.Select(p => p.Estatus));
        Assert.Equal(Datos.Clientes.Select(c => c.Nombre), otra.Clientes.Select(c => c.Nombre));
    }

    [Fact]
    public void Tiene_el_tamano_esperado_y_cubre_hasta_la_fecha_de_corte()
    {
        Assert.Equal(6, Datos.Sucursales.Count);
        Assert.Equal(18, Datos.Vendedores.Count);
        Assert.Equal(240, Datos.Clientes.Count);
        Assert.Equal(60, Datos.Productos.Count);
        Assert.InRange(Datos.Pedidos.Count, 10_000, 14_000);
        Assert.InRange(Datos.Partidas.Count, 35_000, 50_000);
        Assert.Equal(GeneradorDeDatos.FechaDeCorte, Datos.Pedidos.Max(p => p.Fecha));
        Assert.Equal(GeneradorDeDatos.PrimerDia, Datos.Pedidos.Min(p => p.Fecha));
    }

    [Fact]
    public void Los_importes_de_cada_partida_cuadran()
    {
        Assert.All(Datos.Partidas, p =>
        {
            Assert.Equal(p.Subtotal + p.Iva, p.Total);
            Assert.Equal(Math.Round(p.Cantidad * p.PrecioUnitario, 2, MidpointRounding.AwayFromZero), p.Subtotal + p.ImporteDescuento);
            Assert.True(p.Costo < p.Subtotal, "Ninguna partida se vende bajo costo.");
        });
    }

    [Fact]
    public void Las_claves_son_unicas_y_los_estados_coherentes()
    {
        Assert.Equal(Datos.Pedidos.Count, Datos.Pedidos.Select(p => p.Folio).Distinct().Count());
        Assert.Equal(Datos.Clientes.Count, Datos.Clientes.Select(c => c.Nombre).Distinct().Count());
        Assert.All(Datos.Pedidos, p =>
        {
            Assert.Contains(p.Estatus, new[] { "Entregado", "Pendiente", "Cancelado" });
            Assert.Equal(p.Estatus == "Entregado", p.FechaEntrega is not null);
            Assert.True(p.FechaEntrega is null || p.FechaEntrega <= GeneradorDeDatos.FechaDeCorte);
        });
    }

    [Fact]
    public void Hay_casos_para_los_reportes()
    {
        Assert.Contains(Datos.Pedidos, p => p.Estatus == "Pendiente");
        Assert.Contains(Datos.Productos, p => p.Existencia < p.Minimo);

        // Clientes que dejaron de comprar: tienen pedidos, pero ninguno en los últimos 120 días.
        var ultimos = Datos.Pedidos.GroupBy(p => p.ClienteId).Select(g => g.Max(p => p.Fecha));
        Assert.Contains(ultimos, u => u < GeneradorDeDatos.FechaDeCorte.AddDays(-120));
    }
}
