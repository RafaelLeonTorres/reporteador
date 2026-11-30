using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Reporteador.Datos.Migraciones;

/// <inheritdoc />
public partial class _20261130161739_Inicial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "categorias",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false),
                nombre = table.Column<string>(type: "text", nullable: false),
                iva = table.Column<decimal>(type: "numeric(4,2)", precision: 4, scale: 2, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_categorias", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "siembra",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false),
                version = table.Column<string>(type: "text", nullable: false),
                sembrada_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_siembra", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "sucursales",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false),
                nombre = table.Column<string>(type: "text", nullable: false),
                ciudad = table.Column<string>(type: "text", nullable: false),
                estado = table.Column<string>(type: "text", nullable: false),
                region = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_sucursales", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "productos",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false),
                sku = table.Column<string>(type: "text", nullable: false),
                nombre = table.Column<string>(type: "text", nullable: false),
                categoria_id = table.Column<int>(type: "integer", nullable: false),
                precio = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                costo = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                existencia = table.Column<int>(type: "integer", nullable: false),
                minimo = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_productos", x => x.id);
                table.ForeignKey(
                    name: "fk_productos_categorias_categoria_id",
                    column: x => x.categoria_id,
                    principalTable: "categorias",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "clientes",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false),
                nombre = table.Column<string>(type: "text", nullable: false),
                segmento = table.Column<string>(type: "text", nullable: false),
                ciudad = table.Column<string>(type: "text", nullable: false),
                estado = table.Column<string>(type: "text", nullable: false),
                alta = table.Column<DateOnly>(type: "date", nullable: false),
                sucursal_id = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_clientes", x => x.id);
                table.ForeignKey(
                    name: "fk_clientes_sucursales_sucursal_id",
                    column: x => x.sucursal_id,
                    principalTable: "sucursales",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "vendedores",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false),
                nombre = table.Column<string>(type: "text", nullable: false),
                sucursal_id = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_vendedores", x => x.id);
                table.ForeignKey(
                    name: "fk_vendedores_sucursales_sucursal_id",
                    column: x => x.sucursal_id,
                    principalTable: "sucursales",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "pedidos",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false),
                folio = table.Column<string>(type: "text", nullable: false),
                fecha = table.Column<DateOnly>(type: "date", nullable: false),
                cliente_id = table.Column<int>(type: "integer", nullable: false),
                vendedor_id = table.Column<int>(type: "integer", nullable: false),
                sucursal_id = table.Column<int>(type: "integer", nullable: false),
                estatus = table.Column<string>(type: "text", nullable: false),
                forma_de_pago = table.Column<string>(type: "text", nullable: false),
                fecha_entrega = table.Column<DateOnly>(type: "date", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_pedidos", x => x.id);
                table.ForeignKey(
                    name: "fk_pedidos_clientes_cliente_id",
                    column: x => x.cliente_id,
                    principalTable: "clientes",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_pedidos_sucursales_sucursal_id",
                    column: x => x.sucursal_id,
                    principalTable: "sucursales",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_pedidos_vendedores_vendedor_id",
                    column: x => x.vendedor_id,
                    principalTable: "vendedores",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "partidas",
            columns: table => new
            {
                id = table.Column<int>(type: "integer", nullable: false),
                pedido_id = table.Column<int>(type: "integer", nullable: false),
                producto_id = table.Column<int>(type: "integer", nullable: false),
                cantidad = table.Column<int>(type: "integer", nullable: false),
                precio_unitario = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                descuento = table.Column<decimal>(type: "numeric(5,4)", precision: 5, scale: 4, nullable: false),
                importe_descuento = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                subtotal = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                iva = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                total = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                costo = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_partidas", x => x.id);
                table.ForeignKey(
                    name: "fk_partidas_pedidos_pedido_id",
                    column: x => x.pedido_id,
                    principalTable: "pedidos",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_partidas_productos_producto_id",
                    column: x => x.producto_id,
                    principalTable: "productos",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_clientes_nombre",
            table: "clientes",
            column: "nombre",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_clientes_sucursal_id",
            table: "clientes",
            column: "sucursal_id");

        migrationBuilder.CreateIndex(
            name: "ix_partidas_pedido_id",
            table: "partidas",
            column: "pedido_id");

        migrationBuilder.CreateIndex(
            name: "ix_partidas_producto_id",
            table: "partidas",
            column: "producto_id");

        migrationBuilder.CreateIndex(
            name: "ix_pedidos_cliente_id",
            table: "pedidos",
            column: "cliente_id");

        migrationBuilder.CreateIndex(
            name: "ix_pedidos_fecha",
            table: "pedidos",
            column: "fecha");

        migrationBuilder.CreateIndex(
            name: "ix_pedidos_folio",
            table: "pedidos",
            column: "folio",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_pedidos_sucursal_id",
            table: "pedidos",
            column: "sucursal_id");

        migrationBuilder.CreateIndex(
            name: "ix_pedidos_vendedor_id",
            table: "pedidos",
            column: "vendedor_id");

        migrationBuilder.CreateIndex(
            name: "ix_productos_categoria_id",
            table: "productos",
            column: "categoria_id");

        migrationBuilder.CreateIndex(
            name: "ix_productos_sku",
            table: "productos",
            column: "sku",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_vendedores_sucursal_id",
            table: "vendedores",
            column: "sucursal_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "partidas");

        migrationBuilder.DropTable(
            name: "siembra");

        migrationBuilder.DropTable(
            name: "pedidos");

        migrationBuilder.DropTable(
            name: "productos");

        migrationBuilder.DropTable(
            name: "clientes");

        migrationBuilder.DropTable(
            name: "vendedores");

        migrationBuilder.DropTable(
            name: "categorias");

        migrationBuilder.DropTable(
            name: "sucursales");
    }
}
