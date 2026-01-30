using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Infraestructura.DbContext;

namespace SaludSa.Ventas.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de ClienteDireccion
/// </summary>
public class ClienteDireccionRepositorio : IClienteDireccionRepositorio
{
    private readonly VentasDbContext _context;
    private readonly ILoggerPort _loggerEventGrid;
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogIdClienteDireccion = "IdClienteDireccion";

    public ClienteDireccionRepositorio(
        VentasDbContext context,
        ILoggerPort loggerEventGrid)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Consulta todas las direcciones activas de un cliente
    /// </summary>
    public async Task<List<ClienteDireccion>> ConsultarActivasPorClienteAsync(
        Guid idCliente,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.ClienteDirecciones
                .AsNoTracking()
                .Where(d => d.IdClientes == idCliente && d.Activo)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar direcciones activas del cliente",
                ex,
                new Dictionary<string, string>
                {
                    { "IdCliente", idCliente.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    /// <summary>
    /// Obtiene una dirección por su ID (sin tracking, para consultas)
    /// </summary>
    public async Task<ClienteDireccion?> ObtenerPorIdAsync(
        Guid idClienteDireccion,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.ClienteDirecciones
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.IdClienteDireccion == idClienteDireccion, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener dirección por ID",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdClienteDireccion, idClienteDireccion.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    /// <summary>
    /// Obtiene una dirección por su ID con tracking (para actualizaciones)
    /// </summary>
    public async Task<ClienteDireccion?> ObtenerPorIdConTrackingAsync(
        Guid idClienteDireccion,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.ClienteDirecciones
                .FirstOrDefaultAsync(d => d.IdClienteDireccion == idClienteDireccion, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener dirección por ID con tracking",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdClienteDireccion, idClienteDireccion.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    /// <summary>
    /// Crea una nueva dirección de cliente
    /// </summary>
    public async Task<ClienteDireccion> CrearAsync(
        ClienteDireccion clienteDireccion,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _context.ClienteDirecciones.AddAsync(clienteDireccion, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
            return clienteDireccion;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al crear dirección de cliente",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdClienteDireccion, clienteDireccion.IdClienteDireccion.ToString() },
                    { "IdCliente", clienteDireccion.IdClientes.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    /// <summary>
    /// Actualiza una dirección existente
    /// </summary>
    public async Task<ClienteDireccion> ActualizarAsync(
        ClienteDireccion clienteDireccion,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _context.ClienteDirecciones.Update(clienteDireccion);
            await _context.SaveChangesAsync(cancellationToken);
            return clienteDireccion;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al actualizar dirección de cliente",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdClienteDireccion, clienteDireccion.IdClienteDireccion.ToString() },
                    { "IdCliente", clienteDireccion.IdClientes.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }
}
