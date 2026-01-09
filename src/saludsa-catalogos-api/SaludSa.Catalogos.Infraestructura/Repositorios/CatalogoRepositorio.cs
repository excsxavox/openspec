using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Entidades = SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Repositorios;
using SaludSa.Catalogos.Infraestructura.Persistencia;

namespace SaludSa.Catalogos.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de catálogos usando Entity Framework
/// </summary>
public class CatalogoRepositorio : ICatalogoRepositorio
{
    private readonly CatalogosDbContext _context;
    private readonly ILogger<CatalogoRepositorio> _logger;

    public CatalogoRepositorio(
        CatalogosDbContext context,
        ILogger<CatalogoRepositorio> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<Entidades.Catalogo?> ObtenerPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Catalogos
            .Include(c => c.CatalogoDetalles)
            .FirstOrDefaultAsync(c => c.IdCatalogos == id, cancellationToken);
    }

    public async Task<Entidades.Catalogo?> ObtenerPorCodigoAsync(string codigo, Guid? idCompania, CancellationToken cancellationToken = default)
    {
        // Usar timeout interno de 2 minutos para permitir que Azure SQL Serverless despierte
        using var internalCts = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        
        return await _context.Catalogos
            .Include(c => c.CatalogoDetalles)
            .FirstOrDefaultAsync(c => c.Codigo == codigo && c.IdCompania == idCompania, internalCts.Token);
    }

    public async Task<IEnumerable<Entidades.Catalogo>> ObtenerTodosAsync(Guid? idCompania, CancellationToken cancellationToken = default)
    {
        var query = _context.Catalogos.AsQueryable();
        
        if (idCompania.HasValue)
        {
            query = query.Where(c => c.IdCompania == idCompania);
        }
        else
        {
            query = query.Where(c => c.IdCompania == null);
        }
        
        return await query
            .OrderBy(c => c.Codigo)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Entidades.Catalogo>> ObtenerActivosAsync(Guid? idCompania, CancellationToken cancellationToken = default)
    {
        var query = _context.Catalogos.Where(c => c.Activo);
        
        if (idCompania.HasValue)
        {
            query = query.Where(c => c.IdCompania == idCompania);
        }
        else
        {
            query = query.Where(c => c.IdCompania == null);
        }
        
        return await query
            .OrderBy(c => c.Codigo)
            .ToListAsync(cancellationToken);
    }

    public async Task<Entidades.Catalogo> CrearAsync(Entidades.Catalogo catalogo, CancellationToken cancellationToken = default)
    {
        _context.Catalogos.Add(catalogo);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Catálogo creado: {Id} - {Codigo}", catalogo.IdCatalogos, catalogo.Codigo);

        return catalogo;
    }

    public async Task<Entidades.Catalogo> ActualizarAsync(Entidades.Catalogo catalogo, CancellationToken cancellationToken = default)
    {
        _context.Catalogos.Update(catalogo);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Catálogo actualizado: {Id} - {Codigo}", catalogo.IdCatalogos, catalogo.Codigo);

        return catalogo;
    }

    public async Task<bool> EliminarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var catalogo = await _context.Catalogos.FindAsync(new object[] { id }, cancellationToken);

        if (catalogo == null)
        {
            return false;
        }

        // Eliminación lógica usando método de la clase base
        catalogo.Desactivar("Sistema");

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Catálogo eliminado (lógico): {Id}", id);

        return true;
    }
}







