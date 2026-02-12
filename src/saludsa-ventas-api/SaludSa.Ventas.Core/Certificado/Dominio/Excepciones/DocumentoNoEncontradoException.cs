using SaludSa.Compartido.Dominio.Excepciones;

namespace SaludSa.Ventas.Core.Certificado.Dominio.Excepciones;

/// <summary>
/// Excepción cuando no se encuentra un documento asociado a una venta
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
}
