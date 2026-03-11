namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Servicio para obtener dependientes desde una API externa
/// </summary>
public interface IServicioDependientes
{
    /// <summary>
    /// Obtiene los dependientes de un contrato desde la API externa (por número de certificado).
    /// </summary>
    /// <param name="numeroCertificado">Número de certificado del documento</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de dependientes o lista vacía si no hay dependientes o hay error</returns>
    Task<List<DependienteExternoDto>> ObtenerDependientesAsync(
        string numeroCertificado,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los dependientes de un contrato desde la API externa por ID de contrato Affinity.
    /// </summary>
    /// <param name="idContratoAffinity">ID del contrato en Affinity (IdContratoAffinity)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de dependientes o lista vacía si no hay dependientes o hay error</returns>
    Task<List<DependienteExternoDto>> ObtenerDependientesPorContratoAsync(
        int idContratoAffinity,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los dependientes por IdAffinity del cliente (Clientes.IdAffinity / client_id en Affinity).
    /// </summary>
    /// <param name="idAffinityCliente">ID del cliente en Affinity (Clientes.IdAffinity)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de dependientes o lista vacía si no hay dependientes o hay error</returns>
    Task<List<DependienteExternoDto>> ObtenerDependientesPorClienteAffinityAsync(
        int idAffinityCliente,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// DTO que representa un dependiente obtenido de la API externa
/// </summary>
public record DependienteExternoDto
{
    /// <summary>
    /// ID del dependiente
    /// </summary>
    public int Dependent_id { get; init; }

    /// <summary>
    /// Número de identificación
    /// </summary>
    public string Identification { get; init; } = string.Empty;

    /// <summary>
    /// Tipo de documento de identificación
    /// </summary>
    public string Identification_type { get; init; } = string.Empty;

    /// <summary>
    /// Nombres del dependiente
    /// </summary>
    public string Names { get; init; } = string.Empty;

    /// <summary>
    /// Apellidos del dependiente
    /// </summary>
    public string Surnames { get; init; } = string.Empty;

    /// <summary>
    /// Fecha de nacimiento (formato ISO 8601 o "dd-MM-yyyy")
    /// </summary>
    public string? Birthdate { get; init; }

    /// <summary>
    /// Parentesco con el titular (Hijo/a, Cónyuge, etc.)
    /// </summary>
    public string Relationship { get; init; } = string.Empty;

    /// <summary>
    /// Género del dependiente
    /// </summary>
    public string Gender { get; init; } = string.Empty;

    /// <summary>
    /// Edad del dependiente
    /// </summary>
    public int Age { get; init; }
}
