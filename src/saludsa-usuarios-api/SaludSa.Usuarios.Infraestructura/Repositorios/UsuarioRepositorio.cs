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

    /// <summary>
    /// Constructor del repositorio de usuario
    /// </summary>
    /// <param name="contexto">Contexto de base de datos para acceso a datos</param>
    public UsuarioRepositorio(UsuarioContextoDb contexto)
    {
        _contexto = contexto;
    }

    /// <summary>
    /// Obtiene un usuario por su ID
    /// </summary>
    /// <param name="idUsuario">ID único del usuario a obtener</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>Usuario encontrado, o null si no existe</returns>
    public async Task<UsuarioEntidad?> ObtenerPorIdAsync(Guid idUsuario, CancellationToken cancellationToken = default)
    {
        return await _contexto.Usuarios
            .FirstOrDefaultAsync(u => u.IdUsuario == idUsuario, cancellationToken);
    }

    /// <summary>
    /// Obtiene un usuario por su correo electrónico
    /// </summary>
    /// <param name="correo">Correo electrónico del usuario a obtener</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>Usuario encontrado, o null si no existe</returns>
    public async Task<UsuarioEntidad?> ObtenerPorCorreoAsync(string correo, CancellationToken cancellationToken = default)
    {
        return await _contexto.Usuarios
            .FirstOrDefaultAsync(u => u.Correo == correo, cancellationToken);
    }

    /// <summary>
    /// Obtiene un usuario por su IdAffinity (vendedor/asesor).
    /// </summary>
    /// <param name="idAffinity">IdAffinity del usuario.</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona.</param>
    /// <returns>Usuario encontrado, o null si no existe.</returns>
    public async Task<UsuarioEntidad?> ObtenerPorIdAffinityAsync(int idAffinity, CancellationToken cancellationToken = default)
    {
        if (idAffinity <= 0)
            return null;
        return await _contexto.Usuarios
            .FirstOrDefaultAsync(u => u.IdAffinity == idAffinity, cancellationToken);
    }

    /// <summary>
    /// Obtiene todos los usuarios activos de una compañía
    /// </summary>
    /// <param name="idCompania">ID de la compañía para filtrar usuarios</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>Lista de usuarios activos de la compañía</returns>
    public async Task<List<UsuarioEntidad>> ObtenerPorCompaniaAsync(Guid idCompania, CancellationToken cancellationToken = default)
    {
        return await _contexto.Usuarios
            .Where(u => u.IdCompania == idCompania && u.Activo)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Obtiene usuarios con paginación aplicando múltiples filtros opcionales
    /// </summary>
    /// <param name="opciones">Opciones de consulta que incluyen filtros, paginación y ordenamiento</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>Tupla con la lista de usuarios paginados y el total de registros que cumplen los filtros</returns>
    public async Task<(List<UsuarioEntidad> Usuarios, int Total)> ObtenerConPaginacionAsync(
        ObtenerUsuariosOpciones opciones,
        CancellationToken cancellationToken = default)
    {
        // Construir consulta base con todos los filtros
        IQueryable<UsuarioEntidad> consultaBase = _contexto.Usuarios;

        // ✅ FILTRO OBLIGATORIO: Filtrar por compañía PRIMERO
        // Filtra tabla Usuarios por IdCompania para asegurar aislamiento de datos
        consultaBase = consultaBase.Where(u => u.IdCompania == opciones.IdCompania);

        // Filtrar por IDs de usuarios pre-filtrados desde Perfil API
        // Estos IDs ya están filtrados por idCompania en las tablas Perfil y PerfilUsuario
        if (opciones.IdsUsuariosFiltrados != null && opciones.IdsUsuariosFiltrados.Count > 0)
        {
            consultaBase = consultaBase.Where(u => opciones.IdsUsuariosFiltrados.Contains(u.IdUsuario));
        }

        // Filtrar por estado (ACTIVO/INACTIVO)
        if (!string.IsNullOrWhiteSpace(opciones.Estado))
        {
            var esActivo = string.Equals(opciones.Estado, "ACTIVO", StringComparison.OrdinalIgnoreCase);
            consultaBase = consultaBase.Where(u => u.Activo == esActivo);
        }

        // Filtrar por identificación (manejar NULL en Documento)
        if (!string.IsNullOrWhiteSpace(opciones.Identificacion))
        {
            consultaBase = consultaBase.Where(u => u.Documento != null && u.Documento.Contains(opciones.Identificacion));
        }

        // Filtrar por correo (Correo es requerido, pero por seguridad verificamos)
        if (!string.IsNullOrWhiteSpace(opciones.Correo))
        {
            consultaBase = consultaBase.Where(u => u.Correo != null && u.Correo.Contains(opciones.Correo));
        }

        // Filtrar por búsqueda general (nombres, apellidos, identificación y correo)
        if (!string.IsNullOrWhiteSpace(opciones.Busqueda))
        {
            var busqueda = opciones.Busqueda.Trim();
            consultaBase = consultaBase.Where(u =>
                (u.Nombre != null && u.Nombre.Contains(busqueda)) ||
                (u.Apellido != null && u.Apellido.Contains(busqueda)) ||
                (u.Documento != null && u.Documento.Contains(busqueda)) ||
                (u.Correo != null && u.Correo.Contains(busqueda))
            );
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
            .Skip((opciones.NumeroPagina - 1) * opciones.TamanoPagina)
            .Take(opciones.TamanoPagina)
            .ToListAsync(cancellationToken);

        return (usuarios, total);
    }

    /// <summary>
    /// Obtiene todos los usuarios que cumplen con los filtros especificados (sin paginación)
    /// </summary>
    /// <param name="idCompania">ID de la compañía para filtrar usuarios (requerido)</param>
    /// <param name="idsUsuariosFiltrados">Lista opcional de IDs de usuarios pre-filtrados desde Perfil API</param>
    /// <param name="estado">Filtro opcional por estado: "ACTIVO" o "INACTIVO"</param>
    /// <param name="identificacion">Filtro opcional por identificación (búsqueda parcial)</param>
    /// <param name="correo">Filtro opcional por correo electrónico (búsqueda parcial)</param>
    /// <param name="busqueda">Filtro opcional de búsqueda general en nombres, apellidos, identificación y correo</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>Lista completa de usuarios que cumplen los filtros, ordenados por apellido y nombre</returns>
    public async Task<List<UsuarioEntidad>> ObtenerTodosConFiltrosAsync(
        Guid idCompania,
        List<Guid>? idsUsuariosFiltrados = null,
        string? estado = null,
        string? identificacion = null,
        string? correo = null,
        string? busqueda = null,
        CancellationToken cancellationToken = default)
    {
        // Construir consulta base con todos los filtros
        IQueryable<UsuarioEntidad> consultaBase = _contexto.Usuarios;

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

        // Filtrar por búsqueda general (nombres, apellidos, identificación y correo)
        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var busquedaTrim = busqueda.Trim();
            consultaBase = consultaBase.Where(u =>
                (u.Nombre != null && u.Nombre.Contains(busquedaTrim)) ||
                (u.Apellido != null && u.Apellido.Contains(busquedaTrim)) ||
                (u.Documento != null && u.Documento.Contains(busquedaTrim)) ||
                (u.Correo != null && u.Correo.Contains(busquedaTrim))
            );
        }

        // Obtener todos los usuarios ordenados
        var usuarios = await consultaBase
            .OrderBy(u => u.Apellido ?? string.Empty)  // Manejar NULLs en Apellido
            .ThenBy(u => u.Nombre ?? string.Empty)     // Manejar NULLs en Nombre
            .ToListAsync(cancellationToken);

        return usuarios;
    }

    /// <summary>
    /// Agrega un nuevo usuario al contexto de base de datos
    /// </summary>
    /// <param name="usuario">Usuario a agregar</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    public async Task AgregarAsync(UsuarioEntidad usuario, CancellationToken cancellationToken = default)
    {
        await _contexto.Usuarios.AddAsync(usuario, cancellationToken);
    }

    /// <summary>
    /// Marca un usuario como modificado en el contexto de base de datos
    /// </summary>
    /// <param name="usuario">Usuario a actualizar</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>Tarea completada</returns>
    public Task ActualizarAsync(UsuarioEntidad usuario, CancellationToken cancellationToken = default)
    {
        _contexto.Usuarios.Update(usuario);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Marca un usuario para eliminación en el contexto de base de datos
    /// </summary>
    /// <param name="usuario">Usuario a eliminar</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>Tarea completada</returns>
    public Task EliminarAsync(UsuarioEntidad usuario, CancellationToken cancellationToken = default)
    {
        _contexto.Usuarios.Remove(usuario);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Verifica si existe un usuario con el correo electrónico especificado (comparación case-insensitive)
    /// </summary>
    /// <param name="correo">Correo electrónico a verificar</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>True si existe un usuario con ese correo, False en caso contrario</returns>
    public async Task<bool> ExistePorCorreoAsync(string correo, CancellationToken cancellationToken = default)
    {
        // Comparación case-insensitive usando ToLower() que es traducible por EF Core
        // El correo ya viene normalizado desde el caso de uso, pero esta comparación asegura que funcione con datos existentes
        // Nota: No se puede usar string.Equals(..., StringComparison) en consultas LINQ to EF Core
        // porque no se traduce a SQL. ToLower() es la forma correcta para EF Core.
        var correoNormalizado = correo.ToLowerInvariant();
#pragma warning disable CA1862 // Use the 'StringComparison' method overloads - Not applicable in LINQ to EF Core
        return await _contexto.Usuarios
            .AnyAsync(u => u.Correo.ToLower() == correoNormalizado, cancellationToken);
#pragma warning restore CA1862
    }

    /// <summary>
    /// Verifica si existe un usuario con la identificación especificada
    /// </summary>
    /// <param name="identificacion">Identificación (documento) a verificar</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>True si existe un usuario con esa identificación, False en caso contrario</returns>
    public async Task<bool> ExistePorIdentificacionAsync(string identificacion, CancellationToken cancellationToken = default)
    {
        return await _contexto.Usuarios
            .AnyAsync(u => u.Documento == identificacion, cancellationToken);
    }

    /// <summary>
    /// Guarda todos los cambios pendientes en el contexto de base de datos
    /// </summary>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>Número de registros afectados</returns>
    public async Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        return await _contexto.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Obtiene usuarios activos de una compañía que pertenecen a zonas de un nivel jerárquico específico
    /// </summary>
    /// <param name="idCompania">ID de la compañía para filtrar usuarios</param>
    /// <param name="nivelJerarquia">Nivel jerárquico de las zonas a filtrar</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>Lista de usuarios activos que pertenecen a zonas del nivel jerárquico especificado</returns>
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

    /// <summary>
    /// Obtiene usuarios de una compañía que pertenecen a los lugares especificados
    /// </summary>
    /// <param name="idCompania">ID de la compañía para filtrar usuarios</param>
    /// <param name="idsLugares">Lista de IDs de lugares para filtrar usuarios</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>Lista de usuarios que pertenecen a los lugares especificados. Retorna lista vacía si idsLugares está vacío o es null</returns>
    public async Task<List<UsuarioEntidad>> ObtenerPorLugaresAsync(
        Guid idCompania,
        List<Guid> idsLugares,
        CancellationToken cancellationToken = default)
    {
        if (idsLugares == null || idsLugares.Count == 0)
        {
            return new List<UsuarioEntidad>();
        }

        return await _contexto.Usuarios
            .Where(u => u.IdCompania == idCompania)
            .Join(
                _contexto.UsuarioLugares.Where(ul => ul.Activo && idsLugares.Contains(ul.IdLugar)),
                usuario => usuario.IdUsuario,
                usuarioLugar => usuarioLugar.IdUsuario,
                (usuario, usuarioLugar) => usuario)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Obtiene usuarios de una compañía que están en la lista de usuarios especificada Y pertenecen a los lugares especificados
    /// </summary>
    /// <param name="idCompania">ID de la compañía para filtrar usuarios</param>
    /// <param name="idsUsuarios">Lista de IDs de usuarios para filtrar</param>
    /// <param name="idsLugares">Lista de IDs de lugares para filtrar</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>Lista de usuarios que cumplen ambos filtros. Retorna lista vacía si alguna de las listas está vacía o es null</returns>
    public async Task<List<UsuarioEntidad>> ObtenerPorUsuariosYLugaresAsync(
        Guid idCompania,
        List<Guid> idsUsuarios,
        List<Guid> idsLugares,
        CancellationToken cancellationToken = default)
    {
        if (idsUsuarios == null || idsUsuarios.Count == 0)
        {
            return new List<UsuarioEntidad>();
        }

        if (idsLugares == null || idsLugares.Count == 0)
        {
            return new List<UsuarioEntidad>();
        }

        return await _contexto.Usuarios
            .Where(u => u.IdCompania == idCompania && idsUsuarios.Contains(u.IdUsuario))
            .Join(
                _contexto.UsuarioLugares.Where(ul => ul.Activo && idsLugares.Contains(ul.IdLugar)),
                usuario => usuario.IdUsuario,
                usuarioLugar => usuarioLugar.IdUsuario,
                (usuario, usuarioLugar) => usuario)
            .Distinct()
            .ToListAsync(cancellationToken);
    }
}
