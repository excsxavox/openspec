using Grpc.Core;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Infraestructura.Servicios;
using SaludSa.Seguridad.Core.ProteccionDatos.Aplicacion.Puertos;
using SaludSa.Compartido.Logging.Abstractions;
using System.Collections.Generic;

namespace SaludSa.Seguridad.Api.Grpc;

/// <summary>
/// Implementación del servicio gRPC de Seguridad para encriptación
/// </summary>
public class SeguridadServicioGrpc : SeguridadGrpc.SeguridadGrpcBase
{
    private readonly IEncriptarDatoSensibleCasoDeUso _encriptarCasoDeUso;
    private readonly IDesencriptarDatoSensibleCasoDeUso _desencriptarCasoDeUso;
    private readonly IServicioCifradoRSA _servicioCifradoRSA;
    private readonly ILoggerPort _loggerEventGrid;

    // Constantes para claves de logging repetidas (S1192)
    private static class ClavesLogging
    {
        public const string ClaveProposito = "Proposito";
    }

    public SeguridadServicioGrpc(
        IEncriptarDatoSensibleCasoDeUso encriptarCasoDeUso,
        IDesencriptarDatoSensibleCasoDeUso desencriptarCasoDeUso,
        IServicioCifradoRSA servicioCifradoRSA,
        ILoggerPort loggerEventGrid)
    {
        _encriptarCasoDeUso = encriptarCasoDeUso ?? throw new ArgumentNullException(nameof(encriptarCasoDeUso));
        _desencriptarCasoDeUso = desencriptarCasoDeUso ?? throw new ArgumentNullException(nameof(desencriptarCasoDeUso));
        _servicioCifradoRSA = servicioCifradoRSA ?? throw new ArgumentNullException(nameof(servicioCifradoRSA));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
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

            var datoEncriptado = await _encriptarCasoDeUso.EjecutarAsync(
                request.DatoPlano,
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
            _loggerEventGrid.Error("Error al encriptar dato vía gRPC", ex, new Dictionary<string, string>
            {
                { ClavesLogging.ClaveProposito, request.Proposito }
            });
            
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

            var datoPlano = await _desencriptarCasoDeUso.EjecutarAsync(
                request.DatoEncriptado,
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
            _loggerEventGrid.Error("Error al desencriptar dato vía gRPC", ex, new Dictionary<string, string>
            {
                { ClavesLogging.ClaveProposito, request.Proposito }
            });
            
            throw new RpcException(new Status(StatusCode.Internal, mensaje));
        }
    }

    public override async Task<ObtenerClavePublicaRSARespuesta> ObtenerClavePublicaRSA(
        ObtenerClavePublicaRSASolicitud request,
        ServerCallContext context)
    {
        try
        {
            var clavePublica = await _servicioCifradoRSA.ObtenerClavePublicaAsync();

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
            _loggerEventGrid.Error("Error al obtener clave pública RSA vía gRPC", ex, new Dictionary<string, string>());
            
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

            var datoPlano = await _servicioCifradoRSA.DescifrarAsync(request.DatoCifradoRsa);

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
            _loggerEventGrid.Error("Error al desencriptar dato con RSA vía gRPC", ex, new Dictionary<string, string>());
            
            throw new RpcException(new Status(StatusCode.Internal, mensaje));
        }
    }
}