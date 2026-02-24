using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Nexsa.Core.Aplicacion.Contratos;
using SaludSa.Nexsa.Core.Dominio.Entidades;
using SaludSa.Nexsa.Core.Puertos;
using SaludSa.Nexsa.Infraestructura.Persistencia;

namespace SaludSa.Nexsa.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de productos.
/// </summary>
public class ProductoRepositorio : IProductoRepositorio
{
    private const string ClaveIdProducto = "IdProducto";
    private readonly NexsaContextoDb _contexto;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el repositorio.
    /// </summary>
    public ProductoRepositorio(NexsaContextoDb contexto, ILoggerPort loggerEventGrid)
    {
        _contexto = contexto ?? throw new ArgumentNullException(nameof(contexto));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<(List<Producto> Datos, int TotalRegistros)> ConsultarAsync(
        ConsultarProductosRequest request,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        var query = ConstruirQuery(request);
        var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);
        var datos = await query
            .OrderBy(p => p.Nombre)
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .ToListAsync(cancellationToken);
        return (datos, totalRegistros);
    }

    /// <inheritdoc />
    public async Task<List<Producto>> ConsultarSinPaginacionAsync(
        ConsultarProductosRequest request,
        CancellationToken cancellationToken = default)
    {
        var query = ConstruirQuery(request);
        return await query.OrderBy(p => p.Nombre).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Producto?> ObtenerPorIdAsync(Guid idProducto, CancellationToken cancellationToken = default)
    {
        return await _contexto.Productos
            .FirstOrDefaultAsync(p => p.IdProducto == idProducto, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Producto> CrearAsync(Producto producto, CancellationToken cancellationToken = default)
    {
        await _contexto.Productos.AddAsync(producto, cancellationToken);
        await _contexto.SaveChangesAsync(cancellationToken);
        return producto;
    }

    /// <inheritdoc />
    public async Task<Producto> ActualizarAsync(Producto producto, CancellationToken cancellationToken = default)
    {
        _contexto.Productos.Update(producto);
        await _contexto.SaveChangesAsync(cancellationToken);
        return producto;
    }

    /// <inheritdoc />
    public async Task EliminarAsync(Producto producto, CancellationToken cancellationToken = default)
    {
        _contexto.Productos.Update(producto);
        await _contexto.SaveChangesAsync(cancellationToken);
    }

    private IQueryable<Producto> ConstruirQuery(ConsultarProductosRequest request)
    {
        var query = _contexto.Productos.AsNoTracking();

        if (request.IdProducto.HasValue)
        {
            query = query.Where(p => p.IdProducto == request.IdProducto.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Nombre))
        {
            var nombre = request.Nombre.Trim();
            query = query.Where(p => p.Nombre.Contains(nombre));
        }

        if (!string.IsNullOrWhiteSpace(request.Codigo))
        {
            var codigo = request.Codigo.Trim();
            query = query.Where(p => p.Codigo.Contains(codigo));
        }

        if (request.PrecioMinimo.HasValue)
        {
            query = query.Where(p => p.Precio >= request.PrecioMinimo.Value);
        }

        if (request.PrecioMaximo.HasValue)
        {
            query = query.Where(p => p.Precio <= request.PrecioMaximo.Value);
        }

        if (request.SoloActivos == true)
        {
            query = query.Where(p => p.Activo);
        }

        return query;
    }
}
