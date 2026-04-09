using System;
using System.Diagnostics;
using System.Globalization;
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
    private const int LimiteCaracteresMuestraJsonDiagnostico = 4000;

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

        var cronometro = Stopwatch.StartNew();
        EscribirTrazaConsolaServidor(
            $"{nameof(ConsultarResumenPorMesParaExportacion)} INICIO deadline={context.Deadline:O} cancelado={context.CancellationToken.IsCancellationRequested}");

        try
        {
            var resultado = await _consultarIncentivosPuntosCasoDeUso
                .ConsultarResumenPorMesAsync(dto, context.CancellationToken)
                .ConfigureAwait(false);
            var datosJson = JsonSerializer.Serialize(resultado.Datos, OpcionesJsonSalida);
            EscribirTrazaConsolaServidor(
                $"{nameof(ConsultarResumenPorMesParaExportacion)} OK ms={cronometro.ElapsedMilliseconds} filas={resultado.Datos.Count}");
            RegistrarDiagnosticoGrpcExportacion(nameof(ConsultarResumenPorMesParaExportacion), resultado.Datos.Count, datosJson);
            return new IncentivosPuntosExportacionRespuesta { DatosJson = datosJson };
        }
        catch (Exception ex)
        {
            EscribirTrazaConsolaServidor(
                $"{nameof(ConsultarResumenPorMesParaExportacion)} FALLO ms={cronometro.ElapsedMilliseconds} tipo={ex.GetType().Name} msg={ex.Message}");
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

        var cronometroListado = Stopwatch.StartNew();
        EscribirTrazaConsolaServidor(
            $"{nameof(ConsultarDetalleListadoParaExportacion)} INICIO deadline={context.Deadline:O} cancelado={context.CancellationToken.IsCancellationRequested}");

        try
        {
            var resultado = await _consultarIncentivosPuntosCasoDeUso
                .ConsultarDetalleListadoAsync(dto, context.CancellationToken)
                .ConfigureAwait(false);
            var datosJson = JsonSerializer.Serialize(resultado.Datos, OpcionesJsonSalida);
            EscribirTrazaConsolaServidor(
                $"{nameof(ConsultarDetalleListadoParaExportacion)} OK ms={cronometroListado.ElapsedMilliseconds} filas={resultado.Datos.Count}");
            RegistrarDiagnosticoGrpcExportacion(nameof(ConsultarDetalleListadoParaExportacion), resultado.Datos.Count, datosJson);
            return new IncentivosPuntosExportacionRespuesta { DatosJson = datosJson };
        }
        catch (Exception ex)
        {
            EscribirTrazaConsolaServidor(
                $"{nameof(ConsultarDetalleListadoParaExportacion)} FALLO ms={cronometroListado.ElapsedMilliseconds} tipo={ex.GetType().Name} msg={ex.Message}");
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

        var cronometroPersona = Stopwatch.StartNew();
        EscribirTrazaConsolaServidor(
            $"{nameof(ConsultarDetallePorPersonaParaExportacion)} INICIO deadline={context.Deadline:O} cancelado={context.CancellationToken.IsCancellationRequested} muestraSolicitud={RecortarParaConsola(request.SolicitudJson, 200)}");

        try
        {
            var resultado = await _consultarIncentivosPuntosCasoDeUso
                .ConsultarDetallePorPersonaAsync(dto, context.CancellationToken)
                .ConfigureAwait(false);
            var datosJson = JsonSerializer.Serialize(resultado.Datos, OpcionesJsonSalida);
            EscribirTrazaConsolaServidor(
                $"{nameof(ConsultarDetallePorPersonaParaExportacion)} OK ms={cronometroPersona.ElapsedMilliseconds} filas={resultado.Datos.Count}");
            RegistrarDiagnosticoGrpcExportacion(nameof(ConsultarDetallePorPersonaParaExportacion), resultado.Datos.Count, datosJson);
            return new IncentivosPuntosExportacionRespuesta { DatosJson = datosJson };
        }
        catch (Exception ex)
        {
            EscribirTrazaConsolaServidor(
                $"{nameof(ConsultarDetallePorPersonaParaExportacion)} FALLO ms={cronometroPersona.ElapsedMilliseconds} tipo={ex.GetType().Name} msg={ex.Message}");
            throw CrearRpcException(ex);
        }
    }

    /// <summary>
    /// Registra en log la respuesta enviada a Reportes (tamaño y muestra truncada del JSON) para diagnóstico de integración.
    /// </summary>
    private void RegistrarDiagnosticoGrpcExportacion(string nombreOperacionGrpc, int cantidadFilas, string datosJson)
    {
        _loggerEventGrid.Info(
            "gRPC VentasIncentivosPuntos: respuesta de exportación hacia Reportes",
            new Dictionary<string, string>
            {
                ["operacion"] = nombreOperacionGrpc,
                ["cantidadFilas"] = cantidadFilas.ToString(CultureInfo.InvariantCulture),
                ["longitudDatosJson"] = datosJson.Length.ToString(CultureInfo.InvariantCulture)
            });

        if (string.IsNullOrEmpty(datosJson))
        {
            return;
        }

        var muestra = datosJson.Length <= LimiteCaracteresMuestraJsonDiagnostico
            ? datosJson
            : datosJson[..LimiteCaracteresMuestraJsonDiagnostico] + "...";
        _loggerEventGrid.Debug(
            $"gRPC VentasIncentivosPuntos muestra datos_json truncada (operación={nombreOperacionGrpc}): {muestra}");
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

    private static void EscribirTrazaConsolaServidor(string mensaje) =>
        Console.WriteLine($"{DateTime.UtcNow:yyyy-MM-ddTHH:mm:ss.fffZ} [Ventas gRPC IncentivosPuntos servidor] {mensaje}");

    private static string RecortarParaConsola(string? texto, int maximo)
    {
        if (string.IsNullOrEmpty(texto))
            return "(vacío)";
        var t = texto.Trim();
        return t.Length <= maximo ? t : t[..maximo] + "...";
    }

    private RpcException CrearRpcException(Exception ex)
    {
        if (ex is RpcException rpc)
        {
            EscribirTrazaConsolaServidor($"Creando RpcException desde RpcException anidada status={rpc.StatusCode} detail={rpc.Status.Detail}");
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
