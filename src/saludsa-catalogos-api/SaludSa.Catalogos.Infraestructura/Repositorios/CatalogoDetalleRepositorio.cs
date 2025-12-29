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
        return await _context.CatalogosDetalles
            .Include(cd => cd.CatalogoMaestro)
            .FirstOrDefaultAsync(cd => cd.IdCatalogoDetalle == id, cancellationToken);
    }

    public async Task<IEnumerable<CatalogoDetalle>> ObtenerPorMaestroAsync(Guid idCatalogoMaestro, CancellationToken cancellationToken = default)
    {
        return await _context.CatalogosDetalles
            .Where(cd => cd.IdCatalogoMaestro == idCatalogoMaestro)
            .OrderBy(cd => cd.OrdenNivel)
            .ThenBy(cd => cd.OrdenRelacion)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<CatalogoDetalle>> ObtenerPorCodigoMaestroAsync(string codigoMaestro, Guid idEmpresa, CancellationToken cancellationToken = default)
    {
        return await _context.CatalogosDetalles
            .Include(cd => cd.CatalogoMaestro)
            .Where(cd => cd.CatalogoMaestro!.Codigo == codigoMaestro && cd.IdEmpresa == idEmpresa)
            .OrderBy(cd => cd.OrdenNivel)
            .ThenBy(cd => cd.OrdenRelacion)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<CatalogoDetalle>> ObtenerActivosPorMaestroAsync(Guid idCatalogoMaestro, CancellationToken cancellationToken = default)
    {
        return await _context.CatalogosDetalles
            .Where(cd => cd.IdCatalogoMaestro == idCatalogoMaestro && cd.EstaActivo)
            .OrderBy(cd => cd.OrdenNivel)
            .ThenBy(cd => cd.OrdenRelacion)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<CatalogoDetalle>> ObtenerPorNivelAsync(Guid idCatalogoMaestro, int nivel, CancellationToken cancellationToken = default)
    {
        return await _context.CatalogosDetalles
            .Where(cd => cd.IdCatalogoMaestro == idCatalogoMaestro && cd.Nivel == nivel)
            .OrderBy(cd => cd.OrdenRelacion)
            .ToListAsync(cancellationToken);
    }

    public async Task<CatalogoDetalle> CrearAsync(CatalogoDetalle detalle, CancellationToken cancellationToken = default)
    {
        detalle.IdCatalogoDetalle = Guid.NewGuid();
        detalle.FechaCreacion = DateTime.UtcNow;
        detalle.FechaActualizacion = DateTime.UtcNow;
        detalle.FechaEliminacion = DateTime.MinValue;

        _context.CatalogosDetalles.Add(detalle);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Catálogo detalle creado: {Id} - {Codigo}", detalle.IdCatalogoDetalle, detalle.CodigoDetalle);

        return detalle;
    }

    public async Task<CatalogoDetalle> ActualizarAsync(CatalogoDetalle detalle, CancellationToken cancellationToken = default)
    {
        detalle.FechaActualizacion = DateTime.UtcNow;

        _context.CatalogosDetalles.Update(detalle);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Catálogo detalle actualizado: {Id} - {Codigo}", detalle.IdCatalogoDetalle, detalle.CodigoDetalle);

        return detalle;
    }

    public async Task<bool> EliminarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var detalle = await _context.CatalogosDetalles.FindAsync(new object[] { id }, cancellationToken);

        if (detalle == null)
        {
            return false;
        }

        // Eliminación lógica
        detalle.EstaActivo = false;
        detalle.FechaEliminacion = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Catálogo detalle eliminado (lógico): {Id}", id);

        return true;
    }
}







