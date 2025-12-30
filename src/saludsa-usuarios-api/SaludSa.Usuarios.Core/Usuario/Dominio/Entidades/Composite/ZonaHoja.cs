namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;

/// <summary>
/// Representa una zona hoja (sin hijos) en el patrón Composite
/// </summary>
public class ZonaHoja : IZonaComponente
{
    public Guid IdZona { get; }
    public Guid IdCompania { get; }
    public Guid? IdZonaPadre { get; }
    public string TipoZona { get; }
    public string NombreZona { get; }
    public string RutaZona { get; }
    public int Nivel { get; }
    public bool Activo { get; }

    public ZonaHoja(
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
    }

    public List<IZonaComponente> ObtenerTodasLasZonas()
    {
        return new List<IZonaComponente> { this };
    }

    public List<IZonaComponente> ObtenerZonasHoja()
    {
        return new List<IZonaComponente> { this };
    }
}

