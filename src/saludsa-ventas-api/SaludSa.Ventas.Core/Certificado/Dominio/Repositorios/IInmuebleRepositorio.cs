using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

/// <summary>
/// Repositorio para operaciones de Inmueble
/// </summary>
public interface IInmuebleRepositorio
{
    /// <summary>
    /// Consulta inmuebles con filtros y paginación
    /// </summary>
    Task<(List<Inmueble> Datos, int TotalRegistros)> ConsultarAsync(
        ConsultarInmueblesFiltros filtros,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta todos los inmuebles con filtros (sin paginación)
    /// </summary>
    Task<List<Inmueble>> ConsultarTodosAsync(
        ConsultarInmueblesFiltros filtros,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un inmueble por su ID (sin tracking, para consultas)
    /// </summary>
    Task<Inmueble?> ObtenerPorIdAsync(
        Guid idInmuebles,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un inmueble por su ID con tracking (para actualizaciones)
    /// </summary>
    Task<Inmueble?> ObtenerPorIdConTrackingAsync(
        Guid idInmuebles,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene inmueble por ID de venta (un solo inmueble)
    /// </summary>
    Task<Inmueble?> ObtenerPorIdVentasAsync(
        Guid idVentas,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene todos los inmuebles por ID de venta
    /// </summary>
    Task<List<Inmueble>> ObtenerTodosPorIdVentasAsync(
        Guid idVentas,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea un nuevo inmueble
    /// </summary>
    Task<Inmueble> CrearAsync(
        Inmueble inmueble,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza un inmueble existente
    /// </summary>
    Task<Inmueble> ActualizarAsync(
        Inmueble inmueble,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Filtros para consultar inmuebles
/// </summary>
public record ConsultarInmueblesFiltros(
    Guid? IdVentas = null,
    string? IdCatTipoBien = null,
    string? IdCatProvincia = null,
    string? IdCatCiudad = null,
    string? Sector = null,
    bool? CumpleValidaciones = null);
