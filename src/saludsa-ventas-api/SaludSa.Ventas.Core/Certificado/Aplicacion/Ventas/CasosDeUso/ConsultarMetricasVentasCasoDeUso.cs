using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Contratos;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para consultar las métricas de ventas del vendedor
/// </summary>
public class ConsultarMetricasVentasCasoDeUso : IConsultarMetricasVentasCasoDeUso
{
    private readonly IVentaRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    // Meta mensual por defecto (puede venir de configuración o base de datos)
    private const int META_MENSUAL_DEFAULT = 30;

    public ConsultarMetricasVentasCasoDeUso(
        IVentaRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta de métricas de ventas para un vendedor
    /// </summary>
    public async Task<MetricasVentasDto> EjecutarAsync(
        Guid idVendedor,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var ahora = DateTime.UtcNow;
            
            // Calcular rangos de fechas
            var inicioDelDia = ahora.Date;
            var finDelDia = inicioDelDia.AddDays(1).AddTicks(-1);
            
            // Inicio de la semana (lunes)
            var diasDesdeInicioSemana = ((int)ahora.DayOfWeek + 6) % 7; // Lunes = 0
            var inicioSemana = ahora.Date.AddDays(-diasDesdeInicioSemana);
            var finSemana = inicioSemana.AddDays(7).AddTicks(-1);
            
            // Inicio del mes
            var inicioMes = new DateTime(ahora.Year, ahora.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var finMes = inicioMes.AddMonths(1).AddTicks(-1);

            // Consultar conteos secuencialmente (DbContext no es thread-safe)
            var ventasDelDia = await _repositorio.ContarVentasCompletadasAsync(
                idVendedor, inicioDelDia, finDelDia, cancellationToken);
            
            var ventasSemana = await _repositorio.ContarVentasCompletadasAsync(
                idVendedor, inicioSemana, finSemana, cancellationToken);
            
            var ventasMes = await _repositorio.ContarVentasCompletadasAsync(
                idVendedor, inicioMes, finMes, cancellationToken);

            return new MetricasVentasDto(
                VentasDelDia: ventasDelDia,
                VentasDeLaSemana: ventasSemana,
                VentasDelMes: ventasMes,
                MetaMensual: META_MENSUAL_DEFAULT
            );
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar métricas de ventas",
                ex,
                new Dictionary<string, string>
                {
                    { "IdVendedor", idVendedor.ToString() },
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }
}
