using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Servicios;

/// <summary>
/// Servicio para exportar ventas a Excel
/// </summary>
public interface IExportarVentasExcelServicio
{
    /// <summary>
    /// Genera un archivo Excel con las ventas filtradas
    /// </summary>
    /// <param name="ventas">Lista de ventas a exportar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Stream con el contenido del archivo Excel</returns>
    Task<Stream> GenerarExcelAsync(
        IEnumerable<VentaConClienteDto> ventas,
        CancellationToken cancellationToken = default);
}
