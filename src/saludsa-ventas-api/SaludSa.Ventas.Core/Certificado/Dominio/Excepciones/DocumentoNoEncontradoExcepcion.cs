using SaludSa.Compartido.Dominio.Excepciones;

namespace SaludSa.Ventas.Core.Certificado.Dominio.Excepciones;

/// <summary>
/// Excepción cuando no se encuentra un documento asociado a una venta
/// </summary>
public class DocumentoNoEncontradoExcepcion : ExcepcionDominio
{
    public DocumentoNoEncontradoExcepcion(Guid idVentas)
        : base($"No se encontró ningún documento PDF asociado a la venta. Verifique el ID de venta e intente nuevamente.")
    {
    }
}
