using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Constantes;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso que arma la respuesta del dashboard de métricas de ventas según el perfil del usuario.
/// Las métricas día/semana/mes son reales y, para perfil gerente, se calcula el bloque extendido con datos de zonificación y ventas.
/// </summary>
public class ConsultarMetricasVentasDashboardCasoDeUso
{
    private const int META_PUNTOS_TOTALES_DIGITALIZADOS_COBRADOS_DEFAULT = 120;

    private readonly ConsultarMetricasVentasCasoDeUso _consultarMetricasBase;
    private readonly IResolvedorPerfilMetricasVentas _resolvedorPerfil;
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IZonificacionVentaRepositorio _zonificacionVentaRepositorio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa una nueva instancia del caso de uso.
    /// </summary>
    public ConsultarMetricasVentasDashboardCasoDeUso(
        ConsultarMetricasVentasCasoDeUso consultarMetricasBase,
        IResolvedorPerfilMetricasVentas resolvedorPerfil,
        IVentaRepositorio ventaRepositorio,
        IZonificacionVentaRepositorio zonificacionVentaRepositorio,
        ILoggerPort loggerEventGrid)
    {
        _consultarMetricasBase = consultarMetricasBase ?? throw new ArgumentNullException(nameof(consultarMetricasBase));
        _resolvedorPerfil = resolvedorPerfil ?? throw new ArgumentNullException(nameof(resolvedorPerfil));
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _zonificacionVentaRepositorio = zonificacionVentaRepositorio ?? throw new ArgumentNullException(nameof(zonificacionVentaRepositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la consulta de métricas del dashboard para el vendedor autenticado y los códigos de componente recibidos.
    /// </summary>
    public async Task<MetricasVentasDashboardDto> EjecutarAsync(
        Guid idVendedor,
        Guid idCompania,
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
                    Gerente: await CrearMetricasGerenteRealesAsync(
                        idCompania,
                        idVendedor,
                        baseMetricas.VentasDelMes,
                        cancellationToken).ConfigureAwait(false)),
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

    /// <summary>
    /// Construye las métricas reales del bloque gerente usando ventas del equipo zonificado y ventas propias del gerente.
    /// </summary>
    private async Task<MetricasVentasGerenteDto> CrearMetricasGerenteRealesAsync(
        Guid idCompania,
        Guid idGerente,
        int ventasMensualesPropias,
        CancellationToken cancellationToken)
    {
        var primerDiaMes = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var zonificaciones = await _zonificacionVentaRepositorio
            .ObtenerPorUsuarioAsync(idGerente, idCompania, cancellationToken)
            .ConfigureAwait(false);
        var idsLugar = zonificaciones
            .Where(z => z.Activo && z.IdLugar != Guid.Empty)
            .Select(z => z.IdLugar)
            .Distinct()
            .ToList();
        if (idsLugar.Count == 0)
        {
            return new MetricasVentasGerenteDto(
                VentasMensualesAgencia: 0,
                VentasDigitalizadasCobradasAgencia: 0,
                VentasMensualesPropias: ventasMensualesPropias,
                VentasDigitalizadasCobradasPropias: 0,
                PuntosTotalesDigitalizadosCobrados: 0,
                MetaPuntosTotalesDigitalizadosCobrados: META_PUNTOS_TOTALES_DIGITALIZADOS_COBRADOS_DEFAULT);
        }

        var ventasMensualesAgencia = await _ventaRepositorio
            .ContarVentasCompletadasConContratoAffinityPorLugaresYMesAsync(idCompania, idsLugar, primerDiaMes, cancellationToken)
            .ConfigureAwait(false);
        var ventasDigitalizadasCobradasAgencia = await _ventaRepositorio
            .ContarVentasCompletadasConAffinityYPrimeraCuotaCubPagadaEnMesPorLugaresAsync(idCompania, idsLugar, primerDiaMes, cancellationToken)
            .ConfigureAwait(false);
        var ventasDigitalizadasCobradasPropias = await _ventaRepositorio
            .ContarVentasCompletadasConAffinityYPrimeraCuotaCubPagadaEnMesPorVendedorAsync(idCompania, idGerente, primerDiaMes, cancellationToken)
            .ConfigureAwait(false);

        return new MetricasVentasGerenteDto(
            VentasMensualesAgencia: ventasMensualesAgencia,
            VentasDigitalizadasCobradasAgencia: ventasDigitalizadasCobradasAgencia,
            VentasMensualesPropias: ventasMensualesPropias,
            VentasDigitalizadasCobradasPropias: ventasDigitalizadasCobradasPropias,
            PuntosTotalesDigitalizadosCobrados: ventasDigitalizadasCobradasAgencia,
            MetaPuntosTotalesDigitalizadosCobrados: META_PUNTOS_TOTALES_DIGITALIZADOS_COBRADOS_DEFAULT);
    }
}
