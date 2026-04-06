using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Constantes;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso que arma la respuesta del dashboard de métricas de ventas según el perfil del usuario.
/// Las métricas día/semana/mes son reales; el detalle por perfil usa mock hasta conectar helpers/repositorios reales.
/// </summary>
public class ConsultarMetricasVentasDashboardCasoDeUso
{
    private readonly ConsultarMetricasVentasCasoDeUso _consultarMetricasBase;
    private readonly IResolvedorPerfilMetricasVentas _resolvedorPerfil;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa una nueva instancia del caso de uso.
    /// </summary>
    public ConsultarMetricasVentasDashboardCasoDeUso(
        ConsultarMetricasVentasCasoDeUso consultarMetricasBase,
        IResolvedorPerfilMetricasVentas resolvedorPerfil,
        ILoggerPort loggerEventGrid)
    {
        _consultarMetricasBase = consultarMetricasBase ?? throw new ArgumentNullException(nameof(consultarMetricasBase));
        _resolvedorPerfil = resolvedorPerfil ?? throw new ArgumentNullException(nameof(resolvedorPerfil));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta de métricas del dashboard para el vendedor autenticado y los códigos de componente recibidos.
    /// </summary>
    public async Task<MetricasVentasDashboardDto> EjecutarAsync(
        Guid idVendedor,
        IReadOnlyList<string> codigosComponenteMenu,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var baseMetricas = await _consultarMetricasBase.EjecutarAsync(idVendedor, cancellationToken);
            var perfil = _resolvedorPerfil.Resolver(codigosComponenteMenu);

            return perfil switch
            {
                MetricasVentasPerfilResuelto.Gerente => new MetricasVentasDashboardDto(
                    Perfil: CodigosComponenteVentasMetricasConstantes.Gerente,
                    VentasDelDia: baseMetricas.VentasDelDia,
                    VentasDeLaSemana: baseMetricas.VentasDeLaSemana,
                    VentasDelMes: baseMetricas.VentasDelMes,
                    MetaMensual: baseMetricas.MetaMensual,
                    Asesor: null,
                    Gerente: MetricasVentasDashboardMockHelper.CrearMockGerente()),
                MetricasVentasPerfilResuelto.Vendedor => new MetricasVentasDashboardDto(
                    Perfil: CodigosComponenteVentasMetricasConstantes.Vendedor,
                    VentasDelDia: baseMetricas.VentasDelDia,
                    VentasDeLaSemana: baseMetricas.VentasDeLaSemana,
                    VentasDelMes: baseMetricas.VentasDelMes,
                    MetaMensual: baseMetricas.MetaMensual,
                    Asesor: MetricasVentasDashboardMockHelper.CrearMockAsesor(),
                    Gerente: null),
                MetricasVentasPerfilResuelto.Comisiona => new MetricasVentasDashboardDto(
                    Perfil: CodigosComponenteVentasMetricasConstantes.Comisiona,
                    VentasDelDia: baseMetricas.VentasDelDia,
                    VentasDeLaSemana: baseMetricas.VentasDeLaSemana,
                    VentasDelMes: baseMetricas.VentasDelMes,
                    MetaMensual: baseMetricas.MetaMensual,
                    Asesor: MetricasVentasDashboardMockHelper.CrearMockAsesor(),
                    Gerente: null),
                _ => new MetricasVentasDashboardDto(
                    Perfil: null,
                    VentasDelDia: baseMetricas.VentasDelDia,
                    VentasDeLaSemana: baseMetricas.VentasDeLaSemana,
                    VentasDelMes: baseMetricas.VentasDelMes,
                    MetaMensual: baseMetricas.MetaMensual,
                    Asesor: null,
                    Gerente: null)
            };
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar métricas del dashboard de ventas",
                ex,
                new Dictionary<string, string>
                {
                    { "IdVendedor", idVendedor.ToString() },
                    { "Mensaje", ex.Message }
                });
            throw new ErrorOperacionException("Error al consultar métricas del dashboard de ventas", ex);
        }
    }
}
