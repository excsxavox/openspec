namespace SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;

/// <summary>
/// Interfaz del patrón Composite para representar zonas jerárquicas
/// </summary>
public interface IZonaComponente
{
    /// <summary>
    /// ID de la zona
    /// </summary>
    Guid IdZona { get; }

    /// <summary>
    /// ID de la compañía
    /// </summary>
    Guid IdCompania { get; }

    /// <summary>
    /// ID de la zona padre (nullable)
    /// </summary>
    Guid? IdZonaPadre { get; }

    /// <summary>
    /// Tipo de zona (REGION, ZONA, AGENCIA, etc)
    /// </summary>
    string TipoZona { get; }

    /// <summary>
    /// Nombre descriptivo de la zona
    /// </summary>
    string NombreZona { get; }

    /// <summary>
    /// Ruta materializada de la zona
    /// </summary>
    string RutaZona { get; }

    /// <summary>
    /// Nivel jerárquico
    /// </summary>
    int Nivel { get; }

    /// <summary>
    /// Indica si la zona está activa
    /// </summary>
    bool Activo { get; }

    /// <summary>
    /// Identificador de Affinity (nullable)
    /// </summary>
    int? IdAffinity { get; }

    /// <summary>
    /// Obtiene todas las zonas (incluyendo esta y sus descendientes)
    /// </summary>
    List<IZonaComponente> ObtenerTodasLasZonas();

    /// <summary>
    /// Obtiene solo las zonas hoja (sin hijos)
    /// </summary>
    List<IZonaComponente> ObtenerZonasHoja();
}

