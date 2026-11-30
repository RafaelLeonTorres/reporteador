namespace Reporteador.Datos.Generacion;

/// <summary>Los nombres y los precios de la distribuidora inventada. Ninguno corresponde a una empresa o persona real.</summary>
internal static class CatalogoFicticio
{
    public sealed record DatosDeSucursal(
        string Nombre, string Estado, string Region, int Peso, (string Ciudad, string Estado)[] Ciudades);

    public static readonly DatosDeSucursal[] Sucursales =
    [
        new("Ciudad de México", "Ciudad de México", "Centro", 30,
            [("Ciudad de México", "Ciudad de México"), ("Naucalpan", "Estado de México"), ("Toluca", "Estado de México")]),
        new("Monterrey", "Nuevo León", "Noreste", 22,
            [("Monterrey", "Nuevo León"), ("San Pedro Garza García", "Nuevo León"), ("Apodaca", "Nuevo León"), ("Saltillo", "Coahuila")]),
        new("Guadalajara", "Jalisco", "Occidente", 18,
            [("Guadalajara", "Jalisco"), ("Zapopan", "Jalisco"), ("Tlaquepaque", "Jalisco"), ("León", "Guanajuato")]),
        new("Puebla", "Puebla", "Centro", 11,
            [("Puebla", "Puebla"), ("Cholula", "Puebla"), ("Tlaxcala", "Tlaxcala")]),
        new("Mérida", "Yucatán", "Sureste", 10,
            [("Mérida", "Yucatán"), ("Campeche", "Campeche"), ("Cancún", "Quintana Roo")]),
        new("Tijuana", "Baja California", "Noroeste", 9,
            [("Tijuana", "Baja California"), ("Mexicali", "Baja California"), ("Ensenada", "Baja California")]),
    ];

    public static readonly string[] Vendedores =
    [
        "Andrea Montalvo", "Bruno Escalante", "Carla Ibarra", "Darío Quintero", "Elena Villaseñor", "Fabián Orozco",
        "Gabriela Zepeda", "Hugo Arredondo", "Iris Cárdenas", "Julián Barragán", "Karina Medrano", "Leonel Figueroa",
        "Mariana Ocampo", "Néstor Valadez", "Olivia Salgado", "Pablo Cervantes", "Renata Gallardo", "Santiago Lozano",
    ];

    public static readonly string[] Segmentos = ["Minorista", "Mayorista", "Gobierno"];

    public static readonly Dictionary<string, string[]> Prefijos = new()
    {
        ["Minorista"] =
        [
            "Papelería", "Despacho", "Colegio", "Clínica", "Hotel", "Restaurante", "Estudio", "Consultorio", "Cafetería",
            "Taller",
        ],
        ["Mayorista"] = ["Distribuidora", "Comercializadora", "Abastecedora", "Grupo", "Central de Suministros"],
        ["Gobierno"] = ["Instituto", "Escuela Primaria", "Hospital General", "Dirección de Servicios", "Secundaria Técnica"],
    };

    public static readonly string[] Palabras =
    [
        "Alameda", "Ámbar", "Arrecife", "Azahar", "Bugambilia", "Cantera", "Cedro", "Colibrí", "Coral", "Encino",
        "Esmeralda", "Faro", "Girasol", "Granado", "Jacaranda", "Jade", "Laurel", "Lince", "Magnolia", "Mirador",
        "Nogal", "Obsidiana", "Ocelote", "Palmar", "Pedregal", "Pinar", "Quetzal", "Roble", "Sauce", "Tabachín",
        "Tornasol", "Turquesa", "Vereda", "Zafiro", "Zenzontle", "Ahuehuete", "Ceiba", "Fresno", "Huizache", "Liquidámbar",
    ];

    public sealed record DatosDeCategoria(string Nombre, string Prefijo, decimal Iva, (string Nombre, decimal Precio)[] Productos);

    public static readonly DatosDeCategoria[] Categorias =
    [
        new("Papelería", "PAP", 0.16m,
        [
            ("Papel bond carta (500 hojas)", 129m), ("Papel bond oficio (500 hojas)", 159m),
            ("Cuaderno profesional 100 hojas", 38.50m), ("Bolígrafo tinta azul (12 piezas)", 62m),
            ("Lápiz del número 2 (12 piezas)", 41m), ("Marcador para pizarrón (4 colores)", 74m),
            ("Folder tamaño carta (100 piezas)", 118m), ("Engrapadora de escritorio", 96m), ("Grapas estándar (5,000)", 29m),
            ("Notas adhesivas (12 blocs)", 84m), ("Cinta adhesiva transparente (6 rollos)", 57m),
            ("Calculadora de escritorio", 189m),
        ]),
        new("Cómputo", "COM", 0.16m,
        [
            ("Monitor de 24 pulgadas", 2899m), ("Teclado inalámbrico", 449m), ("Ratón inalámbrico", 289m),
            ("Memoria USB de 64 GB", 149m), ("Disco sólido externo de 1 TB", 1699m), ("Cable HDMI de 2 m", 119m),
            ("Tóner láser negro", 1249m), ("Cartucho de tinta de color", 389m), ("Impresora láser monocromática", 3499m),
            ("Cámara web 1080p", 699m), ("Diadema con micrófono", 549m), ("Regulador de voltaje", 479m),
        ]),
        new("Mobiliario", "MOB", 0.16m,
        [
            ("Silla ejecutiva ergonómica", 3299m), ("Silla secretarial", 1399m), ("Escritorio de 1.40 m", 2799m),
            ("Archivero de 3 cajones", 2199m), ("Librero de 5 repisas", 1599m), ("Mesa de juntas para 8", 6899m),
            ("Pizarrón blanco de 120 x 90 cm", 899m), ("Casillero metálico de 4 puertas", 3199m), ("Mesa plegable", 799m),
            ("Silla de visita", 649m), ("Lámpara de escritorio LED", 359m), ("Perchero de pie", 429m),
        ]),
        new("Limpieza", "LIM", 0.16m,
        [
            ("Detergente multiusos (20 L)", 489m), ("Cloro (4 L)", 69m), ("Jabón líquido para manos (5 L)", 179m),
            ("Papel higiénico institucional (12 rollos)", 349m), ("Toalla de papel (6 rollos)", 259m),
            ("Bolsas para basura (100 piezas)", 189m), ("Trapeador de microfibra", 129m), ("Escoba de abanico", 79m),
            ("Gel antibacterial (1 L)", 95m), ("Aromatizante en aerosol (3 piezas)", 112m), ("Guantes de nitrilo (100 piezas)", 229m),
            ("Cubeta con exprimidor", 249m),
        ]),
        new("Cafetería", "CAF", 0m,
        [
            ("Café molido (1 kg)", 249m), ("Café en grano (1 kg)", 289m), ("Azúcar (5 kg)", 139m),
            ("Sustituto de crema (1 kg)", 129m), ("Té surtido (100 sobres)", 118m), ("Galletas surtidas (2 kg)", 199m),
            ("Agua embotellada (24 piezas)", 119m), ("Chocolate en polvo (1 kg)", 159m), ("Mezcla de nueces (1 kg)", 279m),
            ("Leche en polvo (1.8 kg)", 269m), ("Miel de abeja (1 kg)", 189m), ("Barras de cereal (24 piezas)", 175m),
        ]),
    ];

    public static readonly string[] FormasDePago = ["Transferencia", "Tarjeta", "Crédito a 30 días", "Efectivo"];

    public static readonly string[] Estatus = ["Entregado", "Pendiente", "Cancelado"];
}
