using System.Globalization;
using Reporteador.Core.Catalogo;
using Reporteador.Core.Consulta;

namespace Reporteador.Core.Motor;

/// <summary>
/// Lo que hace falta para resumir una medida de forma exacta: suma, cuenta, mínimo y máximo (y numerador y denominador
/// de un cociente). Se juntan sin perder precisión, así el promedio de un grupo sale de sus registros y no de los
/// promedios de sus subgrupos.
/// </summary>
internal sealed class Acumulador
{
    private decimal _suma;
    private long _cuenta;
    private object? _minimo;
    private object? _maximo;
    private decimal _numerador;
    private decimal _denominador;
    private bool _conCociente;

    /// <summary>Toma de un renglón del resultado los parciales o el valor de una medida.</summary>
    public void Agregar(PlanDeMedida medida, object?[] fila)
    {
        if (medida.Numerador is { } posicionNumerador && medida.Denominador is { } posicionDenominador)
        {
            if (fila[posicionNumerador] is { } numerador && fila[posicionDenominador] is { } denominador)
            {
                _numerador += Numero(numerador);
                _denominador += Numero(denominador);
                _conCociente = true;
            }

            return;
        }

        if (medida.Valor is { } posicion)
        {
            AgregarValor(fila[posicion]);
            return;
        }

        if (medida.Cuenta is { } posicionCuenta && fila[posicionCuenta] is { } cuenta)
        {
            _cuenta += (long)Numero(cuenta);
        }

        if (medida.Suma is { } posicionSuma && fila[posicionSuma] is { } suma)
        {
            _suma += Numero(suma);
        }

        if (medida.Minimo is { } posicionMinimo)
        {
            Menor(fila[posicionMinimo]);
        }

        if (medida.Maximo is { } posicionMaximo)
        {
            Mayor(fila[posicionMaximo]);
        }
    }

    public void Fusionar(Acumulador otro)
    {
        _suma += otro._suma;
        _cuenta += otro._cuenta;
        _numerador += otro._numerador;
        _denominador += otro._denominador;
        _conCociente |= otro._conCociente;
        Menor(otro._minimo);
        Mayor(otro._maximo);
    }

    public void Reiniciar()
    {
        _suma = 0;
        _cuenta = 0;
        _numerador = 0;
        _denominador = 0;
        _conCociente = false;
        _minimo = null;
        _maximo = null;
    }

    /// <summary>El resultado de la medida; nulo si no hubo nada que resumir (se muestra como "—").</summary>
    public object? Resultado(Agregacion agregacion) => agregacion switch
    {
        Agregacion.Suma => _cuenta == 0 ? null : _suma,
        Agregacion.Promedio => _cuenta == 0 ? null : _suma / _cuenta,
        Agregacion.Minimo => _minimo,
        Agregacion.Maximo => _maximo,
        Agregacion.Conteo => (decimal)_cuenta,
        Agregacion.Ponderado => !_conCociente || _denominador == 0 ? null : _numerador / _denominador,
        _ => null,
    };

    public static decimal Numero(object valor) => valor switch
    {
        decimal d => d,
        int i => i,
        long l => l,
        _ => Convert.ToDecimal(valor, CultureInfo.InvariantCulture),
    };

    private void AgregarValor(object? valor)
    {
        if (valor is null)
        {
            return;
        }

        _cuenta++;
        if (valor is decimal or int or long)
        {
            var numero = Numero(valor);
            _suma += numero;
            Menor(numero);
            Mayor(numero);
        }
        else if (valor is DateOnly)
        {
            Menor(valor);
            Mayor(valor);
        }
    }

    private void Menor(object? valor)
    {
        if (valor is not null && (_minimo is null || Comparer<object>.Default.Compare(valor, _minimo) < 0))
        {
            _minimo = valor;
        }
    }

    private void Mayor(object? valor)
    {
        if (valor is not null && (_maximo is null || Comparer<object>.Default.Compare(valor, _maximo) > 0))
        {
            _maximo = valor;
        }
    }
}
