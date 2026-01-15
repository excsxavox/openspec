using Grpc.Core;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Grpc.Seguridad;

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
    private readonly ILogger<SeguridadGrpcClient> _logger;

    public SeguridadGrpcClient(
        SeguridadGrpc.SeguridadGrpcClient cliente,
        ILogger<SeguridadGrpcClient> logger)
    {
        _cliente = cliente ?? throw new ArgumentNullException(nameof(cliente));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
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

        _logger.LogInformation(
            "Llamando a Seguridad.Service gRPC: Encriptar. Propósito: {Proposito}", 
            proposito);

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
                _logger.LogError(mensajeError);
                throw new InvalidOperationException(mensajeError);
            }

            _logger.LogInformation(
                "Dato encriptado exitosamente. Propósito: {Proposito}, Longitud: {Longitud}", 
                proposito, 
                respuesta.DatoEncriptado?.Length ?? 0);

            return respuesta.DatoEncriptado ?? throw new InvalidOperationException(
                "El servicio de seguridad retornó éxito pero el dato encriptado está vacío");
        }
        catch (RpcException ex)
        {
            _logger.LogError(ex, 
                "Error gRPC al encriptar dato. Propósito: {Proposito}, Status: {Status}", 
                proposito, 
                ex.StatusCode);
            throw;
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
            throw new ArgumentException("El dato encriptado no puede estar vacío", nameof(datoEncriptado));
        }

        if (string.IsNullOrWhiteSpace(proposito))
        {
            throw new ArgumentException("El propósito no puede estar vacío", nameof(proposito));
        }

        _logger.LogInformation(
            "Llamando a Seguridad.Service gRPC: Desencriptar. Propósito: {Proposito}", 
            proposito);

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
                _logger.LogError(mensajeError);
                throw new InvalidOperationException(mensajeError);
            }

            _logger.LogInformation(
                "Dato desencriptado exitosamente. Propósito: {Proposito}", 
                proposito);

            return respuesta.DatoPlano;
        }
        catch (RpcException ex)
        {
            _logger.LogError(ex, 
                "Error gRPC al desencriptar dato. Propósito: {Proposito}, Status: {Status}", 
                proposito, 
                ex.StatusCode);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<string> ObtenerClavePublicaRSAAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Llamando a Seguridad.Service gRPC: ObtenerClavePublicaRSA");

        try
        {
            var solicitud = new ObtenerClavePublicaRSASolicitud();

            var respuesta = await _cliente.ObtenerClavePublicaRSAAsync(solicitud, cancellationToken: cancellationToken);

            if (!respuesta.Exito)
            {
                var mensajeError = $"Error al obtener clave pública RSA: {respuesta.Mensaje}";
                _logger.LogError(mensajeError);
                throw new InvalidOperationException(mensajeError);
            }

            _logger.LogInformation(
                "Clave pública RSA obtenida exitosamente. Formato: {Formato}, Algoritmo: {Algoritmo}, Tamaño: {TamanoClave}",
                respuesta.Formato,
                respuesta.Algoritmo,
                respuesta.TamanoClave);

            return respuesta.ClavePublica ?? throw new InvalidOperationException(
                "El servicio de seguridad retornó éxito pero la clave pública está vacía");
        }
        catch (RpcException ex)
        {
            _logger.LogError(ex,
                "Error gRPC al obtener clave pública RSA. Status: {Status}",
                ex.StatusCode);
            throw;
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

        _logger.LogInformation("Llamando a Seguridad.Service gRPC: DesencriptarRSA");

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
                _logger.LogError(mensajeError);
                throw new InvalidOperationException(mensajeError);
            }

            _logger.LogInformation("Dato desencriptado con RSA exitosamente");

            return respuesta.DatoPlano ?? throw new InvalidOperationException(
                "El servicio de seguridad retornó éxito pero el dato desencriptado está vacío");
        }
        catch (RpcException ex)
        {
            _logger.LogError(ex,
                "Error gRPC al desencriptar dato con RSA. Status: {Status}",
                ex.StatusCode);
            throw;
        }
    }
}
