using System.Data;
using System.Globalization;
using System.Runtime.CompilerServices;
using Npgsql;
using Reporteador.Core.Catalogo;
using Reporteador.Core.Consulta;

namespace Reporteador.Datos.Consultas;

/// <summary>
/// Ejecuta el SQL de un reporte en una transacción de solo lectura con límite de tiempo: aunque algo fallara antes, la
/// base no puede cambiar ni quedarse ocupada para siempre.
/// </summary>
public sealed class LectorDeReportes(NpgsqlDataSource fuente)
{
    public async Task<SesionDeLectura> AbrirAsync(int segundosPorConsulta, CancellationToken cancelacion)
    {
        var conexion = await fuente.OpenConnectionAsync(cancelacion);
        try
        {
            var transaccion = await conexion.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancelacion);
            var milisegundos = (segundosPorConsulta * 1000).ToString(CultureInfo.InvariantCulture);
            await using var ajustes = new NpgsqlCommand(
                $"SET TRANSACTION READ ONLY; SET LOCAL statement_timeout = {milisegundos}", conexion, transaccion);
            await ajustes.ExecuteNonQueryAsync(cancelacion);
            return new SesionDeLectura(conexion, transaccion);
        }
        catch
        {
            await conexion.DisposeAsync();
            throw;
        }
    }

    /// <summary>Todos los valores distintos de un campo, para los filtros con lista.</summary>
    public async Task<IReadOnlyList<string>> OpcionesAsync(Origen origen, Campo campo, CancellationToken cancelacion)
    {
        var sql = $"SELECT DISTINCT \"{campo.Clave}\" FROM \"{origen.Vista}\" WHERE \"{campo.Clave}\" IS NOT NULL ORDER BY 1";
        await using var comando = fuente.CreateCommand(sql);
        return await LeerTextosAsync(comando, cancelacion);
    }

    /// <summary>Hasta <paramref name="maximo"/> valores que contienen <paramref name="texto"/>.</summary>
    public async Task<IReadOnlyList<string>> SugerenciasAsync(
        Origen origen, Campo campo, string texto, int maximo, CancellationToken cancelacion)
    {
        var sql = $"SELECT DISTINCT \"{campo.Clave}\" FROM \"{origen.Vista}\" " +
                  $"WHERE \"{campo.Clave}\" ILIKE $1 ESCAPE '\\' ORDER BY 1 LIMIT $2";
        await using var comando = fuente.CreateCommand(sql);
        var patron = "%" + texto.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
        comando.Parameters.Add(new NpgsqlParameter { Value = patron });
        comando.Parameters.Add(new NpgsqlParameter { Value = maximo });
        return await LeerTextosAsync(comando, cancelacion);
    }

    public async Task<(DateOnly Desde, DateOnly Hasta)> RangoDeFechasAsync(CancellationToken cancelacion)
    {
        await using var comando = fuente.CreateCommand("SELECT min(fecha), max(fecha) FROM pedidos");
        await using var lector = await comando.ExecuteReaderAsync(cancelacion);
        await lector.ReadAsync(cancelacion);
        return lector.IsDBNull(0)
            ? (default, default)
            : (lector.GetFieldValue<DateOnly>(0), lector.GetFieldValue<DateOnly>(1));
    }

    private static async Task<IReadOnlyList<string>> LeerTextosAsync(NpgsqlCommand comando, CancellationToken cancelacion)
    {
        var valores = new List<string>();
        await using var lector = await comando.ExecuteReaderAsync(cancelacion);
        while (await lector.ReadAsync(cancelacion))
        {
            valores.Add(lector.GetString(0));
        }

        return valores;
    }
}

/// <summary>Una transacción de lectura: cuenta y lee el mismo instante de los datos.</summary>
public sealed class SesionDeLectura(NpgsqlConnection conexion, NpgsqlTransaction transaccion) : IAsyncDisposable
{
    public async Task<long> ContarAsync(PlanDeConsulta plan, CancellationToken cancelacion)
    {
        await using var comando = Comando(plan.SqlDeConteo, plan.Parametros);
        return Convert.ToInt64(await comando.ExecuteScalarAsync(cancelacion), CultureInfo.InvariantCulture);
    }

    /// <summary>Los renglones conforme llegan, con los números como <c>decimal</c> y las fechas como <c>DateOnly</c>.</summary>
    public async IAsyncEnumerable<object?[]> LeerAsync(
        PlanDeConsulta plan, [EnumeratorCancellation] CancellationToken cancelacion)
    {
        await using var comando = Comando(plan.Sql, plan.Parametros);
        await using var lector = await comando.ExecuteReaderAsync(cancelacion);
        while (await lector.ReadAsync(cancelacion))
        {
            var fila = new object?[lector.FieldCount];
            for (var i = 0; i < fila.Length; i++)
            {
                fila[i] = Normalizar(lector.GetValue(i));
            }

            yield return fila;
        }
    }

    public async ValueTask DisposeAsync()
    {
        // No hay nada que confirmar: la transacción solo lee.
        await transaccion.DisposeAsync();
        await conexion.DisposeAsync();
    }

    private NpgsqlCommand Comando(string sql, IReadOnlyList<ParametroSql> parametros)
    {
        var comando = new NpgsqlCommand(sql, conexion, transaccion);
        foreach (var parametro in parametros)
        {
            comando.Parameters.Add(new NpgsqlParameter(parametro.Nombre, parametro.Valor));
        }

        return comando;
    }

    private static object? Normalizar(object valor) => valor switch
    {
        DBNull => null,
        DateTime fechaYHora => DateOnly.FromDateTime(fechaYHora),
        DateOnly fecha => fecha,
        int entero => (decimal)entero,
        long largo => (decimal)largo,
        short corto => (decimal)corto,
        double doble => (decimal)doble,
        float simple => (decimal)simple,
        _ => valor,
    };
}
