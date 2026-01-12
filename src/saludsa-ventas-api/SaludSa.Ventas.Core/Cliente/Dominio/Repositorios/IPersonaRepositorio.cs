using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

/// <summary>
/// Repositorio para operaciones de Persona
/// </summary>
public interface IPersonaRepositorio
{
    /// <summary>
    /// Consulta personas con filtros y paginación
    /// </summary>
    Task<(List<Persona> Datos, int TotalRegistros)> ConsultarAsync(
        ConsultarPersonasFiltros filtros,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta todas las personas con filtros (sin paginación)
    /// </summary>
    Task<List<Persona>> ConsultarTodosAsync(
        ConsultarPersonasFiltros filtros,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene una persona por su ID (sin tracking, para consultas)
    /// </summary>
    Task<Persona?> ObtenerPorIdAsync(
        Guid idPersona,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene una persona por su ID con tracking (para actualizaciones)
    /// </summary>
    Task<Persona?> ObtenerPorIdConTrackingAsync(
        Guid idPersona,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene una persona por número de identificación
    /// </summary>
    Task<Persona?> ObtenerPorNumeroIdentificacionAsync(
        string numeroIdentificacion,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea una nueva persona
    /// </summary>
    Task<Persona> CrearAsync(
        Persona persona,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza una persona existente
    /// </summary>
    Task<Persona> ActualizarAsync(
        Persona persona,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Filtros para consultar personas
/// </summary>
public record ConsultarPersonasFiltros(
    Guid? IdCompania = null,
    Guid? IdPersonas = null,
    string? NumeroIdentificacion = null,
    string? Nombres = null,
    string? Apellidos = null,
    string? IdCatTipoIdentificacion = null,
    string? IdCatProvincia = null,
    string? IdCatCiudad = null);
