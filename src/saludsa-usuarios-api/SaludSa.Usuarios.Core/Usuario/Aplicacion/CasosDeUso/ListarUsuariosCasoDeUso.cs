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
        // ===== STEP 1: Pre-filter by profile IDs if requested =====
        List<Guid>? idsUsuariosFiltrados = null;
        
        if (solicitud.IdPerfiles != null && solicitud.IdPerfiles.Any())
        {
            _logger.LogInformation(
                "Filtrando usuarios por {Count} perfiles: {Perfiles}", 
                solicitud.IdPerfiles.Count,
                string.Join(", ", solicitud.IdPerfiles));
            
            // Call Perfil API to get user IDs that have ANY of these profiles
            idsUsuariosFiltrados = await _servicioPerfilUsuario
                .ObtenerUsuariosPorPerfilesAsync(
                    solicitud.IdPerfiles, 
                    idCompania: null, // Could add to solicitud if needed
                    cancellationToken);
            
            _logger.LogInformation(
                "Encontrados {Count} usuarios con los perfiles solicitados", 
                idsUsuariosFiltrados.Count);
            
            // If no users found with these profiles, return empty result early
            if (!idsUsuariosFiltrados.Any())
            {
                _logger.LogInformation(
                    "No se encontraron usuarios con los perfiles especificados");
                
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
        var (usuarios, total) = await _usuarioRepositorio.ObtenerConPaginacionAsync(
            solicitud.Page,
            solicitud.PageSize,
            idsUsuariosFiltrados,  // Pre-filtered IDs from Perfil API (or null)
            solicitud.Estado,
            solicitud.Identificacion,
            solicitud.Correo,
            cancellationToken);
        
        _logger.LogInformation(
            "Paginación completada: Página {Page}, Tamaño {PageSize}, Total {Total}", 
            solicitud.Page, 
            solicitud.PageSize, 
            total);
        
        // If no users in this page, return empty
        if (!usuarios.Any())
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
        var userIds = usuarios.Select(u => u.IdUsuario).ToList();
        var perfilesPorUsuario = await _servicioPerfilUsuario
            .ObtenerPerfilesActivosPorUsuariosAsync(userIds, cancellationToken);
        
        _logger.LogInformation(
            "Obtenidos perfiles para {Count} usuarios en la página", 
            perfilesPorUsuario.Count);
        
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
