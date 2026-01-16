using Reportes.Aplicacion.CasosDeUso;
using Reportes.Aplicacion.CasosUso;

namespace Reportes.Aplicacion.Servicios;

/// <summary>
/// Agrupa los casos de uso de reportes para reducir el número de parámetros en el constructor del controlador
/// Esta clase sigue el patrón de agrupación de dependencias para cumplir con la regla S107 (máximo 7 parámetros)
/// </summary>
public class ReporteCasosDeUsoAgrupados
{
    public ConsultarVentasCasoDeUso ConsultarVentas { get; }
    public ConsultarTotalesCasoDeUso ConsultarTotales { get; }
    public ConsultarCancelacionesCasoDeUso ConsultarCancelaciones { get; }
    public ObtenerFiltrosVentasDesempenoCasoDeUso ObtenerFiltrosDesempeno { get; }
    public ConsultarVentasDesempenoCasoDeUso ConsultarVentasDesempeno { get; }
    public ObtenerFiltrosCuotasCobradasCasoDeUso ObtenerFiltrosCuotasCobradas { get; }
    public ConsultarCuotasCobradasCasoDeUso ConsultarCuotasCobradas { get; }
    public ObtenerFiltrosAlertasCasoDeUso ObtenerFiltrosAlertas { get; }
    public ConsultarAlertasReventasCasoDeUso ConsultarAlertasReventas { get; }
    public ConsultarAlertasCancelacionesCuota01CasoDeUso ConsultarAlertasCancelacionesCuota01 { get; }
    public ConsultarAlertasCancelacionesVendedorCasoDeUso ConsultarAlertasCancelacionesVendedor { get; }
    public ConsultarAlertasDevolucionesCasoDeUso ConsultarAlertasDevoluciones { get; }

    public ReporteCasosDeUsoAgrupados(
        ConsultarVentasCasoDeUso consultarVentas,
        ConsultarTotalesCasoDeUso consultarTotales,
        ConsultarCancelacionesCasoDeUso consultarCancelaciones,
        ObtenerFiltrosVentasDesempenoCasoDeUso obtenerFiltrosDesempeno,
        ConsultarVentasDesempenoCasoDeUso consultarVentasDesempeno,
        ObtenerFiltrosCuotasCobradasCasoDeUso obtenerFiltrosCuotasCobradas,
        ConsultarCuotasCobradasCasoDeUso consultarCuotasCobradas,
        ObtenerFiltrosAlertasCasoDeUso obtenerFiltrosAlertas,
        ConsultarAlertasReventasCasoDeUso consultarAlertasReventas,
        ConsultarAlertasCancelacionesCuota01CasoDeUso consultarAlertasCancelacionesCuota01,
        ConsultarAlertasCancelacionesVendedorCasoDeUso consultarAlertasCancelacionesVendedor,
        ConsultarAlertasDevolucionesCasoDeUso consultarAlertasDevoluciones)
    {
        ConsultarVentas = consultarVentas ?? throw new ArgumentNullException(nameof(consultarVentas));
        ConsultarTotales = consultarTotales ?? throw new ArgumentNullException(nameof(consultarTotales));
        ConsultarCancelaciones = consultarCancelaciones ?? throw new ArgumentNullException(nameof(consultarCancelaciones));
        ObtenerFiltrosDesempeno = obtenerFiltrosDesempeno ?? throw new ArgumentNullException(nameof(obtenerFiltrosDesempeno));
        ConsultarVentasDesempeno = consultarVentasDesempeno ?? throw new ArgumentNullException(nameof(consultarVentasDesempeno));
        ObtenerFiltrosCuotasCobradas = obtenerFiltrosCuotasCobradas ?? throw new ArgumentNullException(nameof(obtenerFiltrosCuotasCobradas));
        ConsultarCuotasCobradas = consultarCuotasCobradas ?? throw new ArgumentNullException(nameof(consultarCuotasCobradas));
        ObtenerFiltrosAlertas = obtenerFiltrosAlertas ?? throw new ArgumentNullException(nameof(obtenerFiltrosAlertas));
        ConsultarAlertasReventas = consultarAlertasReventas ?? throw new ArgumentNullException(nameof(consultarAlertasReventas));
        ConsultarAlertasCancelacionesCuota01 = consultarAlertasCancelacionesCuota01 ?? throw new ArgumentNullException(nameof(consultarAlertasCancelacionesCuota01));
        ConsultarAlertasCancelacionesVendedor = consultarAlertasCancelacionesVendedor ?? throw new ArgumentNullException(nameof(consultarAlertasCancelacionesVendedor));
        ConsultarAlertasDevoluciones = consultarAlertasDevoluciones ?? throw new ArgumentNullException(nameof(consultarAlertasDevoluciones));
    }
}
