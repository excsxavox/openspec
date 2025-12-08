namespace SaludSa.Compartido.Dominio.Resultados;

/// <summary>
/// Representa el resultado de una operación que puede tener éxito o fallar
/// </summary>
public class Resultado
{
    public bool EsExitoso { get; }
    public bool EsFallido => !EsExitoso;
    public string Error { get; }
    public List<string> Errores { get; }

    protected Resultado(bool esExitoso, string error)
    {
        EsExitoso = esExitoso;
        Error = error;
        Errores = new List<string>();
        if (!string.IsNullOrEmpty(error))
        {
            Errores.Add(error);
        }
    }

    protected Resultado(bool esExitoso, List<string> errores)
    {
        EsExitoso = esExitoso;
        Errores = errores ?? new List<string>();
        Error = errores?.Count > 0 ? string.Join("; ", errores) : string.Empty;
    }

    public static Resultado Exito() => new(true, string.Empty);
    public static Resultado Fallo(string error) => new(false, error);
    public static Resultado Fallo(List<string> errores) => new(false, errores);
}

/// <summary>
/// Representa el resultado de una operación que puede tener éxito o fallar y retorna un valor
/// </summary>
public class Resultado<T> : Resultado
{
    public T? Valor { get; }

    protected Resultado(T? valor, bool esExitoso, string error) : base(esExitoso, error)
    {
        Valor = valor;
    }

    protected Resultado(T? valor, bool esExitoso, List<string> errores) : base(esExitoso, errores)
    {
        Valor = valor;
    }

    public static Resultado<T> Exito(T valor) => new(valor, true, string.Empty);
    public static new Resultado<T> Fallo(string error) => new(default, false, error);
    public static new Resultado<T> Fallo(List<string> errores) => new(default, false, errores);
}

