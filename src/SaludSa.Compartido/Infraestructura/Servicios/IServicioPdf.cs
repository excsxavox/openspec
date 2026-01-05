using SaludSa.Compartido.Grpc.Contratos;

namespace SaludSa.Compartido.Infraestructura.Servicios;

/// <summary>
/// Servicio para convertir HTML a PDF
/// </summary>
public interface IServicioPdf
{
    /// <summary>
    /// Convierte HTML a PDF
    /// Cada elemento del array de HTML será una página separada en el PDF
    /// </summary>
    /// <param name="htmlPlantillas">Array de plantillas HTML (cada una será una página)</param>
    /// <param name="opciones">Opciones de configuración del PDF (opcional, si no se proporcionan se usan las del appsettings.json)</param>
    /// <param name="fechaCertificado">Fecha del certificado para usar en el footer (opcional, si no se proporciona se usa la fecha actual)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Bytes del PDF generado</returns>
    Task<byte[]> ConvertirHtmlAPdfAsync(
        List<string> htmlPlantillas,
        OpcionesPdf? opciones = null,
        DateTime? fechaCertificado = null,
        CancellationToken cancellationToken = default);
}

