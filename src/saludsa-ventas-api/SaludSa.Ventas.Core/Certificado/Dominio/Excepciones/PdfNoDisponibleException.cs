using SaludSa.Compartido.Dominio.Excepciones;

namespace SaludSa.Ventas.Core.Certificado.Dominio.Excepciones;

/// <summary>
/// Excepción cuando el documento existe pero no se puede obtener el archivo PDF
/// </summary>
public class PdfNoDisponibleException : DominioException
{
    /// <summary>
    /// Inicializa una nueva instancia sin excepción interna.
    /// </summary>
    public PdfNoDisponibleException()
        : base("El documento está registrado pero no se pudo obtener el archivo PDF en este momento. Intente más tarde.")
    {
    }

    /// <summary>
    /// Inicializa una nueva instancia con la excepción interna que causó el fallo.
    /// </summary>
    public PdfNoDisponibleException(Exception innerException)
        : base(
            "El documento está registrado pero no se pudo obtener el archivo PDF en este momento. Intente más tarde.",
            innerException)
    {
    }
}
