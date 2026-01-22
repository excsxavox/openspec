using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Requerimientos.Core.Dominio.Entidades;
using SaludSa.Requerimientos.Core.Puertos;
using SaludSa.Requerimientos.Infraestructura.Persistencia;

namespace SaludSa.Requerimientos.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Solicitud
/// </summary>
public class RepositorioSolicitud : IRepositorioSolicitud
{
    private const string ClaveExceptionType = "ExceptionType";
    private const string ClaveExceptionMessage = "ExceptionMessage";
    private const string ClaveIdSolicitud = "IdSolicitud";
    private const string ClaveIdClientes = "IdClientes";

    private readonly RequerimientosContextoDb _contexto;
    private readonly ILoggerPort _loggerEventGrid;

    public RepositorioSolicitud(
        RequerimientosContextoDb contexto,
        ILoggerPort loggerEventGrid)
    {
        _contexto = contexto ?? throw new ArgumentNullException(nameof(contexto));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<Solicitud> CrearAsync(
        Solicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Agregar la solicitud y sus teléfonos de contacto al contexto
            await _contexto.Solicitudes.AddAsync(solicitud, cancellationToken);

            // Guardar cambios (EF Core manejará la transacción automáticamente)
            await _contexto.SaveChangesAsync(cancellationToken);

            // Recargar la entidad con sus relaciones para asegurar la sincronización completa
            await _contexto.Entry(solicitud)
                .Collection(s => s.TelefonosContacto)
                .LoadAsync(cancellationToken);

            return solicitud;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al crear solicitud",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveIdClientes, solicitud.IdClientes.ToString() },
                    { ClaveExceptionType, ex.GetType().Name },
                    { ClaveExceptionMessage, ex.Message }
                });
            throw new InvalidOperationException("Error al crear la solicitud", ex);
        }
    }

    public async Task<Solicitud?> ObtenerPorIdAsync(
        Guid idSolicitud,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var solicitud = await _contexto.Solicitudes
                .Include(s => s.TelefonosContacto)
                .FirstOrDefaultAsync(s => s.IdSolicitudes == idSolicitud, cancellationToken);

            // Rehidratar el estado interno cuando se carga desde la base de datos
            if (solicitud != null)
            {
                solicitud.RehidratarState();
            }

            return solicitud;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener solicitud por ID",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveIdSolicitud, idSolicitud.ToString() },
                    { ClaveExceptionType, ex.GetType().Name },
                    { ClaveExceptionMessage, ex.Message }
                });
            throw new InvalidOperationException("Error al obtener la solicitud", ex);
        }
    }
}
