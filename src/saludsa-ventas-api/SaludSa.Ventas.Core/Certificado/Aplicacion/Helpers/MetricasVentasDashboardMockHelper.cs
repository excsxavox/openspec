using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Datos de respaldo (mock) para las métricas extendidas del dashboard hasta implementar la consulta real.
/// </summary>
public static class MetricasVentasDashboardMockHelper
{
    /// <summary>
    /// Mock asesor: ventas mensuales, digitalizadas/cobradas, puntos/meta.
    /// </summary>
    public static MetricasVentasAsesorDto CrearMockAsesor() =>
        new(
            VentasMensuales: 5,
            VentasDigitalizadasCobradas: 3,
            PuntosDigitalizadosCobrados: 12,
            MetaPuntosDigitalizadosCobrados: 30);

    /// <summary>
    /// Mock gerente: agencia, propias y puntos totales.
    /// </summary>
    public static MetricasVentasGerenteDto CrearMockGerente() =>
        new(
            VentasMensualesAgencia: 48,
            VentasDigitalizadasCobradasAgencia: 45,
            VentasMensualesPropias: 2,
            VentasDigitalizadasCobradasPropias: 1,
            PuntosTotalesDigitalizadosCobrados: 94,
            MetaPuntosTotalesDigitalizadosCobrados: 120);
}
