using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Infraestructura.DbContext;

namespace SaludSa.Ventas.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Contacto
/// </summary>
public class ContactoRepositorio : IContactoRepositorio
{
    private const string ClaveLogMensaje = "Mensaje";
    
    private readonly VentasDbContext _contexto;
    private readonly ILoggerPort _loggerEventGrid;

    public ContactoRepositorio(
        VentasDbContext contexto,
        ILoggerPort loggerEventGrid)
    {
        _contexto = contexto ?? throw new ArgumentNullException(nameof(contexto));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<(List<Contacto> Datos, int TotalRegistros)> ConsultarAsync(
        Guid idCliente,
        ConsultarContactosFiltros filtros,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Construir query base
            var query = _contexto.Contactos
                .AsNoTracking()
                .Where(c => c.IdClientes == idCliente && c.Activo);

            // Aplicar filtros
            if (!string.IsNullOrWhiteSpace(filtros.Identificacion))
            {
                query = query.Where(c => c.Identificacion.Contains(filtros.Identificacion));
            }

            if (!string.IsNullOrWhiteSpace(filtros.Nombres))
            {
                query = query.Where(c => c.Nombres.Contains(filtros.Nombres));
            }

            if (!string.IsNullOrWhiteSpace(filtros.Apellidos))
            {
                query = query.Where(c => c.Apellidos.Contains(filtros.Apellidos));
            }

            // Contar total (optimizado)
            var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);

            // Aplicar ordenamiento y paginación
            var resultados = await query
                .OrderByDescending(c => c.FechaCreacion)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            return (resultados, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar contactos",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    public async Task<List<Contacto>> ConsultarTodosAsync(
        Guid idCliente,
        ConsultarContactosFiltros filtros,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Construir query base
            var query = _contexto.Contactos
                .AsNoTracking()
                .Where(c => c.IdClientes == idCliente && c.Activo);

            // Aplicar filtros
            if (!string.IsNullOrWhiteSpace(filtros.Identificacion))
            {
                query = query.Where(c => c.Identificacion.Contains(filtros.Identificacion));
            }

            if (!string.IsNullOrWhiteSpace(filtros.Nombres))
            {
                query = query.Where(c => c.Nombres.Contains(filtros.Nombres));
            }

            if (!string.IsNullOrWhiteSpace(filtros.Apellidos))
            {
                query = query.Where(c => c.Apellidos.Contains(filtros.Apellidos));
            }

            // Aplicar ordenamiento
            var resultados = await query
                .OrderByDescending(c => c.FechaCreacion)
                .ToListAsync(cancellationToken);

            return resultados;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar todos los contactos",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    public async Task<Contacto?> ObtenerPorIdAsync(
        Guid idContacto,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _contexto.Contactos
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.IdContactos == idContacto && c.Activo, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener contacto por ID",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    public async Task<Contacto?> ObtenerPorIdConTrackingAsync(
        Guid idContacto,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _contexto.Contactos
                .FirstOrDefaultAsync(c => c.IdContactos == idContacto && c.Activo, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener contacto por ID con tracking",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    public async Task<Contacto> CrearAsync(
        Contacto contacto,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _contexto.Contactos.AddAsync(contacto, cancellationToken);
            await _contexto.SaveChangesAsync(cancellationToken);
            return contacto;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al crear contacto",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }

    public async Task<Contacto> ActualizarAsync(
        Contacto contacto,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // La entidad ya debe estar siendo trackeada cuando llega aquí
            // Solo guardar cambios
            await _contexto.SaveChangesAsync(cancellationToken);
            return contacto;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al actualizar contacto",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            throw;
        }
    }
}
