namespace SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

/// <summary>
/// Puerto para generar el nombre de archivo de exportación y registrar la descarga en la tabla DescargasReportes.
/// Llama al microservicio de Reportes vía gRPC.
/// </summary>
public interface IGenerarNombreArchivoDescargasServicio
{
    /// <summary>
    /// Genera el nombre del archivo con formato Rpt{Tipo}_{sponsor}_{usuario}_{fecha}_{secuencial}.xlsx
    /// y registra la descarga en la tabla DescargasReportes de Reportes.
    /// </summary>
    /// <param name="tipoReporte">Tipo de reporte (ej. "VentasRealizadas", "VentasPendientes").</param>
    /// <param name="nombreSponsor">Nombre del sponsor.</param>
    /// <param name="usuario">Usuario que realiza la descarga.</param>
    /// <param name="fechaDesdeFiltro">Fecha desde del filtro aplicado (opcional).</param>
    /// <param name="fechaHastaFiltro">Fecha hasta del filtro aplicado (opcional).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Nombre del archivo generado, o null si el servicio de Reportes no está configurado.</returns>
    Task<string?> GenerarNombreArchivoYRegistrarAsync(
        string tipoReporte,
        string nombreSponsor,
        string usuario,
        DateTime? fechaDesdeFiltro,
        DateTime? fechaHastaFiltro,
        CancellationToken cancellationToken = default);
}
