using System.Globalization;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Constantes;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso que arma la respuesta del dashboard de métricas de ventas según el perfil del usuario.
/// Las métricas día/semana/mes son reales; los bloques extendidos (gerente y asesor/vendedor) se calculan con datos de zonificación, ventas e incentivos.
/// </summary>
public class ConsultarMetricasVentasDashboardCasoDeUso : IConsultarMetricasVentasDashboardCasoDeUso
{
    private readonly IConsultarMetricasVentasCasoDeUso _consultarMetricasBase;
    private readonly IResolvedorPerfilMetricasVentas _resolvedorPerfil;
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IZonificacionVentaRepositorio _zonificacionVentaRepositorio;
    private readonly IParametrizacionIncentivoRepositorio _parametrizacionIncentivoRepositorio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa una nueva instancia del caso de uso.
    /// </summary>
    public ConsultarMetricasVentasDashboardCasoDeUso(
        IConsultarMetricasVentasCasoDeUso consultarMetricasBase,
        IResolvedorPerfilMetricasVentas resolvedorPerfil,
        IVentaRepositorio ventaRepositorio,
        IZonificacionVentaRepositorio zonificacionVentaRepositorio,
        IParametrizacionIncentivoRepositorio parametrizacionIncentivoRepositorio,
        ILoggerPort loggerEventGrid)
    {
        _consultarMetricasBase = consultarMetricasBase ?? throw new ArgumentNullException(nameof(consultarMetricasBase));
        _resolvedorPerfil = resolvedorPerfil ?? throw new ArgumentNullException(nameof(resolvedorPerfil));
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _zonificacionVentaRepositorio = zonificacionVentaRepositorio ?? throw new ArgumentNullException(nameof(zonificacionVentaRepositorio));
        _parametrizacionIncentivoRepositorio = parametrizacionIncentivoRepositorio ?? throw new ArgumentNullException(nameof(parametrizacionIncentivoRepositorio));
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
                    Asesor: await CrearMetricasAsesorRealesAsync(idCompania, idVendedor, cancellationToken)
                        .ConfigureAwait(false),
                    Gerente: null),
                MetricasVentasPerfilResuelto.Comisiona => new MetricasVentasDashboardDto(
                    Perfil: CodigosComponenteVentasMetricasConstantes.Comisiona,
                    VentasDelDia: baseMetricas.VentasDelDia,
                    VentasDeLaSemana: baseMetricas.VentasDeLaSemana,
                    VentasDelMes: baseMetricas.VentasDelMes,
                    MetaMensual: baseMetricas.MetaMensual,
                    Asesor: await CrearMetricasAsesorRealesAsync(idCompania, idVendedor, cancellationToken)
                        .ConfigureAwait(false),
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
                MetaPuntosTotalesDigitalizadosCobrados: 0);
        }

        var ventasMensualesAgencia = await _ventaRepositorio
            .ContarVentasCompletadasConContratoAffinityPorLugaresYMesAsync(
                idCompania,
                idsLugar,
                primerDiaMes,
                cancellationToken,
                excluirIdVendedor: idGerente)
            .ConfigureAwait(false);
        var ventasDigitalizadasCobradasAgencia = await _ventaRepositorio
            .ContarVentasCompletadasConAffinityYPrimeraCuotaCubPagadaEnMesPorLugaresAsync(idCompania, idsLugar, primerDiaMes, cancellationToken)
            .ConfigureAwait(false);
        var ventasDigitalizadasCobradasPropias = await _ventaRepositorio
            .ContarVentasCompletadasConAffinityYPrimeraCuotaCubPagadaEnMesPorVendedorAsync(idCompania, idGerente, primerDiaMes, cancellationToken)
            .ConfigureAwait(false);

        var finMesExclusivo = primerDiaMes.AddMonths(1);
        var filasCubMes = await _ventaRepositorio
            .ListarVentasConPrimeraCuotaCubPorRangoFechaVentaAsync(
                idCompania,
                idsLugar,
                primerDiaMes,
                finMesExclusivo.AddDays(-1),
                idVendedor: null,
                cancellationToken)
            .ConfigureAwait(false);

        var parametrosPuntos = await _parametrizacionIncentivoRepositorio
            .ObtenerParametrosPorCodigoIncentivoAsync(
                IncentivosPorAgenciaParametrizacionConstantes.CodigoIncentivo,
                idCompania,
                DateOnly.FromDateTime(primerDiaMes),
                cancellationToken)
            .ConfigureAwait(false);

        var idsVentasMes = filasCubMes
            .SelectMany(f => f.Filas)
            .Select(f => f.IdVentas)
            .Distinct()
            .ToList();
        var idsVentasConNumeroCertificado = idsVentasMes.Count == 0
            ? new HashSet<Guid>()
            : await _ventaRepositorio
                .ObtenerIdsVentasConNumeroCertificadoEnDocumentosActivosAsync(idsVentasMes, cancellationToken)
                .ConfigureAwait(false);

        var agregadosPuntos = IncentivosPorAgenciaVentasRealizadasPuntosAgregacionHelper.AgregarRubrosPuntosPorVendedorYLugar(
            filasCubMes,
            parametrosPuntos,
            idsVentasConNumeroCertificado);
        var puntosTotalesDigitalizadosCobrados = Convert.ToInt32(
            Math.Round(
                agregadosPuntos.Sum(x => x.PuntosCobrados + x.PuntosCobradosMesesAnteriores),
                MidpointRounding.AwayFromZero));

        var idPerfilGerente = zonificaciones
            .Where(z => z.Activo && z.IdPerfil.HasValue && z.IdPerfil.Value != Guid.Empty)
            .Select(z => z.IdPerfil!.Value)
            .FirstOrDefault();
        var fechaVigenciaMes = DateOnly.FromDateTime(primerDiaMes);
        var metaPuntosTotalesDigitalizadosCobrados = CalcularMetaPuntosTotalesGerenteDesdeParametrosIncentivoPorAgencia(
            parametrosPuntos,
            idPerfilGerente,
            fechaVigenciaMes);

        return new MetricasVentasGerenteDto(
            VentasMensualesAgencia: ventasMensualesAgencia,
            VentasDigitalizadasCobradasAgencia: ventasDigitalizadasCobradasAgencia,
            VentasMensualesPropias: ventasMensualesPropias,
            VentasDigitalizadasCobradasPropias: ventasDigitalizadasCobradasPropias,
            PuntosTotalesDigitalizadosCobrados: puntosTotalesDigitalizadosCobrados,
            MetaPuntosTotalesDigitalizadosCobrados: metaPuntosTotalesDigitalizadosCobrados);
    }

    /// <summary>
    /// Construye las métricas reales del bloque asesor/vendedor (ventas Affinity del mes, cobradas CUB, puntos y meta desde incentivo por agencia).
    /// </summary>
    private async Task<MetricasVentasAsesorDto> CrearMetricasAsesorRealesAsync(
        Guid idCompania,
        Guid idVendedor,
        CancellationToken cancellationToken)
    {
        var primerDiaMes = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var finMesExclusivo = primerDiaMes.AddMonths(1);

        if (idVendedor == Guid.Empty)
        {
            return new MetricasVentasAsesorDto(0, 0, 0, 0);
        }

        var ventasMensuales = await _ventaRepositorio
            .ContarVentasCompletadasConContratoAffinityPorVendedorYMesAsync(
                idCompania,
                idVendedor,
                primerDiaMes,
                cancellationToken)
            .ConfigureAwait(false);

        var ventasDigitalizadasCobradas = await _ventaRepositorio
            .ContarVentasCompletadasConAffinityYPrimeraCuotaCubPagadaEnMesPorVendedorAsync(
                idCompania,
                idVendedor,
                primerDiaMes,
                cancellationToken)
            .ConfigureAwait(false);

        var filasCubMes = await _ventaRepositorio
            .ListarVentasConPrimeraCuotaCubPorRangoFechaVentaAsync(
                idCompania,
                null,
                primerDiaMes,
                finMesExclusivo.AddDays(-1),
                idVendedor,
                cancellationToken)
            .ConfigureAwait(false);

        var parametrosPuntos = await _parametrizacionIncentivoRepositorio
            .ObtenerParametrosPorCodigoIncentivoAsync(
                IncentivosPorAgenciaParametrizacionConstantes.CodigoIncentivo,
                idCompania,
                DateOnly.FromDateTime(primerDiaMes),
                cancellationToken)
            .ConfigureAwait(false);

        var idsVentasMes = filasCubMes
            .SelectMany(f => f.Filas)
            .Select(f => f.IdVentas)
            .Distinct()
            .ToList();
        var idsVentasConNumeroCertificado = idsVentasMes.Count == 0
            ? new HashSet<Guid>()
            : await _ventaRepositorio
                .ObtenerIdsVentasConNumeroCertificadoEnDocumentosActivosAsync(idsVentasMes, cancellationToken)
                .ConfigureAwait(false);

        var agregadosPuntos = IncentivosPorAgenciaVentasRealizadasPuntosAgregacionHelper.AgregarRubrosPuntosPorVendedorYLugar(
            filasCubMes,
            parametrosPuntos,
            idsVentasConNumeroCertificado);

        var puntosDigitalizadosCobradosDecimal = agregadosPuntos
            .Where(x => x.IdUsuarioVendedor == idVendedor)
            .Sum(x => x.PuntosCobrados + x.PuntosCobradosMesesAnteriores);
        var puntosDigitalizadosCobrados = Convert.ToInt32(
            Math.Round(puntosDigitalizadosCobradosDecimal, MidpointRounding.AwayFromZero));

        var zonificaciones = await _zonificacionVentaRepositorio
            .ObtenerPorUsuarioAsync(idVendedor, idCompania, cancellationToken)
            .ConfigureAwait(false);
        var idPerfilAsesor = zonificaciones
            .Where(z => z.Activo && z.IdPerfil.HasValue && z.IdPerfil.Value != Guid.Empty)
            .Select(z => z.IdPerfil!.Value)
            .FirstOrDefault();
        var fechaVigenciaMes = DateOnly.FromDateTime(primerDiaMes);
        var metaPuntosDigitalizadosCobrados = CalcularMetaPuntosTotalesGerenteDesdeParametrosIncentivoPorAgencia(
            parametrosPuntos,
            idPerfilAsesor,
            fechaVigenciaMes);

        return new MetricasVentasAsesorDto(
            ventasMensuales,
            ventasDigitalizadasCobradas,
            puntosDigitalizadosCobrados,
            metaPuntosDigitalizadosCobrados);
    }

    /// <summary>
    /// Calcula la meta de puntos del gerente a partir de los parámetros ya cargados del incentivo
    /// <c>IncentivosPorAgencia</c>: filas <c>Tipo</c> META, <c>VigenciaHasta</c> nula, <c>IdPerfil</c> del gerente
    /// y <c>VigenciaDesde</c> aplicable al mes. Evita una segunda consulta LINQ a <c>IncentivoParametros</c>.
    /// </summary>
    private static int CalcularMetaPuntosTotalesGerenteDesdeParametrosIncentivoPorAgencia(
        List<ParametroIncentivoDto> parametrosIncentivoPorAgencia,
        Guid idPerfilGerente,
        DateOnly fechaVigencia)
    {
        if (idPerfilGerente == Guid.Empty || parametrosIncentivoPorAgencia.Count == 0)
        {
            return 0;
        }

        var tipoMeta = IncentivosPorAgenciaParametrizacionConstantes.TipoMetaIncentivoParametro;
        var parametrosMeta = parametrosIncentivoPorAgencia
            .Where(p =>
                !string.IsNullOrWhiteSpace(p.Tipo)
                && string.Equals(p.Tipo.Trim(), tipoMeta, StringComparison.OrdinalIgnoreCase)
                && p.VigenciaHasta == null
                && p.VigenciaDesde <= fechaVigencia
                && p.IdPerfil == idPerfilGerente)
            .ToList();
        if (parametrosMeta.Count == 0)
        {
            return 0;
        }

        var valoresCantidad = parametrosMeta
            .Where(p => string.Equals(p.TipoParametro, "CANTIDAD", StringComparison.OrdinalIgnoreCase))
            .Select(p => p.Valor)
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Select(IntentarParsearDecimal)
            .Where(v => v.HasValue)
            .Select(v => v!.Value)
            .ToList();
        if (valoresCantidad.Count > 0)
        {
            return Convert.ToInt32(Math.Round(valoresCantidad.Max(), MidpointRounding.AwayFromZero));
        }

        var valoresNumericos = parametrosMeta
            .Select(p => p.Valor)
            .Where(v => !string.IsNullOrWhiteSpace(v))
            .Select(IntentarParsearDecimal)
            .Where(v => v.HasValue)
            .Select(v => v!.Value)
            .ToList();
        return valoresNumericos.Count == 0
            ? 0
            : Convert.ToInt32(Math.Round(valoresNumericos.Max(), MidpointRounding.AwayFromZero));
    }

    private static decimal? IntentarParsearDecimal(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            return null;
        }

        var texto = valor.Trim();
        if (decimal.TryParse(texto, NumberStyles.Number, CultureInfo.InvariantCulture, out var numero))
        {
            return numero;
        }

        return decimal.TryParse(texto, NumberStyles.Number, CultureInfo.GetCultureInfo("es-ES"), out numero)
            ? numero
            : null;
    }
}
