namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;

/// <summary>
/// Representa una compañía hoja (sin hijos) en el patrón Composite
/// </summary>
public class CompaniaHoja : ICompaniaComponente
{
    public Guid IdCompania { get; }
    public string? CodigoCompania { get; }
    public string RazonSocial { get; }

    public CompaniaHoja(Guid idCompania, string? codigoCompania, string razonSocial)
    {
        IdCompania = idCompania;
        CodigoCompania = codigoCompania;
        RazonSocial = razonSocial;
    }

    public List<ICompaniaComponente> ObtenerTodasLasCompanias()
    {
        return new List<ICompaniaComponente> { this };
    }

    public List<ICompaniaComponente> ObtenerCompaniasHoja()
    {
        return new List<ICompaniaComponente> { this };
    }
}

