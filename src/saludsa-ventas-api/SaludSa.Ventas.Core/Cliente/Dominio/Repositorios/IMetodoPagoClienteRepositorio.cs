using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

/// <summary>
/// Repositorio para operaciones de Método de Pago de Cliente
/// </summary>
public interface IMetodoPagoClienteRepositorio
{
    /// <summary>
    /// Consulta todos los métodos de pago de cliente con filtros
    /// </summary>
    Task<IEnumerable<MetodoPagoCliente>> ConsultarTodosAsync(
        ConsultarMetodosPagoClienteFiltros filtros,
        CancellationToken cancellationToken);

    /// <summary>
    /// Obtiene IdCatTipoMetodoPago por una lista de IDs de métodos de pago (consulta batch).
    /// </summary>
    Task<IReadOnlyDictionary<Guid, string>> ObtenerIdCatTipoMetodoPagoPorIdsAsync(
        IEnumerable<Guid> idsMetodosPago,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un método de pago de cliente por su ID (sin tracking, para consultas)
    /// </summary>
    Task<MetodoPagoCliente?> ObtenerPorIdAsync(
        Guid idMetodosPago,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un método de pago de cliente por su ID con tracking (para actualizaciones)
    /// </summary>
    Task<MetodoPagoCliente?> ObtenerPorIdConTrackingAsync(
        Guid idMetodosPago,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Agrega un nuevo método de pago de cliente
    /// </summary>
    Task<MetodoPagoCliente> AgregarAsync(
        MetodoPagoCliente metodoPago,
        CancellationToken cancellationToken);

    /// <summary>
    /// Actualiza un método de pago de cliente existente
    /// </summary>
    Task<MetodoPagoCliente> ActualizarAsync(
        MetodoPagoCliente metodoPago,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Filtros para consultar métodos de pago de cliente
/// </summary>
public class ConsultarMetodosPagoClienteFiltros
{
    public Guid? IdClientes { get; set; }
    public string? IdCatTipoMetodoPago { get; set; }
    public bool? Activo { get; set; }
}
