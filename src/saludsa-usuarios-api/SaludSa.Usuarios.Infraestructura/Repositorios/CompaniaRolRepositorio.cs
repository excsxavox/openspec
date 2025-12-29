using Microsoft.EntityFrameworkCore;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Infraestructura.Persistencia;

namespace SaludSa.Usuarios.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de CompaniaRol usando Entity Framework Core
/// </summary>
public class CompaniaRolRepositorio : ICompaniaRolRepositorio
{
    private readonly UsuarioContextoDb _contexto;

    public CompaniaRolRepositorio(UsuarioContextoDb contexto)
    {
        _contexto = contexto;
    }

    public async Task<CompaniaRol?> ObtenerPorIdAsync(int idCompaniaRol, CancellationToken cancellationToken = default)
    {
        return await _contexto.CompaniaRoles
            .FirstOrDefaultAsync(cr => cr.IdCompaniaRol == idCompaniaRol, cancellationToken);
    }

    public async Task<List<CompaniaRol>> ObtenerPorCompaniaAsync(Guid idCompania, CancellationToken cancellationToken = default)
    {
        return await _contexto.CompaniaRoles
            .Where(cr => cr.IdCompania == idCompania && cr.Activo)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<CompaniaRol>> ObtenerPorRolAsync(Guid idRol, CancellationToken cancellationToken = default)
    {
        return await _contexto.CompaniaRoles
            .Where(cr => cr.IdRol == idRol && cr.Activo)
            .ToListAsync(cancellationToken);
    }

    public async Task<CompaniaRol?> ObtenerPorCompaniaYRolAsync(Guid idCompania, Guid idRol, CancellationToken cancellationToken = default)
    {
        return await _contexto.CompaniaRoles
            .FirstOrDefaultAsync(cr => cr.IdCompania == idCompania && cr.IdRol == idRol, cancellationToken);
    }

    public async Task AgregarAsync(CompaniaRol companiaRol, CancellationToken cancellationToken = default)
    {
        await _contexto.CompaniaRoles.AddAsync(companiaRol, cancellationToken);
    }

    public Task ActualizarAsync(CompaniaRol companiaRol, CancellationToken cancellationToken = default)
    {
        _contexto.CompaniaRoles.Update(companiaRol);
        return Task.CompletedTask;
    }

    public Task EliminarAsync(CompaniaRol companiaRol, CancellationToken cancellationToken = default)
    {
        _contexto.CompaniaRoles.Remove(companiaRol);
        return Task.CompletedTask;
    }

    public async Task<bool> ExisteAsync(Guid idCompania, Guid idRol, CancellationToken cancellationToken = default)
    {
        return await _contexto.CompaniaRoles
            .AnyAsync(cr => cr.IdCompania == idCompania && cr.IdRol == idRol, cancellationToken);
    }

    public async Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        return await _contexto.SaveChangesAsync(cancellationToken);
    }
}

