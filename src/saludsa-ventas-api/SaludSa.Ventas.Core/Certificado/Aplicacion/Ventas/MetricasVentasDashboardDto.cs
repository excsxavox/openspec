namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Métricas extendidas del dashboard de ventas según perfil (gerente o vendedor).
/// Las propiedades <see cref="Asesor"/> y <see cref="Gerente"/> se completan según <see cref="Perfil"/>.
/// </summary>
/// <param name="Perfil">Código de perfil para la UI: GERENTE, VENDEDOR, COMISIONA o null si es <see cref="MetricasVentasPerfilResuelto.Desconocido"/>.</param>
/// <param name="VentasDelDia">Conteo real de ventas completadas del día del vendedor autenticado.</param>
/// <param name="VentasDeLaSemana">Conteo real de la semana.</param>
/// <param name="VentasDelMes">Conteo real del mes.</param>
/// <param name="MetaMensual">Meta mensual legada (contador de ventas).</param>
/// <param name="Asesor">Métricas específicas de asesor; null si no aplica.</param>
/// <param name="Gerente">Métricas específicas de gerente; null si no aplica.</param>
public record MetricasVentasDashboardDto(
    string? Perfil,
    int VentasDelDia,
    int VentasDeLaSemana,
    int VentasDelMes,
    int MetaMensual,
    MetricasVentasAsesorDto? Asesor,
    MetricasVentasGerenteDto? Gerente);

/// <summary>
/// Métricas de dashboard para perfil asesor/vendedor.
/// </summary>
/// <param name="VentasMensuales">Solo ventas (sin digitalización ni cobros).</param>
/// <param name="VentasDigitalizadasCobradas">Ventas digitalizadas y cobradas.</param>
/// <param name="PuntosDigitalizadosCobrados">Puntos del periodo.</param>
/// <param name="MetaPuntosDigitalizadosCobrados">Meta de puntos.</param>
public record MetricasVentasAsesorDto(
    int VentasMensuales,
    int VentasDigitalizadasCobradas,
    int PuntosDigitalizadosCobrados,
    int MetaPuntosDigitalizadosCobrados);

/// <summary>
/// Métricas de dashboard para gerente de agencia (agencia + propias).
/// </summary>
public record MetricasVentasGerenteDto(
    int VentasMensualesAgencia,
    int VentasDigitalizadasCobradasAgencia,
    int VentasMensualesPropias,
    int VentasDigitalizadasCobradasPropias,
    int PuntosTotalesDigitalizadosCobrados,
    int MetaPuntosTotalesDigitalizadosCobrados);
