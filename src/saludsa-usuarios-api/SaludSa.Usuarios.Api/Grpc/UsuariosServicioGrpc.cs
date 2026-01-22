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
    private readonly ObtenerIdAffinityPorCompaniaCasoDeUso _obtenerIdAffinityPorCompaniaCasoDeUso;
    private readonly ILogger<UsuariosServicioGrpc> _logger;

    public UsuariosServicioGrpc(
        ObtenerPorCorreoCasoDeUso obtenerPorCorreoCasoDeUso,
        ObtenerUsuarioCasoDeUso obtenerUsuarioCasoDeUso,
        ObtenerIdAffinityPorCompaniaCasoDeUso obtenerIdAffinityPorCompaniaCasoDeUso,
        ILogger<UsuariosServicioGrpc> logger)
    {
        _obtenerPorCorreoCasoDeUso = obtenerPorCorreoCasoDeUso;
        _obtenerUsuarioCasoDeUso = obtenerUsuarioCasoDeUso;
        _obtenerIdAffinityPorCompaniaCasoDeUso = obtenerIdAffinityPorCompaniaCasoDeUso;
        _logger = logger;
    }

    public override async Task<UsuarioRespuestaGrpc> ObtenerPorCorreo(
        ObtenerPorCorreoSolicitud request,
        ServerCallContext context)
    {
        try
        {
            var solicitud = new Contratos.ObtenerPorCorreoSolicitud(request.Correo);
            var usuario = await _obtenerPorCorreoCasoDeUso.EjecutarAsync(solicitud, context.CancellationToken);

            return MapearAGrpc(usuario);
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener usuario por correo: {Mensaje}", mensaje);
            }
            throw new RpcException(new Status(StatusCode.NotFound, mensaje));
        }
    }

    public override async Task<UsuarioRespuestaGrpc> ObtenerPorId(
        ObtenerPorIdSolicitud request,
        ServerCallContext context)
    {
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
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener usuario por ID: {Mensaje}", mensaje);
            }
            throw new RpcException(new Status(StatusCode.NotFound, mensaje));
        }
    }

    public override async Task<ObtenerIdAffinityPorCompaniaRespuesta> ObtenerIdAffinityPorCompania(
        ObtenerIdAffinityPorCompaniaSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (!Guid.TryParse(request.IdCompania, out var idCompania))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "ID de compañía inválido"));
            }

            var (idAffinity, encontrado) = await _obtenerIdAffinityPorCompaniaCasoDeUso.EjecutarAsync(
                idCompania, 
                context.CancellationToken);

            return new ObtenerIdAffinityPorCompaniaRespuesta
            {
                IdAffinity = idAffinity ?? 0, // gRPC no acepta null en int32
                Encontrado = encontrado
            };
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener IdAffinity por compañía: {Mensaje}", mensaje);
            }
            throw new RpcException(new Status(StatusCode.Internal, mensaje));
        }
    }

    /// <summary>
    /// Mapea UsuarioRespuesta a UsuarioRespuestaGrpc
    /// NOTA: usuario.IdCompania contiene IdTenant de CompaniaNegocio
    /// </summary>
    private static UsuarioRespuestaGrpc MapearAGrpc(Contratos.UsuarioRespuesta usuario)
    {
        return new UsuarioRespuestaGrpc
        {
            IdUsuario = usuario.IdUsuario.ToString(),
            Correo = usuario.Correo,
            Nombre = usuario.Nombre,
            Apellido = usuario.Apellido,
            Tipo = (int)usuario.Tipo,
            IdCompania = usuario.IdCompania.ToString(), // IdTenant de CompaniaNegocio
            EsActivo = usuario.Activo,
            FechaCreacion = usuario.FechaCreacion.ToString("o"),
            FechaModificacion = usuario.FechaModificacion.ToString("o"),
            IdAffinity = usuario.IdAffinity ?? 0 // Si es null, se envía 0 (gRPC no acepta null en int32)
        };
    }
}
