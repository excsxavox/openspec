using SaludSa.Compartido.Dominio.Excepciones;

namespace SaludSa.Ventas.Core.Certificado.Dominio.Excepciones;

/// <summary>
/// Excepción cuando el documento existe pero no se puede obtener el archivo PDF
/// </summary>
public class PdfNoDisponibleExcepcion : ExcepcionDominio
{
    public PdfNoDisponibleExcepcion()
        : base("El documento está registrado pero no se pudo obtener el archivo PDF en este momento. Intente más tarde.")
    {
    }

    public PdfNoDisponibleExcepcion(Exception innerException)
        : base(
            "El documento está registrado pero no se pudo obtener el archivo PDF en este momento. Intente más tarde.",
            innerException)
    {
    }
}
