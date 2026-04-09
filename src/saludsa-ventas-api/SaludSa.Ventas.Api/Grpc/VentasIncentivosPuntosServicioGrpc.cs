using System.Text.Json;
using Grpc.Core;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.VentasIncentivosPuntos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Api.Grpc;

/// <summary>
/// gRPC de incentivos por puntos para exportación (Reportes); delega en <see cref="IConsultarIncentivosPuntosCasoDeUso"/>.
/// </summary>
public sealed class VentasIncentivosPuntosServicioGrpc
    : global::SaludSa.Compartido.Grpc.VentasIncentivosPuntos.VentasIncentivosPuntos.VentasIncentivosPuntosBase
{
    private static readonly JsonSerializerOptions OpcionesJsonSalida = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    private static readonly JsonSerializerOptions OpcionesJsonEntrada = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IConsultarIncentivosPuntosCasoDeUso _consultarIncentivosPuntosCasoDeUso;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el servicio gRPC.
    /// </summary>
    public VentasIncentivosPuntosServicioGrpc(
        IConsultarIncentivosPuntosCasoDeUso consultarIncentivosPuntosCasoDeUso,
        ILoggerPort loggerEventGrid)
    {
        _consultarIncentivosPuntosCasoDeUso = consultarIncentivosPuntosCasoDeUso
            ?? throw new ArgumentNullException(nameof(consultarIncentivosPuntosCasoDeUso));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public override async Task<IncentivosPuntosExportacionRespuesta> ConsultarResumenPorMesParaExportacion(
        IncentivosPuntosExportacionSolicitud request,
        ServerCallContext context)
    {
        var dto = DeserializarSolicitudOrThrow(request);
        dto.Pagina = null;
        dto.TamanoPagina = null;
        NormalizarCompania(dto);

        try
        {
            var resultado = await _consultarIncentivosPuntosCasoDeUso
                .ConsultarResumenPorMesAsync(dto, context.CancellationToken)
                .ConfigureAwait(false);
            return new IncentivosPuntosExportacionRespuesta
            {
                DatosJson = JsonSerializer.Serialize(resultado.Datos, OpcionesJsonSalida)
            };
        }
        catch (Exception ex)
        {
            throw CrearRpcException(ex);
        }
    }

    /// <inheritdoc />
    public override async Task<IncentivosPuntosExportacionRespuesta> ConsultarDetalleListadoParaExportacion(
        IncentivosPuntosExportacionSolicitud request,
        ServerCallContext context)
    {
        var dto = DeserializarSolicitudOrThrow(request);
        dto.Pagina = null;
        dto.TamanoPagina = null;
        NormalizarCompania(dto);

        try
        {
            var resultado = await _consultarIncentivosPuntosCasoDeUso
                .ConsultarDetalleListadoAsync(dto, context.CancellationToken)
                .ConfigureAwait(false);
            return new IncentivosPuntosExportacionRespuesta
            {
                DatosJson = JsonSerializer.Serialize(resultado.Datos, OpcionesJsonSalida)
            };
        }
        catch (Exception ex)
        {
            throw CrearRpcException(ex);
        }
    }

    /// <inheritdoc />
    public override async Task<IncentivosPuntosExportacionRespuesta> ConsultarDetallePorPersonaParaExportacion(
        IncentivosPuntosExportacionSolicitud request,
        ServerCallContext context)
    {
        var dto = DeserializarSolicitudOrThrow(request);
        dto.Pagina = null;
        dto.TamanoPagina = null;
        NormalizarCompania(dto);

        try
        {
            var resultado = await _consultarIncentivosPuntosCasoDeUso
                .ConsultarDetallePorPersonaAsync(dto, context.CancellationToken)
                .ConfigureAwait(false);
            return new IncentivosPuntosExportacionRespuesta
            {
                DatosJson = JsonSerializer.Serialize(resultado.Datos, OpcionesJsonSalida)
            };
        }
        catch (Exception ex)
        {
            throw CrearRpcException(ex);
        }
    }

    private ConsultarIncentivosPuntosSolicitudDto DeserializarSolicitudOrThrow(IncentivosPuntosExportacionSolicitud request)
    {
        var json = request.SolicitudJson?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(json))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "solicitud_json es requerido."));
        }

        try
        {
            return JsonSerializer.Deserialize<ConsultarIncentivosPuntosSolicitudDto>(json, OpcionesJsonEntrada)
                   ?? new ConsultarIncentivosPuntosSolicitudDto();
        }
        catch (JsonException ex)
        {
            _loggerEventGrid.Error("gRPC incentivos por puntos: solicitud_json inválido", ex);
            throw new RpcException(new Status(StatusCode.InvalidArgument, "solicitud_json no es JSON válido para incentivos por puntos."));
        }
    }

    private static void NormalizarCompania(ConsultarIncentivosPuntosSolicitudDto dto)
    {
        if (string.IsNullOrEmpty(dto.IdCompania))
        {
            dto.IdCompania = dto.CompaniaId;
        }

        if (string.IsNullOrEmpty(dto.CompaniaId) && !string.IsNullOrEmpty(dto.IdCompania))
        {
            dto.CompaniaId = dto.IdCompania;
        }
    }

    private RpcException CrearRpcException(Exception ex)
    {
        if (ex is RpcException rpc)
        {
            return new RpcException(rpc.Status);
        }

        var mensajeLog = ex switch
        {
            ValidacionDominioException => "gRPC incentivos por puntos: validación dominio",
            InvalidOperationException => "gRPC incentivos por puntos: validación",
            UnauthorizedAccessException => "gRPC incentivos por puntos: no autorizado",
            _ => "gRPC incentivos por puntos"
        };
        _loggerEventGrid.Error(mensajeLog, ex);

        return new RpcException(ex switch
        {
            ValidacionDominioException v => new Status(StatusCode.InvalidArgument, v.Message),
            InvalidOperationException i => new Status(StatusCode.InvalidArgument, i.Message),
            UnauthorizedAccessException u => new Status(StatusCode.PermissionDenied, u.Message),
            _ => new Status(StatusCode.Internal, "Error al consultar incentivos por puntos.")
        });
    }
}
