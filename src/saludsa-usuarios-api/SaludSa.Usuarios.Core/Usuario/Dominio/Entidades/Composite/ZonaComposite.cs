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
    public int? IdAffinity { get; }

    private readonly List<IZonaComponente> _hijos;

    public ZonaComposite(DatosZonaComposite datos)
    {
        ArgumentNullException.ThrowIfNull(datos);

        IdZona = datos.IdZona;
        IdCompania = datos.IdCompania;
        IdZonaPadre = datos.IdZonaPadre;
        TipoZona = datos.TipoZona;
        NombreZona = datos.NombreZona;
        RutaZona = datos.RutaZona;
        Nivel = datos.Nivel;
        Activo = datos.Activo;
        IdAffinity = datos.IdAffinity;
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

public sealed record DatosZonaComposite(
    Guid IdZona,
    Guid IdCompania,
    Guid? IdZonaPadre,
    string TipoZona,
    string NombreZona,
    string RutaZona,
    int Nivel,
    bool Activo,
    int? IdAffinity);

public static class FabricaZonaComposite
{
    public static ZonaComposite Crear(DatosZonaComposite datos)
    {
        ArgumentNullException.ThrowIfNull(datos);
        return new ZonaComposite(datos);
    }
}

