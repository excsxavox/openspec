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
    public int? IdAffinity { get; }

    public ZonaHoja(DatosZonaHoja datos)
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

public sealed record DatosZonaHoja(
    Guid IdZona,
    Guid IdCompania,
    Guid? IdZonaPadre,
    string TipoZona,
    string NombreZona,
    string RutaZona,
    int Nivel,
    bool Activo,
    int? IdAffinity);

public static class FabricaZonaHoja
{
    public static ZonaHoja Crear(DatosZonaHoja datos)
    {
        ArgumentNullException.ThrowIfNull(datos);
        return new ZonaHoja(datos);
    }
}

