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
    /// Obtiene inmueble por ID de venta
    /// </summary>
    Task<Inmueble?> ObtenerPorIdVentasAsync(
        int idVentas,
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
    int? IdVentas = null,
    Guid? IdCatTipoBien = null,
    Guid? IdCatProvincia = null,
    Guid? IdCatCiudad = null,
    string? Sector = null,
    bool? CumpleValidaciones = null);
