using System;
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
        Guid idCompania,  // MANDATORY parameter
        List<Guid>? idsUsuariosFiltrados = null,
        string? estado = null,
        string? identificacion = null,
        string? correo = null,
        CancellationToken cancellationToken = default)
    {
        // Construir consulta base con todos los filtros
        IQueryable<UsuarioEntidad> consultaBase = _contexto.Usuarios;

        // ✅ FILTRO OBLIGATORIO: Filtrar por compañía PRIMERO
        // Filtra tabla Usuarios por IdCompania para asegurar aislamiento de datos
        consultaBase = consultaBase.Where(u => u.IdCompania == idCompania);

        // Filtrar por IDs de usuarios pre-filtrados desde Perfil API
        // Estos IDs ya están filtrados por idCompania en las tablas Perfil y PerfilUsuario
        if (idsUsuariosFiltrados != null && idsUsuariosFiltrados.Count > 0)
        {
            consultaBase = consultaBase.Where(u => idsUsuariosFiltrados.Contains(u.IdUsuario));
        }

        // Filtrar por estado (ACTIVO/INACTIVO)
        if (!string.IsNullOrWhiteSpace(estado))
        {
            var esActivo = string.Equals(estado, "ACTIVO", StringComparison.OrdinalIgnoreCase);
            consultaBase = consultaBase.Where(u => u.Activo == esActivo);
        }

        // Filtrar por identificación (manejar NULL en Documento)
        if (!string.IsNullOrWhiteSpace(identificacion))
        {
            consultaBase = consultaBase.Where(u => u.Documento != null && u.Documento.Contains(identificacion));
        }

        // Filtrar por correo (Correo es requerido, pero por seguridad verificamos)
        if (!string.IsNullOrWhiteSpace(correo))
        {
            consultaBase = consultaBase.Where(u => u.Correo != null && u.Correo.Contains(correo));
        }

        // IMPORTANTE: Obtener total ANTES de aplicar ordenamiento y paginación
        // Ejecutar el count directamente sobre la consulta filtrada (sin ordenamiento ni paginación)
        // El count debe ejecutarse ANTES de cualquier operación de ordenamiento o paginación
        var total = await consultaBase.CountAsync(cancellationToken);

        // Aplicar ordenamiento y paginación para obtener los datos
        // IMPORTANTE: La consulta base ya tiene todos los filtros aplicados
        // El ordenamiento y paginación se aplican DESPUÉS del count
        var usuarios = await consultaBase
            .OrderBy(u => u.Apellido ?? string.Empty)  // Manejar NULLs en Apellido
            .ThenBy(u => u.Nombre ?? string.Empty)     // Manejar NULLs en Nombre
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
            var esActivo = string.Equals(estado, "ACTIVO", StringComparison.OrdinalIgnoreCase);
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
            .AnyAsync(u => string.Equals(u.Correo, correoNormalizado, StringComparison.OrdinalIgnoreCase), cancellationToken);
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
