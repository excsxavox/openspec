using SaludSa.Compartido.Dominio.Excepciones;

namespace SaludSa.Ventas.Core.Certificado.Dominio.Excepciones;

/// <summary>
/// Excepción cuando no se encuentra un documento asociado a una venta o por ID de documento.
/// </summary>
public class DocumentoNoEncontradoException : DominioException
{
    /// <summary>
    /// Inicializa una nueva instancia con el ID de venta.
    /// </summary>
    public DocumentoNoEncontradoException(Guid idVentas)
        : base($"No se encontró ningún documento PDF asociado a la venta. Verifique el ID de venta e intente nuevamente.")
    {
    }

    /// <summary>
    /// Inicializa una nueva instancia con el ID del documento (para descarga por idDocumento).
    /// </summary>
    public DocumentoNoEncontradoException(Guid idDocumento, bool porIdDocumento)
        : base($"No se encontró el documento con ID {idDocumento} o no tiene archivo disponible para descarga.")
    {
    }
}
