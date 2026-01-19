namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Interface del cliente gRPC para consumir el servicio de Seguridad
/// </summary>
public interface ISeguridadGrpcClient
{
    /// <summary>
    /// Encripta un dato sensible usando un propósito específico
    /// </summary>
    /// <param name="datoPlano">Dato en texto plano a encriptar</param>
    /// <param name="proposito">Purpose string (ej: "SaludSa.DatosUsuario")</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Dato encriptado listo para persistir</returns>
    Task<string> EncriptarAsync(
        string datoPlano, 
        string proposito, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Desencripta un dato sensible usando un propósito específico
    /// </summary>
    /// <param name="datoEncriptado">Dato encriptado a desencriptar</param>
    /// <param name="proposito">Purpose string (debe ser el mismo usado para encriptar)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Dato desencriptado en texto plano</returns>
    Task<string> DesencriptarAsync(
        string datoEncriptado, 
        string proposito, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene la clave pública RSA para cifrado asimétrico
    /// </summary>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Clave pública RSA en formato PEM</returns>
    Task<string> ObtenerClavePublicaRSAAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Desencripta un dato cifrado con RSA usando la clave privada
    /// </summary>
    /// <param name="datoCifradoRSA">Dato cifrado con RSA (Base64)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Dato desencriptado en texto plano</returns>
    Task<string> DesencriptarRSAAsync(
        string datoCifradoRSA,
        CancellationToken cancellationToken = default);
}
