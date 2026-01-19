using Microsoft.EntityFrameworkCore;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Infraestructura.Persistencia;

namespace SaludSa.Usuarios.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de UsuarioZona usando Entity Framework Core
/// </summary>
public class UsuarioZonaRepositorio : IUsuarioZonaRepositorio
{
    private readonly UsuarioContextoDb _contexto;

    public UsuarioZonaRepositorio(UsuarioContextoDb contexto)
    {
        _contexto = contexto;
    }

    public async Task<UsuarioZona?> ObtenerPorUsuarioAsync(Guid idUsuario, CancellationToken cancellationToken = default)
    {
        return await _contexto.UsuarioZonas
            .FirstOrDefaultAsync(uz => uz.IdUsuario == idUsuario && uz.Activo, cancellationToken);
    }

    public async Task<UsuarioZona?> ObtenerPorUsuarioYZonaAsync(Guid idUsuario, Guid idZona, CancellationToken cancellationToken = default)
    {
        return await _contexto.UsuarioZonas
            .FirstOrDefaultAsync(uz => uz.IdUsuario == idUsuario && uz.IdZona == idZona, cancellationToken);
    }

    public async Task AgregarAsync(UsuarioZona usuarioZona, CancellationToken cancellationToken = default)
    {
        await _contexto.UsuarioZonas.AddAsync(usuarioZona, cancellationToken);
    }

    public Task ActualizarAsync(UsuarioZona usuarioZona, CancellationToken cancellationToken = default)
    {
        _contexto.UsuarioZonas.Update(usuarioZona);
        return Task.CompletedTask;
    }

    public async Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        return await _contexto.SaveChangesAsync(cancellationToken);
    }
}

