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
        if (idLugares == null || !idLugares.Any())
            return true;

        var lugaresActivos = await _contexto.Lugares
            .Where(l => idLugares.Contains(l.IdLugar) && l.Activo)
            .Select(l => l.IdLugar)
            .ToListAsync(cancellationToken);

        return lugaresActivos.Count == idLugares.Count;
    }
}

