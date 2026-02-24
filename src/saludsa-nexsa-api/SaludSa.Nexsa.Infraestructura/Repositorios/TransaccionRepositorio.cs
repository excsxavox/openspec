using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Nexsa.Core.Aplicacion.Contratos;
using SaludSa.Nexsa.Core.Dominio.Entidades;
using SaludSa.Nexsa.Core.Puertos;
using SaludSa.Nexsa.Infraestructura.Persistencia;

namespace SaludSa.Nexsa.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de transacciones.
/// </summary>
public class TransaccionRepositorio : ITransaccionRepositorio
{
    private const string ClaveIdTransaccion = "IdTransaccion";
    private readonly NexsaContextoDb _contexto;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el repositorio.
    /// </summary>
    public TransaccionRepositorio(NexsaContextoDb contexto, ILoggerPort loggerEventGrid)
    {
        _contexto = contexto ?? throw new ArgumentNullException(nameof(contexto));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<(List<Transaccion> Datos, int TotalRegistros)> ConsultarAsync(
        ConsultarTransaccionesRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        var query = ConstruirQuery(request);
        var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);
        var datos = await query
            .OrderByDescending(t => t.FechaTransaccion)
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .ToListAsync(cancellationToken);
        return (datos, totalRegistros);
    }

    /// <inheritdoc />
    public async Task<List<Transaccion>> ConsultarSinPaginacionAsync(
        ConsultarTransaccionesRequest request,
        CancellationToken cancellationToken = default)
    {
        var query = ConstruirQuery(request);
        return await query.OrderByDescending(t => t.FechaTransaccion).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Transaccion?> ObtenerPorIdAsync(Guid idTransaccion, CancellationToken cancellationToken = default)
    {
        return await _contexto.Transacciones
            .Include(t => t.Producto)
            .FirstOrDefaultAsync(t => t.IdTransaccion == idTransaccion, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Transaccion> CrearAsync(Transaccion transaccion, CancellationToken cancellationToken = default)
    {
        await _contexto.Transacciones.AddAsync(transaccion, cancellationToken);
        await _contexto.SaveChangesAsync(cancellationToken);
        return transaccion;
    }

    /// <inheritdoc />
    public async Task<Transaccion> ActualizarAsync(Transaccion transaccion, CancellationToken cancellationToken = default)
    {
        _contexto.Transacciones.Update(transaccion);
        await _contexto.SaveChangesAsync(cancellationToken);
        return transaccion;
    }

    /// <inheritdoc />
    public async Task EliminarAsync(Transaccion transaccion, CancellationToken cancellationToken = default)
    {
        _contexto.Transacciones.Update(transaccion);
        await _contexto.SaveChangesAsync(cancellationToken);
    }

    private IQueryable<Transaccion> ConstruirQuery(ConsultarTransaccionesRequest request)
    {
        var query = _contexto.Transacciones.AsNoTracking().Include(t => t.Producto);

        if (request.IdTransaccion.HasValue)
        {
            query = query.Where(t => t.IdTransaccion == request.IdTransaccion.Value);
        }

        if (request.IdProducto.HasValue)
        {
            query = query.Where(t => t.IdProducto == request.IdProducto.Value);
        }

        if (request.MontoMinimo.HasValue)
        {
            query = query.Where(t => t.Monto >= request.MontoMinimo.Value);
        }

        if (request.MontoMaximo.HasValue)
        {
            query = query.Where(t => t.Monto <= request.MontoMaximo.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Estado))
        {
            var estado = request.Estado.Trim();
            query = query.Where(t => t.Estado == estado);
        }

        if (request.FechaDesde.HasValue)
        {
            query = query.Where(t => t.FechaTransaccion >= request.FechaDesde.Value);
        }

        if (request.FechaHasta.HasValue)
        {
            var hasta = request.FechaHasta.Value.Date.AddDays(1);
            query = query.Where(t => t.FechaTransaccion < hasta);
        }

        if (request.SoloActivos == true)
        {
            query = query.Where(t => t.Activo);
        }

        return query;
    }
}
