using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

/// <summary>
/// Repositorio para operaciones de Contacto
/// </summary>
public interface IContactoRepositorio
{
    /// <summary>
    /// Consulta contactos de un cliente con filtros y paginación
    /// </summary>
    Task<(List<Contacto> Datos, int TotalRegistros)> ConsultarAsync(
        Guid idCliente,
        ConsultarContactosFiltros filtros,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta todos los contactos de un cliente con filtros (sin paginación)
    /// </summary>
    Task<List<Contacto>> ConsultarTodosAsync(
        Guid idCliente,
        ConsultarContactosFiltros filtros,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un contacto por su ID (sin tracking, para consultas)
    /// </summary>
    Task<Contacto?> ObtenerPorIdAsync(
        Guid idContacto,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un contacto por su ID con tracking (para actualizaciones)
    /// </summary>
    Task<Contacto?> ObtenerPorIdConTrackingAsync(
        Guid idContacto,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea un nuevo contacto
    /// </summary>
    Task<Contacto> CrearAsync(
        Contacto contacto,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza un contacto existente
    /// </summary>
    Task<Contacto> ActualizarAsync(
        Contacto contacto,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Filtros para consultar contactos
/// </summary>
public record ConsultarContactosFiltros(
    string? Identificacion = null,
    string? Nombres = null,
    string? Apellidos = null);
