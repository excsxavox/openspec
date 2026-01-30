using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

/// <summary>
/// Repositorio para operaciones de ClienteDireccion
/// </summary>
public interface IClienteDireccionRepositorio
{
    /// <summary>
    /// Consulta todas las direcciones activas de un cliente
    /// </summary>
    Task<List<ClienteDireccion>> ConsultarActivasPorClienteAsync(
        Guid idCliente,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene una dirección por su ID (sin tracking, para consultas)
    /// </summary>
    Task<ClienteDireccion?> ObtenerPorIdAsync(
        Guid idClienteDireccion,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene una dirección por su ID con tracking (para actualizaciones)
    /// </summary>
    Task<ClienteDireccion?> ObtenerPorIdConTrackingAsync(
        Guid idClienteDireccion,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea una nueva dirección de cliente
    /// </summary>
    Task<ClienteDireccion> CrearAsync(
        ClienteDireccion clienteDireccion,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza una dirección existente
    /// </summary>
    Task<ClienteDireccion> ActualizarAsync(
        ClienteDireccion clienteDireccion,
        CancellationToken cancellationToken = default);
}
