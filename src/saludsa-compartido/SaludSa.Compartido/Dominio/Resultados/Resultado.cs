namespace Compartido.Dominio.Resultados;

/// <summary>
/// Representa el resultado de una operación que puede tener éxito o fallar
/// </summary>
public class Resultado
{
    public bool EsExitoso { get; }
    public bool EsFallido => !EsExitoso;
    public string Error { get; }

    protected Resultado(bool esExitoso, string error)
    {
        EsExitoso = esExitoso;
        Error = error;
    }

    public static Resultado Exito() => new(true, string.Empty);
    public static Resultado Fallo(string error) => new(false, error);
}

/// <summary>
/// Representa el resultado de una operación que puede tener éxito o fallar y retorna un valor
/// </summary>
public class Resultado<T> : Resultado
{
    public T Valor { get; }

    protected Resultado(T valor, bool esExitoso, string error) : base(esExitoso, error)
    {
        Valor = valor;
    }

    public static Resultado<T> Exito(T valor) => new(valor, true, string.Empty);
    public static new Resultado<T> Fallo(string error) => new(default!, false, error);
}

