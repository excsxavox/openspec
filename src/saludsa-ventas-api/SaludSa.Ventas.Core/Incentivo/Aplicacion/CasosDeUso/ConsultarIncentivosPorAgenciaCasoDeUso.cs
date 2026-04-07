using System.Linq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.CadenaResponsabilidad;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que consulta incentivos por agencia: dos flujos por cliente (internacional u otros), cadena interna de tabla (filas mensuales y totales)
/// y precarga unificada de ventas + primera cuota CUB vía <see cref="IIncentivosPorAgenciaVentasPrimeraCuotaCubPrecargaServicio"/> (agrupación por mes con
/// <see cref="Certificado.Aplicacion.Helpers.VentaPrimeraCuotaCubPorRangoAgrupacionPorMesHelper"/>).
/// </summary>
public class ConsultarIncentivosPorAgenciaCasoDeUso : IConsultarIncentivosPorAgenciaCasoDeUso
{
    private const string MensajeNingunFlujoClienteAplica =
        "Ningún manejador de flujo por cliente pudo procesar la solicitud de incentivos por agencia.";

    private const string MensajeSponsorRequerido =
        "Debe indicar el sponsor: idTenant (GUID o IdAffinity numérico), idAffinity o idCompania/companiaId (GUID).";
    private const string MensajePeriodoRequerido = "El periodo es requerido.";
    private const string MensajeFiltroGeograficoRequerido =
        "Debe indicar al menos un filtro geográfico: idLugar (GUID válido), región, zona o agencia.";
    private const string MensajeFechasRequeridas = "Las fechas de inicio y fin del rango son requeridas.";
    private const string MensajeFechaInicioMayorQueFin = "La fecha de inicio no puede ser posterior a la fecha de fin.";

    private readonly IEnumerable<IIncentivosPorAgenciaFlujoClienteManejador> _manejadoresFlujoCliente;
    private readonly IVentasPeriodoServicio _ventasPeriodoServicio;
    private readonly IIncentivosPorAgenciaVentasPrimeraCuotaCubPrecargaServicio _precargaVentasPrimeraCuotaCub;

    /// <summary>
    /// Inicializa el caso de uso con los manejadores de flujo por cliente, el servicio de ventas por periodo (contexto para CUB)
    /// y la precarga compartida de ventas + CUB tras el flujo elegido.
    /// </summary>
    /// <param name="manejadoresFlujoCliente">Cadena por IdAffinity registrada en infraestructura.</param>
    /// <param name="ventasPeriodoServicio">Consulta ventas + primera cuota CUB agrupadas por mes.</param>
    /// <param name="precargaVentasPrimeraCuotaCub">Resolución de compañía, lugares y relleno del contexto CUB.</param>
    public ConsultarIncentivosPorAgenciaCasoDeUso(
        IEnumerable<IIncentivosPorAgenciaFlujoClienteManejador> manejadoresFlujoCliente,
        IVentasPeriodoServicio ventasPeriodoServicio,
        IIncentivosPorAgenciaVentasPrimeraCuotaCubPrecargaServicio precargaVentasPrimeraCuotaCub)
    {
        _manejadoresFlujoCliente = manejadoresFlujoCliente ?? throw new ArgumentNullException(nameof(manejadoresFlujoCliente));
        _ventasPeriodoServicio = ventasPeriodoServicio ?? throw new ArgumentNullException(nameof(ventasPeriodoServicio));
        _precargaVentasPrimeraCuotaCub = precargaVentasPrimeraCuotaCub
            ?? throw new ArgumentNullException(nameof(precargaVentasPrimeraCuotaCub));
    }

