using System.Diagnostics.CodeAnalysis;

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

    /// <summary>
    /// Constructor del componente hoja de lugar
    /// </summary>
    /// <remarks>
    /// SonarQube S107: El constructor tiene 8 parámetros (supera el límite de 7).
    /// Esto es aceptable porque:
    /// 1. Es una entidad de dominio inmutable con propiedades readonly que deben inicializarse en el constructor
    /// 2. Todos los parámetros son necesarios para representar correctamente un lugar en la jerarquía
    /// 3. Usar un objeto de parámetros (Parameter Object) rompería la inmutabilidad y claridad del dominio
    /// 4. El patrón Composite requiere que los componentes sean creados con todos sus datos desde el inicio
    /// </remarks>
    [SuppressMessage("SonarQube", "S107", Justification = "Constructor de entidad de dominio inmutable. Todos los 8 parámetros son necesarios para representar correctamente un lugar en la jerarquía Composite. Usar un objeto de parámetros rompería la inmutabilidad y claridad del dominio.")]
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

