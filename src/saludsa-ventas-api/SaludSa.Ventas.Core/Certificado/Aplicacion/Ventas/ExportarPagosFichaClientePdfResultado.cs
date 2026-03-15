namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Resultado del caso de uso de exportación de pagos (ficha cliente) a PDF
/// </summary>
/// <param name="Contenido">Bytes del archivo PDF generado</param>
/// <param name="NombreArchivo">Nombre sugerido para la descarga (ej. pagos-ficha-cliente-340268.pdf)</param>
public record ExportarPagosFichaClientePdfResultado(byte[] Contenido, string NombreArchivo);
