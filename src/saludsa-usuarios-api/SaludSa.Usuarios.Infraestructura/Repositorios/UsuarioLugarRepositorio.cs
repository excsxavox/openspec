using Microsoft.EntityFrameworkCore;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Infraestructura.Persistencia;

namespace SaludSa.Usuarios.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de UsuarioLugar usando Entity Framework Core
/// </summary>
public class UsuarioLugarRepositorio : IUsuarioLugarRepositorio
{
    private readonly UsuarioContextoDb _contexto;

    public UsuarioLugarRepositorio(UsuarioContextoDb contexto)
    {
        _contexto = contexto;
    }

    public async Task<List<UsuarioLugar>> ObtenerPorUsuarioAsync(Guid idUsuario, CancellationToken cancellationToken = default)
    {
        return await _contexto.UsuarioLugares
            .Where(ul => ul.IdUsuario == idUsuario && ul.Activo)
            .ToListAsync(cancellationToken);
    }

    public async Task<UsuarioLugar?> ObtenerPorUsuarioYLugarAsync(Guid idUsuario, Guid idLugar, CancellationToken cancellationToken = default)
    {
        return await _contexto.UsuarioLugares
            .FirstOrDefaultAsync(ul => ul.IdUsuario == idUsuario && ul.IdLugar == idLugar, cancellationToken);
    }

    public async Task AgregarAsync(UsuarioLugar usuarioLugar, CancellationToken cancellationToken = default)
    {
        await _contexto.UsuarioLugares.AddAsync(usuarioLugar, cancellationToken);
    }

    public async Task AgregarRangoAsync(IEnumerable<UsuarioLugar> usuarioLugares, CancellationToken cancellationToken = default)
    {
        await _contexto.UsuarioLugares.AddRangeAsync(usuarioLugares, cancellationToken);
    }

    public Task ActualizarAsync(UsuarioLugar usuarioLugar, CancellationToken cancellationToken = default)
    {
        _contexto.UsuarioLugares.Update(usuarioLugar);
        return Task.CompletedTask;
    }

    public async Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        return await _contexto.SaveChangesAsync(cancellationToken);
    }
}

