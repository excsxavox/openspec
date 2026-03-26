using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para listar usuarios con paginación según el prompt
/// </summary>
public class ListarUsuariosCasoDeUso
{
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly IServicioPerfilUsuario _servicioPerfilUsuario;

    /// <summary>
    /// Constructor del caso de uso para listar usuarios
    /// </summary>
    /// <param name="usuarioRepositorio">Repositorio para acceso a usuarios</param>
    /// <param name="servicioPerfilUsuario">Servicio para obtener información de perfiles de usuarios</param>
    public ListarUsuariosCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        IServicioPerfilUsuario servicioPerfilUsuario)
    {
        _usuarioRepositorio = usuarioRepositorio;
        _servicioPerfilUsuario = servicioPerfilUsuario;
    }

    /// <summary>
    /// Ejecuta el caso de uso para listar usuarios con paginación y filtros
    /// </summary>
    /// <param name="solicitud">Solicitud con los filtros y parámetros de paginación</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta paginada con la lista de usuarios</returns>
    public async Task<UsuariosPaginadosRespuesta> EjecutarAsync(
        ListarUsuariosSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        // ===== STEP 1: Pre-filter by profile IDs if requested =====
        List<Guid>? idsUsuariosFiltrados = null;
        
        if (solicitud.IdPerfiles != null && solicitud.IdPerfiles.Count > 0)
        {
            // CRITICAL: Call Perfil API with idCompania to filter:
            // - Table Perfil: Profiles belonging to this company
            // - Table PerfilUsuario: User-profile relationships in this company
            idsUsuariosFiltrados = await _servicioPerfilUsuario
                .ObtenerUsuariosPorPerfilesAsync(
                    solicitud.IdPerfiles, 
                    idCompania: solicitud.IdCompania,  // MANDATORY for Perfil API filtering
                    cancellationToken);
            
            // If no users found with these profiles, return empty result early
            if (idsUsuariosFiltrados.Count == 0)
            {
                return new UsuariosPaginadosRespuesta(
                    Usuarios: new List<UsuarioListadoRespuesta>(),
                    TotalRegistros: 0,
                    NumeroPagina: solicitud.Page,
                    TamanoPagina: solicitud.PageSize,
                    TotalPaginas: 0
                );
            }
        }
        
        // ===== STEP 2: Paginate with all filters =====
        // Query usuarios filtered by company from Usuario API database
        var opciones = new ObtenerUsuariosOpciones(
            NumeroPagina: solicitud.Page,
            TamanoPagina: solicitud.PageSize,
            IdCompania: solicitud.IdCompania,  // Filter users by company in Usuarios table
            IdsUsuariosFiltrados: idsUsuariosFiltrados,  // Pre-filtered by Perfil API (already company-filtered)
            Estado: solicitud.Estado,
            Identificacion: solicitud.Identificacion,
            Correo: solicitud.Correo,
            Busqueda: solicitud.Busqueda  // Búsqueda general que filtra por nombres, apellidos, identificación y correo
        );
        var (usuarios, total) = await _usuarioRepositorio.ObtenerConPaginacionAsync(opciones, cancellationToken);
        
        // If no users in this page, return empty
        if (usuarios.Count == 0)
        {
            return new UsuariosPaginadosRespuesta(
                Usuarios: new List<UsuarioListadoRespuesta>(),
                TotalRegistros: total,
                NumeroPagina: solicitud.Page,
                TamanoPagina: solicitud.PageSize,
                TotalPaginas: total > 0 ? (int)Math.Ceiling(total / (double)solicitud.PageSize) : 0
            );
        }
        
        // ===== STEP 3: Batch fetch profile names for display =====
        // CRITICAL: Pass idCompania to filter PerfilUsuario relationships by company
        var userIds = usuarios.Select(u => u.IdUsuario).ToList();
        var perfilesPorUsuario = await _servicioPerfilUsuario
            .ObtenerPerfilesActivosPorUsuariosAsync(
                userIds, 
                solicitud.IdCompania,  // MANDATORY: Filters table PerfilUsuario by IdCompania
                cancellationToken);
        
        // ===== STEP 4: Map to DTOs =====
        var usuariosDtos = new List<UsuarioListadoRespuesta>();
        var secuencial = (solicitud.Page - 1) * solicitud.PageSize;
        
        foreach (var usuario in usuarios)
        {
            secuencial++;
            
            var nombrePerfil = perfilesPorUsuario.TryGetValue(usuario.IdUsuario, out var perfil)
                ? perfil?.NombrePerfil
                : null;
            
            usuariosDtos.Add(new UsuarioListadoRespuesta(
                IdUsuario: usuario.IdUsuario,
                SecuencialUsuario: secuencial,
                Nombres: usuario.Nombre,
                Apellidos: usuario.Apellido,
                Identificacion: usuario.Documento ?? string.Empty,
                Correo: usuario.Correo,
                Estado: usuario.Activo ? "ACTIVO" : "INACTIVO",
                Perfil: nombrePerfil
            ));
        }
        
        // ===== STEP 5: Calculate pagination metadata =====
        var totalPaginas = total > 0 
            ? (int)Math.Ceiling(total / (double)solicitud.PageSize) 
            : 0;
        
        return new UsuariosPaginadosRespuesta(
            Usuarios: usuariosDtos,
            TotalRegistros: total,
            NumeroPagina: solicitud.Page,
            TamanoPagina: solicitud.PageSize,
            TotalPaginas: totalPaginas
        );
    }
}
