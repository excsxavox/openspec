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
    private const string ClaveLogIdCliente = "IdCliente";
    private const string ClaveLogIdContacto = "IdContacto";
    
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
                    { ClaveLogIdCliente, idCliente.ToString() },
                    { "Pagina", pagina.ToString() },
                    { "TamanoPagina", tamanoPagina.ToString() }
                });
            throw new InvalidOperationException($"Error al consultar contactos. IdCliente: {idCliente}, Página: {pagina}", ex);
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
                    { ClaveLogIdCliente, idCliente.ToString() },
                    { "Identificacion", filtros.Identificacion ?? "N/A" }
                });
            throw new InvalidOperationException($"Error al consultar todos los contactos. IdCliente: {idCliente}", ex);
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
                    { ClaveLogIdContacto, idContacto.ToString() }
                });
            throw new InvalidOperationException($"Error al obtener contacto por ID: {idContacto}", ex);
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
                    { ClaveLogIdContacto, idContacto.ToString() }
                });
            throw new InvalidOperationException($"Error al obtener contacto por ID con tracking: {idContacto}", ex);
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
                    { ClaveLogIdContacto, contacto.IdContactos.ToString() },
                    { ClaveLogIdCliente, contacto.IdClientes.ToString() }
                });
            throw new InvalidOperationException($"Error al crear contacto. ID Cliente: {contacto.IdClientes}", ex);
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
                    { ClaveLogIdContacto, contacto.IdContactos.ToString() },
                    { ClaveLogIdCliente, contacto.IdClientes.ToString() }
                });
            throw new InvalidOperationException($"Error al actualizar contacto. ID: {contacto.IdContactos}", ex);
        }
    }
}
