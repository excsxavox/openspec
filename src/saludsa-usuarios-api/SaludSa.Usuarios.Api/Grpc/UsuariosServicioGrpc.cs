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
    private readonly ObtenerPorHashCorreoCasoDeUso _obtenerPorHashCorreoCasoDeUso;
    private readonly ObtenerUsuarioCasoDeUso _obtenerUsuarioCasoDeUso;
    private readonly ILogger<UsuariosServicioGrpc> _logger;

    public UsuariosServicioGrpc(
        ObtenerPorHashCorreoCasoDeUso obtenerPorHashCorreoCasoDeUso,
        ObtenerUsuarioCasoDeUso obtenerUsuarioCasoDeUso,
        ILogger<UsuariosServicioGrpc> logger)
    {
        _obtenerPorHashCorreoCasoDeUso = obtenerPorHashCorreoCasoDeUso;
        _obtenerUsuarioCasoDeUso = obtenerUsuarioCasoDeUso;
        _logger = logger;
    }

    public override async Task<UsuarioRespuestaGrpc> ObtenerPorHashCorreo(
        ObtenerPorHashCorreoSolicitud request,
        ServerCallContext context)
    {
        _logger.LogInformation("Solicitud gRPC: ObtenerPorHashCorreo con hash: {HashCorreo}", request.HashCorreo);

        try
        {
            var solicitud = new Contratos.ObtenerPorHashCorreoSolicitud(request.HashCorreo);
            var usuario = await _obtenerPorHashCorreoCasoDeUso.EjecutarAsync(solicitud, context.CancellationToken);

            return MapearAGrpc(usuario);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener usuario por hash de correo");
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
            IdEmpresa = usuario.IdEmpresa.ToString(),
            EsActivo = usuario.EsActivo,
            FechaCreacion = usuario.FechaCreacion.ToString("o"),
            FechaModificacion = usuario.FechaModificacion.ToString("o")
        };
    }
}
