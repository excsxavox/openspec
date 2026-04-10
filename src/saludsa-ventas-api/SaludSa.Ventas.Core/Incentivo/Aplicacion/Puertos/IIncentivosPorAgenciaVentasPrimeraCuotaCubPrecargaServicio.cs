using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

/// <summary>
/// Precarga en el contexto: por defecto CUB primera cuota, distribución por zona, certificados en documentos y métricas Affinity;
/// si la solicitud indica excluir CUB, solo resolución de lugares (zonificación) y métricas de ventas completadas con contrato Affinity.
/// Reutiliza la resolución de compañía alineada con <see cref="SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers.IncentivosPorAgenciaIdCompaniaConsultaResolutor"/>.
/// </summary>
public interface IIncentivosPorAgenciaVentasPrimeraCuotaCubPrecargaServicio
{
    /// <summary>
    /// Resuelve IdCompania para consulta de ventas, filtra lugares y rellena
    /// <see cref="ConsultaIncentivosPorAgenciaContextoConstruccion.VentasPrimeraCuotaCubPorMesAgrupadas"/>,
    /// <see cref="ConsultaIncentivosPorAgenciaContextoConstruccion.DistribucionPrimeraCuotaCubPorZona"/> y
    /// <see cref="ConsultaIncentivosPorAgenciaContextoConstruccion.IdsVentasPrecargaCubConNumeroCertificado"/>.
    /// </summary>
    Task PrecargarAsync(
        ConsultaIncentivosPorAgenciaContextoConstruccion contexto,
        CancellationToken cancellationToken = default);
}
