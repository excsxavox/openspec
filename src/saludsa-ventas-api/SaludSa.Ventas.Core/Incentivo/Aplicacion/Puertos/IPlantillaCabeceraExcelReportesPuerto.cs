using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

/// <summary>
/// Puerto de salida hacia Reportes: obtiene un libro Excel con cabecera corporativa (sin tabla de datos).
/// </summary>
public interface IPlantillaCabeceraExcelReportesPuerto
{
    /// <summary>
    /// Solicita la plantilla; devuelve null si el cliente gRPC no está disponible o falla la llamada (se usa cabecera local).
    /// </summary>
    /// <param name="hojas">Definición de cada hoja (orden igual al libro final).</param>
    /// <param name="fechaDesde">Inicio de período para la cabecera.</param>
    /// <param name="fechaHasta">Fin de período para la cabecera.</param>
    /// <param name="sponsorId">Identificador del sponsor para logo y nombre en Reportes.</param>
    /// <param name="filtrosVertical">Pares etiqueta/valor mostrados bajo el período.</param>
    /// <param name="layoutTipoDetalleInternacional">Alineación de columnas y logos como detalle internacional.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Bytes del libro y posición de inicio del cuerpo por hoja, o null si no aplica.</returns>
    Task<PlantillaCabeceraExcelReportesResultado?> SolicitarPlantillaAsync(
        IReadOnlyList<PlantillaCabeceraExcelHojaDefinicion> hojas,
        DateTime? fechaDesde,
        DateTime? fechaHasta,
        string? sponsorId,
        IReadOnlyList<(string Etiqueta, string Valor)> filtrosVertical,
        bool layoutTipoDetalleInternacional,
        CancellationToken cancellationToken = default);
}
