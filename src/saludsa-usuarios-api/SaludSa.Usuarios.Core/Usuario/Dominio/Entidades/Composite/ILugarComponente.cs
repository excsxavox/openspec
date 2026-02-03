namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;

/// <summary>
/// Interfaz del patrón Composite para representar lugares jerárquicos
/// </summary>
public interface ILugarComponente
{
    /// <summary>
    /// ID del lugar
    /// </summary>
    Guid IdLugar { get; }

    /// <summary>
    /// ID de la compañía
    /// </summary>
    Guid IdCompania { get; }

    /// <summary>
    /// ID de la zona a la que pertenece el lugar
    /// </summary>
    Guid IdZona { get; }

    /// <summary>
    /// ID del lugar padre (nullable)
    /// </summary>
    Guid? IdLugarPadre { get; }

    /// <summary>
    /// Código único del lugar
    /// </summary>
    string CodigoLugar { get; }

    /// <summary>
    /// Nombre descriptivo del lugar
    /// </summary>
    string NombreLugar { get; }

    /// <summary>
    /// Indica si el lugar está activo
    /// </summary>
    bool Activo { get; }

    /// <summary>
    /// Identificador de Affinity (nullable)
    /// </summary>
    int? IdAffinity { get; }

    /// <summary>
    /// Obtiene todos los lugares (incluyendo este y sus descendientes)
    /// </summary>
    List<ILugarComponente> ObtenerTodosLosLugares();

    /// <summary>
    /// Obtiene solo los lugares hoja (sin hijos)
    /// </summary>
    List<ILugarComponente> ObtenerLugaresHoja();
}

