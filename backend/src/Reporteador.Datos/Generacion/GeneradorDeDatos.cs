using Reporteador.Datos.Modelo;

namespace Reporteador.Datos.Generacion;

public sealed record DatosFicticios(
    IReadOnlyList<Sucursal> Sucursales,
    IReadOnlyList<Vendedor> Vendedores,
    IReadOnlyList<Cliente> Clientes,
    IReadOnlyList<Categoria> Categorias,
    IReadOnlyList<Producto> Productos,
    IReadOnlyList<Pedido> Pedidos,
    IReadOnlyList<Partida> Partidas)
{
    public int TotalDeFilas =>
        Sucursales.Count + Vendedores.Count + Clientes.Count + Categorias.Count + Productos.Count + Pedidos.Count + Partidas.Count;
}

/// <summary>
/// Inventa la distribuidora: con la misma semilla produce siempre las mismas filas, así los reportes dan los mismos
/// totales en cualquier equipo y las pruebas pueden contar con ellos. Los datos tienen temporadas (regreso a clases, fin
/// de año), crecimiento de un año al otro, pedidos pendientes y cancelados, clientes que dejaron de comprar y productos
/// bajo el mínimo.
/// </summary>
public static class GeneradorDeDatos
{
    /// <summary>Cambia cuando cambian los datos, para que la API los vuelva a cargar.</summary>
    public const string Version = "2026-11-30.1";

    private const int Semilla = 20261130;
    private const int Clientes = 240;
    private const double PedidosPorDiaHabil = 20;

    public static readonly DateOnly PrimerDia = new(2025, 1, 2);

    /// <summary>La fecha "de hoy" de los datos: las vistas calculan con ella los días sin comprar.</summary>
    public static readonly DateOnly FechaDeCorte = new(2026, 11, 30);

    // Enero..diciembre: regreso a clases en agosto y cierre de año.
    private static readonly double[] Temporada = [0.80, 0.90, 1.00, 0.95, 1.00, 0.95, 0.90, 1.35, 1.15, 1.05, 1.20, 1.25];

    private sealed record Comprador(Cliente Cliente, double Peso, DateOnly? DejaDeComprar);

    public static DatosFicticios Generar()
    {
        var azar = new Random(Semilla);
        var sucursales = Sucursales();
        var vendedores = Vendedores();
        var categorias = CatalogoFicticio.Categorias
            .Select((c, i) => new Categoria { Id = i + 1, Nombre = c.Nombre, Iva = c.Iva })
            .ToList();
        var productos = Productos(azar);
        var compradores = Compradores(azar);
        var (pedidos, partidas) = Pedidos(azar, sucursales, vendedores, compradores, categorias, productos);

        return new DatosFicticios(
            sucursales, vendedores, [.. compradores.Select(c => c.Cliente)], categorias, productos, pedidos, partidas);
    }

    private static List<Sucursal> Sucursales() =>
    [
        .. CatalogoFicticio.Sucursales.Select((s, i) => new Sucursal
        {
            Id = i + 1,
            Nombre = s.Nombre,
            Ciudad = s.Ciudades[0].Ciudad,
            Estado = s.Estado,
            Region = s.Region,
        }),
    ];

    private static List<Vendedor> Vendedores() =>
    [
        .. CatalogoFicticio.Vendedores.Select((nombre, i) => new Vendedor
        {
            Id = i + 1,
            Nombre = nombre,
            SucursalId = i / 3 + 1,
        }),
    ];

    private static List<Producto> Productos(Random azar)
    {
        var productos = new List<Producto>();
        for (var c = 0; c < CatalogoFicticio.Categorias.Length; c++)
        {
            var categoria = CatalogoFicticio.Categorias[c];
            for (var i = 0; i < categoria.Productos.Length; i++)
            {
                var (nombre, precio) = categoria.Productos[i];
                var costo = Redondear(precio * (decimal)(0.58 + azar.NextDouble() * 0.14));
                var mobiliario = categoria.Prefijo == "MOB";
                var minimo = mobiliario ? azar.Next(4, 11) : azar.Next(20, 61);
                var existencia = azar.NextDouble() < 0.18
                    ? azar.Next(0, minimo)
                    : minimo + azar.Next(0, mobiliario ? 30 : 250);

                productos.Add(new Producto
                {
                    Id = productos.Count + 1,
                    Sku = $"{categoria.Prefijo}-{i + 1:000}",
                    Nombre = nombre,
                    CategoriaId = c + 1,
                    Precio = precio,
                    Costo = costo,
                    Existencia = existencia,
                    Minimo = minimo,
                });
            }
        }

        return productos;
    }

