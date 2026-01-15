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
    private readonly ILogger<ListarUsuariosCasoDeUso> _logger;

    public ListarUsuariosCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        IServicioPerfilUsuario servicioPerfilUsuario,
        ILogger<ListarUsuariosCasoDeUso> logger)
    {
        _usuarioRepositorio = usuarioRepositorio;
        _servicioPerfilUsuario = servicioPerfilUsuario;
        _logger = logger;
    }

    public async Task<UsuariosPaginadosRespuesta> EjecutarAsync(
        ListarUsuariosSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Listando usuarios - IdCompania: {IdCompania}, Página: {Page}/{PageSize}", 
            solicitud.IdCompania,
            solicitud.Page,
            solicitud.PageSize);
        
        // ===== STEP 1: Pre-filter by profile IDs if requested =====
        List<Guid>? idsUsuariosFiltrados = null;
        
        if (solicitud.IdPerfiles != null && solicitud.IdPerfiles.Count > 0)
        {
            _logger.LogInformation(
                "Filtrando usuarios por {Count} perfiles en compañía {IdCompania}", 
                solicitud.IdPerfiles.Count,
                solicitud.IdCompania);
            
            // CRITICAL: Call Perfil API with idCompania to filter:
            // - Table Perfil: Profiles belonging to this company
            // - Table PerfilUsuario: User-profile relationships in this company
            idsUsuariosFiltrados = await _servicioPerfilUsuario
                .ObtenerUsuariosPorPerfilesAsync(
                    solicitud.IdPerfiles, 
                    idCompania: solicitud.IdCompania,  // MANDATORY for Perfil API filtering
                    cancellationToken);
            
            _logger.LogInformation(
                "Encontrados {Count} usuarios con perfiles en compañía {IdCompania}", 
                idsUsuariosFiltrados.Count,
                solicitud.IdCompania);
            
            // If no users found with these profiles, return empty result early
            if (idsUsuariosFiltrados.Count == 0)
            {
                _logger.LogInformation(
                    "No se encontraron usuarios con los perfiles especificados en compañía {IdCompania}",
                    solicitud.IdCompania);
                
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
        var (usuarios, total) = await _usuarioRepositorio.ObtenerConPaginacionAsync(
            solicitud.Page,
            solicitud.PageSize,
            solicitud.IdCompania,  // Filter users by company in Usuarios table
            idsUsuariosFiltrados,  // Pre-filtered by Perfil API (already company-filtered)
            solicitud.Estado,
            solicitud.Identificacion,
            solicitud.Correo,
            cancellationToken);
        
        _logger.LogInformation(
            "Paginación completada: Compañía {IdCompania}, Página {Page}, Tamaño {PageSize}, Total {Total}", 
            solicitud.IdCompania,
            solicitud.Page, 
            solicitud.PageSize, 
            total);
        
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
        
        _logger.LogInformation(
            "Obtenidos perfiles de tabla PerfilUsuario para {Count} usuarios en compañía {IdCompania}", 
            perfilesPorUsuario.Count,
            solicitud.IdCompania);
        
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
