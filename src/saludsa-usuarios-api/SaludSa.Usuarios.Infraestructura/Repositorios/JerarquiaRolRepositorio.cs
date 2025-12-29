using Microsoft.EntityFrameworkCore;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Infraestructura.Persistencia;

namespace SaludSa.Usuarios.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de JerarquiaRol usando Entity Framework Core
/// </summary>
public class JerarquiaRolRepositorio : IJerarquiaRolRepositorio
{
    private readonly UsuarioContextoDb _contexto;

    public JerarquiaRolRepositorio(UsuarioContextoDb contexto)
    {
        _contexto = contexto;
    }

    public async Task<JerarquiaRol?> ObtenerPorIdAsync(Guid idRol, CancellationToken cancellationToken = default)
    {
        return await _contexto.JerarquiaRoles
            .FirstOrDefaultAsync(r => r.IdRol == idRol, cancellationToken);
    }

    public async Task<JerarquiaRol?> ObtenerPorCodigoAsync(string codigoRol, CancellationToken cancellationToken = default)
    {
        return await _contexto.JerarquiaRoles
            .FirstOrDefaultAsync(r => r.CodigoRol == codigoRol, cancellationToken);
    }

    public async Task<List<JerarquiaRol>> ObtenerPorCompaniaAsync(Guid idCompania, CancellationToken cancellationToken = default)
    {
        return await _contexto.JerarquiaRoles
            .Where(r => r.IdCompania == idCompania && r.Activo)
            .OrderBy(r => r.Nivel)
            .ThenBy(r => r.NombreRol)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<JerarquiaRol>> ObtenerHijosAsync(Guid idRolPadre, CancellationToken cancellationToken = default)
    {
        return await _contexto.JerarquiaRoles
            .Where(r => r.IdRolPadre == idRolPadre && r.Activo)
            .OrderBy(r => r.Nivel)
            .ThenBy(r => r.NombreRol)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<JerarquiaRol>> ObtenerRaicesPorCompaniaAsync(Guid idCompania, CancellationToken cancellationToken = default)
    {
        return await _contexto.JerarquiaRoles
            .Where(r => r.IdCompania == idCompania && r.IdRolPadre == null && r.Activo)
            .OrderBy(r => r.NombreRol)
            .ToListAsync(cancellationToken);
    }

    public async Task AgregarAsync(JerarquiaRol rol, CancellationToken cancellationToken = default)
    {
        await _contexto.JerarquiaRoles.AddAsync(rol, cancellationToken);
    }

    public Task ActualizarAsync(JerarquiaRol rol, CancellationToken cancellationToken = default)
    {
        _contexto.JerarquiaRoles.Update(rol);
        return Task.CompletedTask;
    }

    public Task EliminarAsync(JerarquiaRol rol, CancellationToken cancellationToken = default)
    {
        _contexto.JerarquiaRoles.Remove(rol);
        return Task.CompletedTask;
    }

    public async Task<bool> ExistePorCodigoAsync(string codigoRol, CancellationToken cancellationToken = default)
    {
        return await _contexto.JerarquiaRoles
            .AnyAsync(r => r.CodigoRol == codigoRol, cancellationToken);
    }

    public async Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        return await _contexto.SaveChangesAsync(cancellationToken);
    }
}

