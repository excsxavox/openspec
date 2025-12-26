using Grpc.Core;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using Contratos = SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Api.Grpc;

/// <summary>
/// Implementación del servicio gRPC de Usuarios
/// </summary>
public class UsuariosServicioGrpc : UsuariosGrpc.UsuariosGrpcBase
{
    private readonly ObtenerPorCorreoCasoDeUso _obtenerPorCorreoCasoDeUso;
    private readonly ObtenerUsuarioCasoDeUso _obtenerUsuarioCasoDeUso;
    private readonly ILogger<UsuariosServicioGrpc> _logger;

    public UsuariosServicioGrpc(
        ObtenerPorCorreoCasoDeUso obtenerPorCorreoCasoDeUso,
        ObtenerUsuarioCasoDeUso obtenerUsuarioCasoDeUso,
        ILogger<UsuariosServicioGrpc> logger)
    {
        _obtenerPorCorreoCasoDeUso = obtenerPorCorreoCasoDeUso;
        _obtenerUsuarioCasoDeUso = obtenerUsuarioCasoDeUso;
        _logger = logger;
    }

    public override async Task<UsuarioRespuestaGrpc> ObtenerPorCorreo(
        ObtenerPorCorreoSolicitud request,
        ServerCallContext context)
    {
        _logger.LogInformation("Solicitud gRPC: ObtenerPorCorreo con correo: {Correo}", request.Correo);

        try
        {
            var solicitud = new Contratos.ObtenerPorCorreoSolicitud(request.Correo);
            var usuario = await _obtenerPorCorreoCasoDeUso.EjecutarAsync(solicitud, context.CancellationToken);

            return MapearAGrpc(usuario);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener usuario por correo");
            throw new RpcException(new Status(StatusCode.NotFound, ex.Message));
        }
    }

    public override async Task<UsuarioRespuestaGrpc> ObtenerPorId(
        ObtenerPorIdSolicitud request,
        ServerCallContext context)
    {
        _logger.LogInformation("Solicitud gRPC: ObtenerPorId con ID: {IdUsuario}", request.IdUsuario);

        try
        {
            if (!Guid.TryParse(request.IdUsuario, out var idUsuario))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "ID de usuario inválido"));
            }

            var usuario = await _obtenerUsuarioCasoDeUso.EjecutarAsync(idUsuario, context.CancellationToken);

            return MapearAGrpc(usuario);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener usuario por ID");
            throw new RpcException(new Status(StatusCode.NotFound, ex.Message));
        }
    }

    private static UsuarioRespuestaGrpc MapearAGrpc(Contratos.UsuarioRespuesta usuario)
    {
        return new UsuarioRespuestaGrpc
        {
            IdUsuario = usuario.IdUsuario.ToString(),
            Correo = usuario.Correo,
            HashCorreo = usuario.HashCorreo,
            Nombre = usuario.Nombre,
            Apellido = usuario.Apellido,
            Tipo = (int)usuario.Tipo,
            IdCompania = usuario.IdCompania.ToString(),
            EsActivo = usuario.Activo,
            FechaCreacion = usuario.FechaCreacion.ToString("o"),
            FechaModificacion = usuario.FechaModificacion.ToString("o")
        };
    }
}
