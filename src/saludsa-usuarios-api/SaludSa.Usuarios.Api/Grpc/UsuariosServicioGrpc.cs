using Grpc.Core;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using Contratos = SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using UsuariosGrpc = SaludSa.Compartido.Grpc.Usuarios;

namespace SaludSa.Usuarios.Api.Grpc;

/// <summary>
/// Agrupa los casos de uso de Usuario (por correo, por ID, por IdAffinity) para el servicio gRPC.
/// Reduce parámetros del constructor para cumplir regla SonarQube (máximo 7).
/// </summary>
public record DependenciasUsuarioGrpc(
    IObtenerPorCorreoCasoDeUso ObtenerPorCorreo,
    IObtenerUsuarioCasoDeUso ObtenerUsuario,
    IObtenerUsuarioPorIdAffinityCasoDeUso ObtenerUsuarioPorIdAffinity);

/// <summary>
/// Agrupa los casos de uso de Lugar y Zona para el servicio gRPC.
/// Reduce parámetros del constructor para cumplir regla SonarQube (máximo 7).
/// </summary>
/// <param name="ObtenerLugarPorId">Caso de uso para obtener lugar por ID.</param>
/// <param name="ObtenerLugarPorIdAffinity">Caso de uso para obtener lugar por IdAffinity.</param>
/// <param name="ObtenerZonaPorId">Caso de uso para obtener zona por ID.</param>
/// <param name="ObtenerZonaPorIdAffinity">Caso de uso para obtener zona por IdAffinity.</param>
/// <param name="ObtenerContextoZonaUsuario">Caso de uso para obtener contexto de zona del usuario (jerarquía ventas).</param>
/// <param name="ObtenerIdsLugaresIncluyendoHijos">Caso de uso para obtener lugar y sus hijos (filtro ventas por lugar).</param>
public record DependenciasLugarYZonaGrpc(
    IObtenerLugarPorIdCasoDeUso ObtenerLugarPorId,
    IObtenerLugarPorIdAffinityCasoDeUso ObtenerLugarPorIdAffinity,
    IObtenerZonaPorIdCasoDeUso ObtenerZonaPorId,
    IObtenerZonaPorIdAffinityCasoDeUso ObtenerZonaPorIdAffinity,
    IObtenerContextoZonaUsuarioCasoDeUso ObtenerContextoZonaUsuario,
    IObtenerIdsLugaresIncluyendoHijosCasoDeUso ObtenerIdsLugaresIncluyendoHijos);

/// <summary>
/// Implementación del servicio gRPC de Usuarios
/// </summary>
public class UsuariosServicioGrpc : UsuariosGrpc.UsuariosGrpc.UsuariosGrpcBase
{
    
