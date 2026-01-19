using Grpc.Core;
using Microsoft.Extensions.Logging;
using SaludSa.Digitalizacion.Api.Grpc;

namespace SaludSa.Digitalizacion.Api.Grpc;

/// <summary>
/// Servicio gRPC para operaciones de digitalización
/// </summary>
public class DigitalizacionServicioGrpc : DigitalizacionGrpc.DigitalizacionGrpcBase
{
    private readonly ILogger<DigitalizacionServicioGrpc> _logger;

    public DigitalizacionServicioGrpc(
        ILogger<DigitalizacionServicioGrpc> logger)
    {
        _logger = logger;
    }

    public override Task<ProcesarDocumentoRespuesta> ProcesarDocumento(
        ProcesarDocumentoSolicitud request,
        ServerCallContext context)
    {
        try
        {
            // TODO: Implementar lógica de procesamiento de documentos
            var response = new ProcesarDocumentoRespuesta
            {
                IdProcesamiento = Guid.NewGuid().ToString(),
                Estado = "Pendiente",
                Mensaje = "Documento recibido para procesamiento",
                FechaProcesamiento = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            };

            return Task.FromResult(response);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al procesar documento");
            }
            throw new RpcException(new Status(StatusCode.Internal, "Error al procesar documento"));
        }
    }

    public override Task<ObtenerEstadoProcesamientoRespuesta> ObtenerEstadoProcesamiento(
        ObtenerEstadoProcesamientoSolicitud request,
        ServerCallContext context)
    {
        try
        {
            // TODO: Implementar lógica de consulta de estado
            var response = new ObtenerEstadoProcesamientoRespuesta
            {
                IdProcesamiento = request.IdProcesamiento,
                Estado = "EnProceso",
                Mensaje = "Procesamiento en curso",
                FechaInicio = DateTimeOffset.UtcNow.AddMinutes(-5).ToUnixTimeSeconds(),
                FechaFin = 0
            };

            return Task.FromResult(response);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al obtener estado de procesamiento");
            }
            throw new RpcException(new Status(StatusCode.Internal, "Error al obtener estado de procesamiento"));
        }
    }
}
