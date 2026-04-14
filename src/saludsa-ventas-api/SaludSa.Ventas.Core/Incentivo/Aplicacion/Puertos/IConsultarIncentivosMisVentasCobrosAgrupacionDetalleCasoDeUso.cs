using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

/// <summary>
/// Detalle paginado de ventas que componen una celda de «cobros por agrupación» (misma lógica que totales y conteos),
/// reutilizando la salida ya calculada de <see cref="IConsultarIncentivosPorAgenciaCasoDeUso"/>.
/// </summary>
public interface IConsultarIncentivosMisVentasCobrosAgrupacionDetalleCasoDeUso
{
    /// <summary>
    /// Arma el detalle a partir de la salida de incentivos por agencia (sin repetir la consulta pesada).
    /// </summary>
    Task<DatosPaginados<IncentivosMisVentasCobrosAgrupacionDetalleFilaDto>> EjecutarConSalidaIncentivosPorAgenciaAsync(
        ConsultarIncentivosPorAgenciaConsultaSalidaDto salidaIncentivosPorAgencia,
        ConsultarIncentivosPorAgenciaSolicitudDto solicitudIncentivosPorAgencia,
        string codigoLinea,
        string claveMes,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);
}
