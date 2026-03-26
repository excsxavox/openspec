using SaludSa.Compartido.Grpc.Contratos;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Cliente gRPC para consumir el servicio de Documentos (PDF, etc.)
/// </summary>
public interface IDocumentosGrpcClient
{
    /// <summary>
    /// Convierte HTML a PDF
    /// Cada elemento del array de HTML será una página separada en el PDF
    /// </summary>
    /// <param name="htmlPlantillas">Array de plantillas HTML (cada una será una página)</param>
    /// <param name="nombreArchivo">Nombre sugerido para el archivo (opcional)</param>
    /// <param name="opcionesPersonalizadas">Opciones personalizadas (opcional, si no se proporcionan se usan las del appsettings.json)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Bytes del PDF generado</returns>
    Task<byte[]> ConvertirHtmlAPdfAsync(
        List<string> htmlPlantillas,
        string? nombreArchivo = null,
        OpcionesPdf? opcionesPersonalizadas = null,
        CancellationToken cancellationToken = default);
}

