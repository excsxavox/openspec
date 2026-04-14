using System.Globalization;
using System.Linq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;
using SaludSa.Ventas.Core.Incentivo.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using EntidadCliente = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.CasosDeUso;

/// <summary>
/// Arma el detalle paginado de ventas de una celda de cobros por agrupación reutilizando la salida de incentivos por agencia.
/// </summary>
public sealed class ConsultarIncentivosMisVentasCobrosAgrupacionDetalleCasoDeUso
    : IConsultarIncentivosMisVentasCobrosAgrupacionDetalleCasoDeUso
{
    private const int TamanoPaginaDetalleMaximo = 200;
    private const long IdAffinitySponsorPorDefecto = 9L;

    private readonly IParametrizacionIncentivoRepositorio _parametrizacionIncentivoRepositorio;
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IServicioUsuarios _servicioUsuarios;
    private readonly IServicioCatalogos _servicioCatalogos;

    /// <summary>
    /// Inicializa el caso de uso con parametrización, ventas, clientes y servicios externos.
    /// </summary>
    public ConsultarIncentivosMisVentasCobrosAgrupacionDetalleCasoDeUso(
        IParametrizacionIncentivoRepositorio parametrizacionIncentivoRepositorio,
        IVentaRepositorio ventaRepositorio,
        IClienteRepositorio clienteRepositorio,
        IServicioUsuarios servicioUsuarios,
        IServicioCatalogos servicioCatalogos)
    {
        _parametrizacionIncentivoRepositorio = parametrizacionIncentivoRepositorio
            ?? throw new ArgumentNullException(nameof(parametrizacionIncentivoRepositorio));
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _servicioUsuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
    }

    /// <inheritdoc />
    public async Task<DatosPaginados<IncentivosMisVentasCobrosAgrupacionDetalleFilaDto>> EjecutarConSalidaIncentivosPorAgenciaAsync(
        ConsultarIncentivosPorAgenciaConsultaSalidaDto salidaIncentivosPorAgencia,
        ConsultarIncentivosPorAgenciaSolicitudDto solicitudIncentivosPorAgencia,
        string codigoLinea,
        string claveMes,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(salidaIncentivosPorAgencia);
        ArgumentNullException.ThrowIfNull(solicitudIncentivosPorAgencia);
        ValidarPaginacion(pagina, tamanoPagina);

        if (!IncentivosMisVentasCobrosAgrupacionCodigoLineaParserHelper.IntentarParsear(
                codigoLinea,
                out var idParametroAgrupacion,
                out var detalleEsMesActual))
        {
            throw new ArgumentException("El código de línea no es válido para cobros por agrupación.", nameof(codigoLinea));
        }

        if (!IntentarParsearClaveMes(claveMes, out var anio, out var mes))
        {
            throw new ArgumentException("La clave de mes debe tener el formato yyyy-MM.", nameof(claveMes));
        }

        if (!solicitudIncentivosPorAgencia.FechaFin.HasValue)
        {
            return CrearRespuestaDetalleVacia(pagina, tamanoPagina);
        }

        var idCompaniaVentas = await ResolverIdCompaniaVentasAsync(solicitudIncentivosPorAgencia, cancellationToken)
            .ConfigureAwait(false);
        if (idCompaniaVentas == Guid.Empty)
        {
            return CrearRespuestaDetalleVacia(pagina, tamanoPagina);
        }

        var (fechaInicioDt, fechaFinDt) = NormalizarRangoFechasConsulta(solicitudIncentivosPorAgencia);
        var fechaVigencia = DateOnly.FromDateTime(fechaFinDt);
        var fechaInicioRango = DateOnly.FromDateTime(fechaInicioDt);
        var fechaFinRango = DateOnly.FromDateTime(fechaFinDt);

        var (parametroAgrupacion, parametros) = await ObtenerParametroAgrupacionFusionadoAsync(
                idCompaniaVentas,
                fechaVigencia,
                fechaInicioRango,
                fechaFinRango,
                idParametroAgrupacion,
                cancellationToken)
            .ConfigureAwait(false);

        var agrupadasPorMes = VentasPrimeraCuotaCubPeriodoFilasDominioDesdeRespuestaDtoHelper.MapearLista(
            salidaIncentivosPorAgencia.VentasPrimeraCuotaCubPorPeriodo);

        var idsOrdenados = IncentivosMisVentasCobrosAgrupacionPuntosPorMesHelper.ObtenerIdsVentasDetalleCobrosAgrupacionPorMes(
            agrupadasPorMes,
            anio,
            mes,
            parametroAgrupacion,
            parametros,
            detalleEsMesActual);

        var paginacion = CalcularPaginacionIdsDetalle(idsOrdenados, pagina, tamanoPagina);
        if (paginacion.IdsPagina.Count == 0)
        {
            return CrearRespuestaDetalleVacia(pagina, paginacion.Tamano, paginacion.Total, paginacion.TotalPaginas);
        }

        var enriquecimiento = await CargarEnriquecimientoDetalleCobrosAgrupacionAsync(
                idCompaniaVentas,
                paginacion.IdsPagina,
                cancellationToken)
            .ConfigureAwait(false);

        var filas = ConstruirFilasDetalleCobrosAgrupacion(paginacion.IdsPagina, enriquecimiento);

        return new DatosPaginados<IncentivosMisVentasCobrosAgrupacionDetalleFilaDto>(
            filas,
            new InformacionPaginacion(paginacion.Total, pagina, paginacion.Tamano, paginacion.TotalPaginas));
    }

    private sealed record PaginacionIdsDetalle(
        List<Guid> IdsPagina,
        int Total,
        int Tamano,
        int TotalPaginas);

    private sealed record EnriquecimientoDetalleCobrosAgrupacion(
        Dictionary<Guid, Venta> VentasPorId,
        Dictionary<int, string> ProductosPorId,
        Dictionary<Guid, string> NombresLugares,
        Dictionary<Guid, EntidadCliente> ClientesPorId);

    private static DatosPaginados<IncentivosMisVentasCobrosAgrupacionDetalleFilaDto> CrearRespuestaDetalleVacia(
        int pagina,
        int tamanoPagina,
        int total = 0,
        int totalPaginas = 0) =>
        new(
            new List<IncentivosMisVentasCobrosAgrupacionDetalleFilaDto>(),
            new InformacionPaginacion(total, pagina, tamanoPagina, totalPaginas));

    private static (DateTime FechaInicio, DateTime FechaFin) NormalizarRangoFechasConsulta(
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud)
    {
        var fechaFinDt = solicitud.FechaFin!.Value.Date;
        var fechaInicioDt = solicitud.FechaInicio?.Date ?? fechaFinDt;
        if (fechaInicioDt > fechaFinDt)
        {
            (fechaInicioDt, fechaFinDt) = (fechaFinDt, fechaInicioDt);
        }

        return (fechaInicioDt, fechaFinDt);
    }

    private async Task<(ParametroIncentivoDto ParametroAgrupacion, List<ParametroIncentivoDto> Parametros)>
        ObtenerParametroAgrupacionFusionadoAsync(
            Guid idCompaniaVentas,
            DateOnly fechaVigencia,
            DateOnly fechaInicioRango,
            DateOnly fechaFinRango,
            Guid idParametroAgrupacion,
            CancellationToken cancellationToken)
    {
        var parametros = await _parametrizacionIncentivoRepositorio
            .ObtenerParametrosPorCodigoIncentivoAsync(
                IncentivosPorAgenciaParametrizacionConstantes.CodigoIncentivo,
                idCompaniaVentas,
                fechaVigencia,
                cancellationToken)
            .ConfigureAwait(false);

        var candidatosAgrupacion = await _parametrizacionIncentivoRepositorio
            .ObtenerParametrosPorCompaniaTiposParametroYRangoVigenciaAsync(
                idCompaniaVentas,
                new[]
                {
                    IncentivosPorAgenciaParametrizacionConstantes.TipoParametroAgrupacionPorProducto,
                    IncentivosPorAgenciaParametrizacionConstantes.TipoParametroAgrupacionPorGrupoProducto
                },
                fechaInicioRango,
                fechaFinRango,
                cancellationToken)
            .ConfigureAwait(false);

        IncentivoParametrosListaFusionAgrupacionHelper.FusionarFilasAgrupacionSiFaltanEnLista(parametros, candidatosAgrupacion);

        var parametroAgrupacion = parametros.FirstOrDefault(p => p.Id == idParametroAgrupacion);
        if (parametroAgrupacion == null)
        {
            throw new InvalidOperationException(
                "No existe parametrización de agrupación vigente para el identificador indicado en el código de línea.");
        }

        return (parametroAgrupacion, parametros);
    }

    private static PaginacionIdsDetalle CalcularPaginacionIdsDetalle(
        List<Guid> idsOrdenados,
        int pagina,
        int tamanoPagina)
    {
        var total = idsOrdenados.Count;
        var tamano = Math.Min(tamanoPagina, TamanoPaginaDetalleMaximo);
        var totalPaginas = total <= 0 ? 0 : (int)Math.Ceiling(total / (double)tamano);
        var indiceBaseCero = (pagina - 1) * tamano;
        var idsPagina = indiceBaseCero >= total
            ? new List<Guid>()
            : idsOrdenados.Skip(indiceBaseCero).Take(tamano).ToList();
        return new PaginacionIdsDetalle(idsPagina, total, tamano, totalPaginas);
    }

    private async Task<EnriquecimientoDetalleCobrosAgrupacion> CargarEnriquecimientoDetalleCobrosAgrupacionAsync(
        Guid idCompaniaVentas,
        IReadOnlyList<Guid> idsPagina,
        CancellationToken cancellationToken)
    {
        var ventas = await _ventaRepositorio
            .ObtenerActivasPorIdsSinTrackingAsync(idsPagina, cancellationToken)
            .ConfigureAwait(false);
        var ventasPorId = ventas.ToDictionary(v => v.IdVentas);

        var (idAffinity, _, _) = await _servicioUsuarios
            .ObtenerIdAffinityPorCompaniaAsync(idCompaniaVentas, cancellationToken)
            .ConfigureAwait(false);
        var sponsorId = idAffinity is > 0 ? idAffinity.Value : IdAffinitySponsorPorDefecto;

        var planesCompletosDict = await _servicioCatalogos
            .ObtenerPlanesCompletosAsync(sponsorId, cancellationToken)
            .ConfigureAwait(false);
        var productosDict = planesCompletosDict.Values
            .Where(p => p.ProductoId > 0)
            .GroupBy(p => p.ProductoId)
            .ToDictionary(g => g.Key, g => g.First().ProductoNombre ?? string.Empty);

        var idsLugares = idsPagina
            .Select(id => ventasPorId.TryGetValue(id, out var v) ? v.IdLugar : Guid.Empty)
            .Where(l => l != Guid.Empty)
            .Distinct()
            .ToList();
        var nombresLugares = await _servicioUsuarios
            .ObtenerNombresLugaresAsync(idsLugares, idCompaniaVentas, cancellationToken)
            .ConfigureAwait(false);

        var idsTitulares = idsPagina
            .Select(id => ventasPorId.TryGetValue(id, out var v) ? v.IdClienteTipoTitular : Guid.Empty)
            .Where(c => c != Guid.Empty)
            .Distinct()
            .ToList();
        var clientesLista = await _clienteRepositorio
            .ObtenerPorIdsConIntervinienteAsync(idsTitulares, cancellationToken)
            .ConfigureAwait(false);
        var clientesDict = clientesLista.ToDictionary(c => c.IdClientes);

        return new EnriquecimientoDetalleCobrosAgrupacion(ventasPorId, productosDict, nombresLugares, clientesDict);
    }

    private static List<IncentivosMisVentasCobrosAgrupacionDetalleFilaDto> ConstruirFilasDetalleCobrosAgrupacion(
        IReadOnlyList<Guid> idsPagina,
        EnriquecimientoDetalleCobrosAgrupacion ctx)
    {
        var filas = new List<IncentivosMisVentasCobrosAgrupacionDetalleFilaDto>(idsPagina.Count);
        foreach (var idVenta in idsPagina)
        {
            if (!ctx.VentasPorId.TryGetValue(idVenta, out var venta))
            {
                continue;
            }

            ctx.ClientesPorId.TryGetValue(venta.IdClienteTipoTitular, out var cliente);
            var identificacion = cliente?.Interviniente?.NumeroIdentificacion?.Trim() ?? string.Empty;
            var nombre = ObtenerNombreTitularCliente(cliente) ?? string.Empty;
            var fechaVenta = venta.FechaVenta?.Date
                ?? (venta.FechaCreacion != default && venta.FechaCreacion != DateTime.MinValue
                    ? venta.FechaCreacion.Date
                    : (DateTime?)null);
            var agencia = ctx.NombresLugares.TryGetValue(venta.IdLugar, out var nl) && !string.IsNullOrWhiteSpace(nl)
                ? nl.Trim()
                : string.Empty;
            var producto = MappingHelper.ObtenerNombreProducto(venta.IdProducto, ctx.ProductosPorId)?.Trim()
                ?? string.Empty;

            filas.Add(new IncentivosMisVentasCobrosAgrupacionDetalleFilaDto
            {
                Identificacion = identificacion,
                Nombre = nombre,
                FechaVenta = fechaVenta,
                Agencia = agencia,
                Producto = producto
            });
        }

        return filas;
    }

    private static void ValidarPaginacion(int pagina, int tamanoPagina)
    {
        if (pagina < 1)
        {
            throw new ArgumentException("La página debe ser mayor o igual a 1.", nameof(pagina));
        }

        if (tamanoPagina < 1)
        {
            throw new ArgumentException("El tamaño de página debe ser mayor o igual a 1.", nameof(tamanoPagina));
        }
    }

    private static bool IntentarParsearClaveMes(string? claveMes, out int anio, out int mes)
    {
        anio = 0;
        mes = 0;
        if (string.IsNullOrWhiteSpace(claveMes))
        {
            return false;
        }

        if (!DateTime.TryParseExact(
                claveMes.Trim(),
                "yyyy-MM",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var dt))
        {
            return false;
        }

        anio = dt.Year;
        mes = dt.Month;
        return anio > 0 && mes is >= 1 and <= 12;
    }

    private async Task<Guid> ResolverIdCompaniaVentasAsync(
        ConsultarIncentivosPorAgenciaSolicitudDto solicitud,
        CancellationToken cancellationToken)
    {
        var (tieneCompania, idCompania, _) =
            await IncentivosPorAgenciaIdCompaniaConsultaResolutor.ResolverIdCompaniaParaConsultaVentasAsync(
                solicitud,
                _servicioUsuarios,
                cancellationToken).ConfigureAwait(false);
        return tieneCompania ? idCompania : Guid.Empty;
    }

    private static string? ObtenerNombreTitularCliente(EntidadCliente? cliente)
    {
        if (cliente?.Interviniente == null)
        {
            return null;
        }

        var interviniente = cliente.Interviniente;

        if (!string.IsNullOrWhiteSpace(interviniente.RazonSocial))
        {
            return interviniente.RazonSocial.Trim();
        }

        var nombres = interviniente.Nombres?.Trim();
        var apellidos = interviniente.Apellidos?.Trim();
        var nombresSinDefinir = string.IsNullOrWhiteSpace(nombres) || nombres.Equals("Sin nombre", StringComparison.OrdinalIgnoreCase);
        var apellidosSinDefinir = string.IsNullOrWhiteSpace(apellidos) || apellidos.Equals("Sin apellido", StringComparison.OrdinalIgnoreCase);

        if (!nombresSinDefinir || !apellidosSinDefinir)
        {
            var nombreCompleto = $"{interviniente.Nombres} {interviniente.Apellidos}".Trim();
            if (!string.IsNullOrWhiteSpace(nombreCompleto))
            {
                return nombreCompleto;
            }
        }

        return null;
    }
}
