using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Modelos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;
using ZonificacionVentaEntidad = SaludSa.Ventas.Core.ZonificacionVenta.Entidades.ZonificacionVenta;

namespace SaludSa.Ventas.Infraestructura.Repositorios;

/// <summary>
/// Agrega incentivos por puntos mediante enfoque CUB-first: parte de cobros de primera cuota en el mes,
/// relaciona ventas (que pueden ser del mes o anteriores), y clasifica según fecha de venta.
/// Alineado a <see cref="VentaRealizadaPuntosCalculadora"/> y a las reglas de negocio de incentivos internacionales.
/// </summary>
public sealed class IncentivosPuntosConsultaRepositorio : IIncentivosPuntosConsultaRepositorio
{
    private const string MensajeErrorConsulta = "Error al consultar datos de incentivos por puntos.";

    private readonly IZonificacionVentaRepositorio _zonificacionVentaRepositorio;
    private readonly IParametrizacionIncentivoRepositorio _parametrizacionIncentivoRepositorio;
    private readonly IIncentivosVentasRepositorio _incentivosVentasRepositorio;
    private readonly IServicioUsuarios _servicioUsuarios;
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly ICalcularIncentivoReglaCliente _calcularIncentivoReglaCliente;
    private readonly IObtenerNombrePerfilPorId _obtenerNombrePerfilPorId;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el repositorio con dependencias de zonificación, parametrización, ventas e incentivos.
    /// </summary>
    public IncentivosPuntosConsultaRepositorio(
        IZonificacionVentaRepositorio zonificacionVentaRepositorio,
        IParametrizacionIncentivoRepositorio parametrizacionIncentivoRepositorio,
        IIncentivosVentasRepositorio incentivosVentasRepositorio,
        IServicioUsuarios servicioUsuarios,
        IServicioCatalogos servicioCatalogos,
        ICalcularIncentivoReglaCliente calcularIncentivoReglaCliente,
        IObtenerNombrePerfilPorId obtenerNombrePerfilPorId,
        ILoggerPort loggerEventGrid)
    {
        _zonificacionVentaRepositorio = zonificacionVentaRepositorio
            ?? throw new ArgumentNullException(nameof(zonificacionVentaRepositorio));
        _parametrizacionIncentivoRepositorio = parametrizacionIncentivoRepositorio
            ?? throw new ArgumentNullException(nameof(parametrizacionIncentivoRepositorio));
        _incentivosVentasRepositorio = incentivosVentasRepositorio
            ?? throw new ArgumentNullException(nameof(incentivosVentasRepositorio));
        _servicioUsuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _calcularIncentivoReglaCliente = calcularIncentivoReglaCliente
            ?? throw new ArgumentNullException(nameof(calcularIncentivoReglaCliente));
        _obtenerNombrePerfilPorId = obtenerNombrePerfilPorId
            ?? throw new ArgumentNullException(nameof(obtenerNombrePerfilPorId));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<List<IncentivosPuntosResumenMesFilaDto>> ObtenerResumenPorMesAsync(
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        try
        {
            if (!IntentarResolverIdCompania(solicitud, out var idCompania))
            {
                throw new InvalidOperationException(
                    "Se requiere un identificador de compañía válido (CompaniaId o IdCompania).");
            }

            if (!solicitud.FechaInicio.HasValue || !solicitud.FechaFin.HasValue)
            {
                throw new InvalidOperationException("FechaInicio y FechaFin son obligatorias.");
            }

            var idsLugar = await ResolverIdsLugarAsync(idCompania, solicitud, cancellationToken)
                .ConfigureAwait(false);
            if (idsLugar.Count == 0)
            {
                return new List<IncentivosPuntosResumenMesFilaDto>();
            }

            var contexto = await CargarContextoParametrosAsync(idCompania, solicitud, cancellationToken)
                .ConfigureAwait(false);
            var filtroVendedores = ConstruirFiltroVendedores(solicitud);
            var procesadas = await RecolectarVentasProcesadasAsync(
                    idCompania,
                    idsLugar,
                    solicitud,
                    contexto,
                    filtroVendedores,
                    cancellationToken)
                .ConfigureAwait(false);

            var inicioMesInforme = new DateTime(
                solicitud.FechaInicio!.Value.Year,
                solicitud.FechaInicio.Value.Month,
                1,
                0,
                0,
                0,
                DateTimeKind.Unspecified);
            var finMesInformeExcl = inicioMesInforme.AddMonths(1);
            var primerDiaReglaMotor = DateOnly.FromDateTime(inicioMesInforme);
            var ultimoDiaReglaMotor = DateOnly.FromDateTime(finMesInformeExcl.AddDays(-1));
            var mapasReglaMotor = IncentivosPuntosReglaTotalPuntosHelper.ConstruirMapasPuntosPorProducto(
                contexto.ParametrosLista,
                idCompania,
                primerDiaReglaMotor,
                ultimoDiaReglaMotor);

            var acum = new Dictionary<(int Anio, int Mes, Guid IdVendedor), (decimal Ganados, decimal Dig, decimal ReglaMotor)>();
            foreach (var item in procesadas)
            {
                var mes = item.PrimerDiaMes;
                var clave = (mes.Year, mes.Month, item.Venta.IdVendedor);
                var cobrado = item.Dto.PuntosCobrados + item.Dto.PuntosCobradosMesesAnteriores;
                acum.TryGetValue(clave, out var prev);
                var ganados = prev.Ganados + cobrado;
                var dig = prev.Dig;
                var reglaMotor = prev.ReglaMotor;
                if (item.Digitalizada && cobrado > 0m)
                {
                    dig += VentaRealizadaPuntosCalculadora.ObtenerPuntosUnitariosPlan(
                        item.Venta,
                        contexto.PuntosPorPlan,
                        contexto.PuntosUpgradePorPlan,
                        contexto.MetaPuntosNivel1);
                    reglaMotor += IncentivosPuntosReglaTotalPuntosHelper.ObtenerPuntosVentaParaReglaMotor(
                        item.Venta,
                        mapasReglaMotor.PuntosPorIdProducto,
                        mapasReglaMotor.PuntosUpgradePorIdProducto);
                }

                acum[clave] = (ganados, dig, reglaMotor);
            }

            var lista = acum
                .Select(kvp => new IncentivosPuntosResumenMesFilaDto
                {
                    Anio = kvp.Key.Anio,
                    Mes = kvp.Key.Mes,
                    EtiquetaMes = FormatearEtiquetaMes(kvp.Key.Anio, kvp.Key.Mes),
                    IdVendedor = kvp.Key.IdVendedor,
                    TotalPuntosGanados = kvp.Value.Ganados,
                    TotalPuntosDigitalizados = kvp.Value.Dig,
                    TotalPuntosReglaMotor = kvp.Value.ReglaMotor,
                    NumeroVendedores = 0
                })
                .OrderBy(x => x.Anio)
                .ThenBy(x => x.Mes)
                .ThenBy(x => x.IdVendedor)
                .ToList();

            await AsignarComisionVendedorMotorResumenMesAsync(
                    lista,
                    idCompania,
                    solicitud,
                    contexto,
                    cancellationToken)
                .ConfigureAwait(false);

            await EnriquecerFilasResumenMesConDatosPersonaAsync(lista, idCompania, cancellationToken)
                .ConfigureAwait(false);

            return lista;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(MensajeErrorConsulta, ex);
            throw new ErrorOperacionException(MensajeErrorConsulta, ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<IncentivosPuntosDetalleListadoFilaDto>> ObtenerDetalleListadoAsync(
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        try
        {
            if (!IntentarResolverIdCompania(solicitud, out var idCompania))
            {
                throw new InvalidOperationException(
                    "Se requiere un identificador de compañía válido (CompaniaId o IdCompania).");
            }

            if (!solicitud.FechaInicio.HasValue || !solicitud.FechaFin.HasValue)
            {
                throw new InvalidOperationException("FechaInicio y FechaFin son obligatorias.");
            }

            var idsLugar = await ResolverIdsLugarAsync(idCompania, solicitud, cancellationToken)
                .ConfigureAwait(false);
            if (idsLugar.Count == 0)
            {
                return new List<IncentivosPuntosDetalleListadoFilaDto>();
            }

            var contexto = await CargarContextoParametrosAsync(idCompania, solicitud, cancellationToken)
                .ConfigureAwait(false);
            var zonificaciones = await CargarZonificacionesFiltradasAsync(
                    idCompania,
                    solicitud.CodigoPerfil,
                    cancellationToken)
                .ConfigureAwait(false);
            var filtroVendedores = ConstruirFiltroVendedores(solicitud);
            var procesadas = await RecolectarVentasProcesadasAsync(
                    idCompania,
                    idsLugar,
                    solicitud,
                    contexto,
                    filtroVendedores,
                    cancellationToken)
                .ConfigureAwait(false);

            var filas = ConstruirFilasListadoDesdeVentasProcesadas(procesadas, contexto, zonificaciones, idCompania);
            await EnriquecerFilasDetalleListadoConPersonasYLugaresAsync(filas, idCompania, cancellationToken)
                .ConfigureAwait(false);
            await AsignarComisionVendedorMotorDetalleListadoAsync(
                    filas,
                    idCompania,
                    solicitud,
                    contexto,
                    cancellationToken)
                .ConfigureAwait(false);
            return filas;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(MensajeErrorConsulta, ex);
            throw new ErrorOperacionException(MensajeErrorConsulta, ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<IncentivosPuntosDetallePorPersonaDto>> ObtenerDetallePorPersonaAsync(
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        CancellationToken cancellationToken = default)
    {
        var listado = await ObtenerDetalleListadoAsync(solicitud, cancellationToken).ConfigureAwait(false);
        return listado
            .Select(f => new IncentivosPuntosDetallePorPersonaDto
            {
                IdVendedor = f.IdVendedor,
                DetallePorPlan = f.DetallePorPlan.ToList(),
                ReferenciasCatalogo = f.ReferenciasCatalogo.ToList(),
                TotalPuntosGanados = f.TotalPuntosGanados,
                TotalPuntosDigitalizados = f.TotalPuntosDigitalizados,
                TotalPuntosReglaMotor = f.TotalPuntosReglaMotor,
                NumeroVendedores = f.NumeroVendedores,
                NombreCompleto = f.NombreCompleto,
                NumeroIdentificacion = f.NumeroIdentificacion,
                Usuario = f.Usuario,
                NombrePerfil = f.NombrePerfil,
                Comision = f.Comision
            })
            .ToList();
    }

    private async Task<IncentivosPuntosContextoParametros> CargarContextoParametrosAsync(
        Guid idCompania,
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        CancellationToken cancellationToken)
    {
        var fechaVigencia = DateOnly.FromDateTime(solicitud.FechaInicio!.Value);
        var codigo = ResolverCodigoIncentivoParametros(solicitud);
        var parametrizacionIncentivo = await _parametrizacionIncentivoRepositorio
            .ObtenerPorCodigoAsync(codigo, idCompania, fechaVigencia, cancellationToken)
            .ConfigureAwait(false);
        var parametrosLista = new List<ParametroIncentivoDto>(parametrizacionIncentivo?.Parametros ?? []);
        await FusionarParametrosAgrupacionPorCompaniaSiFaltanEnListaAsync(
                parametrosLista,
                idCompania,
                fechaVigencia,
                cancellationToken)
            .ConfigureAwait(false);

        IReadOnlyDictionary<int, PlanCompletoInfo>? planesCatalogo = null;
        var (idAffinityNegocio, encontradoAffinity, _) = await _servicioUsuarios
            .ObtenerIdAffinityPorCompaniaAsync(idCompania, cancellationToken)
            .ConfigureAwait(false);
        if (encontradoAffinity && idAffinityNegocio.HasValue && idAffinityNegocio.Value > 0)
        {
            var planesDict = await _servicioCatalogos
                .ObtenerPlanesCompletosAsync(idAffinityNegocio.Value, cancellationToken)
                .ConfigureAwait(false);
            if (planesDict.Count > 0)
            {
                planesCatalogo = planesDict;
            }
        }

        var (puntosPorPlan, puntosUpgradePorPlan) =
            IncentivoParametrosPlanDesdeListaHelper.ConstruirMapasPuntosPorPlanDesdeParametros(
                parametrosLista,
                planesCatalogo);

        var hayMeta = IncentivoParametrosPlanDesdeListaHelper.IntentarObtenerDecimalParametroPresupuesto(
            parametrosLista,
            IncentivosPorAgenciaParametrizacionConstantes.ParametroMetaPuntosGerenteNivel1,
            out var metaNivel1);

        return new IncentivosPuntosContextoParametros(
            puntosPorPlan,
            puntosUpgradePorPlan,
            hayMeta ? metaNivel1 : (decimal?)null,
            planesCatalogo,
            parametrosLista,
            parametrizacionIncentivo?.XStageCode);
    }

    /// <summary>
    /// <see cref="IParametrizacionIncentivoRepositorio.ObtenerPorCodigoAsync"/> solo devuelve parámetros con fila en
    /// <c>IncentivoParametroIncentivos</c>. Las filas <c>Tipo=AGRUPACION</c> suelen vivir solo en <c>IncentivoParametros</c>
    /// por compañía; aquí se incorporan si faltan, usando el mismo criterio que
    /// <see cref="IParametrizacionIncentivoRepositorio.ObtenerParametrosPorCompaniaTiposParametroYRangoVigenciaAsync"/>.
    /// </summary>
    private async Task FusionarParametrosAgrupacionPorCompaniaSiFaltanEnListaAsync(
        List<ParametroIncentivoDto> parametrosLista,
        Guid idCompania,
        DateOnly fechaReferenciaEnMes,
        CancellationToken cancellationToken)
    {
        var idsPresentes = new HashSet<Guid>(parametrosLista.Select(p => p.Id));
        var primerDiaMes = new DateTime(
            fechaReferenciaEnMes.Year,
            fechaReferenciaEnMes.Month,
            1,
            0,
            0,
            0,
            DateTimeKind.Unspecified);
        var ultimoDiaMes = DateOnly.FromDateTime(primerDiaMes.AddMonths(1).AddDays(-1));
        var fechaInicioRango = DateOnly.FromDateTime(primerDiaMes);
        var candidatos = await _parametrizacionIncentivoRepositorio
            .ObtenerParametrosPorCompaniaTiposParametroYRangoVigenciaAsync(
                idCompania,
                new[]
                {
                    IncentivosPuntosParametrizacionConstantes.TipoParametroAgrupacionPorProducto,
                    IncentivosPuntosParametrizacionConstantes.TipoParametroAgrupacionPorGrupoProducto
                },
                fechaInicioRango,
                ultimoDiaMes,
                cancellationToken)
            .ConfigureAwait(false);

        foreach (var p in candidatos)
        {
            if (!string.Equals(
                    p.Tipo,
                    IncentivosPuntosParametrizacionConstantes.TipoParametroIncentivoAgrupacion,
                    StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (idsPresentes.Contains(p.Id))
            {
                continue;
            }

            parametrosLista.Add(p);
            idsPresentes.Add(p.Id);
        }
    }

    private static string ResolverCodigoIncentivoParametros(ConsultarIncentivosPuntosSolicitudDto solicitud)
    {
        if (!string.IsNullOrWhiteSpace(solicitud.CodigoIncentivoParametros))
        {
            return solicitud.CodigoIncentivoParametros.Trim();
        }

        return IncentivosPuntosParametrizacionConstantes.CodigoIncentivoParametrosPorDefecto;
    }

    private static bool IntentarResolverIdCompania(
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        out Guid idCompania)
    {
        idCompania = Guid.Empty;
        if (!string.IsNullOrWhiteSpace(solicitud.CompaniaId)
            && Guid.TryParse(solicitud.CompaniaId.AsSpan().Trim(), out var g1)
            && g1 != Guid.Empty)
        {
            idCompania = g1;
            return true;
        }

        if (!string.IsNullOrWhiteSpace(solicitud.IdCompania)
            && Guid.TryParse(solicitud.IdCompania.AsSpan().Trim(), out var g2)
            && g2 != Guid.Empty)
        {
            idCompania = g2;
            return true;
        }

        return false;
    }

    private async Task<List<Guid>> ResolverIdsLugarAsync(
        Guid idCompania,
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        CancellationToken cancellationToken)
    {
        // Si el cliente envía IdLugar explícito, usar solo esos.
        var solicitados = ParsearGuidsDesdeCadenas(solicitud.IdLugar);
        if (solicitados.Count > 0)
        {
            return solicitados;
        }

        // Sin IdLugar en request: derivar de zonificación vigente en el mes consultado.
        var inicioMes = new DateTime(
            solicitud.FechaInicio!.Value.Year,
            solicitud.FechaInicio.Value.Month,
            1,
            0,
            0,
            0,
            DateTimeKind.Unspecified);
        var finExcl = inicioMes.AddMonths(1);

        var todas = await _zonificacionVentaRepositorio
            .ConsultarTodosAsync(
                new ConsultarZonificacionVentaFiltros(IdCompania: idCompania, Activo: true),
                cancellationToken)
            .ConfigureAwait(false);

        return todas
            .Where(z => IncentivosVentasZonificacionHelper.IntervaloReporteSolapaFila(inicioMes, finExcl, z))
            .Select(z => z.IdLugar)
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();
    }

    private static List<Guid> ParsearGuidsDesdeCadenas(List<string>? valores)
    {
        if (valores == null || valores.Count == 0)
        {
            return new List<Guid>();
        }

        var vistos = new HashSet<Guid>();
        var resultado = new List<Guid>();
        foreach (var v in valores)
        {
            if (string.IsNullOrWhiteSpace(v))
            {
                continue;
            }

            if (Guid.TryParse(v.AsSpan().Trim(), out var g) && g != Guid.Empty && vistos.Add(g))
            {
                resultado.Add(g);
            }
        }

        return resultado;
    }

    private static HashSet<Guid>? ConstruirFiltroVendedores(ConsultarIncentivosPuntosSolicitudDto solicitud)
    {
        var ids = new List<Guid>();
        ids.AddRange(ParsearGuidsDesdeCadenas(solicitud.Vendedores));
        ids.AddRange(ParsearGuidsDesdeCadenas(solicitud.Gerentes));
        return ids.Count == 0 ? null : ids.ToHashSet();
    }

    private async Task<List<ZonificacionVentaEntidad>> CargarZonificacionesFiltradasAsync(
        Guid idCompania,
        string? codigoPerfil,
        CancellationToken cancellationToken)
    {
        var todas = await _zonificacionVentaRepositorio
            .ConsultarTodosAsync(
                new ConsultarZonificacionVentaFiltros(IdCompania: idCompania, Activo: true),
                cancellationToken)
            .ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(codigoPerfil))
        {
            return todas;
        }

        var codigo = codigoPerfil.Trim();
        return todas
            .Where(z =>
                z.CodigoPerfil != null
                && string.Equals(z.CodigoPerfil.Trim(), codigo, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    private async Task<List<IncentivosPuntosVentaProcesada>> RecolectarVentasProcesadasAsync(
        Guid idCompania,
        List<Guid> idsLugar,
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        IncentivosPuntosContextoParametros contexto,
        HashSet<Guid>? filtroVendedores,
        CancellationToken cancellationToken)
    {
        var salida = new List<IncentivosPuntosVentaProcesada>();
        if (idsLugar.Count == 0)
        {
            return salida;
        }

        cancellationToken.ThrowIfCancellationRequested();

        // Validación ya hecha en el caso de uso: el rango es un único mes.
        var inicioMes = new DateTime(
            solicitud.FechaInicio!.Value.Year,
            solicitud.FechaInicio.Value.Month,
            1,
            0,
            0,
            0,
            DateTimeKind.Unspecified);
        var finExcl = inicioMes.AddMonths(1);

        // PASO 1: CUB-first - Obtener cobros de primera cuota en el mes.
        var cobros = await _incentivosVentasRepositorio
            .ObtenerContratosConCobrosEnPeriodoAsync(inicioMes, finExcl, cancellationToken)
            .ConfigureAwait(false);

        if (cobros.Count == 0)
        {
            return salida;
        }

        // PASO 2: Listar ventas para los contratos cobrados en el mes, filtradas por lugares.
        var ventas = await _incentivosVentasRepositorio
            .ListarVentasPorContratosEnLugaresAsync(
                cobros.Keys,
                idsLugar,
                idCompania,
                cancellationToken)
            .ConfigureAwait(false);

        if (ventas.Count == 0)
        {
            return salida;
        }

        // PASO 3: Aplicar filtro de vendedores si se especificó.
        if (filtroVendedores != null && filtroVendedores.Count > 0)
        {
            ventas = ventas.Where(v => filtroVendedores.Contains(v.IdVendedor)).ToList();
            if (ventas.Count == 0)
            {
                return salida;
            }
        }

        var catalogoAgrupacion = IncentivosPuntosAgrupacionCatalogo.Crear(
            contexto.ParametrosLista,
            idCompania,
            DateOnly.FromDateTime(inicioMes),
            DateOnly.FromDateTime(finExcl.AddDays(-1)));
        ventas = ventas.Where(v => catalogoAgrupacion.PermiteVenta(v)).ToList();
        if (ventas.Count == 0)
        {
            return salida;
        }

        // PASO 4: Obtener IDs de ventas digitalizadas en el mes.
        var idsVentasLista = ventas.Select(v => v.IdVentas).ToList();
        var digitalizadas = await _incentivosVentasRepositorio
            .ObtenerVentasConDigitalizacionEnPeriodoAsync(idsVentasLista, inicioMes, finExcl, cancellationToken)
            .ConfigureAwait(false);

        // PASO 5: Calcular puntos para cada venta.
        foreach (var venta in ventas)
        {
            if (venta.IdVendedor == Guid.Empty)
            {
                continue;
            }

            if (!venta.IdContratoAffinity.HasValue || venta.IdContratoAffinity.Value <= 0)
            {
                continue;
            }

            // Construir CUB sintético desde los cobros del CUB-first.
            cobros.TryGetValue(venta.IdContratoAffinity.Value, out var maxFechaPago);
            var cub = new PrimeraCuotaPorContratoAffinityLectura(
                venta.IdContratoAffinity.Value,
                ExisteFilaPrincipal: true,
                MaxCmpFechaPagadaPrincipal: maxFechaPago,
                ExisteFilaInt: false,
                MaxCmpFechaPagadaInt: null);

            var dto = VentaRealizadaPuntosCalculadora.Calcular(
                venta,
                new PeriodoVentasRealizadas(inicioMes, finExcl),
                contexto.PuntosPorPlan,
                contexto.PuntosUpgradePorPlan,
                contexto.MetaPuntosNivel1,
                cub,
                digitalizadas.Contains(venta.IdVentas));

            salida.Add(new IncentivosPuntosVentaProcesada(venta, dto, digitalizadas.Contains(venta.IdVentas), inicioMes));
        }

        return salida;
    }

    private static List<IncentivosPuntosDetalleListadoFilaDto> ConstruirFilasListadoDesdeVentasProcesadas(
        List<IncentivosPuntosVentaProcesada> procesadas,
        IncentivosPuntosContextoParametros contexto,
        List<ZonificacionVentaEntidad> zonificaciones,
        Guid idCompania)
    {
        var referenciasCatalogo = ConstruirReferenciasCatalogo(contexto.ParametrosLista);
        if (procesadas.Count == 0)
        {
            return new List<IncentivosPuntosDetalleListadoFilaDto>();
        }

        var primerMesDt = procesadas[0].PrimerDiaMes;
        var primerDiaMesInforme = DateOnly.FromDateTime(primerMesDt);
        var ultimoDiaMesInforme = DateOnly.FromDateTime(primerMesDt.AddMonths(1).AddDays(-1));
        var mapasReglaMotor = IncentivosPuntosReglaTotalPuntosHelper.ConstruirMapasPuntosPorProducto(
            contexto.ParametrosLista,
            idCompania,
            primerDiaMesInforme,
            ultimoDiaMesInforme);
        var catalogoAgrupacion = IncentivosPuntosAgrupacionCatalogo.Crear(
            contexto.ParametrosLista,
            idCompania,
            primerDiaMesInforme,
            ultimoDiaMesInforme);

        var zonasPorUsuarioLugar = zonificaciones
            .Where(z => z.Activo)
            .GroupBy(z => (z.IdUsuario, z.IdLugar))
            .ToDictionary(
                g => g.Key,
                g => g.OrderByDescending(x => x.FechaInicioCambio ?? DateTime.MinValue).First());

        var porVendedor = procesadas.GroupBy(p => p.Venta.IdVendedor);
        var filas = new List<IncentivosPuntosDetalleListadoFilaDto>();

        foreach (var grupo in porVendedor)
        {
            var idVendedor = grupo.Key;
            var buckets = new Dictionary<Guid, IncentivosPuntosBucketAgrupacionAcumulado>();
            var lugaresVenta = new HashSet<Guid>();
            decimal totalGanados = 0;
            decimal totalDig = 0;
            decimal totalReglaMotor = 0;

            foreach (var item in grupo)
            {
                var v = item.Venta;
                lugaresVenta.Add(v.IdLugar);
                var cobrado = item.Dto.PuntosCobrados + item.Dto.PuntosCobradosMesesAnteriores;
                totalGanados += cobrado;
                if (item.Digitalizada && cobrado > 0m)
                {
                    totalDig += VentaRealizadaPuntosCalculadora.ObtenerPuntosUnitariosPlan(
                        v,
                        contexto.PuntosPorPlan,
                        contexto.PuntosUpgradePorPlan,
                        contexto.MetaPuntosNivel1);
                    totalReglaMotor += IncentivosPuntosReglaTotalPuntosHelper.ObtenerPuntosVentaParaReglaMotor(
                        v,
                        mapasReglaMotor.PuntosPorIdProducto,
                        mapasReglaMotor.PuntosUpgradePorIdProducto);
                }

                AcumularEnBucketAgrupacion(
                    catalogoAgrupacion,
                    buckets,
                    v,
                    item.Dto,
                    item.Digitalizada,
                    item.PrimerDiaMes,
                    contexto);
            }

            var detallePorPlan = buckets.Values
                .Select(b => b.ToDto())
                .OrderBy(d => d.NombreProductoParametrizado ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                .ThenBy(d => d.IdParametroAgrupacion)
                .ToList();

            var idLugaresOrdenados = lugaresVenta.OrderBy(x => x).ToList();
            var idLugaresConcatenados = string.Join(",", idLugaresOrdenados.Select(x => x.ToString()));
            var lugaresVigencia = idLugaresOrdenados
                .Select(idL =>
                {
                    zonasPorUsuarioLugar.TryGetValue((idVendedor, idL), out var z);
                    return new IncentivoPuntosLugarVigenciaDto
                    {
                        IdLugar = idL,
                        FechaInicioCambio = z?.FechaInicioCambio,
                        FechaFinCambio = z?.FechaFinCambio
                    };
                })
                .ToList();

            var primerDiaMesGrupo = grupo.First().PrimerDiaMes;
            var finMesExclGrupo = primerDiaMesGrupo.AddMonths(1);
            var idPerfil = IncentivosPuntosComisionVendedorMotorHelper.ResolverIdPerfilUsuarioEnPeriodo(
                idVendedor,
                idCompania,
                primerDiaMesGrupo,
                finMesExclGrupo,
                zonificaciones);

            filas.Add(new IncentivosPuntosDetalleListadoFilaDto
            {
                IdVendedor = idVendedor,
                IdPerfil = idPerfil,
                IdLugaresConcatenados = idLugaresConcatenados,
                LugaresConVigenciaZonificacion = lugaresVigencia,
                DetallePorPlan = detallePorPlan,
                ReferenciasCatalogo = referenciasCatalogo.ToList(),
                TotalPuntosGanados = totalGanados,
                TotalPuntosDigitalizados = totalDig,
                TotalPuntosReglaMotor = totalReglaMotor,
                NumeroVendedores = 0
            });
        }

        return filas.OrderBy(f => f.IdVendedor).ToList();
    }

    /// <summary>
    /// Completa nombre e identificación por vendedor para filas de resumen por mes (exportación gRPC a Reportes).
    /// </summary>
    private async Task EnriquecerFilasResumenMesConDatosPersonaAsync(
        List<IncentivosPuntosResumenMesFilaDto> filas,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        if (filas.Count == 0)
        {
            return;
        }

        var idsVendedores = filas
            .Select(f => f.IdVendedor)
            .Where(g => g != Guid.Empty)
            .ToHashSet();
        if (idsVendedores.Count == 0)
        {
            return;
        }

        try
        {
            var usuarios = await _servicioUsuarios
                .ObtenerInformacionUsuariosAsync(idsVendedores, idCompania, cancellationToken)
                .ConfigureAwait(false);

            foreach (var fila in filas)
            {
                if (!usuarios.TryGetValue(fila.IdVendedor, out var u))
                {
                    continue;
                }

                fila.NombreCompleto = u.NombreCompleto;
                fila.NumeroIdentificacion = u.NumeroIdentificacion;
            }
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "No se pudo enriquecer el resumen por mes con datos de persona (Usuarios); se devuelve el resumen sin nombre ni identificación.",
                ex);
        }
    }

    /// <summary>
    /// Completa nombre, identificación, usuario, perfil y nombres de lugares vía gRPC Usuarios y Perfil (mismo criterio que el reporte HTTP de incentivos).
    /// </summary>
    private async Task EnriquecerFilasDetalleListadoConPersonasYLugaresAsync(
        List<IncentivosPuntosDetalleListadoFilaDto> filas,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        if (filas.Count == 0)
        {
            return;
        }

        var idsVendedores = filas
            .Select(f => f.IdVendedor)
            .Where(g => g != Guid.Empty)
            .ToHashSet();

        var idsLugares = new HashSet<Guid>();
        foreach (var fila in filas)
        {
            foreach (var id in ExtraerGuidsDesdeCsv(fila.IdLugaresConcatenados))
            {
                idsLugares.Add(id);
            }
        }

        var idsPerfiles = filas
            .Where(f => f.IdPerfil is { } p && p != Guid.Empty)
            .Select(f => f.IdPerfil!.Value)
            .ToHashSet();

        var usuariosTask = idsVendedores.Count > 0
            ? _servicioUsuarios.ObtenerInformacionUsuariosAsync(idsVendedores, idCompania, cancellationToken)
            : Task.FromResult(new Dictionary<Guid, (string? NombreCompleto, string? NumeroIdentificacion, string? Usuario)>());
        var lugaresTask = idsLugares.Count > 0
            ? _servicioUsuarios.ObtenerNombresLugaresAsync(idsLugares, idCompania, cancellationToken)
            : Task.FromResult(new Dictionary<Guid, string>());

        var tareasPerfil = idsPerfiles
            .Select(async id =>
            {
                var nombre = await _obtenerNombrePerfilPorId
                    .ObtenerNombrePerfilAsync(id, cancellationToken)
                    .ConfigureAwait(false);
                return (id, nombre);
            });
        var resultadosPerfil = await Task.WhenAll(tareasPerfil).ConfigureAwait(false);
        var nombresPerfilPorId = resultadosPerfil.ToDictionary(x => x.id, x => x.nombre);

        await Task.WhenAll(usuariosTask, lugaresTask).ConfigureAwait(false);
        var usuarios = await usuariosTask.ConfigureAwait(false);
        var lugares = await lugaresTask.ConfigureAwait(false);

        foreach (var fila in filas)
        {
            if (usuarios.TryGetValue(fila.IdVendedor, out var u))
            {
                fila.NombreCompleto = u.NombreCompleto;
                fila.NumeroIdentificacion = u.NumeroIdentificacion;
                fila.Usuario = u.Usuario;
            }

            if (fila.IdPerfil is { } idPerfil
                && idPerfil != Guid.Empty
                && nombresPerfilPorId.TryGetValue(idPerfil, out var nombrePerfil))
            {
                fila.NombrePerfil = nombrePerfil;
            }

            var idsFila = ExtraerGuidsDesdeCsv(fila.IdLugaresConcatenados);
            if (idsFila.Count == 0)
            {
                continue;
            }

            var nombres = idsFila
                .Select(id => lugares.TryGetValue(id, out var n) ? n : null)
                .Where(s => !string.IsNullOrEmpty(s))
                .ToList();
            fila.NombresLugaresConcatenados = nombres.Count > 0 ? string.Join(", ", nombres) : null;
        }
    }

    private static List<Guid> ExtraerGuidsDesdeCsv(string? concatenados)
    {
        var list = new List<Guid>();
        if (string.IsNullOrWhiteSpace(concatenados))
        {
            return list;
        }

        foreach (var parte in concatenados.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (Guid.TryParse(parte, out var g) && g != Guid.Empty)
            {
                list.Add(g);
            }
        }

        return list;
    }

    private async Task AsignarComisionVendedorMotorResumenMesAsync(
        List<IncentivosPuntosResumenMesFilaDto> filas,
        Guid idCompania,
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        IncentivosPuntosContextoParametros contexto,
        CancellationToken cancellationToken)
    {
        if (filas.Count == 0)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(contexto.XStageCodeMotor))
        {
            return;
        }

        var zonificaciones = await CargarZonificacionesFiltradasAsync(
                idCompania,
                solicitud.CodigoPerfil,
                cancellationToken)
            .ConfigureAwait(false);

        foreach (var fila in filas)
        {
            if (fila.TotalPuntosReglaMotor == 0m)
            {
                fila.Comision = 0m;
                continue;
            }

            var inicioMes = new DateTime(fila.Anio, fila.Mes, 1, 0, 0, 0, DateTimeKind.Unspecified);
            var finExcl = inicioMes.AddMonths(1);
            var primerDia = DateOnly.FromDateTime(inicioMes);
            var ultimoDia = DateOnly.FromDateTime(finExcl.AddDays(-1));

            var idPerfil = IncentivosPuntosComisionVendedorMotorHelper.ResolverIdPerfilUsuarioEnPeriodo(
                fila.IdVendedor,
                idCompania,
                inicioMes,
                finExcl,
                zonificaciones);
            if (!idPerfil.HasValue)
            {
                continue;
            }

            fila.Comision = await CalcularComisionVendedorMotorParaPerfilAsync(
                    contexto,
                    idCompania,
                    idPerfil.Value,
                    primerDia,
                    ultimoDia,
                    fila.TotalPuntosReglaMotor,
                    cancellationToken)
                .ConfigureAwait(false);
        }
    }

    private async Task AsignarComisionVendedorMotorDetalleListadoAsync(
        List<IncentivosPuntosDetalleListadoFilaDto> filas,
        Guid idCompania,
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        IncentivosPuntosContextoParametros contexto,
        CancellationToken cancellationToken)
    {
        if (filas.Count == 0)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(contexto.XStageCodeMotor))
        {
            return;
        }

        var inicioMes = new DateTime(
            solicitud.FechaInicio!.Value.Year,
            solicitud.FechaInicio.Value.Month,
            1,
            0,
            0,
            0,
            DateTimeKind.Unspecified);
        var finExcl = inicioMes.AddMonths(1);
        var primerDia = DateOnly.FromDateTime(inicioMes);
        var ultimoDia = DateOnly.FromDateTime(finExcl.AddDays(-1));

        foreach (var fila in filas)
        {
            if (fila.TotalPuntosReglaMotor == 0m)
            {
                fila.Comision = 0m;
                continue;
            }

            if (!fila.IdPerfil.HasValue || fila.IdPerfil.Value == Guid.Empty)
            {
                continue;
            }

            fila.Comision = await CalcularComisionVendedorMotorParaPerfilAsync(
                    contexto,
                    idCompania,
                    fila.IdPerfil.Value,
                    primerDia,
                    ultimoDia,
                    fila.TotalPuntosReglaMotor,
                    cancellationToken)
                .ConfigureAwait(false);
        }
    }

    private async Task<decimal> CalcularComisionVendedorMotorParaPerfilAsync(
        IncentivosPuntosContextoParametros contexto,
        Guid idCompania,
        Guid idPerfilVendedor,
        DateOnly primerDiaMesCalendario,
        DateOnly ultimoDiaMesCalendario,
        decimal totalPuntosParaReglaMotor,
        CancellationToken cancellationToken)
    {
        if (!IncentivosPuntosComisionVendedorMotorHelper.IntentarObtenerListasMetaVendedor(
                contexto.ParametrosLista,
                idCompania,
                idPerfilVendedor,
                primerDiaMesCalendario,
                ultimoDiaMesCalendario,
                out var cantidades,
                out var valoresMonetarios))
        {
            return 0m;
        }

        var solicitudRegla = new CalcularReglaRequest
        {
            XStageCode = contexto.XStageCodeMotor,
            ParametrosRegla = new Dictionary<string, object?>
            {
                [IncentivosPuntosParametrizacionConstantes.ClaveParametroReglaTotalPuntos] = totalPuntosParaReglaMotor
            },
            ParametrosMotorObjeto = new Dictionary<string, object?>
            {
                [IncentivosPuntosParametrizacionConstantes.ClaveParametrosMotorCantidad] = cantidades,
                [IncentivosPuntosParametrizacionConstantes.ClaveParametrosMotorValorMonetario] = valoresMonetarios
            }
        };

        try
        {
            var respuesta = await _calcularIncentivoReglaCliente
                .CalcularAsync(solicitudRegla, cancellationToken)
                .ConfigureAwait(false);

            return ResumenIncentivosVentasMotorReglaHelper.LeerComisionDesdeResultadoMotor(respuesta.Resultado);
        }
        catch (Exception)
        {
            return 0m;
        }
    }

    private static void AcumularEnBucketAgrupacion(
        IncentivosPuntosAgrupacionCatalogo catalogoAgrupacion,
        Dictionary<Guid, IncentivosPuntosBucketAgrupacionAcumulado> buckets,
        Venta venta,
        VentaRealizadaPuntosDto dto,
        bool digitalizada,
        DateTime primerDiaMes,
        IncentivosPuntosContextoParametros contexto)
    {
        var filaAgrup = catalogoAgrupacion.ResolverAgrupacionParaVenta(venta);
        if (filaAgrup == null)
        {
            return;
        }

        if (!buckets.TryGetValue(filaAgrup.Id, out var b))
        {
            b = new IncentivosPuntosBucketAgrupacionAcumulado(filaAgrup);
            buckets[filaAgrup.Id] = b;
        }

        var inicioMes = primerDiaMes.Date;
        var finExcl = inicioMes.AddMonths(1);
        var fv = venta.FechaVenta;
        var ventaEnMes = fv.HasValue && fv.Value >= inicioMes && fv.Value < finExcl;
        var esUpgrade = venta.IdVentasPadre.HasValue && venta.IdVentasPadre.Value != Guid.Empty;
        var cobrado = dto.PuntosCobrados + dto.PuntosCobradosMesesAnteriores;

        if (cobrado <= 0m)
        {
            return;
        }

        if (esUpgrade)
        {
            b.PuntosGanadosUpgrades += cobrado;
            if (ventaEnMes)
            {
                b.UpgradesMesActualCobradas++;
            }
            else if (dto.PuntosCobradosMesesAnteriores > 0m)
            {
                b.UpgradesMesesAnterioresCobradas++;
            }

            if (digitalizada)
            {
                b.UpgradesCobradasDigitalizadas++;
            }
        }
        else
        {
            b.PuntosGanadosVentas += cobrado;
            b.VentasNuevasCobradas++;
        }

        if (digitalizada && cobrado > 0m)
        {
            b.TotalPuntosDigitalizadosPlan += VentaRealizadaPuntosCalculadora.ObtenerPuntosUnitariosPlan(
                venta,
                contexto.PuntosPorPlan,
                contexto.PuntosUpgradePorPlan,
                contexto.MetaPuntosNivel1);
        }
    }

    /// <summary>
    /// Catálogo de referencias para detalle por puntos: solo filas <c>Tipo=AGRUPACION</c>;
    /// <see cref="ReferenciasCatalogoPuntosDto.Id"/> = <c>Parametro</c>, <see cref="ReferenciasCatalogoPuntosDto.Nombre"/> = <c>Valor</c>,
    /// <see cref="ReferenciasCatalogoPuntosDto.TipoParametro"/> = columna <c>TipoParametro</c> (si viene vacía, <c>Tipo</c>).
    /// </summary>
    private static List<ReferenciasCatalogoPuntosDto> ConstruirReferenciasCatalogo(
        IReadOnlyList<ParametroIncentivoDto> parametros)
    {
        var lista = new List<ReferenciasCatalogoPuntosDto>();
        foreach (var p in parametros)
        {
            if (!string.Equals(
                    p.Tipo,
                    IncentivosPuntosParametrizacionConstantes.TipoParametroIncentivoAgrupacion,
                    StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(p.Parametro) && string.IsNullOrWhiteSpace(p.Valor))
            {
                continue;
            }

            var idParametro = (p.Parametro ?? string.Empty).Trim();
            var nombreValor = (p.Valor ?? string.Empty).Trim();
            var tipoParametro = string.IsNullOrWhiteSpace(p.TipoParametro)
                ? (p.Tipo ?? string.Empty).Trim()
                : p.TipoParametro.Trim();

            lista.Add(new ReferenciasCatalogoPuntosDto
            {
                Id = string.IsNullOrEmpty(idParametro) ? p.Id.ToString() : idParametro,
                Nombre = nombreValor,
                TipoParametro = tipoParametro
            });
        }

        return lista;
    }

    private static string FormatearEtiquetaMes(int anio, int mes)
    {
        var primerDia = new DateTime(anio, mes, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var cultura = CultureInfo.GetCultureInfo("es-ES");
        var abreviatura = cultura.DateTimeFormat.GetAbbreviatedMonthName(primerDia.Month);
        var mesMayusculas = cultura.TextInfo.ToUpper(abreviatura.TrimEnd('.'));
        return $"{mesMayusculas} - {primerDia.Year}";
    }

}
