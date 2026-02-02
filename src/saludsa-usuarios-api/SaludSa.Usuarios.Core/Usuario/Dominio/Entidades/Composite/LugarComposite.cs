namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;

/// <summary>
/// Representa un grupo de lugares con jerarquía en el patrón Composite
/// </summary>
public class LugarComposite : ILugarComponente
{
    public Guid IdLugar { get; }
    public Guid IdCompania { get; }
    public Guid IdZona { get; }
    public Guid? IdLugarPadre { get; }
    public string CodigoLugar { get; }
    public string NombreLugar { get; }
    public bool Activo { get; }
    public int? IdAffinity { get; }

    private readonly List<ILugarComponente> _hijos;

    public LugarComposite(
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
        _hijos = new List<ILugarComponente>();
    }

    /// <summary>
    /// Agrega un hijo a la jerarquía
    /// </summary>
    public void AgregarHijo(ILugarComponente hijo)
    {
        _hijos.Add(hijo);
    }

    /// <summary>
    /// Obtiene todos los hijos
    /// </summary>
    public IReadOnlyList<ILugarComponente> ObtenerHijos() => _hijos.AsReadOnly();

    public List<ILugarComponente> ObtenerTodosLosLugares()
    {
        var resultado = new List<ILugarComponente> { this };

        foreach (var hijo in _hijos)
        {
            resultado.AddRange(hijo.ObtenerTodosLosLugares());
        }

        return resultado;
    }

    public List<ILugarComponente> ObtenerLugaresHoja()
    {
        var resultado = new List<ILugarComponente>();

        foreach (var hijo in _hijos)
        {
            resultado.AddRange(hijo.ObtenerLugaresHoja());
        }

        return resultado;
    }
}

