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
        string? perfil = null,
        string? estado = null,
        string? identificacion = null,
        string? correo = null,
        CancellationToken cancellationToken = default)
    {
        var consulta = _contexto.Usuarios.AsQueryable();

        // Filtrar por estado (ACTIVO/INACTIVO)
        if (!string.IsNullOrWhiteSpace(estado))
        {
            var esActivo = estado.ToUpperInvariant() == "ACTIVO";
            consulta = consulta.Where(u => u.Activo == esActivo);
        }

        // Filtrar por identificación
        if (!string.IsNullOrWhiteSpace(identificacion))
        {
            consulta = consulta.Where(u => u.Documento.Contains(identificacion));
        }

        // Filtrar por correo
        if (!string.IsNullOrWhiteSpace(correo))
        {
            consulta = consulta.Where(u => u.Correo.Contains(correo));
        }

        // Nota: El filtro por perfil se manejará en el caso de uso ya que requiere consultar el servicio de perfiles vía gRPC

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

    public async Task<List<UsuarioEntidad>> ObtenerTodosConFiltrosAsync(
        string? estado = null,
        string? identificacion = null,
        string? correo = null,
        CancellationToken cancellationToken = default)
    {
        var consulta = _contexto.Usuarios.AsQueryable();

        // Filtrar por estado (ACTIVO/INACTIVO)
        if (!string.IsNullOrWhiteSpace(estado))
        {
            var esActivo = estado.ToUpperInvariant() == "ACTIVO";
            consulta = consulta.Where(u => u.Activo == esActivo);
        }

        // Filtrar por identificación
        if (!string.IsNullOrWhiteSpace(identificacion))
        {
            consulta = consulta.Where(u => u.Documento.Contains(identificacion));
        }

        // Filtrar por correo
        if (!string.IsNullOrWhiteSpace(correo))
        {
            consulta = consulta.Where(u => u.Correo.Contains(correo));
        }

        // Obtener todos los usuarios ordenados
        var usuarios = await consulta
            .OrderBy(u => u.Apellido)
            .ThenBy(u => u.Nombre)
            .ToListAsync(cancellationToken);

        return usuarios;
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
        // Comparación case-insensitive usando EF.Functions para evitar duplicados con diferentes mayúsculas/minúsculas
        // El correo ya viene normalizado desde el caso de uso, pero esta comparación asegura que funcione con datos existentes
        var correoNormalizado = correo.ToLowerInvariant();
        return await _contexto.Usuarios
            .AnyAsync(u => u.Correo.ToLower() == correoNormalizado, cancellationToken);
    }

    public async Task<bool> ExistePorIdentificacionAsync(string identificacion, CancellationToken cancellationToken = default)
    {
        return await _contexto.Usuarios
            .AnyAsync(u => u.Documento == identificacion, cancellationToken);
    }

    public async Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        return await _contexto.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<UsuarioEntidad>> ObtenerPorCompaniaYNivelJerarquiaAsync(
        Guid idCompania,
        int nivelJerarquia,
        CancellationToken cancellationToken = default)
    {
        return await _contexto.Usuarios
            .Where(u => u.IdCompania == idCompania && u.Activo)
            .Join(
                _contexto.UsuarioZonas.Where(uz => uz.Activo),
                usuario => usuario.IdUsuario,
                usuarioZona => usuarioZona.IdUsuario,
                (usuario, usuarioZona) => new { Usuario = usuario, UsuarioZona = usuarioZona })
            .Join(
                _contexto.JerarquiaZonas.Where(jz => jz.Nivel == nivelJerarquia && jz.Activo),
                x => x.UsuarioZona.IdZona,
                jerarquiaZona => jerarquiaZona.IdZona,
                (x, jerarquiaZona) => x.Usuario)
            .Distinct()
            .ToListAsync(cancellationToken);
    }
}
