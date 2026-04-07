using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

/// <summary>
/// Precarga en el contexto las ventas con primera cuota CUB agrupadas por mes, la distribución por zona y los <c>IdVentas</c> con documento
/// activo y <c>CodigoDigitalizacion</c> en <c>Ventas.Documentos</c>, reutilizando la resolución de compañía alineada con
/// <see cref="SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers.IncentivosPorAgenciaIdCompaniaConsultaResolutor"/> y el helper de agrupación por mes.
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
