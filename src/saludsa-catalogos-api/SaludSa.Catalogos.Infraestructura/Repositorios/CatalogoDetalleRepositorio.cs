using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Catalogos.Infraestructura.Persistencia;

namespace SaludSa.Catalogos.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de catálogos detalles usando Entity Framework
/// </summary>
public class CatalogoDetalleRepositorio : ICatalogoDetalleRepositorio
{
    private readonly CatalogosDbContext _context;
    private readonly ILogger<CatalogoDetalleRepositorio> _logger;

    public CatalogoDetalleRepositorio(
        CatalogosDbContext context,
        ILogger<CatalogoDetalleRepositorio> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<CatalogoDetalle?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.CatalogoDetalles
            .Include(cd => cd.Catalogo)
            .Include(cd => cd.CatalogoDetallePadre)
            .FirstOrDefaultAsync(cd => cd.IdCatalogoDetalles == id, cancellationToken);
    }

    public async Task<IEnumerable<CatalogoDetalle>> ObtenerPorCatalogoAsync(Guid idCatalogos, CancellationToken cancellationToken = default)
    {
        return await _context.CatalogoDetalles
            .Where(cd => cd.IdCatalogos == idCatalogos)
            .OrderBy(cd => cd.Orden)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<CatalogoDetalle>> ObtenerPorCodigoCatalogoAsync(string codigoCatalogo, Guid idCompania, CancellationToken cancellationToken = default)
    {
        return await _context.CatalogoDetalles
            .Include(cd => cd.Catalogo)
            .Where(cd => cd.Catalogo!.Codigo == codigoCatalogo && cd.Catalogo.IdCompania == idCompania)
            .OrderBy(cd => cd.Orden)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<CatalogoDetalle>> ObtenerActivosPorCatalogoAsync(Guid idCatalogos, CancellationToken cancellationToken = default)
    {
        // Usar timeout interno de 2 minutos para Azure SQL Serverless
        using var internalCts = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        
        return await _context.CatalogoDetalles
            .Where(cd => cd.IdCatalogos == idCatalogos && cd.Activo)
            .OrderBy(cd => cd.Orden)
            .ToListAsync(internalCts.Token);
    }

    public async Task<IEnumerable<CatalogoDetalle>> ObtenerPorPadreAsync(Guid? idCatalogoDetallePadre, CancellationToken cancellationToken = default)
    {
        return await _context.CatalogoDetalles
            .Where(cd => cd.IdCatalogoDetallePadre == idCatalogoDetallePadre)
            .OrderBy(cd => cd.Orden)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<CatalogoDetalle>> ObtenerRaicesPorCatalogoAsync(Guid idCatalogos, CancellationToken cancellationToken = default)
    {
        return await _context.CatalogoDetalles
            .Where(cd => cd.IdCatalogos == idCatalogos && cd.IdCatalogoDetallePadre == null)
            .OrderBy(cd => cd.Orden)
            .ToListAsync(cancellationToken);
    }

    public async Task<CatalogoDetalle> CrearAsync(CatalogoDetalle detalle, CancellationToken cancellationToken = default)
    {
        _context.CatalogoDetalles.Add(detalle);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Catálogo detalle creado: {Id} - {Codigo}", detalle.IdCatalogoDetalles, detalle.Codigo);

        return detalle;
    }

    public async Task<CatalogoDetalle> ActualizarAsync(CatalogoDetalle detalle, CancellationToken cancellationToken = default)
    {
        _context.CatalogoDetalles.Update(detalle);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Catálogo detalle actualizado: {Id} - {Codigo}", detalle.IdCatalogoDetalles, detalle.Codigo);

        return detalle;
    }

    public async Task<bool> EliminarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var detalle = await _context.CatalogoDetalles.FindAsync(new object[] { id }, cancellationToken);

        if (detalle == null)
        {
            return false;
        }

        // Eliminación lógica usando método de la clase base
        detalle.Desactivar("Sistema");

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Catálogo detalle eliminado (lógico): {Id}", id);

        return true;
    }
}







