using Grpc.Core;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using Contratos = SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using Microsoft.Extensions.Logging;
using UsuariosGrpc = SaludSa.Compartido.Grpc.Usuarios;

namespace SaludSa.Usuarios.Api.Grpc;

/// <summary>
/// Agrupa los casos de uso de Lugar y Zona para el servicio gRPC.
/// Reduce parámetros del constructor para cumplir regla SonarQube (máximo 7).
/// </summary>
/// <param name="ObtenerLugarPorId">Caso de uso para obtener lugar por ID.</param>
/// <param name="ObtenerLugarPorIdAffinity">Caso de uso para obtener lugar por IdAffinity.</param>
/// <param name="ObtenerZonaPorId">Caso de uso para obtener zona por ID.</param>
/// <param name="ObtenerZonaPorIdAffinity">Caso de uso para obtener zona por IdAffinity.</param>
/// <param name="ObtenerContextoZonaUsuario">Caso de uso para obtener contexto de zona del usuario (jerarquía ventas).</param>
public record DependenciasLugarYZonaGrpc(
    ObtenerLugarPorIdCasoDeUso ObtenerLugarPorId,
    ObtenerLugarPorIdAffinityCasoDeUso ObtenerLugarPorIdAffinity,
    ObtenerZonaPorIdCasoDeUso ObtenerZonaPorId,
    ObtenerZonaPorIdAffinityCasoDeUso ObtenerZonaPorIdAffinity,
    ObtenerContextoZonaUsuarioCasoDeUso ObtenerContextoZonaUsuario);

/// <summary>
/// Implementación del servicio gRPC de Usuarios
/// </summary>
public class UsuariosServicioGrpc : UsuariosGrpc.UsuariosGrpc.UsuariosGrpcBase
{
    private const string ValorNull = "(null)";
    
    private readonly ObtenerPorCorreoCasoDeUso _obtenerPorCorreoCasoDeUso;
    private readonly ObtenerUsuarioCasoDeUso _obtenerUsuarioCasoDeUso;
    private readonly ObtenerIdAffinityPorCompaniaCasoDeUso _obtenerIdAffinityPorCompaniaCasoDeUso;
    private readonly ObtenerLogoUrlPorIdAffinityCasoDeUso _obtenerLogoUrlPorIdAffinityCasoDeUso;
    private readonly ObtenerLugarPorIdCasoDeUso _obtenerLugarPorIdCasoDeUso;
    private readonly ObtenerLugarPorIdAffinityCasoDeUso _obtenerLugarPorIdAffinityCasoDeUso;
    private readonly ObtenerZonaPorIdCasoDeUso _obtenerZonaPorIdCasoDeUso;
    private readonly ObtenerZonaPorIdAffinityCasoDeUso _obtenerZonaPorIdAffinityCasoDeUso;
    private readonly ObtenerContextoZonaUsuarioCasoDeUso _obtenerContextoZonaUsuarioCasoDeUso;
    private readonly ILogger<UsuariosServicioGrpc> _logger;

    /// <summary>
    /// Inicializa el servicio gRPC con los casos de uso requeridos.
    /// </summary>
    public UsuariosServicioGrpc(
        ObtenerPorCorreoCasoDeUso obtenerPorCorreoCasoDeUso,
        ObtenerUsuarioCasoDeUso obtenerUsuarioCasoDeUso,
        ObtenerIdAffinityPorCompaniaCasoDeUso obtenerIdAffinityPorCompaniaCasoDeUso,
        ObtenerLogoUrlPorIdAffinityCasoDeUso obtenerLogoUrlPorIdAffinityCasoDeUso,
        DependenciasLugarYZonaGrpc dependenciasLugarYZona,
        ILogger<UsuariosServicioGrpc> logger)
    {
        _obtenerPorCorreoCasoDeUso = obtenerPorCorreoCasoDeUso;
        _obtenerUsuarioCasoDeUso = obtenerUsuarioCasoDeUso;
        _obtenerIdAffinityPorCompaniaCasoDeUso = obtenerIdAffinityPorCompaniaCasoDeUso;
        _obtenerLogoUrlPorIdAffinityCasoDeUso = obtenerLogoUrlPorIdAffinityCasoDeUso;
        _obtenerLugarPorIdCasoDeUso = dependenciasLugarYZona.ObtenerLugarPorId;
        _obtenerLugarPorIdAffinityCasoDeUso = dependenciasLugarYZona.ObtenerLugarPorIdAffinity;
        _obtenerZonaPorIdCasoDeUso = dependenciasLugarYZona.ObtenerZonaPorId;
        _obtenerZonaPorIdAffinityCasoDeUso = dependenciasLugarYZona.ObtenerZonaPorIdAffinity;
        _obtenerContextoZonaUsuarioCasoDeUso = dependenciasLugarYZona.ObtenerContextoZonaUsuario;
        _logger = logger;
    }

