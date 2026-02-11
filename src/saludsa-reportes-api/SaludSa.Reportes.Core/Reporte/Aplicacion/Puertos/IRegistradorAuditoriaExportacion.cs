namespace Reportes.Aplicacion.Puertos;

/// <summary>
/// Puerto para registrar eventos de auditoría de exportación de reportes.
/// La implementación se encarga del enriquecimiento con contexto HTTP (usuario, perfil, IP).
/// </summary>
public interface IRegistradorAuditoriaExportacion
{
    /// <summary>
    /// Genera el nombre del archivo con estructura: Rpt{TipoReporte}_{usuario}_{fecha}_{num}.xlsx
    /// </summary>
    string GenerarNombreArchivo(string nombreTipoReporte);

    /// <summary>
    /// Registra un evento de auditoría de exportación.
    /// </summary>
    Task RegistrarAsync(
        string tipoReporte,
        string? subreporte,
        object? filtros,
        string? nombreArchivo,
        long? tamanoArchivoBytes,
        int? cantidadRegistros,
        string resultadoOperacion,
        string? mensajeDetalle = null,
        CancellationToken cancellationToken = default);
}