    private static List<Comprador> Compradores(Random azar)
    {
        var compradores = new List<Comprador>(Clientes);
        var nombres = new HashSet<string>();
        for (var i = 0; i < Clientes; i++)
        {
            var dado = azar.NextDouble();
            var segmento = dado < 0.55 ? "Minorista" : dado < 0.85 ? "Mayorista" : "Gobierno";
            var sucursal = Elegir(azar, CatalogoFicticio.Sucursales.Select(s => (double)s.Peso).ToArray());
            var ciudades = CatalogoFicticio.Sucursales[sucursal].Ciudades;
            var (ciudad, estado) = ciudades[azar.Next(ciudades.Length)];

            string nombre;
            var intentos = 0;
            do
            {
                var prefijos = CatalogoFicticio.Prefijos[segmento];
                nombre = $"{prefijos[azar.Next(prefijos.Length)]} {CatalogoFicticio.Palabras[azar.Next(CatalogoFicticio.Palabras.Length)]}";
                if (++intentos > 20)
                {
                    nombre = $"{nombre} {ciudad}";
                }
            }
            while (!nombres.Add(nombre));

            // La mayoría ya era cliente; unos cuantos llegaron durante el periodo.
            var alta = azar.NextDouble() < 0.85
                ? new DateOnly(2022, 1, 1).AddDays(azar.Next(0, 1095))
                : PrimerDia.AddDays(azar.Next(0, 600));

            // Uno de cada diez deja de comprar en algún momento.
            DateOnly? dejaDeComprar = azar.NextDouble() < 0.11
                ? new DateOnly(2025, 6, 1).AddDays(azar.Next(0, 420))
                : null;

            var peso = segmento switch { "Mayorista" => 1.4, "Gobierno" => 0.7, _ => 1.0 } * (0.3 + azar.NextDouble() * 1.7);

            compradores.Add(new Comprador(
                new Cliente
                {
                    Id = i + 1,
                    Nombre = nombre,
                    Segmento = segmento,
                    Ciudad = ciudad,
                    Estado = estado,
                    Alta = alta,
                    SucursalId = sucursal + 1,
                },
                peso,
                dejaDeComprar));
        }

        return compradores;
    }

    private static (List<Pedido>, List<Partida>) Pedidos(
        Random azar,
        List<Sucursal> sucursales,
        List<Vendedor> vendedores,
        List<Comprador> compradores,
        List<Categoria> categorias,
        List<Producto> productos)
    {
        var pedidos = new List<Pedido>(13_000);
        var partidas = new List<Partida>(46_000);
        var porSucursal = sucursales.ToDictionary(s => s.Id, s => compradores.Where(c => c.Cliente.SucursalId == s.Id).ToList());
        var pesosDeSucursal = CatalogoFicticio.Sucursales.Select(s => (double)s.Peso).ToArray();
        var porCategoria = categorias.ToDictionary(c => c.Id, c => productos.Where(p => p.CategoriaId == c.Id).ToList());

        for (var dia = PrimerDia; dia <= FechaDeCorte; dia = dia.AddDays(1))
        {
            var deLaSemana = dia.DayOfWeek switch { DayOfWeek.Sunday => 0.0, DayOfWeek.Saturday => 0.4, _ => 1.0 };
            var anual = dia.Year == 2026 ? 1.12 : 1.0;
            var cuantos = (int)Math.Round(
                PedidosPorDiaHabil * deLaSemana * anual * Temporada[dia.Month - 1] * (0.8 + azar.NextDouble() * 0.4));

            for (var n = 0; n < cuantos; n++)
            {
                var sucursal = Elegir(azar, pesosDeSucursal) + 1;
                var candidatos = porSucursal[sucursal]
                    .Where(c => c.Cliente.Alta <= dia && (c.DejaDeComprar is null || dia < c.DejaDeComprar))
                    .ToList();
                if (candidatos.Count == 0)
                {
                    continue;
                }

                var comprador = candidatos[Elegir(azar, candidatos.Select(c => c.Peso).ToArray())];
                var cliente = comprador.Cliente;
                var vendedor = vendedores.Where(v => v.SucursalId == sucursal).ElementAt(azar.Next(3));
                var estatus = Estatus(azar, dia);
                var entrega = estatus == "Entregado" ? dia.AddDays(1 + Elegir(azar, [30, 28, 18, 10, 6, 4, 4])) : (DateOnly?)null;
                if (entrega > FechaDeCorte)
                {
                    estatus = "Pendiente";
                    entrega = null;
                }

                var pedido = new Pedido
                {
                    Id = pedidos.Count + 1,
                    Folio = $"P-{pedidos.Count + 1:000000}",
                    Fecha = dia,
                    ClienteId = cliente.Id,
                    VendedorId = vendedor.Id,
                    SucursalId = sucursal,
                    Estatus = estatus,
                    FormaDePago = FormaDePago(azar, cliente.Segmento),
                    FechaEntrega = entrega,
                };
                pedidos.Add(pedido);
                AgregarPartidas(azar, pedido, cliente.Segmento, dia, porCategoria, categorias, partidas);
            }
        }

        return (pedidos, partidas);
    }

