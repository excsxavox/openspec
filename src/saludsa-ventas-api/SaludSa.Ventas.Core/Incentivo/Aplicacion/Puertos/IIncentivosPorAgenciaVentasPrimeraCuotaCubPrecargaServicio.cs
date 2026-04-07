using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

/// <summary>
/// Precarga en el contexto según el flujo: internacional (CUB, distribución por zona, digitalización) o Hunter (conteo mensual
/// <c>Ventas</c> + <c>ZonificacionVenta</c> por <c>IdVendedor</c>/<c>IdUsuario</c>, sin CUB ni digitalización), reutilizando la resolución de compañía
/// alineada con <see cref="SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers.IncentivosPorAgenciaIdCompaniaConsultaResolutor"/>.
/// </summary>
public interface IIncentivosPorAgenciaVentasPrimeraCuotaCubPrecargaServicio
{
    /// <summary>
    /// Resuelve IdCompania para consulta de ventas, filtra lugares y rellena
    /// <see cref="ConsultaIncentivosPorAgenciaContextoConstruccion.VentasPrimeraCuotaCubPorMesAgrupadas"/>,
    /// <see cref="ConsultaIncentivosPorAgenciaContextoConstruccion.DistribucionPrimeraCuotaCubPorZona"/> y
    /// <see cref="ConsultaIncentivosPorAgenciaContextoConstruccion.IdsVentasPrecargaCubConCodigoDigitalizacion"/>.
    /// </summary>
    Task PrecargarAsync(
        ConsultaIncentivosPorAgenciaContextoConstruccion contexto,
        CancellationToken cancellationToken = default);
}
