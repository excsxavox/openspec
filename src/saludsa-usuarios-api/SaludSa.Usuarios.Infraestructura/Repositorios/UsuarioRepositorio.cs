using Microsoft.EntityFrameworkCore;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Infraestructura.Persistencia;
using UsuarioEntidad = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Usuario;
using TipoUsuario = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.TipoUsuario;

namespace SaludSa.Usuarios.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Usuario usando Entity Framework Core
/// </summary>
public class UsuarioRepositorio : IUsuarioRepositorio
{
    private readonly UsuarioContextoDb _contexto;

    public UsuarioRepositorio(UsuarioContextoDb contexto)
    {
        _contexto = contexto;
    }

    public async Task<UsuarioEntidad?> ObtenerPorIdAsync(Guid idUsuario, CancellationToken cancellationToken = default)
    {
        return await _contexto.Usuarios
            .FirstOrDefaultAsync(u => u.IdUsuario == idUsuario, cancellationToken);
    }

    public async Task<UsuarioEntidad?> ObtenerPorHashCorreoAsync(string hashCorreo, CancellationToken cancellationToken = default)
    {
        return await _contexto.Usuarios
            .FirstOrDefaultAsync(u => u.HashCorreo == hashCorreo, cancellationToken);
    }

    public async Task<UsuarioEntidad?> ObtenerPorCorreoAsync(string correo, CancellationToken cancellationToken = default)
    {
        return await _contexto.Usuarios
            .FirstOrDefaultAsync(u => u.Correo == correo, cancellationToken);
    }

    public async Task<List<UsuarioEntidad>> ObtenerPorCompaniaAsync(Guid idCompania, CancellationToken cancellationToken = default)
    {
        return await _contexto.Usuarios
            .Where(u => u.IdCompania == idCompania && u.Activo)
            .ToListAsync(cancellationToken);
    }

    public async Task<(List<UsuarioEntidad> Usuarios, int Total)> ObtenerConPaginacionAsync(
        int numeroPagina,
        int tamanoPagina,
        string? terminoBusqueda = null,
        TipoUsuario? tipo = null,
        bool? soloActivos = null,
        CancellationToken cancellationToken = default)
    {
        var consulta = _contexto.Usuarios.AsQueryable();

        // Filtrar por término de búsqueda
        if (!string.IsNullOrWhiteSpace(terminoBusqueda))
        {
            consulta = consulta.Where(u =>
                u.Nombre.Contains(terminoBusqueda) ||
                u.Apellido.Contains(terminoBusqueda) ||
                u.HashCorreo.Contains(terminoBusqueda));
        }

        // Filtrar por tipo
        if (tipo.HasValue)
        {
            consulta = consulta.Where(u => u.Tipo == tipo.Value);
        }

        // Filtrar por activos
        if (soloActivos.HasValue)
        {
            consulta = consulta.Where(u => u.Activo == soloActivos.Value);
        }

        // Obtener total
        var total = await consulta.CountAsync(cancellationToken);

        // Aplicar paginación
        var usuarios = await consulta
            .OrderBy(u => u.Apellido)
            .ThenBy(u => u.Nombre)
            .Skip((numeroPagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .ToListAsync(cancellationToken);

        return (usuarios, total);
    }

    public async Task AgregarAsync(UsuarioEntidad usuario, CancellationToken cancellationToken = default)
    {
        await _contexto.Usuarios.AddAsync(usuario, cancellationToken);
    }

    public Task ActualizarAsync(UsuarioEntidad usuario, CancellationToken cancellationToken = default)
    {
        _contexto.Usuarios.Update(usuario);
        return Task.CompletedTask;
    }

    public Task EliminarAsync(UsuarioEntidad usuario, CancellationToken cancellationToken = default)
    {
        _contexto.Usuarios.Remove(usuario);
        return Task.CompletedTask;
    }

    public async Task<bool> ExistePorCorreoAsync(string correo, CancellationToken cancellationToken = default)
    {
        return await _contexto.Usuarios
            .AnyAsync(u => u.Correo == correo, cancellationToken);
    }

    public async Task<bool> ExistePorHashCorreoAsync(string hashCorreo, CancellationToken cancellationToken = default)
    {
        return await _contexto.Usuarios
            .AnyAsync(u => u.HashCorreo == hashCorreo, cancellationToken);
    }

    public async Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        return await _contexto.SaveChangesAsync(cancellationToken);
    }
}
