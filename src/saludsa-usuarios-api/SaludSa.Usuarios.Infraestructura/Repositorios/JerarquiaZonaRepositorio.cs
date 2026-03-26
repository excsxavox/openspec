using Microsoft.EntityFrameworkCore;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Infraestructura.Persistencia;

namespace SaludSa.Usuarios.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de JerarquiaZona usando Entity Framework Core
/// </summary>
public class JerarquiaZonaRepositorio : IJerarquiaZonaRepositorio
{
    private readonly UsuarioContextoDb _contexto;

    public JerarquiaZonaRepositorio(UsuarioContextoDb contexto)
    {
        _contexto = contexto;
    }

    public async Task<JerarquiaZona?> ObtenerPorIdAsync(Guid idZona, CancellationToken cancellationToken = default)
    {
        return await _contexto.JerarquiaZonas
            .FirstOrDefaultAsync(z => z.IdZona == idZona, cancellationToken);
    }

    public async Task<bool> ExisteYEstaActivaAsync(Guid idZona, CancellationToken cancellationToken = default)
    {
        return await _contexto.JerarquiaZonas
            .AnyAsync(z => z.IdZona == idZona && z.Activo, cancellationToken);
    }

    public async Task<List<JerarquiaZona>> ObtenerPorCompaniaAsync(Guid idCompania, CancellationToken cancellationToken = default)
    {
        return await _contexto.JerarquiaZonas
            .Where(z => z.IdCompania == idCompania && z.Activo)
            .OrderBy(z => z.Nivel)
            .ThenBy(z => z.NombreZona)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<JerarquiaZona>> ObtenerHijosAsync(Guid idZonaPadre, CancellationToken cancellationToken = default)
    {
        return await _contexto.JerarquiaZonas
            .Where(z => z.IdZonaPadre == idZonaPadre && z.Activo)
            .OrderBy(z => z.Nivel)
            .ThenBy(z => z.NombreZona)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<JerarquiaZona>> ObtenerRaicesPorCompaniaAsync(Guid idCompania, CancellationToken cancellationToken = default)
    {
        return await _contexto.JerarquiaZonas
            .Where(z => z.IdCompania == idCompania && z.IdZonaPadre == null && z.Activo)
            .OrderBy(z => z.Nivel)
            .ThenBy(z => z.NombreZona)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<JerarquiaZona?> ObtenerPorIdAffinityAsync(int idAffinity, CancellationToken cancellationToken = default)
    {
        return await _contexto.JerarquiaZonas
            .FirstOrDefaultAsync(z => z.IdAffinity == idAffinity && z.Activo, cancellationToken);
    }
}

