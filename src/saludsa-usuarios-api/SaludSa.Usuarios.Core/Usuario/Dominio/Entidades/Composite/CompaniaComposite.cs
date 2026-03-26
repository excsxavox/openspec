namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;

/// <summary>
/// Representa un grupo de compañías con jerarquía en el patrón Composite
/// </summary>
public class CompaniaComposite : ICompaniaComponente
{
    public Guid IdCompania { get; }
    public string? CodigoCompania { get; }
    public string RazonSocial { get; }

    private readonly List<ICompaniaComponente> _hijos;

    public CompaniaComposite(Guid idCompania, string? codigoCompania, string razonSocial)
    {
        IdCompania = idCompania;
        CodigoCompania = codigoCompania;
        RazonSocial = razonSocial;
        _hijos = new List<ICompaniaComponente>();
    }

    /// <summary>
    /// Agrega un hijo a la jerarquía
    /// </summary>
    public void AgregarHijo(ICompaniaComponente hijo)
    {
        _hijos.Add(hijo);
    }

    /// <summary>
    /// Obtiene todos los hijos
    /// </summary>
    public IReadOnlyList<ICompaniaComponente> ObtenerHijos() => _hijos.AsReadOnly();

    public List<ICompaniaComponente> ObtenerTodasLasCompanias()
    {
        var resultado = new List<ICompaniaComponente> { this };
        
        foreach (var hijo in _hijos)
        {
            resultado.AddRange(hijo.ObtenerTodasLasCompanias());
        }

        return resultado;
    }

    public List<ICompaniaComponente> ObtenerCompaniasHoja()
    {
        var resultado = new List<ICompaniaComponente>();

        foreach (var hijo in _hijos)
        {
            resultado.AddRange(hijo.ObtenerCompaniasHoja());
        }

        return resultado;
    }
}

