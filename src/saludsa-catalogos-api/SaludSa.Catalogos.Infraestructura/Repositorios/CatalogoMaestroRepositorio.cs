using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Catalogos.Infraestructura.Persistencia;

namespace SaludSa.Catalogos.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de catálogos maestros usando Entity Framework
/// </summary>
public class CatalogoMaestroRepositorio : ICatalogoMaestroRepositorio
{
    private readonly CatalogosDbContext _context;
    private readonly ILogger<CatalogoMaestroRepositorio> _logger;

    public CatalogoMaestroRepositorio(
        CatalogosDbContext context,
        ILogger<CatalogoMaestroRepositorio> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<CatalogoMaestro?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.CatalogosMaestros
            .Include(cm => cm.Detalles)
            .FirstOrDefaultAsync(cm => cm.IdCatalogoMaestro == id, cancellationToken);
    }

    public async Task<CatalogoMaestro?> ObtenerPorCodigoAsync(string codigo, Guid? idEmpresa, CancellationToken cancellationToken = default)
    {
        return await _context.CatalogosMaestros
            .Include(cm => cm.Detalles)
            .FirstOrDefaultAsync(cm => cm.Codigo == codigo && 
                (idEmpresa.HasValue ? cm.IdEmpresa == idEmpresa.Value : cm.IdEmpresa == null), 
                cancellationToken);
    }

    public async Task<IEnumerable<CatalogoMaestro>> ObtenerTodosAsync(Guid idEmpresa, CancellationToken cancellationToken = default)
    {
        return await _context.CatalogosMaestros
            .Where(cm => cm.IdEmpresa == idEmpresa)
            .OrderBy(cm => cm.OrdenNivel)
            .ThenBy(cm => cm.Codigo)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<CatalogoMaestro>> ObtenerActivosAsync(Guid idEmpresa, CancellationToken cancellationToken = default)
    {
        return await _context.CatalogosMaestros
            .Where(cm => cm.IdEmpresa == idEmpresa && cm.EstaActivo)
            .OrderBy(cm => cm.OrdenNivel)
            .ThenBy(cm => cm.Codigo)
            .ToListAsync(cancellationToken);
    }

    public async Task<CatalogoMaestro> CrearAsync(CatalogoMaestro catalogo, CancellationToken cancellationToken = default)
    {
        catalogo.IdCatalogoMaestro = Guid.NewGuid();
        catalogo.FechaCreacion = DateTime.UtcNow;
        catalogo.FechaActualizacion = DateTime.UtcNow;
        catalogo.FechaEliminacion = DateTime.MinValue;

        _context.CatalogosMaestros.Add(catalogo);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Catálogo maestro creado: {Id} - {Codigo}", catalogo.IdCatalogoMaestro, catalogo.Codigo);

        return catalogo;
    }

    public async Task<CatalogoMaestro> ActualizarAsync(CatalogoMaestro catalogo, CancellationToken cancellationToken = default)
    {
        catalogo.FechaActualizacion = DateTime.UtcNow;

        _context.CatalogosMaestros.Update(catalogo);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Catálogo maestro actualizado: {Id} - {Codigo}", catalogo.IdCatalogoMaestro, catalogo.Codigo);

        return catalogo;
    }

    public async Task<bool> EliminarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var catalogo = await _context.CatalogosMaestros.FindAsync(new object[] { id }, cancellationToken);

        if (catalogo == null)
        {
            return false;
        }

        // Eliminación lógica
        catalogo.EstaActivo = false;
        catalogo.FechaEliminacion = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Catálogo maestro eliminado (lógico): {Id}", id);

        return true;
    }
}







