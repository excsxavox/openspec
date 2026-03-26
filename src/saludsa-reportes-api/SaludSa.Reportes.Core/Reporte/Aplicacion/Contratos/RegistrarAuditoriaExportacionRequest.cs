namespace Reportes.Aplicacion.Contratos;

/// <summary>
/// Parámetros para registrar un evento de auditoría de exportación de reporte.
/// Agrupa los argumentos en un solo objeto para cumplir con el límite de parámetros (S107).
/// </summary>
/// <param name="TipoReporte">Tipo de reporte exportado.</param>
/// <param name="Subreporte">Subtipo de reporte si aplica.</param>
/// <param name="Filtros">Filtros aplicados en la exportación.</param>
/// <param name="NombreArchivo">Nombre del archivo generado.</param>
/// <param name="TamanoArchivoBytes">Tamaño del archivo en bytes.</param>
/// <param name="CantidadRegistros">Cantidad de registros exportados.</param>
/// <param name="ResultadoOperacion">Resultado de la operación (Exitoso, ValidacionFallida, Error).</param>
/// <param name="MensajeDetalle">Mensaje detallado en caso de error o validación fallida.</param>
public record RegistrarAuditoriaExportacionRequest(
    string TipoReporte,
    string? Subreporte,
    object? Filtros,
    string? NombreArchivo,
    long? TamanoArchivoBytes,
    int? CantidadRegistros,
    string ResultadoOperacion,
    string? MensajeDetalle = null);
