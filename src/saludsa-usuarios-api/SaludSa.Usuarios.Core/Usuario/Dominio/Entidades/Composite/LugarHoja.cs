namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;

/// <summary>
/// Representa un lugar hoja (sin hijos) en el patrón Composite
/// </summary>
public class LugarHoja : ILugarComponente
{
    public Guid IdLugar { get; }
    public Guid IdCompania { get; }
    public Guid IdZona { get; }
    public Guid? IdLugarPadre { get; }
    public string CodigoLugar { get; }
    public string NombreLugar { get; }
    public bool Activo { get; }
    public int? IdAffinity { get; }

    public LugarHoja(
        Guid idLugar,
        Guid idCompania,
        Guid idZona,
        Guid? idLugarPadre,
        string codigoLugar,
        string nombreLugar,
        bool activo,
        int? idAffinity)
    {
        IdLugar = idLugar;
        IdCompania = idCompania;
        IdZona = idZona;
        IdLugarPadre = idLugarPadre;
        CodigoLugar = codigoLugar;
        NombreLugar = nombreLugar;
        Activo = activo;
        IdAffinity = idAffinity;
    }

    public List<ILugarComponente> ObtenerTodosLosLugares()
    {
        return new List<ILugarComponente> { this };
    }

    public List<ILugarComponente> ObtenerLugaresHoja()
    {
        return new List<ILugarComponente> { this };
    }
}

