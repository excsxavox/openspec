using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Compartido.Infraestructura.Conexiones.Servicios;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para listar usuarios con paginación
/// </summary>
public class ListarUsuariosCasoDeUso
{
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly IServicioEncriptacion _servicioEncriptacion;
    private readonly ILogger<ListarUsuariosCasoDeUso> _logger;

    public ListarUsuariosCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        IServicioEncriptacion servicioEncriptacion,
        ILogger<ListarUsuariosCasoDeUso> logger)
    {
        _usuarioRepositorio = usuarioRepositorio;
        _servicioEncriptacion = servicioEncriptacion;
        _logger = logger;
    }

    public async Task<UsuariosPaginadosRespuesta> EjecutarAsync(
        ListarUsuariosSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Listando usuarios. Página: {Pagina}, Tamaño: {Tamano}",
            solicitud.NumeroPagina,
            solicitud.TamanoPagina);

        var (usuarios, total) = await _usuarioRepositorio.ObtenerConPaginacionAsync(
            solicitud.NumeroPagina,
            solicitud.TamanoPagina,
            solicitud.TerminoBusqueda,
            solicitud.Tipo,
            solicitud.SoloActivos,
            cancellationToken);

        // Mapear a DTOs
        var usuariosDtos = usuarios.Select(u =>
        {
            var correoDesencriptado = string.Empty;
            try
            {
                correoDesencriptado = _servicioEncriptacion.Desencriptar(u.Correo);
            }
            catch
            {
                _logger.LogWarning("No se pudo desencriptar correo para usuario: {IdUsuario}", u.IdUsuario);
            }

            return new UsuarioRespuesta(
                u.IdUsuario,
                correoDesencriptado,
                u.HashCorreo,
                u.Nombre,
                u.Apellido,
                u.NombreCompleto,
                u.Tipo,
                u.Tipo.ToString(),
                u.IdEmpresa,
                u.EsActivo,
                u.FechaCreacion,
                u.FechaModificacion
            );
        }).ToList();

        var totalPaginas = (int)Math.Ceiling(total / (double)solicitud.TamanoPagina);

        return new UsuariosPaginadosRespuesta(
            usuariosDtos,
            total,
            solicitud.NumeroPagina,
            solicitud.TamanoPagina,
            totalPaginas
        );
    }
}