    public override async Task<UsuariosGrpc.UsuarioRespuestaGrpc> ObtenerPorCorreo(
        UsuariosGrpc.ObtenerPorCorreoSolicitud request,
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

    public override async Task<UsuariosGrpc.UsuarioRespuestaGrpc> ObtenerPorId(
        UsuariosGrpc.ObtenerPorIdSolicitud request,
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

    public override async Task<UsuariosGrpc.ObtenerIdAffinityPorCompaniaRespuesta> ObtenerIdAffinityPorCompania(
        UsuariosGrpc.ObtenerIdAffinityPorCompaniaSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (!Guid.TryParse(request.IdCompania, out var idCompania))
            {
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("ID de compañía inválido recibido: {IdCompania}", request.IdCompania);
                }
                throw new RpcException(new Status(StatusCode.InvalidArgument, "ID de compañía inválido"));
            }

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Consultando IdAffinity para IdCompania: {IdCompania}", idCompania);
            }

            var (idAffinity, encontrado, idCodigoRol, codigoRol, nombreCompania, logoUrl) = await _obtenerIdAffinityPorCompaniaCasoDeUso.EjecutarAsync(
                idCompania,
                context.CancellationToken);

            var idAffinityRespuesta = idAffinity ?? 0; // gRPC no acepta null en int32

            if (_logger.IsEnabled(LogLevel.Information))
            {
                var idAffinityString = idAffinity?.ToString() ?? "null";
                _logger.LogInformation(
                    "Resultado de consulta IdAffinity - IdCompania: {IdCompania}, IdAffinity: {IdAffinity}, Encontrado: {Encontrado}, IdAffinityRespuesta: {IdAffinityRespuesta}, IdCodigoRol: {IdCodigoRol}, CodigoRol: {CodigoRol}, NombreCompania: {NombreCompania}, LogoUrl: {LogoUrl}",
                    idCompania,
                    idAffinityString,
                    encontrado,
                    idAffinityRespuesta,
                    idCodigoRol?.ToString() ?? string.Empty,
                    codigoRol ?? string.Empty,
                    nombreCompania ?? string.Empty,
                    logoUrl ?? ValorNull);
            }

            return new UsuariosGrpc.ObtenerIdAffinityPorCompaniaRespuesta
            {
                IdAffinity = idAffinityRespuesta,
                Encontrado = encontrado,
                IdCodigoRol = idCodigoRol?.ToString() ?? string.Empty,
                CodigoRol = codigoRol ?? string.Empty,
                NombreCompania = nombreCompania ?? string.Empty,
                LogoUrl = logoUrl ?? string.Empty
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

    public override async Task<UsuariosGrpc.ObtenerLogoUrlPorIdAffinityRespuesta> ObtenerLogoUrlPorIdAffinity(
        UsuariosGrpc.ObtenerLogoUrlPorIdAffinitySolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Consultando LogoUrl para IdAffinity: {IdAffinity}", request.IdAffinity);
            }

            var (encontrado, nombreCompania, logoUrl) = await _obtenerLogoUrlPorIdAffinityCasoDeUso.EjecutarAsync(
                request.IdAffinity,
                context.CancellationToken);

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Resultado de consulta LogoUrl por IdAffinity - IdAffinity: {IdAffinity}, Encontrado: {Encontrado}, NombreCompania: {NombreCompania}, LogoUrl: {LogoUrl}",
                    request.IdAffinity,
                    encontrado,
                    nombreCompania ?? ValorNull,
                    logoUrl ?? ValorNull);
            }

