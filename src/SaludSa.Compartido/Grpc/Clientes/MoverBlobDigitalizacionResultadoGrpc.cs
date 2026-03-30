namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Resultado de la llamada gRPC <c>MoverBlobDigitalizacion</c> al servicio de Blob/Digitalización.
/// </summary>
/// <param name="Exito">Indica si la operación fue exitosa.</param>
/// <param name="Mensaje">Mensaje descriptivo.</param>
/// <param name="Contenedor">Contenedor usado.</param>
/// <param name="NombreBlobOrigen">Ruta del blob antes del movimiento.</param>
/// <param name="NombreBlobDestino">Ruta del blob después del movimiento.</param>
/// <param name="UriDestino">URI del blob en destino.</param>
public record MoverBlobDigitalizacionResultadoGrpc(
    bool Exito,
    string Mensaje,
    string Contenedor,
    string NombreBlobOrigen,
    string NombreBlobDestino,
    string UriDestino);
