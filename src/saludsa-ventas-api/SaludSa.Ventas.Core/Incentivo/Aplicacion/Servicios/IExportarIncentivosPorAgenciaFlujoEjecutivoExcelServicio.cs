using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Servicios;

/// <summary>
/// Genera un libro Excel con el resumen mensual y la tabla por agencia del flujo ejecutivo de incentivos por agencia
/// (misma información que la consulta JSON con resumen por sucursal).
/// </summary>
public interface IExportarIncentivosPorAgenciaFlujoEjecutivoExcelServicio
{
    /// <summary>
    /// Construye un archivo Excel con dos hojas: resumen por mes (y totales) y ventas realizadas por agencia con columnas dinámicas de vendedores por mes.
    /// </summary>
    /// <param name="filas">Filas de la consulta de incentivos por agencia sin paginar.</param>
    /// <param name="filtrosAplicados">Texto legible de filtros para la cabecera del reporte (opcional).</param>
    /// <param name="cabeceraReportes">Si no es null y el puerto a Reportes está configurado, se usa cabecera corporativa remota.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Flujo del libro generado; el llamador debe disponer el cierre si aplica.</returns>
    Task<Stream> GenerarExcelFlujoEjecutivoAsync(
        IReadOnlyList<FilaTablaIncentivosPorAgenciaDto> filas,
        IReadOnlyDictionary<string, string>? filtrosAplicados = null,
        ExportacionFlujoEjecutivoCabeceraReportesContextoDto? cabeceraReportes = null,
        CancellationToken cancellationToken = default);
}
