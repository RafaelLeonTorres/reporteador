using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Reporteador.Datos.Modelo;

/// <summary>
/// Las tablas de la distribuidora ficticia, con nombres en <c>snake_case</c>. Las vistas que consultan los reportes se
/// crean en la migración (EF no las modela porque nunca se escriben).
/// </summary>
public sealed class ReportesDbContext(DbContextOptions<ReportesDbContext> opciones) : DbContext(opciones)
{
    public DbSet<Sucursal> Sucursales => Set<Sucursal>();
    public DbSet<Vendedor> Vendedores => Set<Vendedor>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Producto> Productos => Set<Producto>();
    public DbSet<Pedido> Pedidos => Set<Pedido>();
    public DbSet<Partida> Partidas => Set<Partida>();
    public DbSet<Siembra> Siembras => Set<Siembra>();

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        modelo.Entity<Sucursal>(t => Tabla(t, "sucursales"));

        modelo.Entity<Vendedor>(t =>
        {
            Tabla(t, "vendedores");
            t.HasOne<Sucursal>().WithMany().HasForeignKey(v => v.SucursalId);
        });

        modelo.Entity<Cliente>(t =>
        {
            Tabla(t, "clientes");
            t.HasIndex(c => c.Nombre).IsUnique();
            t.HasOne<Sucursal>().WithMany().HasForeignKey(c => c.SucursalId);
        });

        modelo.Entity<Categoria>(t =>
        {
            Tabla(t, "categorias");
            t.Property(c => c.Iva).HasPrecision(4, 2);
        });

        modelo.Entity<Producto>(t =>
        {
            Tabla(t, "productos");
            t.HasIndex(p => p.Sku).IsUnique();
            t.Property(p => p.Precio).HasPrecision(12, 2);
            t.Property(p => p.Costo).HasPrecision(12, 2);
            t.HasOne<Categoria>().WithMany().HasForeignKey(p => p.CategoriaId);
        });

        modelo.Entity<Pedido>(t =>
        {
            Tabla(t, "pedidos");
            t.HasIndex(p => p.Folio).IsUnique();
            t.HasIndex(p => p.Fecha);
            t.HasOne<Cliente>().WithMany().HasForeignKey(p => p.ClienteId);
            t.HasOne<Vendedor>().WithMany().HasForeignKey(p => p.VendedorId);
            t.HasOne<Sucursal>().WithMany().HasForeignKey(p => p.SucursalId);
        });

        modelo.Entity<Partida>(t =>
        {
            Tabla(t, "partidas");
            t.Property(p => p.PrecioUnitario).HasPrecision(12, 2);
            t.Property(p => p.Descuento).HasPrecision(5, 4);
            foreach (var propiedad in new[] { "ImporteDescuento", "Subtotal", "Iva", "Total", "Costo" })
            {
                t.Property(propiedad).HasPrecision(14, 2);
            }

            t.HasOne<Pedido>().WithMany().HasForeignKey(p => p.PedidoId);
            t.HasOne<Producto>().WithMany().HasForeignKey(p => p.ProductoId);
        });

        modelo.Entity<Siembra>(t => Tabla(t, "siembra"));

        foreach (var entidad in modelo.Model.GetEntityTypes())
        {
            foreach (var propiedad in entidad.GetProperties())
            {
                propiedad.SetColumnName(SnakeCase(propiedad.Name));
            }

            foreach (var clave in entidad.GetKeys())
            {
                clave.SetName(SnakeCase(clave.GetName()!));
            }

            foreach (var foranea in entidad.GetForeignKeys())
            {
                foranea.SetConstraintName(SnakeCase(foranea.GetConstraintName()!));
            }

            foreach (var indice in entidad.GetIndexes())
            {
                indice.SetDatabaseName(SnakeCase(indice.GetDatabaseName()!));
            }
        }
    }

    private static void Tabla<T>(EntityTypeBuilder<T> tabla, string nombre) where T : class
    {
        tabla.ToTable(nombre);
        // Los identificadores los pone el generador de datos, para que sean siempre los mismos.
        tabla.Property<int>("Id").ValueGeneratedNever();
    }

    private static string SnakeCase(string nombre)
    {
        var resultado = new StringBuilder(nombre.Length + 8);
        for (var i = 0; i < nombre.Length; i++)
        {
            var c = nombre[i];
            if (char.IsUpper(c))
            {
                if (i > 0 && nombre[i - 1] != '_' && !char.IsUpper(nombre[i - 1]))
                {
                    resultado.Append('_');
                }

                resultado.Append(char.ToLowerInvariant(c));
            }
            else
            {
                resultado.Append(c);
            }
        }

        return resultado.ToString();
    }
}

/// <summary>Solo para <c>dotnet ef</c>: no se conecta a nada al crear una migración.</summary>
internal sealed class FabricaDeDiseno : IDesignTimeDbContextFactory<ReportesDbContext>
{
    public ReportesDbContext CreateDbContext(string[] args) => new(
        new DbContextOptionsBuilder<ReportesDbContext>()
            .UseNpgsql("Host=localhost;Port=5436;Database=reporteador;Username=reporteador")
            .Options);
}
