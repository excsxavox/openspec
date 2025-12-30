namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;

/// <summary>
/// Representa un grupo de zonas con jerarquía en el patrón Composite
/// </summary>
public class ZonaComposite : IZonaComponente
{
    public Guid IdZona { get; }
    public Guid IdCompania { get; }
    public Guid? IdZonaPadre { get; }
    public string TipoZona { get; }
    public string NombreZona { get; }
    public string RutaZona { get; }
    public int Nivel { get; }
    public bool Activo { get; }

    private readonly List<IZonaComponente> _hijos;

    public ZonaComposite(
        Guid idZona,
        Guid idCompania,
        Guid? idZonaPadre,
        string tipoZona,
        string nombreZona,
        string rutaZona,
        int nivel,
        bool activo)
    {
        IdZona = idZona;
        IdCompania = idCompania;
        IdZonaPadre = idZonaPadre;
        TipoZona = tipoZona;
        NombreZona = nombreZona;
        RutaZona = rutaZona;
        Nivel = nivel;
        Activo = activo;
        _hijos = new List<IZonaComponente>();
    }

    /// <summary>
    /// Agrega un hijo a la jerarquía
    /// </summary>
    public void AgregarHijo(IZonaComponente hijo)
    {
        _hijos.Add(hijo);
    }

    /// <summary>
    /// Obtiene todos los hijos
    /// </summary>
    public IReadOnlyList<IZonaComponente> ObtenerHijos() => _hijos.AsReadOnly();

    public List<IZonaComponente> ObtenerTodasLasZonas()
    {
        var resultado = new List<IZonaComponente> { this };

        foreach (var hijo in _hijos)
        {
            resultado.AddRange(hijo.ObtenerTodasLasZonas());
        }

        return resultado;
    }

    public List<IZonaComponente> ObtenerZonasHoja()
    {
        var resultado = new List<IZonaComponente>();

        foreach (var hijo in _hijos)
        {
            resultado.AddRange(hijo.ObtenerZonasHoja());
        }

        return resultado;
    }
}

