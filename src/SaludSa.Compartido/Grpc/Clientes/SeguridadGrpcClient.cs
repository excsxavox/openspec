using Grpc.Core;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.Seguridad;
using SaludSa.Compartido.Logging.Abstractions;
using System.Collections.Generic;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Implementación del cliente gRPC para consumir el servicio de Seguridad
/// Actúa como adaptador puro: traduce llamadas gRPC a métodos simples sin lógica de negocio
/// </summary>
public class SeguridadGrpcClient : ISeguridadGrpcClient
{
    private const string MensajePropositoVacio = "El propósito no puede estar vacío";
    private const string MensajeDatoPlanoVacio = "El dato plano no puede estar vacío";
    private const string MensajeDatoEncriptadoVacio = "El dato encriptado no puede estar vacío";
    private const string MensajeDatoCifradoRSAVacio = "El dato cifrado RSA no puede estar vacío";
    
    private readonly SeguridadGrpc.SeguridadGrpcClient _cliente;
    private readonly ILoggerPort _loggerEventGrid;

    // Constantes para claves de logging repetidas (S1192)
    private static class ClavesLogging
    {
        public const string ClaveProposito = "Proposito";
        public const string ClaveStatus = "Status";
    }

    public SeguridadGrpcClient(
        SeguridadGrpc.SeguridadGrpcClient cliente,
        ILoggerPort loggerEventGrid)
    {
        _cliente = cliente ?? throw new ArgumentNullException(nameof(cliente));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<string> EncriptarAsync(
        string datoPlano, 
        string proposito, 
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(datoPlano))
        {
            throw new ArgumentException(MensajeDatoPlanoVacio, nameof(datoPlano));
        }

        if (string.IsNullOrWhiteSpace(proposito))
        {
            throw new ArgumentException(MensajePropositoVacio, nameof(proposito));
        }

        try
        {
            var solicitud = new EncriptarSolicitud
            {
                DatoPlano = datoPlano,
                Proposito = proposito
            };

            var respuesta = await _cliente.EncriptarAsync(solicitud, cancellationToken: cancellationToken);

            if (!respuesta.Exito)
            {
                var mensajeError = $"Error al encriptar dato: {respuesta.Mensaje}";
                throw new InvalidOperationException(mensajeError);
            }

            return respuesta.DatoEncriptado ?? throw new InvalidOperationException(
                "El servicio de seguridad retornó éxito pero el dato encriptado está vacío");
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error("Error gRPC al encriptar dato", ex, new Dictionary<string, string>
            {
                { ClavesLogging.ClaveProposito, proposito },
                { ClavesLogging.ClaveStatus, ex.StatusCode.ToString() }
            });
            throw new ErrorOperacionException(
                $"Error gRPC al encriptar dato ({ex.StatusCode}): {ex.Status.Detail ?? ex.Message}",
                ex);
        }
    }

    /// <inheritdoc />
    public async Task<string> DesencriptarAsync(
        string datoEncriptado, 
        string proposito, 
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(datoEncriptado))
        {
            throw new ArgumentException(MensajeDatoEncriptadoVacio, nameof(datoEncriptado));
        }

        if (string.IsNullOrWhiteSpace(proposito))
        {
            throw new ArgumentException(MensajePropositoVacio, nameof(proposito));
        }

        try
        {
            var solicitud = new DesencriptarSolicitud
            {
                DatoEncriptado = datoEncriptado,
                Proposito = proposito
            };

            var respuesta = await _cliente.DesencriptarAsync(solicitud, cancellationToken: cancellationToken);

            if (!respuesta.Exito)
            {
                var mensajeError = $"Error al desencriptar dato: {respuesta.Mensaje}";
                throw new InvalidOperationException(mensajeError);
            }

            return respuesta.DatoPlano;
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error("Error gRPC al desencriptar dato", ex, new Dictionary<string, string>
            {
                { ClavesLogging.ClaveProposito, proposito },
                { ClavesLogging.ClaveStatus, ex.StatusCode.ToString() }
            });
            throw new ErrorOperacionException(
                $"Error gRPC al desencriptar dato ({ex.StatusCode}): {ex.Status.Detail ?? ex.Message}",
                ex);
        }
    }

    /// <inheritdoc />
    public async Task<string> ObtenerClavePublicaRSAAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var solicitud = new ObtenerClavePublicaRSASolicitud();

            var respuesta = await _cliente.ObtenerClavePublicaRSAAsync(solicitud, cancellationToken: cancellationToken);

            if (!respuesta.Exito)
            {
                var mensajeError = $"Error al obtener clave pública RSA: {respuesta.Mensaje}";
                throw new InvalidOperationException(mensajeError);
            }

            return respuesta.ClavePublica ?? throw new InvalidOperationException(
                "El servicio de seguridad retornó éxito pero la clave pública está vacía");
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error("Error gRPC al obtener clave pública RSA", ex, new Dictionary<string, string>
            {
                { ClavesLogging.ClaveStatus, ex.StatusCode.ToString() }
            });
            throw new ErrorOperacionException(
                $"Error gRPC al obtener clave pública RSA ({ex.StatusCode}): {ex.Status.Detail ?? ex.Message}",
                ex);
        }
    }

    /// <inheritdoc />
    public async Task<string> DesencriptarRSAAsync(
        string datoCifradoRSA,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(datoCifradoRSA))
        {
            throw new ArgumentException(MensajeDatoCifradoRSAVacio, nameof(datoCifradoRSA));
        }

        try
        {
            var solicitud = new DesencriptarRSASolicitud
            {
                DatoCifradoRsa = datoCifradoRSA
            };

            var respuesta = await _cliente.DesencriptarRSAAsync(solicitud, cancellationToken: cancellationToken);

            if (!respuesta.Exito)
            {
                var mensajeError = $"Error al desencriptar dato con RSA: {respuesta.Mensaje}";
                throw new InvalidOperationException(mensajeError);
            }

            return respuesta.DatoPlano ?? throw new InvalidOperationException(
                "El servicio de seguridad retornó éxito pero el dato desencriptado está vacío");
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error("Error gRPC al desencriptar dato con RSA", ex, new Dictionary<string, string>
            {
                { ClavesLogging.ClaveStatus, ex.StatusCode.ToString() }
            });
            throw new ErrorOperacionException(
                $"Error gRPC al desencriptar dato con RSA ({ex.StatusCode}): {ex.Status.Detail ?? ex.Message}",
                ex);
        }
    }
}
