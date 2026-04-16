using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Servicios;

/// <summary>
/// Servicio para exportar ventas a Excel
/// </summary>
public interface IExportarVentasExcelServicio
{
    /// <summary>
    /// Genera un archivo Excel con las ventas filtradas, con diseño alineado a reportes (header, colores, autofiltros, filtros aplicados, bordes).
    /// </summary>
    /// <param name="ventas">Lista de ventas a exportar</param>
    /// <param name="filtrosAplicados">Filtros usados en la consulta para mostrar en la sección "Filtros aplicados" (opcional)</param>
    /// <param name="tituloReporte">Título del reporte para el header (ej. "Reporte de Ventas", "Ventas Realizadas")</param>
    /// <param name="subtituloReporte">Subtítulo para el header (ej. nombre del sponsor como "Banco Internacional")</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Stream con el contenido del archivo Excel</returns>
    Task<Stream> GenerarExcelAsync(
        IEnumerable<VentaConClienteDto> ventas,
        IReadOnlyDictionary<string, string>? filtrosAplicados = null,
        string? tituloReporte = null,
        string? subtituloReporte = null,
        CancellationToken cancellationToken = default);
}