    /// <inheritdoc />
    public async Task<ConsultarIncentivosPorAgenciaConsultaSalidaDto> EjecutarAsync(
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(solicitud);

        AjustarRangoFechasSiPeriodoMensual(solicitud);
        ValidarFiltrosObligatorios(solicitud);

        var contexto = new ConsultaIncentivosPorAgenciaContextoConstruccion(solicitud)
        {
            VentasPeriodoServicio = _ventasPeriodoServicio
        };

        var procesado = false;
        foreach (var manejador in _manejadoresFlujoCliente.OrderBy(m => m.Orden))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await manejador.IntentarManejarAsync(contexto, cancellationToken).ConfigureAwait(false))
            {
                procesado = true;
                break;
            }
        }

        if (!procesado)
        {
            throw new InvalidOperationException(MensajeNingunFlujoClienteAplica);
        }

        await _precargaVentasPrimeraCuotaCub
            .PrecargarAsync(contexto, cancellationToken)
            .ConfigureAwait(false);

        IncentivosPorAgenciaTablaVentasPeriodoCubSincronizacionHelper.SincronizarVentasPeriodoDesdeCubPrecarga(
            contexto.Filas,
            contexto.VentasPrimeraCuotaCubPorMesAgrupadas);

        IncentivosPorAgenciaTablaVentasDigitalizadasSincronizacionHelper.SincronizarVentasDigitalizadasPeriodoDesdePrecarga(
            contexto.Filas,
            contexto.VentasPrimeraCuotaCubPorMesAgrupadas,
            contexto.IdsVentasPrecargaCubConCodigoDigitalizacion);

        var ventasCubDto = VentasPrimeraCuotaCubPeriodoRespuestaMapeoHelper.MapearLista(contexto.VentasPrimeraCuotaCubPorMesAgrupadas);
        var distribucionZonaDto = VentasPrimeraCuotaCubPeriodoRespuestaMapeoHelper.MapearDistribucionPorZona(
            contexto.DistribucionPrimeraCuotaCubPorZona);

        return ConstruirSalidaConsulta(
            contexto.Filas,
            ventasCubDto,
            distribucionZonaDto,
            solicitud.Pagina,
            solicitud.TamanoPagina);
    }

    private static ConsultarIncentivosPorAgenciaConsultaSalidaDto ConstruirSalidaConsulta(
        List<FilaTablaIncentivosPorAgenciaDto> filasCompletas,
        List<VentasPrimeraCuotaCubMesRespuestaDto> ventasPrimeraCuotaCubPorPeriodo,
        List<VentasPrimeraCuotaCubDistribucionPorZonaRespuestaDto> distribucionPrimeraCuotaCubPorZona,
        int? pagina,
        int? tamanoPagina)
    {
        if (!pagina.HasValue || !tamanoPagina.HasValue)
        {
            return new ConsultarIncentivosPorAgenciaConsultaSalidaDto
            {
                Filas = new List<FilaTablaIncentivosPorAgenciaDto>(filasCompletas),
                VentasPrimeraCuotaCubPorPeriodo = ventasPrimeraCuotaCubPorPeriodo,
                DistribucionPrimeraCuotaCubPorZona = distribucionPrimeraCuotaCubPorZona,
                Paginado = null
            };
        }

        var total = filasCompletas.Count;
        var tamano = tamanoPagina.Value > 0 ? tamanoPagina.Value : 1;
        var indiceBaseCero = pagina.Value - 1;
        if (indiceBaseCero < 0)
        {
            indiceBaseCero = 0;
        }

        var slice = filasCompletas
            .Skip(indiceBaseCero * tamano)
            .Take(tamano)
            .ToList();

        var totalPaginas = total <= 0 ? 0 : (int)Math.Ceiling(total / (double)tamano);

        return new ConsultarIncentivosPorAgenciaConsultaSalidaDto
        {
            Filas = slice,
            VentasPrimeraCuotaCubPorPeriodo = ventasPrimeraCuotaCubPorPeriodo,
            DistribucionPrimeraCuotaCubPorZona = distribucionPrimeraCuotaCubPorZona,
            Paginado = new InformacionPaginacion(total, pagina.Value, tamano, totalPaginas)
        };
    }

    private static void ValidarFiltrosObligatorios(ConsultarIncentivosPorAgenciaSolicitudDto solicitud)
    {
        if (!TieneIdentificadorSponsorValido(solicitud))
        {
            throw new InvalidOperationException(MensajeSponsorRequerido);
        }

        if (string.IsNullOrWhiteSpace(solicitud.Periodo) && string.IsNullOrWhiteSpace(solicitud.TipoPeriodo))
        {
            throw new InvalidOperationException(MensajePeriodoRequerido);
        }

        if (!TieneAlMenosUnFiltroGeografico(solicitud))
        {
            throw new InvalidOperationException(MensajeFiltroGeograficoRequerido);
        }

        if (!solicitud.FechaInicio.HasValue || !solicitud.FechaFin.HasValue)
        {
            throw new InvalidOperationException(MensajeFechasRequeridas);
        }

        if (solicitud.FechaInicio.Value.Date > solicitud.FechaFin.Value.Date)
        {
            throw new InvalidOperationException(MensajeFechaInicioMayorQueFin);
        }
    }

    private static bool TieneIdentificadorSponsorValido(ConsultarIncentivosPorAgenciaSolicitudDto solicitud)
    {
        if (EsGuidNoVacio(solicitud.IdCompania) || EsGuidNoVacio(solicitud.CompaniaId))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(solicitud.IdAffinity) && int.TryParse(solicitud.IdAffinity.Trim(), out var a) && a > 0)
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(solicitud.IdTenant))
        {
            return false;
        }

        var idTenantTrim = solicitud.IdTenant.Trim();
        if (Guid.TryParse(idTenantTrim, out var g) && g != Guid.Empty)
        {
            return true;
        }

        return int.TryParse(idTenantTrim, out var affinity) && affinity > 0;
    }

    private static bool EsGuidNoVacio(string? valor)
    {
        return !string.IsNullOrWhiteSpace(valor)
            && Guid.TryParse(valor.Trim(), out var g)
            && g != Guid.Empty;
    }

    private static bool TieneAlMenosUnIdLugarValido(ConsultarIncentivosPorAgenciaSolicitudDto solicitud)
    {
        if (solicitud.IdLugar == null || solicitud.IdLugar.Count == 0)
        {
            return false;
        }

        return solicitud.IdLugar.Any(id =>
            !string.IsNullOrWhiteSpace(id)
            && Guid.TryParse(id.AsSpan().Trim(), out var g)
            && g != Guid.Empty);
    }

    private static bool TieneAlMenosUnFiltroGeografico(ConsultarIncentivosPorAgenciaSolicitudDto solicitud)
    {
        return TieneAlMenosUnIdLugarValido(solicitud)
            || ListaTieneValorReal(solicitud.Region)
            || ListaTieneValorReal(solicitud.Zona)
            || ListaTieneValorReal(solicitud.Agencia);
    }

    private static bool ListaTieneValorReal(IReadOnlyList<string>? lista)
    {
        return lista != null && lista.Any(s => !string.IsNullOrWhiteSpace(s));
    }

    /// <summary>
    /// En vista mensual, la UI suele mostrar un solo mes pero a veces envía <c>fechaInicio</c> en el mes anterior
    /// (p. ej. desfase UTC o rango mal armado), generando dos filas. Se fija el rango al mes calendario de <see cref="ConsultarIncentivosPorAgenciaSolicitudDto.FechaFin"/>.
    /// </summary>
    private static void AjustarRangoFechasSiPeriodoMensual(ConsultarIncentivosPorAgenciaSolicitudDto solicitud)
    {
        if (!EsPeriodoMensualPantalla(solicitud)
            || !solicitud.FechaInicio.HasValue
            || !solicitud.FechaFin.HasValue)
        {
            return;
        }

        var referencia = solicitud.FechaFin.Value;
        var anio = referencia.Year;
        var mes = referencia.Month;
        var kind = referencia.Kind;
        var primerDia = new DateTime(anio, mes, 1, 0, 0, 0, kind);
        var diasMes = DateTime.DaysInMonth(anio, mes);
        var ultimoDia = new DateTime(anio, mes, diasMes, 0, 0, 0, kind);
        solicitud.FechaInicio = primerDia;
        solicitud.FechaFin = ultimoDia;
    }

    private static bool EsPeriodoMensualPantalla(ConsultarIncentivosPorAgenciaSolicitudDto solicitud)
    {
        return TextoEsPeriodoMensual(solicitud.TipoPeriodo) || TextoEsPeriodoMensual(solicitud.Periodo);
    }

    private static bool TextoEsPeriodoMensual(string? texto)
    {
        return !string.IsNullOrWhiteSpace(texto)
               && texto.Trim().Equals("mensual", StringComparison.OrdinalIgnoreCase);
    }
}