            var respuesta = new UsuariosGrpc.ObtenerLogoUrlPorIdAffinityRespuesta
            {
                Encontrado = encontrado,
                NombreCompania = nombreCompania ?? string.Empty,
                LogoUrl = logoUrl ?? string.Empty
            };

            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Retornando respuesta gRPC ObtenerLogoUrlPorIdAffinity - IdAffinity: {IdAffinity}, Respuesta.Encontrado: {Encontrado}, Respuesta.NombreCompania: {NombreCompania}, Respuesta.LogoUrl: {LogoUrl}",
                    request.IdAffinity,
                    respuesta.Encontrado,
                    respuesta.NombreCompania,
                    respuesta.LogoUrl);
            }

            return respuesta;
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener LogoUrl por IdAffinity: {Mensaje}", mensaje);
            }
            throw new RpcException(new Status(StatusCode.Internal, mensaje));
        }
    }

    /// <summary>
    /// Mapea UsuarioRespuesta a UsuarioRespuestaGrpc
    /// NOTA: usuario.IdCompania contiene IdTenant de CompaniaNegocio
    /// </summary>
    private static UsuariosGrpc.UsuarioRespuestaGrpc MapearAGrpc(Contratos.UsuarioRespuesta usuario)
    {
        return new UsuariosGrpc.UsuarioRespuestaGrpc
        {
            IdUsuario = usuario.IdUsuario.ToString(),
            Correo = usuario.Correo,
            Nombre = usuario.Nombre,
            Apellido = usuario.Apellido,
            Tipo = (int)usuario.Tipo,
            IdCompania = usuario.IdCompania.ToString(), // IdTenant de CompaniaNegocio
            EsActivo = usuario.Activo,
            FechaCreacion = usuario.FechaCreacion.ToString("o"),
            FechaModificacion = usuario.FechaModificacion?.ToString("o") ?? string.Empty,
            IdAffinity = usuario.IdAffinity ?? 0, // Si es null, se envía 0 (gRPC no acepta null en int32)
            Documento = usuario.Identificacion ?? string.Empty // Número de identificación del usuario
        };
    }

    public override async Task<UsuariosGrpc.LugarRespuestaGrpc> ObtenerLugarPorId(
        UsuariosGrpc.ObtenerLugarPorIdSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (!Guid.TryParse(request.IdLugar, out var idLugar))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "ID de lugar inválido"));
            }

            var lugar = await _obtenerLugarPorIdCasoDeUso.EjecutarAsync(idLugar, context.CancellationToken);

            return MapearLugarAGrpc(lugar);
        }
        catch (EntidadNoEncontradaException ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Lugar no encontrado: {Mensaje}", mensaje);
            }
            throw new RpcException(new Status(StatusCode.NotFound, mensaje));
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener lugar por ID: {Mensaje}", mensaje);
            }
            throw new RpcException(new Status(StatusCode.Internal, mensaje));
        }
    }

    public override async Task<UsuariosGrpc.ZonaRespuestaGrpc> ObtenerZonaPorId(
        UsuariosGrpc.ObtenerZonaPorIdSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (!Guid.TryParse(request.IdZona, out var idZona))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "ID de zona inválido"));
            }

            var zona = await _obtenerZonaPorIdCasoDeUso.EjecutarAsync(idZona, context.CancellationToken);

            return MapearZonaAGrpc(zona);
        }
        catch (EntidadNoEncontradaException ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Zona no encontrada: {Mensaje}", mensaje);
            }
            throw new RpcException(new Status(StatusCode.NotFound, mensaje));
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener zona por ID: {Mensaje}", mensaje);
            }
            throw new RpcException(new Status(StatusCode.Internal, mensaje));
        }
    }

    /// <inheritdoc />
    public override async Task<UsuariosGrpc.LugarRespuestaGrpc> ObtenerLugarPorIdAffinity(
        UsuariosGrpc.ObtenerLugarPorIdAffinitySolicitud request,
        ServerCallContext context)
    {
        var lugar = await _obtenerLugarPorIdAffinityCasoDeUso.EjecutarAsync(request.IdAffinity, context.CancellationToken);

        if (lugar == null)
        {
            throw new RpcException(new Status(StatusCode.NotFound, $"No se encontró el lugar con IdAffinity: {request.IdAffinity}"));
        }

        return MapearLugarAGrpc(lugar);
    }

    /// <inheritdoc />
    public override async Task<UsuariosGrpc.ZonaRespuestaGrpc> ObtenerZonaPorIdAffinity(
        UsuariosGrpc.ObtenerZonaPorIdAffinitySolicitud request,
        ServerCallContext context)
    {
        var zona = await _obtenerZonaPorIdAffinityCasoDeUso.EjecutarAsync(request.IdAffinity, context.CancellationToken);

        if (zona == null)
        {
            throw new RpcException(new Status(StatusCode.NotFound, $"No se encontró la zona con IdAffinity: {request.IdAffinity}"));
        }

        return MapearZonaAGrpc(zona);
    }

    /// <inheritdoc />
    public override async Task<UsuariosGrpc.ObtenerContextoZonaUsuarioRespuesta> ObtenerContextoZonaUsuario(
        UsuariosGrpc.ObtenerContextoZonaUsuarioSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (!Guid.TryParse(request.IdUsuario, out var idUsuario))
            {
                return new UsuariosGrpc.ObtenerContextoZonaUsuarioRespuesta
                {
                    IdZona = Guid.Empty.ToString(),
                    EsUltimoNivel = true
                };
            }

            var resultado = await _obtenerContextoZonaUsuarioCasoDeUso.EjecutarAsync(idUsuario, context.CancellationToken);

            var respuesta = new UsuariosGrpc.ObtenerContextoZonaUsuarioRespuesta
            {
                IdZona = resultado.IdZona.ToString(),
                EsUltimoNivel = resultado.EsUltimoNivel
            };
            respuesta.IdsZonasVisibles.AddRange(resultado.IdsZonasVisibles.Select(g => g.ToString()));
            return respuesta;
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener contexto de zona del usuario: {IdUsuario}", request.IdUsuario);
            }
            throw new RpcException(new Status(StatusCode.Internal, ex.Message));
        }
    }

    /// <summary>
    /// Mapea LugarDetalleDto a LugarRespuestaGrpc
    /// </summary>
    private static UsuariosGrpc.LugarRespuestaGrpc MapearLugarAGrpc(Contratos.LugarDetalleDto lugar)
    {
        return new UsuariosGrpc.LugarRespuestaGrpc
        {
            IdLugar = lugar.IdLugar.ToString(),
            IdCompania = lugar.IdCompania.ToString(),
            IdZona = lugar.IdZona.ToString(),
            IdLugarPadre = lugar.IdLugarPadre?.ToString() ?? string.Empty,
            CodigoLugar = lugar.CodigoLugar,
            NombreLugar = lugar.NombreLugar,
            Activo = lugar.Activo,
            IdAffinity = lugar.IdAffinity ?? 0 // Si es null, se envía 0 (gRPC no acepta null en int32)
        };
    }

    /// <summary>
    /// Mapea ZonaDetalleDto a ZonaRespuestaGrpc
    /// </summary>
    private static UsuariosGrpc.ZonaRespuestaGrpc MapearZonaAGrpc(Contratos.ZonaDetalleDto zona)
    {
        return new UsuariosGrpc.ZonaRespuestaGrpc
        {
            IdZona = zona.IdZona.ToString(),
            IdCompania = zona.IdCompania.ToString(),
            IdZonaPadre = zona.IdZonaPadre?.ToString() ?? string.Empty,
            TipoZona = zona.TipoZona,
            NombreZona = zona.NombreZona,
            RutaZona = zona.RutaZona,
            Nivel = zona.Nivel,
            Activo = zona.Activo
        };
    }
}
