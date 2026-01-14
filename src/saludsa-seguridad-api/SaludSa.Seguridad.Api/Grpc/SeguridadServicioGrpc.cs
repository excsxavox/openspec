using Grpc.Core;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Infraestructura.Servicios;
using SaludSa.Seguridad.Core.ProteccionDatos.Aplicacion.Puertos;

namespace SaludSa.Seguridad.Api.Grpc;

/// <summary>
/// Implementación del servicio gRPC de Seguridad para encriptación
/// </summary>
public class SeguridadServicioGrpc : SeguridadGrpc.SeguridadGrpcBase
{
    private readonly IEncriptarDatoSensibleCasoDeUso _encriptarCasoDeUso;
    private readonly IDesencriptarDatoSensibleCasoDeUso _desencriptarCasoDeUso;
    private readonly IServicioCifradoRSA _servicioCifradoRSA;
    private readonly ILogger<SeguridadServicioGrpc> _logger;

    public SeguridadServicioGrpc(
        IEncriptarDatoSensibleCasoDeUso encriptarCasoDeUso,
        IDesencriptarDatoSensibleCasoDeUso desencriptarCasoDeUso,
        IServicioCifradoRSA servicioCifradoRSA,
        ILogger<SeguridadServicioGrpc> logger)
    {
        _encriptarCasoDeUso = encriptarCasoDeUso ?? throw new ArgumentNullException(nameof(encriptarCasoDeUso));
        _desencriptarCasoDeUso = desencriptarCasoDeUso ?? throw new ArgumentNullException(nameof(desencriptarCasoDeUso));
        _servicioCifradoRSA = servicioCifradoRSA ?? throw new ArgumentNullException(nameof(servicioCifradoRSA));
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

    public override async Task<DesencriptarRespuesta> Desencriptar(
        DesencriptarSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.DatoEncriptado))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "El dato encriptado es requerido"));
            }

            if (string.IsNullOrWhiteSpace(request.Proposito))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "El propósito es requerido"));
            }

            _logger.LogInformation(
                "Solicitud gRPC de desencriptación recibida. Propósito: {Proposito}",
                request.Proposito);

            var datoPlano = await _desencriptarCasoDeUso.EjecutarAsync(
                request.DatoEncriptado,
                request.Proposito);

            _logger.LogInformation(
                "Dato desencriptado exitosamente vía gRPC. Propósito: {Proposito}",
                request.Proposito);

            return new DesencriptarRespuesta
            {
                DatoPlano = datoPlano,
                Exito = true,
                Mensaje = "Dato desencriptado exitosamente"
            };
        }
        catch (RpcException)
        {
            // Re-lanzar excepciones gRPC sin modificar
            throw;
        }
        catch (Exception ex)
        {
            var mensaje = $"Error al desencriptar dato: {ex.Message}";
            _logger.LogError(ex, "Error al desencriptar dato vía gRPC. Propósito: {Proposito}", request.Proposito);
            
            throw new RpcException(new Status(StatusCode.Internal, mensaje));
        }
    }

    public override async Task<ObtenerClavePublicaRSARespuesta> ObtenerClavePublicaRSA(
        ObtenerClavePublicaRSASolicitud request,
        ServerCallContext context)
    {
        try
        {
            _logger.LogInformation("Solicitud gRPC de clave pública RSA recibida");

            var clavePublica = await _servicioCifradoRSA.ObtenerClavePublicaAsync();

            _logger.LogInformation("Clave pública RSA obtenida exitosamente vía gRPC");

            return new ObtenerClavePublicaRSARespuesta
            {
                ClavePublica = clavePublica,
                Formato = "PEM",
                Algoritmo = "RSA",
                TamanoClave = 2048,
                Exito = true,
                Mensaje = "Clave pública RSA obtenida exitosamente"
            };
        }
        catch (RpcException)
        {
            // Re-lanzar excepciones gRPC sin modificar
            throw;
        }
        catch (Exception ex)
        {
            var mensaje = $"Error al obtener clave pública RSA: {ex.Message}";
            _logger.LogError(ex, "Error al obtener clave pública RSA vía gRPC");
            
            throw new RpcException(new Status(StatusCode.Internal, mensaje));
        }
    }

    public override async Task<DesencriptarRSARespuesta> DesencriptarRSA(
        DesencriptarRSASolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.DatoCifradoRsa))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "El dato cifrado RSA es requerido"));
            }

            _logger.LogInformation("Solicitud gRPC de desencriptación RSA recibida");

            var datoPlano = await _servicioCifradoRSA.DescifrarAsync(request.DatoCifradoRsa);

            _logger.LogInformation("Dato desencriptado con RSA exitosamente vía gRPC");

            return new DesencriptarRSARespuesta
            {
                DatoPlano = datoPlano,
                Exito = true,
                Mensaje = "Dato desencriptado con RSA exitosamente"
            };
        }
        catch (RpcException)
        {
            // Re-lanzar excepciones gRPC sin modificar
            throw;
        }
        catch (Exception ex)
        {
            var mensaje = $"Error al desencriptar dato con RSA: {ex.Message}";
            _logger.LogError(ex, "Error al desencriptar dato con RSA vía gRPC");
            
            throw new RpcException(new Status(StatusCode.Internal, mensaje));
        }
    }
}