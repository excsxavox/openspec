using Microsoft.EntityFrameworkCore;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Infraestructura.Persistencia;

namespace SaludSa.Usuarios.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Lugar usando Entity Framework Core
/// </summary>
public class LugarRepositorio : ILugarRepositorio
{
    private readonly UsuarioContextoDb _contexto;

    public LugarRepositorio(UsuarioContextoDb contexto)
    {
        _contexto = contexto;
    }

    public async Task<Lugar?> ObtenerPorIdAsync(Guid idLugar, CancellationToken cancellationToken = default)
    {
        return await _contexto.Lugares
            .FirstOrDefaultAsync(l => l.IdLugar == idLugar, cancellationToken);
    }

    public async Task<bool> ExisteYEstaActivoAsync(Guid idLugar, CancellationToken cancellationToken = default)
    {
        return await _contexto.Lugares
            .AnyAsync(l => l.IdLugar == idLugar && l.Activo, cancellationToken);
    }

    public async Task<bool> ExistenYEstanActivosAsync(List<Guid> idLugares, CancellationToken cancellationToken = default)
    {
        if (idLugares == null || idLugares.Count == 0)
            return true;

        var lugaresActivos = await _contexto.Lugares
            .Where(l => idLugares.Contains(l.IdLugar) && l.Activo)
            .Select(l => l.IdLugar)
            .ToListAsync(cancellationToken);

        return lugaresActivos.Count == idLugares.Count;
    }

    public async Task<List<Lugar>> ObtenerPorCompaniaAsync(Guid idCompania, CancellationToken cancellationToken = default)
    {
        return await _contexto.Lugares
            .Where(l => l.IdCompania == idCompania && l.Activo)
            .OrderBy(l => l.NombreLugar)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Lugar>> ObtenerHijosAsync(Guid idLugarPadre, CancellationToken cancellationToken = default)
    {
        return await _contexto.Lugares
            .Where(l => l.IdLugarPadre == idLugarPadre && l.Activo)
            .OrderBy(l => l.NombreLugar)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Lugar>> ObtenerRaicesPorCompaniaAsync(Guid idCompania, CancellationToken cancellationToken = default)
    {
        return await _contexto.Lugares
            .Where(l => l.IdCompania == idCompania && l.IdLugarPadre == null && l.Activo)
            .OrderBy(l => l.NombreLugar)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Lugar>> ObtenerPorZonaAsync(Guid idZona, CancellationToken cancellationToken = default)
    {
        return await _contexto.Lugares
            .Where(l => l.IdZona == idZona && l.Activo)
            .OrderBy(l => l.NombreLugar)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<List<Guid>> ObtenerIdsPorZonasAsync(IReadOnlyList<Guid> idsZonas, Guid? idCompania = null, CancellationToken cancellationToken = default)
    {
        if (idsZonas == null || idsZonas.Count == 0)
        {
            return new List<Guid>();
        }

        var idsZonasList = idsZonas.Where(id => id != Guid.Empty).Distinct().ToList();
        if (idsZonasList.Count == 0)
        {
            return new List<Guid>();
        }

        var query = _contexto.Lugares
            .Where(l => idsZonasList.Contains(l.IdZona) && l.Activo);

        if (idCompania.HasValue && idCompania.Value != Guid.Empty)
        {
            query = query.Where(l => l.IdCompania == idCompania.Value);
        }

        return await query.Select(l => l.IdLugar).ToListAsync(cancellationToken);
    }

    public async Task<Lugar?> ObtenerPorIdAffinityAsync(int idAffinity, CancellationToken cancellationToken = default)
    {
        return await _contexto.Lugares
            .FirstOrDefaultAsync(l => l.IdAffinity == idAffinity && l.Activo, cancellationToken);
    }
}

