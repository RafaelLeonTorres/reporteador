using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using NpgsqlTypes;
using Reporteador.Datos.Generacion;
using Reporteador.Datos.Modelo;

namespace Reporteador.Datos.Siembra;

/// <summary>
/// Aplica las migraciones y carga los datos ficticios si la versión cambió. Se puede llamar en cada arranque: si ya están
/// los datos, no hace nada, y un candado de PostgreSQL evita que dos instancias carguen a la vez.
/// </summary>
public sealed class Sembrador(ReportesDbContext contexto, NpgsqlDataSource fuente, ILogger<Sembrador> registro)
{
    private const long Candado = 7_302_026_113_001;

    public async Task<bool> SembrarAsync(CancellationToken cancelacion = default)
    {
        await contexto.Database.MigrateAsync(cancelacion);

        await using var conexion = await fuente.OpenConnectionAsync(cancelacion);
        await using var transaccion = await conexion.BeginTransactionAsync(cancelacion);
        await EjecutarAsync(conexion, $"SELECT pg_advisory_xact_lock({Candado})", cancelacion);

        await using (var consulta = new NpgsqlCommand("SELECT version FROM siembra WHERE id = 1", conexion))
        {
            if (await consulta.ExecuteScalarAsync(cancelacion) is string cargada && cargada == GeneradorDeDatos.Version)
            {
                await transaccion.CommitAsync(cancelacion);
                registro.LogInformation("Los datos ficticios ya están cargados (versión {Version})", cargada);
                return false;
            }
        }

        var inicio = TimeProvider.System.GetTimestamp();
        var datos = GeneradorDeDatos.Generar();
        foreach (var tabla in new[] { "partidas", "pedidos", "clientes", "vendedores", "sucursales", "productos", "categorias", "siembra" })
        {
            await EjecutarAsync(conexion, $"DELETE FROM {tabla}", cancelacion);
        }

        await CopiarAsync(conexion, datos, cancelacion);
        await using (var marca = new NpgsqlCommand("INSERT INTO siembra (id, version, sembrada_en) VALUES (1, $1, now())", conexion))
        {
            marca.Parameters.Add(new NpgsqlParameter { Value = GeneradorDeDatos.Version });
            await marca.ExecuteNonQueryAsync(cancelacion);
        }

        await transaccion.CommitAsync(cancelacion);

        // Estadísticas frescas para que PostgreSQL planee bien las consultas desde la primera.
        await EjecutarAsync(conexion, "ANALYZE", cancelacion);

        registro.LogInformation(
            "Cargados {Filas} registros ficticios (versión {Version}) en {Segundos:0.0} s",
            datos.TotalDeFilas, GeneradorDeDatos.Version, TimeProvider.System.GetElapsedTime(inicio).TotalSeconds);
        return true;
    }

    private static async Task EjecutarAsync(NpgsqlConnection conexion, string sql, CancellationToken cancelacion)
    {
        await using var comando = new NpgsqlCommand(sql, conexion);
        await comando.ExecuteNonQueryAsync(cancelacion);
    }