    private static void AgregarPartidas(
        Random azar,
        Pedido pedido,
        string segmento,
        DateOnly dia,
        Dictionary<int, List<Producto>> porCategoria,
        List<Categoria> categorias,
        List<Partida> partidas)
    {
        var cuantas = segmento switch { "Mayorista" => azar.Next(3, 9), "Gobierno" => azar.Next(2, 7), _ => azar.Next(1, 5) };
        var elegidos = new HashSet<int>();

        // Papelería, cómputo, mobiliario, limpieza y cafetería; en agosto la papelería pesa más.
        double[] mezcla = segmento switch
        {
            "Gobierno" => [38, 18, 10, 26, 8],
            "Mayorista" => [34, 24, 6, 22, 14],
            _ => [28, 22, 12, 20, 18],
        };
        if (dia.Month == 8)
        {
            mezcla[0] *= 2;
        }

        var intentos = 0;
        while (elegidos.Count < cuantas && intentos++ < 40)
        {
            var categoria = categorias[Elegir(azar, mezcla)];
            var lista = porCategoria[categoria.Id];
            var producto = lista[azar.Next(lista.Count)];
            if (!elegidos.Add(producto.Id))
            {
                continue;
            }

            var caro = producto.Precio > 1000m;
            var cantidad = segmento switch
            {
                "Mayorista" => caro ? azar.Next(1, 9) : azar.Next(5, 61),
                "Gobierno" => caro ? azar.Next(1, 6) : azar.Next(2, 31),
                _ => caro ? azar.Next(1, 4) : azar.Next(1, 9),
            };

            var inflacion = dia.Year == 2026 ? 1.04m : 1.0m;
            var precio = Redondear(producto.Precio * inflacion);
            var descuento = Descuento(azar, segmento);
            var bruto = Redondear(cantidad * precio);
            var importeDescuento = Redondear(bruto * descuento);
            var subtotal = bruto - importeDescuento;
            var iva = Redondear(subtotal * categoria.Iva);
            var costo = Redondear(cantidad * producto.Costo * (dia.Year == 2026 ? 1.03m : 1.0m));

            partidas.Add(new Partida
            {
                Id = partidas.Count + 1,
                PedidoId = pedido.Id,
                ProductoId = producto.Id,
                Cantidad = cantidad,
                PrecioUnitario = precio,
                Descuento = descuento,
                ImporteDescuento = importeDescuento,
                Subtotal = subtotal,
                Iva = iva,
                Total = subtotal + iva,
                Costo = costo,
            });
        }
    }

    private static string Estatus(Random azar, DateOnly dia)
    {
        var dado = azar.NextDouble();
        var antiguedad = FechaDeCorte.DayNumber - dia.DayNumber;
        var pendiente = antiguedad <= 2 ? 0.75 : antiguedad <= 8 ? 0.30 : 0.003;
        return dado < 0.04 ? "Cancelado" : dado < 0.04 + pendiente ? "Pendiente" : "Entregado";
    }

    private static string FormaDePago(Random azar, string segmento)
    {
        double[] pesos = segmento switch
        {
            "Gobierno" => [80, 0, 20, 0],
            "Mayorista" => [50, 12, 35, 3],
            _ => [35, 38, 7, 20],
        };
        return CatalogoFicticio.FormasDePago[Elegir(azar, pesos)];
    }

    private static decimal Descuento(Random azar, string segmento)
    {
        var dado = azar.NextDouble();
        return segmento switch
        {
            "Mayorista" => dado < 0.6 ? 0.08m : dado < 0.8 ? 0.12m : 0.05m,
            "Gobierno" => dado < 0.9 ? 0.05m : 0.10m,
            _ => dado < 0.8 ? 0m : dado < 0.95 ? 0.05m : 0.10m,
        };
    }

    private static int Elegir(Random azar, double[] pesos)
    {
        var punto = azar.NextDouble() * pesos.Sum();
        for (var i = 0; i < pesos.Length; i++)
        {
            punto -= pesos[i];
            if (punto < 0)
            {
                return i;
            }
        }

        return pesos.Length - 1;
    }

    private static decimal Redondear(decimal valor) => Math.Round(valor, 2, MidpointRounding.AwayFromZero);
}
