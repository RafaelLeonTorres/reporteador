using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Reporteador.Datos.Migraciones;

/// <summary>
/// Las vistas que consultan los reportes: hacen las uniones y las columnas calculadas, con los nombres que usa el
/// catálogo (<c>Reporteador.Core</c>). Los cocientes se redondean a 10 decimales para que quepan en <c>decimal</c>.
/// </summary>
public partial class _20261130161751_Vistas : Migration
{
    // Las columnas de calendario que comparten ventas y pedidos. date_trunc sobre un timestamp sin zona: con una fecha a
    // secas, PostgreSQL la convertiría a timestamptz y la zona horaria podría moverla de mes.
    private const string Calendario = """
        p.fecha,
        to_char(p.fecha, 'YYYY') AS anio,
        to_char(p.fecha, 'YYYY') || ' T' || to_char(p.fecha, 'Q') AS trimestre,
        date_trunc('month', p.fecha::timestamp)::date AS mes
        """;

    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql($"""
            CREATE VIEW v_ventas AS
            SELECT
                pa.id,
                {Calendario},
                p.folio,
                c.nombre AS cliente,
                c.segmento,
                c.ciudad,
                c.estado,
                s.region,
                s.nombre AS sucursal,
                v.nombre AS vendedor,
                cat.nombre AS categoria,
                pr.nombre AS producto,
                pr.sku,
                pa.cantidad,
                pa.precio_unitario,
                round(pa.importe_descuento / nullif(pa.subtotal + pa.importe_descuento, 0), 10) AS descuento,
                pa.importe_descuento,
                pa.subtotal + pa.importe_descuento AS importe_bruto,
                pa.subtotal,
                pa.iva,
                pa.total,
                pa.costo,
                pa.subtotal - pa.costo AS utilidad,
                round((pa.subtotal - pa.costo) / nullif(pa.subtotal, 0), 10) AS margen,
                p.forma_de_pago AS forma_pago,
                p.estatus
            FROM partidas pa
            JOIN pedidos p ON p.id = pa.pedido_id
            JOIN clientes c ON c.id = p.cliente_id
            JOIN vendedores v ON v.id = p.vendedor_id
            JOIN sucursales s ON s.id = p.sucursal_id
            JOIN productos pr ON pr.id = pa.producto_id
            JOIN categorias cat ON cat.id = pr.categoria_id;
            """);

        migrationBuilder.Sql($"""
            CREATE VIEW v_pedidos AS
            SELECT
                p.id,
                {Calendario},
                p.folio,
                c.nombre AS cliente,
                c.segmento,
                c.ciudad,
                c.estado,
                s.region,
                s.nombre AS sucursal,
                v.nombre AS vendedor,
                p.forma_de_pago AS forma_pago,
                p.estatus,
                count(pa.id)::int AS partidas,
                coalesce(sum(pa.cantidad), 0)::int AS piezas,
                coalesce(sum(pa.subtotal), 0) AS subtotal,
                coalesce(sum(pa.iva), 0) AS iva,
                coalesce(sum(pa.total), 0) AS total,
                coalesce(sum(pa.subtotal - pa.costo), 0) AS utilidad,
                round(sum(pa.subtotal - pa.costo) / nullif(sum(pa.subtotal), 0), 10) AS margen,
                p.fecha_entrega - p.fecha AS dias_entrega
            FROM pedidos p
            JOIN clientes c ON c.id = p.cliente_id
            JOIN vendedores v ON v.id = p.vendedor_id
            JOIN sucursales s ON s.id = p.sucursal_id
            LEFT JOIN partidas pa ON pa.pedido_id = p.id
            GROUP BY p.id, c.id, v.id, s.id;
            """);

        migrationBuilder.Sql("""
            CREATE VIEW v_productos AS
            SELECT
                pr.id,
                pr.sku,
                pr.nombre AS producto,
                cat.nombre AS categoria,
                pr.precio,
                pr.costo,
                pr.precio - pr.costo AS utilidad_lista,
                round((pr.precio - pr.costo) / nullif(pr.precio, 0), 10) AS margen_lista,
                pr.existencia,
                pr.minimo,
                CASE WHEN pr.existencia < pr.minimo THEN 'Sí' ELSE 'No' END AS bajo_minimo,
                coalesce(v.unidades, 0)::int AS unidades_vendidas,
                coalesce(v.vendido, 0) AS vendido,
                v.ultima_venta
            FROM productos pr
            JOIN categorias cat ON cat.id = pr.categoria_id
            LEFT JOIN (
                SELECT pa.producto_id, sum(pa.cantidad) AS unidades, sum(pa.subtotal) AS vendido, max(p.fecha) AS ultima_venta
                FROM partidas pa
                JOIN pedidos p ON p.id = pa.pedido_id
                WHERE p.estatus <> 'Cancelado'
                GROUP BY pa.producto_id
            ) v ON v.producto_id = pr.id;
            """);

        // La fecha es la del corte de los datos (GeneradorDeDatos.FechaDeCorte); una prueba revisa que coincidan.
        migrationBuilder.Sql("""
            CREATE VIEW v_clientes AS
            SELECT
                c.id,
                c.nombre AS cliente,
                c.segmento,
                c.ciudad,
                c.estado,
                s.nombre AS sucursal,
                s.region,
                c.alta,
                coalesce(r.pedidos, 0)::int AS pedidos,
                coalesce(r.compras, 0) AS compras,
                round(r.compras / nullif(r.pedidos, 0), 10) AS ticket_promedio,
                r.ultima_compra,
                DATE '2026-11-30' - r.ultima_compra AS dias_sin_comprar
            FROM clientes c
            JOIN sucursales s ON s.id = c.sucursal_id
            LEFT JOIN (
                SELECT p.cliente_id, count(DISTINCT p.id) AS pedidos, sum(pa.total) AS compras, max(p.fecha) AS ultima_compra
                FROM pedidos p
                JOIN partidas pa ON pa.pedido_id = p.id
                WHERE p.estatus <> 'Cancelado'
                GROUP BY p.cliente_id
            ) r ON r.cliente_id = c.id;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        foreach (var vista in new[] { "v_ventas", "v_pedidos", "v_productos", "v_clientes" })
        {
            migrationBuilder.Sql($"DROP VIEW {vista};");
        }
    }
}