    private static async Task CopiarAsync(NpgsqlConnection conexion, DatosFicticios datos, CancellationToken cancelacion)
    {
        await CopiarTablaAsync(conexion, "sucursales (id, nombre, ciudad, estado, region)", datos.Sucursales, async (w, s) =>
        {
            await w.WriteAsync(s.Id, NpgsqlDbType.Integer, cancelacion);
            await w.WriteAsync(s.Nombre, NpgsqlDbType.Text, cancelacion);
            await w.WriteAsync(s.Ciudad, NpgsqlDbType.Text, cancelacion);
            await w.WriteAsync(s.Estado, NpgsqlDbType.Text, cancelacion);
            await w.WriteAsync(s.Region, NpgsqlDbType.Text, cancelacion);
        }, cancelacion);

        await CopiarTablaAsync(conexion, "vendedores (id, nombre, sucursal_id)", datos.Vendedores, async (w, v) =>
        {
            await w.WriteAsync(v.Id, NpgsqlDbType.Integer, cancelacion);
            await w.WriteAsync(v.Nombre, NpgsqlDbType.Text, cancelacion);
            await w.WriteAsync(v.SucursalId, NpgsqlDbType.Integer, cancelacion);
        }, cancelacion);

        await CopiarTablaAsync(conexion, "clientes (id, nombre, segmento, ciudad, estado, alta, sucursal_id)", datos.Clientes, async (w, c) =>
        {
            await w.WriteAsync(c.Id, NpgsqlDbType.Integer, cancelacion);
            await w.WriteAsync(c.Nombre, NpgsqlDbType.Text, cancelacion);
            await w.WriteAsync(c.Segmento, NpgsqlDbType.Text, cancelacion);
            await w.WriteAsync(c.Ciudad, NpgsqlDbType.Text, cancelacion);
            await w.WriteAsync(c.Estado, NpgsqlDbType.Text, cancelacion);
            await w.WriteAsync(c.Alta, NpgsqlDbType.Date, cancelacion);
            await w.WriteAsync(c.SucursalId, NpgsqlDbType.Integer, cancelacion);
        }, cancelacion);

        await CopiarTablaAsync(conexion, "categorias (id, nombre, iva)", datos.Categorias, async (w, c) =>
        {
            await w.WriteAsync(c.Id, NpgsqlDbType.Integer, cancelacion);
            await w.WriteAsync(c.Nombre, NpgsqlDbType.Text, cancelacion);
            await w.WriteAsync(c.Iva, NpgsqlDbType.Numeric, cancelacion);
        }, cancelacion);

        await CopiarTablaAsync(conexion, "productos (id, sku, nombre, categoria_id, precio, costo, existencia, minimo)", datos.Productos, async (w, p) =>
        {
            await w.WriteAsync(p.Id, NpgsqlDbType.Integer, cancelacion);
            await w.WriteAsync(p.Sku, NpgsqlDbType.Text, cancelacion);
            await w.WriteAsync(p.Nombre, NpgsqlDbType.Text, cancelacion);
            await w.WriteAsync(p.CategoriaId, NpgsqlDbType.Integer, cancelacion);
            await w.WriteAsync(p.Precio, NpgsqlDbType.Numeric, cancelacion);
            await w.WriteAsync(p.Costo, NpgsqlDbType.Numeric, cancelacion);
            await w.WriteAsync(p.Existencia, NpgsqlDbType.Integer, cancelacion);
            await w.WriteAsync(p.Minimo, NpgsqlDbType.Integer, cancelacion);
        }, cancelacion);

        await CopiarTablaAsync(
            conexion,
            "pedidos (id, folio, fecha, cliente_id, vendedor_id, sucursal_id, estatus, forma_de_pago, fecha_entrega)",
            datos.Pedidos,
            async (w, p) =>
            {
                await w.WriteAsync(p.Id, NpgsqlDbType.Integer, cancelacion);
                await w.WriteAsync(p.Folio, NpgsqlDbType.Text, cancelacion);
                await w.WriteAsync(p.Fecha, NpgsqlDbType.Date, cancelacion);
                await w.WriteAsync(p.ClienteId, NpgsqlDbType.Integer, cancelacion);
                await w.WriteAsync(p.VendedorId, NpgsqlDbType.Integer, cancelacion);
                await w.WriteAsync(p.SucursalId, NpgsqlDbType.Integer, cancelacion);
                await w.WriteAsync(p.Estatus, NpgsqlDbType.Text, cancelacion);
                await w.WriteAsync(p.FormaDePago, NpgsqlDbType.Text, cancelacion);
                if (p.FechaEntrega is { } entrega)
                {
                    await w.WriteAsync(entrega, NpgsqlDbType.Date, cancelacion);
                }
                else
                {
                    await w.WriteNullAsync(cancelacion);
                }
            },
            cancelacion);

        await CopiarTablaAsync(
            conexion,
            "partidas (id, pedido_id, producto_id, cantidad, precio_unitario, descuento, importe_descuento, subtotal, iva, total, costo)",
            datos.Partidas,
            async (w, p) =>
            {
                await w.WriteAsync(p.Id, NpgsqlDbType.Integer, cancelacion);
                await w.WriteAsync(p.PedidoId, NpgsqlDbType.Integer, cancelacion);
                await w.WriteAsync(p.ProductoId, NpgsqlDbType.Integer, cancelacion);
                await w.WriteAsync(p.Cantidad, NpgsqlDbType.Integer, cancelacion);
                await w.WriteAsync(p.PrecioUnitario, NpgsqlDbType.Numeric, cancelacion);
                await w.WriteAsync(p.Descuento, NpgsqlDbType.Numeric, cancelacion);
                await w.WriteAsync(p.ImporteDescuento, NpgsqlDbType.Numeric, cancelacion);
                await w.WriteAsync(p.Subtotal, NpgsqlDbType.Numeric, cancelacion);
                await w.WriteAsync(p.Iva, NpgsqlDbType.Numeric, cancelacion);
                await w.WriteAsync(p.Total, NpgsqlDbType.Numeric, cancelacion);
                await w.WriteAsync(p.Costo, NpgsqlDbType.Numeric, cancelacion);
            },
            cancelacion);
    }

    private static async Task CopiarTablaAsync<T>(
        NpgsqlConnection conexion,
        string tabla,
        IReadOnlyList<T> filas,
        Func<NpgsqlBinaryImporter, T, Task> escribir,
        CancellationToken cancelacion)
    {
        await using var importador = await conexion.BeginBinaryImportAsync($"COPY {tabla} FROM STDIN (FORMAT BINARY)", cancelacion);
        foreach (var fila in filas)
        {
            await importador.StartRowAsync(cancelacion);
            await escribir(importador, fila);
        }

        await importador.CompleteAsync(cancelacion);
    }
}
