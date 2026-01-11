using Grpc.Core;
using Microsoft.Extensions.Logging;
using SaludSa.Seguridad.Core.ProteccionDatos.Aplicacion.Puertos;

namespace SaludSa.Seguridad.Api.Grpc;

/// <summary>
/// Implementación del servicio gRPC de Seguridad para encriptación
/// </summary>
public class SeguridadServicioGrpc : SeguridadGrpc.SeguridadGrpcBase
{
    private readonly IEncriptarDatoSensibleCasoDeUso _encriptarCasoDeUso;
    private readonly ILogger<SeguridadServicioGrpc> _logger;

    public SeguridadServicioGrpc(
        IEncriptarDatoSensibleCasoDeUso encriptarCasoDeUso,
        ILogger<SeguridadServicioGrpc> logger)
    {
        _encriptarCasoDeUso = encriptarCasoDeUso ?? throw new ArgumentNullException(nameof(encriptarCasoDeUso));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public override async Task<EncriptarRespuesta> Encriptar(
        EncriptarSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.DatoPlano))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "El dato plano es requerido"));
            }

            if (string.IsNullOrWhiteSpace(request.Proposito))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "El propósito es requerido"));
            }

            _logger.LogInformation(
                "Solicitud gRPC de encriptación recibida. Propósito: {Proposito}",
                request.Proposito);

            var datoEncriptado = await _encriptarCasoDeUso.EjecutarAsync(
                request.DatoPlano,
                request.Proposito);

            _logger.LogInformation(
                "Dato encriptado exitosamente vía gRPC. Propósito: {Proposito}",
                request.Proposito);

            return new EncriptarRespuesta
            {
                DatoEncriptado = datoEncriptado,
                Exito = true,
                Mensaje = "Dato encriptado exitosamente"
            };
        }
        catch (RpcException)
        {
            // Re-lanzar excepciones gRPC sin modificar
            throw;
        }
        catch (Exception ex)
        {
            var mensaje = $"Error al encriptar dato: {ex.Message}";
            _logger.LogError(ex, "Error al encriptar dato vía gRPC. Propósito: {Proposito}", request.Proposito);
            
            throw new RpcException(new Status(StatusCode.Internal, mensaje));
        }
    }
}