using System.Text.RegularExpressions;
using Reporteador.Core.Catalogo;

namespace Reporteador.UnitTests.Catalogo;

public sealed partial class CatalogoDeOrigenesTests
{
    [Fact]
    public void Los_identificadores_que_van_al_SQL_son_simples()
    {
        foreach (var origen in CatalogoDeOrigenes.Todos)
        {
            Assert.Matches(Identificador(), origen.Vista);
            foreach (var campo in origen.Campos)
            {
                Assert.Matches(Identificador(), campo.Clave);
                if (campo.Razon is { } razon)
                {
                    Assert.Matches(Identificador(), razon.Numerador);
                    Assert.Matches(Identificador(), razon.Denominador);
                }
            }
        }
    }

    [Fact]
    public void Cada_origen_tiene_claves_unicas_y_agregaciones_coherentes()
    {
        foreach (var origen in CatalogoDeOrigenes.Todos)
        {
            Assert.Equal(origen.Campos.Count, origen.Campos.Select(c => c.Clave).Distinct().Count());
            foreach (var campo in origen.Campos)
            {
                if (campo.AgregacionSugerida is { } sugerida)
                {
                    Assert.Contains(sugerida, campo.Agregaciones);
                }

                Assert.Equal(campo.Razon is not null, campo.Agregaciones.Contains(Agregacion.Ponderado));
                Assert.NotEmpty(campo.Operadores);
            }
        }
    }

    [GeneratedRegex("^[a-z][a-z_]*$")]
    private static partial Regex Identificador();
}
