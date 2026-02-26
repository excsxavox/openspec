using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

/// <summary>
/// Repositorio para operaciones de Interviniente
/// (Renombrado de Persona para mejor entendimiento de negocio)
/// </summary>
public interface IIntervinienteRepositorio
{
    /// <summary>
    /// Consulta intervinientes con filtros y paginación
    /// </summary>
    Task<(List<Interviniente> Datos, int TotalRegistros)> ConsultarAsync(
        ConsultarIntervinientesFiltros filtros,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta todos los intervinientes con filtros (sin paginación)
    /// </summary>
    Task<List<Interviniente>> ConsultarTodosAsync(
        ConsultarIntervinientesFiltros filtros,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un interviniente por su ID (sin tracking, para consultas)
    /// </summary>
    Task<Interviniente?> ObtenerPorIdAsync(
        Guid idInterviniente,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un interviniente por su ID con tracking (para actualizaciones)
    /// </summary>
    Task<Interviniente?> ObtenerPorIdConTrackingAsync(
        Guid idInterviniente,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un interviniente por número de identificación
    /// </summary>
    Task<Interviniente?> ObtenerPorNumeroIdentificacionAsync(
        string numeroIdentificacion,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un interviniente por número de identificación y compañía, incluyendo inactivos.
    /// Sirve para detectar registros dados de baja y reactivarlos en lugar de crear duplicados.
    /// </summary>
    Task<Interviniente?> ObtenerPorNumeroIdentificacionYCompaniaIncluyendoInactivosAsync(
        string numeroIdentificacion,
        Guid idCompania,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene múltiples intervinientes por sus IDs
    /// </summary>
    Task<List<Interviniente>> ObtenerPorIdsAsync(
        IEnumerable<Guid> idsIntervinientes,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea un nuevo interviniente
    /// </summary>
    Task<Interviniente> CrearAsync(
        Interviniente interviniente,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza un interviniente existente
    /// </summary>
    Task<Interviniente> ActualizarAsync(
        Interviniente interviniente,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Filtros para consultar intervinientes
/// </summary>
public record ConsultarIntervinientesFiltros(
    Guid? IdCompania = null,
    Guid? IdIntervinientes = null,
    string? NumeroIdentificacion = null,
    string? Nombres = null,
    string? Apellidos = null,
    string? NombresApellidos = null,  // Búsqueda LIKE en Nombres + Apellidos combinados
    string? NumeroIdentificacionLike = null,  // Búsqueda LIKE en NumeroIdentificacion
    string? TextoBusquedaCombinada = null,  // Búsqueda combinada: número de identificación (exacto/LIKE) O nombres/apellidos (LIKE)
    string? IdCatTipoIdentificacion = null,
    string? IdCatProvincia = null,
    string? IdCatCiudad = null,
    bool SoloConClienteEnVentas = false);  // Si es true, solo devuelve intervinientes que tienen un Cliente asociado y que ese Cliente está en la tabla de Ventas como IdClienteTipoTitular
