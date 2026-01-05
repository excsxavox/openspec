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
            "Listando usuarios. Página: {Page}, Tamaño: {PageSize}",
            solicitud.Page,
            solicitud.PageSize);

        var (usuarios, total) = await _usuarioRepositorio.ObtenerConPaginacionAsync(
            solicitud.Page,
            solicitud.PageSize,
            solicitud.Perfil,
            solicitud.Estado,
            solicitud.Identificacion,
            solicitud.Correo,
            cancellationToken);

        // Mapear a DTOs según el prompt
        var usuariosDtos = new List<UsuarioListadoRespuesta>();
        var secuencial = (solicitud.Page - 1) * solicitud.PageSize + 1;

        foreach (var usuario in usuarios)
        {
            // Obtener perfil del usuario vía gRPC
            var nombrePerfil = await _servicioPerfilUsuario.ObtenerNombrePerfilAsync(
                usuario.IdUsuario,
                cancellationToken);

            // Filtrar por perfil si se especificó
            if (!string.IsNullOrWhiteSpace(solicitud.Perfil))
            {
                if (nombrePerfil == null || !nombrePerfil.Contains(solicitud.Perfil, StringComparison.OrdinalIgnoreCase))
                {
                    continue; // Saltar este usuario si no coincide con el filtro de perfil
                }
            }

            usuariosDtos.Add(new UsuarioListadoRespuesta(
                IdUsuario: usuario.IdUsuario,
                SecuencialUsuario: secuencial++,
                Nombres: usuario.Nombre,
                Apellidos: usuario.Apellido,
                Identificacion: usuario.Documento ?? string.Empty,
                Correo: usuario.Correo,
                Estado: usuario.Activo ? "ACTIVO" : "INACTIVO",
                Perfil: nombrePerfil // null si no hay perfil
            ));
        }

        // Nota: Si se filtró por perfil, el total puede ser menor que el total de la consulta inicial
        // ya que el filtro de perfil se aplica post-consulta vía gRPC
        var totalFinal = usuariosDtos.Count;
        var totalPaginas = totalFinal > 0 ? (int)Math.Ceiling(totalFinal / (double)solicitud.PageSize) : 0;

        return new UsuariosPaginadosRespuesta(
            usuariosDtos,
            totalFinal,
            solicitud.Page,
            solicitud.PageSize,
            totalPaginas
        );
    }
}