    private readonly IObtenerPorCorreoCasoDeUso _obtenerPorCorreoCasoDeUso;
    private readonly IObtenerUsuarioCasoDeUso _obtenerUsuarioCasoDeUso;
    private readonly IObtenerUsuarioPorIdAffinityCasoDeUso _obtenerUsuarioPorIdAffinityCasoDeUso;
    private readonly IObtenerIdAffinityPorCompaniaCasoDeUso _obtenerIdAffinityPorCompaniaCasoDeUso;
    private readonly IActualizarNombreCarpetaBlobCompaniaNegocioCasoDeUso _actualizarNombreCarpetaBlobCompaniaNegocioCasoDeUso;
    private readonly IObtenerLogoUrlPorIdAffinityCasoDeUso _obtenerLogoUrlPorIdAffinityCasoDeUso;
    private readonly IObtenerLugarPorIdCasoDeUso _obtenerLugarPorIdCasoDeUso;
    private readonly IObtenerLugarPorIdAffinityCasoDeUso _obtenerLugarPorIdAffinityCasoDeUso;
    private readonly IObtenerZonaPorIdCasoDeUso _obtenerZonaPorIdCasoDeUso;
    private readonly IObtenerZonaPorIdAffinityCasoDeUso _obtenerZonaPorIdAffinityCasoDeUso;
    private readonly IObtenerContextoZonaUsuarioCasoDeUso _obtenerContextoZonaUsuarioCasoDeUso;
    private readonly IObtenerIdsLugaresIncluyendoHijosCasoDeUso _obtenerIdsLugaresIncluyendoHijosCasoDeUso;
    private readonly IFiltrarUsuariosPorCompaniaYZonificacionCasoDeUso _filtrarUsuariosPorCompaniaYZonificacionCasoDeUso;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el servicio gRPC con los casos de uso requeridos.
    /// </summary>
    public UsuariosServicioGrpc(
        DependenciasUsuarioGrpc dependenciasUsuario,
        IObtenerIdAffinityPorCompaniaCasoDeUso obtenerIdAffinityPorCompaniaCasoDeUso,
        IActualizarNombreCarpetaBlobCompaniaNegocioCasoDeUso actualizarNombreCarpetaBlobCompaniaNegocioCasoDeUso,
        IObtenerLogoUrlPorIdAffinityCasoDeUso obtenerLogoUrlPorIdAffinityCasoDeUso,
        DependenciasLugarYZonaGrpc dependenciasLugarYZona,
        IFiltrarUsuariosPorCompaniaYZonificacionCasoDeUso filtrarUsuariosPorCompaniaYZonificacionCasoDeUso,
        ILoggerPort loggerEventGrid)
    {
        ArgumentNullException.ThrowIfNull(dependenciasUsuario);
        _obtenerPorCorreoCasoDeUso = dependenciasUsuario.ObtenerPorCorreo;
        _obtenerUsuarioCasoDeUso = dependenciasUsuario.ObtenerUsuario;
        _obtenerUsuarioPorIdAffinityCasoDeUso = dependenciasUsuario.ObtenerUsuarioPorIdAffinity;
        _obtenerIdAffinityPorCompaniaCasoDeUso = obtenerIdAffinityPorCompaniaCasoDeUso;
        _actualizarNombreCarpetaBlobCompaniaNegocioCasoDeUso = actualizarNombreCarpetaBlobCompaniaNegocioCasoDeUso
            ?? throw new ArgumentNullException(nameof(actualizarNombreCarpetaBlobCompaniaNegocioCasoDeUso));
        _obtenerLogoUrlPorIdAffinityCasoDeUso = obtenerLogoUrlPorIdAffinityCasoDeUso;
        _obtenerLugarPorIdCasoDeUso = dependenciasLugarYZona.ObtenerLugarPorId;
        _obtenerLugarPorIdAffinityCasoDeUso = dependenciasLugarYZona.ObtenerLugarPorIdAffinity;
        _obtenerZonaPorIdCasoDeUso = dependenciasLugarYZona.ObtenerZonaPorId;
        _obtenerZonaPorIdAffinityCasoDeUso = dependenciasLugarYZona.ObtenerZonaPorIdAffinity;
        _obtenerContextoZonaUsuarioCasoDeUso = dependenciasLugarYZona.ObtenerContextoZonaUsuario;
        _obtenerIdsLugaresIncluyendoHijosCasoDeUso = dependenciasLugarYZona.ObtenerIdsLugaresIncluyendoHijos;
        _filtrarUsuariosPorCompaniaYZonificacionCasoDeUso = filtrarUsuariosPorCompaniaYZonificacionCasoDeUso ?? throw new ArgumentNullException(nameof(filtrarUsuariosPorCompaniaYZonificacionCasoDeUso));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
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
            _loggerEventGrid.Error("Error al obtener usuario por correo", ex);
            throw new RpcException(new Status(StatusCode.NotFound, ex.Message));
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
            _loggerEventGrid.Error("Error al obtener usuario por ID", ex);
            throw new RpcException(new Status(StatusCode.NotFound, ex.Message));
        }
    }

    /// <inheritdoc />
    public override async Task<UsuariosGrpc.UsuarioRespuestaGrpc> ObtenerUsuarioPorIdAffinity(
        UsuariosGrpc.ObtenerUsuarioPorIdAffinitySolicitud request,
        ServerCallContext context)
    {
        var usuario = await _obtenerUsuarioPorIdAffinityCasoDeUso.EjecutarAsync(request.IdAffinity, context.CancellationToken);

        if (usuario == null)
        {
            throw new RpcException(new Status(StatusCode.NotFound, $"No se encontró usuario con IdAffinity: {request.IdAffinity}"));
        }

        return MapearUsuarioEntidadAGrpc(usuario);
    }

    public override async Task<UsuariosGrpc.ObtenerIdAffinityPorCompaniaRespuesta> ObtenerIdAffinityPorCompania(
        UsuariosGrpc.ObtenerIdAffinityPorCompaniaSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (!Guid.TryParse(request.IdCompania, out var idCompania))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "ID de compañía inválido"));
            }

            var (idAffinity, encontrado, idCodigoRol, codigoRol, nombreCompania, logoUrl, nombreCarpetaBlob, idTenantNegocio) =
                await _obtenerIdAffinityPorCompaniaCasoDeUso.EjecutarAsync(
                    idCompania,
                    context.CancellationToken);

            if (encontrado && string.IsNullOrWhiteSpace(nombreCompania))
            {
                _loggerEventGrid.Warning(
                    "CompaniaNegocio encontrada por IdTenant pero Companias.RazonSocial vacío; completar RazonSocial para que el nombre del sponsor se muestre correctamente en Ventas",
                    new Dictionary<string, string>
                    {
                        { "IdTenant", idCompania.ToString() },
                        { "IdAffinity", (idAffinity ?? 0).ToString() }
                    });
            }

            var idAffinityRespuesta = idAffinity ?? 0; // gRPC no acepta null en int32

            return new UsuariosGrpc.ObtenerIdAffinityPorCompaniaRespuesta
            {
                IdAffinity = idAffinityRespuesta,
                Encontrado = encontrado,
                IdCodigoRol = idCodigoRol?.ToString() ?? string.Empty,
                CodigoRol = codigoRol ?? string.Empty,
                NombreCompania = nombreCompania ?? string.Empty,
                LogoUrl = logoUrl ?? string.Empty,
                NombreCarpetaBlob = nombreCarpetaBlob ?? string.Empty,
                IdTenant = idTenantNegocio.HasValue && idTenantNegocio.Value != Guid.Empty
                    ? idTenantNegocio.Value.ToString()
                    : string.Empty
            };
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener IdAffinity por compañía", ex);
            throw new RpcException(new Status(StatusCode.Internal, ex.Message));
        }
    }

    /// <inheritdoc />
    public override async Task<UsuariosGrpc.ActualizarNombreCarpetaBlobPorIdTenantRespuesta> ActualizarNombreCarpetaBlobPorIdTenant(
        UsuariosGrpc.ActualizarNombreCarpetaBlobPorIdTenantSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (!Guid.TryParse(request.IdTenant, out var idTenant))
            {
                return new UsuariosGrpc.ActualizarNombreCarpetaBlobPorIdTenantRespuesta
                {
                    Exito = false,
                    Mensaje = "IdTenant inválido"
                };
            }

            var (exito, mensaje) = await _actualizarNombreCarpetaBlobCompaniaNegocioCasoDeUso.EjecutarAsync(
                idTenant,
                request.NombreCarpetaBlob,
                context.CancellationToken);

            return new UsuariosGrpc.ActualizarNombreCarpetaBlobPorIdTenantRespuesta
            {
                Exito = exito,
                Mensaje = mensaje ?? string.Empty
            };
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al actualizar NombreCarpetaBlob por IdTenant", ex);
            throw new RpcException(new Status(StatusCode.Internal, ex.Message));
        }
    }

    public override async Task<UsuariosGrpc.ObtenerLogoUrlPorIdAffinityRespuesta> ObtenerLogoUrlPorIdAffinity(
        UsuariosGrpc.ObtenerLogoUrlPorIdAffinitySolicitud request,
        ServerCallContext context)
    {
        try
        {
            var (encontrado, nombreCompania, logoUrl, idTenant) = await _obtenerLogoUrlPorIdAffinityCasoDeUso.EjecutarAsync(
                request.IdAffinity,
                context.CancellationToken);

            return new UsuariosGrpc.ObtenerLogoUrlPorIdAffinityRespuesta
            {
                Encontrado = encontrado,
                NombreCompania = nombreCompania ?? string.Empty,
                LogoUrl = logoUrl ?? string.Empty,
                IdTenant = idTenant.HasValue ? idTenant.Value.ToString() : string.Empty
            };
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener LogoUrl por IdAffinity", ex);
            throw new RpcException(new Status(StatusCode.Internal, ex.Message));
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

    /// <summary>
    /// Mapea la entidad Usuario a UsuarioRespuestaGrpc (para ObtenerUsuarioPorIdAffinity).
    /// </summary>
    private static UsuariosGrpc.UsuarioRespuestaGrpc MapearUsuarioEntidadAGrpc(Usuario usuario)
    {
        return new UsuariosGrpc.UsuarioRespuestaGrpc
        {
            IdUsuario = usuario.IdUsuario.ToString(),
            Correo = usuario.Correo ?? string.Empty,
            Nombre = usuario.Nombre ?? string.Empty,
            Apellido = usuario.Apellido ?? string.Empty,
            Tipo = (int)usuario.Tipo,
            IdCompania = usuario.IdCompania.ToString(),
            EsActivo = usuario.Activo,
            FechaCreacion = usuario.FechaCreacion.ToString("o"),
            FechaModificacion = usuario.FechaModificacion.ToString("o"),
            IdAffinity = usuario.IdAffinity ?? 0,
            Documento = usuario.Documento ?? string.Empty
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
            _loggerEventGrid.Error("Lugar no encontrado", ex);
            throw new RpcException(new Status(StatusCode.NotFound, ex.Message));
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener lugar por ID", ex);
            throw new RpcException(new Status(StatusCode.Internal, ex.Message));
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
            _loggerEventGrid.Error("Zona no encontrada", ex);
            throw new RpcException(new Status(StatusCode.NotFound, ex.Message));
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener zona por ID", ex);
            throw new RpcException(new Status(StatusCode.Internal, ex.Message));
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
                EsUltimoNivel = resultado.EsUltimoNivel,
                IgnorarZonificacion = resultado.IgnorarZonificacion
            };
            respuesta.IdsZonasVisibles.AddRange(resultado.IdsZonasVisibles.Select(g => g.ToString()));
            // Enviar siempre la lista de lugares visibles (aunque vacía) para que Ventas aplique el filtro por lugar de forma consistente
            if (resultado.IdsLugaresVisibles != null)
            {
                respuesta.IdsLugaresVisibles.AddRange(resultado.IdsLugaresVisibles.Select(g => g.ToString()));
            }

            if (resultado.IgnorarZonificacion && resultado.IdsTenantsVentasJerarquia != null)
            {
                respuesta.IdsTenantsVentasJerarquia.AddRange(resultado.IdsTenantsVentasJerarquia.Select(g => g.ToString()));
            }

            return respuesta;
        }
        catch (Exception ex)
        {
            throw new RpcException(new Status(StatusCode.Internal, ex.Message));
        }
    }

    /// <inheritdoc />
    public override async Task<UsuariosGrpc.ObtenerIdsLugaresIncluyendoHijosRespuesta> ObtenerIdsLugaresIncluyendoHijos(
        UsuariosGrpc.ObtenerIdsLugaresIncluyendoHijosSolicitud request,
        ServerCallContext context)
    {
        if (!Guid.TryParse(request.IdLugar, out var idLugar))
        {
            return new UsuariosGrpc.ObtenerIdsLugaresIncluyendoHijosRespuesta();
        }

        Guid? idCompania = null;
        if (!string.IsNullOrWhiteSpace(request.IdCompania) && Guid.TryParse(request.IdCompania, out var idCompaniaParsed))
        {
            idCompania = idCompaniaParsed;
        }

        var ids = await _obtenerIdsLugaresIncluyendoHijosCasoDeUso.EjecutarAsync(idLugar, idCompania, context.CancellationToken);
        var respuesta = new UsuariosGrpc.ObtenerIdsLugaresIncluyendoHijosRespuesta();
        respuesta.IdsLugares.AddRange(ids.Select(g => g.ToString()));
        return respuesta;
    }

    /// <inheritdoc />
    public override async Task<UsuariosGrpc.FiltrarUsuariosPorCompaniaYZonificacionRespuesta> FiltrarUsuariosPorCompaniaYZonificacion(
        UsuariosGrpc.FiltrarUsuariosPorCompaniaYZonificacionSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (!Guid.TryParse(request.IdTenant, out var idTenant))
            {
                return new UsuariosGrpc.FiltrarUsuariosPorCompaniaYZonificacionRespuesta();
            }

            var idLugares = request.IdsLugares
                .Select(id => Guid.TryParse(id, out var g) ? g : (Guid?)null)
                .Where(g => g.HasValue && g.Value != Guid.Empty)
                .Select(g => g!.Value)
                .ToList();

            var resultado = await _filtrarUsuariosPorCompaniaYZonificacionCasoDeUso.EjecutarAsync(
                idTenant,
                idLugares,
                context.CancellationToken);

            var respuesta = new UsuariosGrpc.FiltrarUsuariosPorCompaniaYZonificacionRespuesta();
            respuesta.IdsLugares.AddRange(resultado.IdsLugares.Select(g => g.ToString()));
            return respuesta;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al filtrar usuarios por compañía y zonificación", ex);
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
