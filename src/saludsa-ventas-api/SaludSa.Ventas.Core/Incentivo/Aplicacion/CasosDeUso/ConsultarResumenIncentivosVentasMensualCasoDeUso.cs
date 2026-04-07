using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.CasosDeUso;

/// <summary>
/// Orquesta validación de mes, expansión de lugares, parametrización de planes, agregación vía puerto y enriquecimiento con Usuarios/Perfil.
/// </summary>
public class ConsultarResumenIncentivosVentasMensualCasoDeUso : IConsultarResumenIncentivosVentasMensualCasoDeUso
{
    private readonly IObtenerAgregacionResumenIncentivosVentasMensualPort _agregacionPort;
    private readonly IServicioUsuarios _servicioUsuarios;
    private readonly IObtenerNombrePerfilPorId _obtenerNombrePerfilPorId;
    private readonly IParametrizacionIncentivoRepositorio _parametrizacionIncentivoRepositorio;
    private readonly ICalcularIncentivoReglaCliente _calcularIncentivoReglaCliente;

    /// <summary>
    /// Constructor.
    /// </summary>
    public ConsultarResumenIncentivosVentasMensualCasoDeUso(
        IObtenerAgregacionResumenIncentivosVentasMensualPort agregacionPort,
        IServicioUsuarios servicioUsuarios,
        IObtenerNombrePerfilPorId obtenerNombrePerfilPorId,
        IParametrizacionIncentivoRepositorio parametrizacionIncentivoRepositorio,
        ICalcularIncentivoReglaCliente calcularIncentivoReglaCliente)
    {
        _agregacionPort = agregacionPort ?? throw new ArgumentNullException(nameof(agregacionPort));
        _servicioUsuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
        _obtenerNombrePerfilPorId = obtenerNombrePerfilPorId ?? throw new ArgumentNullException(nameof(obtenerNombrePerfilPorId));
        _parametrizacionIncentivoRepositorio = parametrizacionIncentivoRepositorio
            ?? throw new ArgumentNullException(nameof(parametrizacionIncentivoRepositorio));
        _calcularIncentivoReglaCliente = calcularIncentivoReglaCliente
            ?? throw new ArgumentNullException(nameof(calcularIncentivoReglaCliente));
    }

    /// <inheritdoc />
    public async Task<RespuestaConsultaRepositorio<ResumenIncentivosVentasMensualFilaDto>> EjecutarAsync(
        ConsultarResumenIncentivosVentasMensualSolicitudDto solicitud,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(solicitud);

        if (string.IsNullOrWhiteSpace(solicitud.CodigoPerfil))
            throw new ValidacionDominioException("El código de perfil del informe es obligatorio.");

        ResumenIncentivosVentasMensualRangoMesValidador.ValidarMesCalendarioCompleto(solicitud.FechaInicio, solicitud.FechaFin);

        if (!Guid.TryParse(solicitud.IdCompania, out var idCompania) || idCompania == Guid.Empty)
            throw new ValidacionDominioException("El identificador de compañía debe ser un GUID válido.");

        var fechaFinExclusiva = solicitud.FechaFin.Date.AddDays(1);
        IReadOnlyList<Guid>? lugaresExpandidos = null;
        if (solicitud.Lugar is { Count: > 0 })
        {
            lugaresExpandidos = await ResolverLugaresExpandidosAsync(solicitud, idCompania, cancellationToken).ConfigureAwait(false);
            if (lugaresExpandidos == null || lugaresExpandidos.Count == 0)
                return RespuestaSinDatos(solicitud);
        }

        var codigoIncentivo = string.IsNullOrWhiteSpace(solicitud.CodigoIncentivoParametros)
            ? ResumenIncentivosVentasMensualConstantes.CodigoIncentivoParametrosPorDefecto
            : solicitud.CodigoIncentivoParametros.Trim();

        var fechaVigenciaParametros = DateOnly.FromDateTime(solicitud.FechaInicio.Date);
        var parametrizacion = await _parametrizacionIncentivoRepositorio
            .ObtenerPorCodigoAsync(codigoIncentivo, idCompania, fechaVigenciaParametros, cancellationToken)
            .ConfigureAwait(false);

        if (parametrizacion == null)
        {
            throw new ValidacionDominioException(
                $"No existe parametrización vigente del incentivo «{codigoIncentivo}» para la compañía y la fecha del informe " +
                $"(vínculo API-regla y regla aplicable a {fechaVigenciaParametros:yyyy-MM-dd}).");
        }

        var parametros = parametrizacion.Parametros;
        var (idPlanTitularSolo, idPlanTitularFamilia) =
            ResumenIncentivosVentasParametrosPlanesHelper.ObtenerIdPlanesTitularResumenIncentivosVentas(parametros);

        var fechaFinInforme = DateOnly.FromDateTime(solicitud.FechaFin.Date);

        var parametrosListaMotorComisionEjecutivo = await CargarParametrosListaMotorComisionEjecutivoAsync(
                idCompania,
                fechaVigenciaParametros,
                fechaFinInforme,
                parametrizacion.XPlan,
                cancellationToken)
            .ConfigureAwait(false);

        var (parametrosListaComisionJefatura, filasParametrosPresupuestoJefatura) =
            await CargarParametrosMotorJefaturaYPresupuestoAsync(
                    idCompania,
                    fechaVigenciaParametros,
                    fechaFinInforme,
                    parametrizacion.XPlan,
                    cancellationToken)
                .ConfigureAwait(false);

        var contextoAgregacion = new ConsultarResumenIncentivosVentasMensualContextoAgregacionDto
        {
            IdCompania = idCompania,
            FechaInicioReporte = solicitud.FechaInicio.Date,
            FechaFinReporteExclusiva = fechaFinExclusiva,
            CodigoPerfil = solicitud.CodigoPerfil.Trim(),
            IdsVendedores = solicitud.Vendedores,
            IdsGerentes = solicitud.Gerentes,
            IdsLugaresExpandidos = lugaresExpandidos,
            IdPlanTitularSolo = idPlanTitularSolo,
            IdPlanTitularFamilia = idPlanTitularFamilia
        };

        var agregadas = await _agregacionPort
            .ObtenerFilasAgregadasAsync(contextoAgregacion, cancellationToken)
            .ConfigureAwait(false);

        var contextoEnriquecimiento = new ConsultarResumenIncentivosVentasMensualContextoEnriquecimientoDto
        {
            IdCompania = idCompania,
            ParametrosIncentivo = parametros,
            IdPlanTitularSolo = idPlanTitularSolo,
            IdPlanTitularFamilia = idPlanTitularFamilia,
            CodigoXPlanRegla = parametrizacion.XPlan,
            ParametrosListaMotorComisionEjecutivo = parametrosListaMotorComisionEjecutivo,
            ParametrosListaComisionJefatura = parametrosListaComisionJefatura,
            FilasParametrosPresupuestoJefatura = filasParametrosPresupuestoJefatura,
            XStageCodeMotor = parametrizacion.XStageCode
        };

        var filasCompletas = await ConstruirFilasEnriquecidasAsync(agregadas, contextoEnriquecimiento, cancellationToken)
            .ConfigureAwait(false);

        return AplicarPaginacion(filasCompletas, solicitud);
    }

    private static RespuestaConsultaRepositorio<ResumenIncentivosVentasMensualFilaDto> RespuestaSinDatos(
        ConsultarResumenIncentivosVentasMensualSolicitudDto solicitud)
    {
        if (solicitud.Pagina.HasValue && solicitud.TamanoPagina.HasValue)
        {
            return RespuestaConsultaRepositorio<ResumenIncentivosVentasMensualFilaDto>.ConPaginacion(
                new List<ResumenIncentivosVentasMensualFilaDto>(),
                0,
                solicitud.Pagina.Value,
                solicitud.TamanoPagina.Value);
        }

        return RespuestaConsultaRepositorio<ResumenIncentivosVentasMensualFilaDto>.SinPaginacion(
            new List<ResumenIncentivosVentasMensualFilaDto>());
    }

    private async Task<List<ParametroMotorListaItemDto>> CargarParametrosListaMotorComisionEjecutivoAsync(
        Guid idCompania,
        DateOnly fechaVigenciaParametros,
        DateOnly fechaFinInforme,
        string? codigoXPlanRegla,
        CancellationToken cancellationToken)
    {
        if (!ResumenIncentivosVentasMotorReglaHelper.IndicaComisionEjecutivoMotorPorCodigoXPlan(codigoXPlanRegla))
            return new List<ParametroMotorListaItemDto>();

        var tiposComisionMotor = new[] { ResumenIncentivosVentasMensualConstantes.TipoParametroComisionEjecutivoMotor };
        var filasComisionEjecutivoMotor = await _parametrizacionIncentivoRepositorio
            .ObtenerParametrosPorCompaniaTiposParametroYRangoVigenciaAsync(
                idCompania,
                tiposComisionMotor,
                fechaVigenciaParametros,
                fechaFinInforme,
                cancellationToken)
            .ConfigureAwait(false);

        return ResumenIncentivosVentasMotorReglaHelper.MapearFilasAListaMotor(filasComisionEjecutivoMotor);
    }

    private async Task<(List<ParametroMotorListaItemDto> ListaMotor, List<ParametroIncentivoDto> FilasPresupuesto)>
        CargarParametrosMotorJefaturaYPresupuestoAsync(
            Guid idCompania,
            DateOnly fechaVigenciaParametros,
            DateOnly fechaFinInforme,
            string? codigoXPlanRegla,
            CancellationToken cancellationToken)
    {
        if (!ResumenIncentivosVentasMotorReglaHelper.IndicaComisionJefaturaMotorPorCodigoXPlan(codigoXPlanRegla))
            return (new List<ParametroMotorListaItemDto>(), new List<ParametroIncentivoDto>());

        var tiposJefatura = new[] { ResumenIncentivosVentasMensualConstantes.TipoParametroComisionJefaturaMotor };
        var filasComisionJefatura = await _parametrizacionIncentivoRepositorio
            .ObtenerParametrosPorCompaniaTiposParametroYRangoVigenciaAsync(
                idCompania,
                tiposJefatura,
                fechaVigenciaParametros,
                fechaFinInforme,
                cancellationToken)
            .ConfigureAwait(false);
        var parametrosListaComisionJefatura = ResumenIncentivosVentasMotorReglaHelper.MapearFilasAListaMotor(filasComisionJefatura);

        var tiposPresupuesto = new[] { ResumenIncentivosVentasMensualConstantes.TipoParametroPresupuestoInformeJefatura };
        var filasParametrosPresupuestoJefatura = await _parametrizacionIncentivoRepositorio
            .ObtenerParametrosPorCompaniaTiposParametroYRangoVigenciaAsync(
                idCompania,
                tiposPresupuesto,
                fechaVigenciaParametros,
                fechaFinInforme,
                cancellationToken)
            .ConfigureAwait(false);

        return (parametrosListaComisionJefatura, filasParametrosPresupuestoJefatura);
    }

    private async Task<IReadOnlyList<Guid>> ResolverLugaresExpandidosAsync(
        ConsultarResumenIncentivosVentasMensualSolicitudDto solicitud,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        var idsRaiz = solicitud.Lugar!.Where(x => x != Guid.Empty).Distinct().ToList();
        if (idsRaiz.Count == 0)
            return new List<Guid>();

        var expandidos = (await _servicioUsuarios
            .ObtenerIdsLugaresExpandidosConHijosAsync(idCompania, idsRaiz, cancellationToken)
            .ConfigureAwait(false)).ToList();

        return expandidos;
    }

    private async Task<List<ResumenIncentivosVentasMensualFilaDto>> ConstruirFilasEnriquecidasAsync(
        List<ResumenIncentivosVentasMensualFilaAgregadaDto> agregadas,
        ConsultarResumenIncentivosVentasMensualContextoEnriquecimientoDto contexto,
        CancellationToken cancellationToken)
    {
        var mapas = await CargarMapasUsuarioYGeografiaAsync(agregadas, contexto.IdCompania, cancellationToken)
            .ConfigureAwait(false);
        var totalComisionPorFila = await CalcularTotalesComisionPorFilaAsync(mapas.FilasOrdenadas, contexto, cancellationToken)
            .ConfigureAwait(false);
        var nombresPerfil = await CargarNombresPerfilPorFilasAsync(mapas.FilasOrdenadas, cancellationToken).ConfigureAwait(false);

        return ConstruirFilasDtoResultado(mapas, nombresPerfil, totalComisionPorFila);
    }

    private async Task<ConsultarResumenIncentivosVentasMensualMapasUsuarioGeografiaDto> CargarMapasUsuarioYGeografiaAsync(
        List<ResumenIncentivosVentasMensualFilaAgregadaDto> agregadas,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        var idsUsuarios = agregadas.Select(a => a.IdUsuario).Where(x => x != Guid.Empty).Distinct().ToList();
        var infoUsuarios = idsUsuarios.Count == 0
            ? new Dictionary<Guid, (string? NombreCompleto, string? NumeroIdentificacion, string? Usuario)>()
            : await _servicioUsuarios
                .ObtenerInformacionUsuariosAsync(idsUsuarios, idCompania, cancellationToken)
                .ConfigureAwait(false);

        var todosLugares = agregadas.SelectMany(a => a.IdsLugaresEnVentas).Where(x => x != Guid.Empty).Distinct().ToList();
        var mapaLugarZona = todosLugares.Count == 0
            ? new Dictionary<Guid, Guid>()
            : await _servicioUsuarios.ObtenerIdZonaPorIdsLugarAsync(todosLugares, cancellationToken).ConfigureAwait(false);

        var idsZonas = mapaLugarZona.Values.Where(x => x != Guid.Empty).Distinct().ToList();
        var zonasConRuta = idsZonas.Count == 0
            ? new Dictionary<Guid, (string? Nombre, string? RutaJerarquia)>()
            : await _servicioUsuarios
                .ObtenerZonasConRutaAsync(idsZonas, idCompania, cancellationToken)
                .ConfigureAwait(false);

        var idsZonasEnRutas = zonasConRuta.Values
            .SelectMany(z => ResumenIncentivosVentasMensualGeografiaHelper.ExtraerIdentificadoresZonaDesdeRuta(z.RutaJerarquia))
            .Where(x => x != Guid.Empty)
            .Distinct()
            .ToList();

        var idsZonasParaNombres = idsZonas
            .Concat(idsZonasEnRutas)
            .Where(x => x != Guid.Empty)
            .Distinct()
            .ToList();

        var nombresZonaPorId = idsZonasParaNombres.Count == 0
            ? new Dictionary<Guid, string>()
            : await _servicioUsuarios
                .ObtenerNombresZonasAsync(idsZonasParaNombres, idCompania, cancellationToken)
                .ConfigureAwait(false);

        foreach (var kv in zonasConRuta.Where(x => !string.IsNullOrWhiteSpace(x.Value.Nombre)))
            nombresZonaPorId[kv.Key] = kv.Value.Nombre!.Trim();

        var nombresLugar = todosLugares.Count == 0
            ? new Dictionary<Guid, string>()
            : await _servicioUsuarios
                .ObtenerNombresLugaresAsync(todosLugares, idCompania, cancellationToken)
                .ConfigureAwait(false);

        var filasOrdenadas = agregadas.OrderBy(x => x.IdUsuario).ToList();

        return new ConsultarResumenIncentivosVentasMensualMapasUsuarioGeografiaDto
        {
            InfoUsuarios = infoUsuarios,
            MapaLugarZona = mapaLugarZona,
            ZonasConRuta = zonasConRuta,
            NombresZonaPorId = nombresZonaPorId,
            NombresLugar = nombresLugar,
            FilasOrdenadas = filasOrdenadas
        };
    }

    private async Task<List<decimal>> CalcularTotalesComisionPorFilaAsync(
        List<ResumenIncentivosVentasMensualFilaAgregadaDto> filasOrdenadas,
        ConsultarResumenIncentivosVentasMensualContextoEnriquecimientoDto contexto,
        CancellationToken cancellationToken)
    {
        var totalComisionPorFila = new List<decimal>(filasOrdenadas.Count);
        foreach (var filaAgregada in filasOrdenadas)
        {
            var totalComision = await ResolverTotalComisionParaFilaAsync(filaAgregada, contexto, cancellationToken)
                .ConfigureAwait(false);
            totalComisionPorFila.Add(totalComision);
        }

        return totalComisionPorFila;
    }

    private async Task<decimal> ResolverTotalComisionParaFilaAsync(
        ResumenIncentivosVentasMensualFilaAgregadaDto filaAgregada,
        ConsultarResumenIncentivosVentasMensualContextoEnriquecimientoDto contexto,
        CancellationToken cancellationToken)
    {
        if (DebeUsarMotorComisionJefaturaParaFila(
                filaAgregada,
                contexto.CodigoXPlanRegla,
                contexto.ParametrosListaComisionJefatura))
        {
            return await CalcularComisionJefaturaConMotorAsync(
                    new ConsultarResumenIncentivosVentasMensualComisionJefaturaMotorParametrosDto
                    {
                        ParametrosListaComisionJefatura = contexto.ParametrosListaComisionJefatura,
                        FilasParametrosPresupuestoJefatura = contexto.FilasParametrosPresupuestoJefatura,
                        ParametrosIncentivoHunter = contexto.ParametrosIncentivo,
                        Fila = filaAgregada,
                        IdPlanTitularSolo = contexto.IdPlanTitularSolo,
                        IdPlanTitularFamilia = contexto.IdPlanTitularFamilia,
                        XStageCodeMotor = contexto.XStageCodeMotor
                    },
                    cancellationToken)
                .ConfigureAwait(false);
        }

        if (DebeUsarMotorComisionEjecutivoParaFila(
                filaAgregada,
                contexto.CodigoXPlanRegla,
                contexto.ParametrosListaMotorComisionEjecutivo))
        {
            return await CalcularComisionEjecutivoConMotorAsync(
                    contexto.ParametrosListaMotorComisionEjecutivo,
                    contexto.ParametrosIncentivo,
                    filaAgregada,
                    contexto.IdPlanTitularSolo,
                    contexto.IdPlanTitularFamilia,
                    contexto.XStageCodeMotor,
                    cancellationToken)
                .ConfigureAwait(false);
        }

        return ResumenIncentivosVentasComisionHunterHelper.CalcularComisionTotalPorTramos(
            contexto.ParametrosIncentivo,
            filaAgregada.VentasTitularSolo,
            filaAgregada.VentasTitularFamilia,
            contexto.IdPlanTitularSolo,
            contexto.IdPlanTitularFamilia);
    }

    private async Task<Dictionary<Guid, string?>> CargarNombresPerfilPorFilasAsync(
        List<ResumenIncentivosVentasMensualFilaAgregadaDto> filasOrdenadas,
        CancellationToken cancellationToken)
    {
        var nombresPerfil = new Dictionary<Guid, string?>();
        foreach (var idPerfil in filasOrdenadas
                     .Select(a => a.IdPerfilNexsa)
                     .Where(x => x.HasValue && x.Value != Guid.Empty)
                     .Select(x => x!.Value)
                     .Distinct())
        {
            nombresPerfil[idPerfil] = await _obtenerNombrePerfilPorId
                .ObtenerNombrePerfilAsync(idPerfil, cancellationToken)
                .ConfigureAwait(false);
        }

        return nombresPerfil;
    }

    private static List<ResumenIncentivosVentasMensualFilaDto> ConstruirFilasDtoResultado(
        ConsultarResumenIncentivosVentasMensualMapasUsuarioGeografiaDto mapas,
        Dictionary<Guid, string?> nombresPerfil,
        List<decimal> totalComisionPorFila)
    {
        var filasOrdenadas = mapas.FilasOrdenadas;
        var resultado = new List<ResumenIncentivosVentasMensualFilaDto>(filasOrdenadas.Count);
        for (var indice = 0; indice < filasOrdenadas.Count; indice++)
        {
            var a = filasOrdenadas[indice];
            mapas.InfoUsuarios.TryGetValue(a.IdUsuario, out var info);
            var (ciudad, departamento) = ResolverGeografiaFila(
                a,
                mapas.MapaLugarZona,
                mapas.ZonasConRuta,
                mapas.NombresLugar,
                mapas.NombresZonaPorId);
            string? perfil = null;
            if (a.IdPerfilNexsa is { } idP && idP != Guid.Empty && nombresPerfil.TryGetValue(idP, out var np))
                perfil = np;

            resultado.Add(new ResumenIncentivosVentasMensualFilaDto
            {
                IdUsuario = a.IdUsuario,
                Identificacion = info.NumeroIdentificacion,
                Nombre = info.NombreCompleto,
                Perfil = perfil,
                Ciudad = ciudad,
                Departamento = departamento,
                ConPresupuesto = a.ConPresupuesto,
                NumeroVendedores = a.NumeroVendedores,
                TotalVentas = a.TotalVentas,
                VentasTitularSolo = a.VentasTitularSolo,
                VentasTitularFamilia = a.VentasTitularFamilia,
                TotalComision = totalComisionPorFila[indice]
            });
        }

        return resultado;
    }

    private static bool DebeUsarMotorComisionJefaturaParaFila(
        ResumenIncentivosVentasMensualFilaAgregadaDto filaAgregada,
        string? codigoXPlanRegla,
        IReadOnlyList<ParametroMotorListaItemDto> parametrosListaComisionJefatura) =>
        filaAgregada.EsFilaInformeGerente
        && parametrosListaComisionJefatura.Count > 0
        && ResumenIncentivosVentasMotorReglaHelper.IndicaComisionJefaturaMotorPorCodigoXPlan(codigoXPlanRegla);

    private async Task<decimal> CalcularComisionJefaturaConMotorAsync(
        ConsultarResumenIncentivosVentasMensualComisionJefaturaMotorParametrosDto parametros,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(parametros);
        var fila = parametros.Fila;

        if (!ResumenIncentivosVentasPresupuestoJefaturaHelper.IntentarObtenerValoresPresupuestoYCumplimiento(
                parametros.FilasParametrosPresupuestoJefatura,
                out var valorPresupuesto,
                out var valorCumplimientoOpcional))
        {
            return ResumenIncentivosVentasComisionHunterHelper.CalcularComisionTotalPorTramos(
                parametros.ParametrosIncentivoHunter,
                fila.VentasTitularSolo,
                fila.VentasTitularFamilia,
                parametros.IdPlanTitularSolo,
                parametros.IdPlanTitularFamilia);
        }

        if (fila.NumeroVendedores <= 0)
        {
            return ResumenIncentivosVentasComisionHunterHelper.CalcularComisionTotalPorTramos(
                parametros.ParametrosIncentivoHunter,
                fila.VentasTitularSolo,
                fila.VentasTitularFamilia,
                parametros.IdPlanTitularSolo,
                parametros.IdPlanTitularFamilia);
        }

        var itemsMotor = ResumenIncentivosVentasMotorReglaHelper.FiltrarYOrdenarItemsMotorComisionJefatura(
            parametros.ParametrosListaComisionJefatura,
            fila.IdPerfilNexsa);

        if (itemsMotor.Count == 0)
        {
            return ResumenIncentivosVentasComisionHunterHelper.CalcularComisionTotalPorTramos(
                parametros.ParametrosIncentivoHunter,
                fila.VentasTitularSolo,
                fila.VentasTitularFamilia,
                parametros.IdPlanTitularSolo,
                parametros.IdPlanTitularFamilia);
        }

        var porcentajeCumplimiento = ResumenIncentivosVentasPresupuestoJefaturaHelper.CalcularPorcentajeCumplimientoPresupuestoEquipo(
            fila.TotalVentas,
            fila.NumeroVendedores,
            valorPresupuesto);

        return await InvocarMotorComisionJefaturaAsync(
                itemsMotor,
                fila.TotalVentas,
                porcentajeCumplimiento,
                valorCumplimientoOpcional,
                parametros.XStageCodeMotor,
                cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task<decimal> InvocarMotorComisionJefaturaAsync(
        IReadOnlyList<ParametroMotorListaItemDto> parametrosListaOrdenados,
        int totalVentasEquipo,
        decimal porcentajeCumplimientoPresupuesto,
        decimal? valorCumplimientoOpcional,
        string? xStageCodeMotor,
        CancellationToken cancellationToken)
    {
        var parametrosRegla = new Dictionary<string, object?>
        {
            [ResumenIncentivosVentasMensualConstantes.ClaveJsonParametroReglaTotalVentasEquipoMotor] = totalVentasEquipo,
            [ResumenIncentivosVentasMensualConstantes.ClaveJsonParametroReglaPorcentajePresupuestoJefaturaMotor] =
                porcentajeCumplimientoPresupuesto
        };

        if (valorCumplimientoOpcional.HasValue)
        {
            parametrosRegla[ResumenIncentivosVentasMensualConstantes.ClaveJsonParametroReglaValorCumplimientoJefaturaMotor] =
                valorCumplimientoOpcional.Value;
        }

        var solicitudRegla = new CalcularReglaRequest
        {
            ParametrosRegla = parametrosRegla,
            ParametrosListaMotor = parametrosListaOrdenados,
            Parametros = Array.Empty<ParametroItemDto>(),
            XStageCode = xStageCodeMotor
        };

        var respuesta = await _calcularIncentivoReglaCliente
            .CalcularAsync(solicitudRegla, cancellationToken)
            .ConfigureAwait(false);

        return ResumenIncentivosVentasMotorReglaHelper.LeerComisionDesdeResultadoMotor(respuesta.Resultado);
    }

    private static bool DebeUsarMotorComisionEjecutivoParaFila(
        ResumenIncentivosVentasMensualFilaAgregadaDto filaAgregada,
        string? codigoXPlanRegla,
        IReadOnlyList<ParametroMotorListaItemDto> parametrosListaMotorComisionEjecutivo) =>
        !filaAgregada.EsFilaInformeGerente
        && parametrosListaMotorComisionEjecutivo.Count > 0
        && ResumenIncentivosVentasMotorReglaHelper.IndicaComisionEjecutivoMotorPorCodigoXPlan(codigoXPlanRegla);

    private async Task<decimal> CalcularComisionEjecutivoConMotorAsync(
        IReadOnlyList<ParametroMotorListaItemDto> parametrosMotorTodosPlanes,
        IReadOnlyList<ParametroIncentivoDto> parametrosIncentivoHunter,
        ResumenIncentivosVentasMensualFilaAgregadaDto fila,
        int idPlanTitularSolo,
        int idPlanTitularFamilia,
        string? xStageCodeMotor,
        CancellationToken cancellationToken)
    {
        decimal suma = 0m;

        if (fila.VentasTitularSolo > 0)
        {
            suma += await ResolverComisionUnPlanMotorPreferenteAsync(
                    parametrosMotorTodosPlanes,
                    parametrosIncentivoHunter,
                    idPlanTitularSolo,
                    fila.VentasTitularSolo,
                    fila.IdPerfilNexsa,
                    xStageCodeMotor,
                    cancellationToken)
                .ConfigureAwait(false);
        }

        if (fila.VentasTitularFamilia > 0)
        {
            suma += await ResolverComisionUnPlanMotorPreferenteAsync(
                    parametrosMotorTodosPlanes,
                    parametrosIncentivoHunter,
                    idPlanTitularFamilia,
                    fila.VentasTitularFamilia,
                    fila.IdPerfilNexsa,
                    xStageCodeMotor,
                    cancellationToken)
                .ConfigureAwait(false);
        }

        return suma;
    }

    private async Task<decimal> ResolverComisionUnPlanMotorPreferenteAsync(
        IReadOnlyList<ParametroMotorListaItemDto> parametrosMotorTodosPlanes,
        IReadOnlyList<ParametroIncentivoDto> parametrosIncentivoHunter,
        int idPlan,
        int ventasEnPlan,
        Guid? idPerfilNexsaVendedor,
        string? xStageCodeMotor,
        CancellationToken cancellationToken)
    {
        var itemsMotor = ResumenIncentivosVentasMotorReglaHelper.FiltrarYOrdenarItemsMotorComisionEjecutivoPorPlan(
            parametrosMotorTodosPlanes,
            idPlan,
            idPerfilNexsaVendedor);

        if (itemsMotor.Count > 0)
        {
            return await InvocarMotorComisionEjecutivoUnPlanAsync(
                    itemsMotor,
                    ventasEnPlan,
                    xStageCodeMotor,
                    cancellationToken)
                .ConfigureAwait(false);
        }

        return ResumenIncentivosVentasComisionHunterHelper.CalcularComisionHunterParaUnPlan(
            parametrosIncentivoHunter,
            idPlan,
            ventasEnPlan);
    }

    private async Task<decimal> InvocarMotorComisionEjecutivoUnPlanAsync(
        IReadOnlyList<ParametroMotorListaItemDto> parametrosListaOrdenados,
        int ventas,
        string? xStageCodeMotor,
        CancellationToken cancellationToken)
    {
        var parametrosRegla = new Dictionary<string, object?>
        {
            [ResumenIncentivosVentasMensualConstantes.ClaveJsonParametroReglaVentasMotor] = ventas
        };

        var solicitudRegla = new CalcularReglaRequest
        {
            ParametrosRegla = parametrosRegla,
            ParametrosListaMotor = parametrosListaOrdenados,
            Parametros = Array.Empty<ParametroItemDto>(),
            XStageCode = xStageCodeMotor
        };

        var respuesta = await _calcularIncentivoReglaCliente
            .CalcularAsync(solicitudRegla, cancellationToken)
            .ConfigureAwait(false);

        return ResumenIncentivosVentasMotorReglaHelper.LeerComisionDesdeResultadoMotor(respuesta.Resultado);
    }

    private static (string Ciudad, string Departamento) ResolverGeografiaFila(
        ResumenIncentivosVentasMensualFilaAgregadaDto fila,
        Dictionary<Guid, Guid> mapaLugarZona,
        Dictionary<Guid, (string? Nombre, string? RutaJerarquia)> zonasConRuta,
        Dictionary<Guid, string> nombresLugar,
        IReadOnlyDictionary<Guid, string> nombresZonaPorId)
    {
        var ciudades = new List<string>();
        var departamentos = new List<string>();
        foreach (var idLugar in fila.IdsLugaresEnVentas.Where(x => x != Guid.Empty).Distinct().OrderBy(x => x))
        {
            nombresLugar.TryGetValue(idLugar, out var nombreLugar);
            if (!mapaLugarZona.TryGetValue(idLugar, out var idZona) || idZona == Guid.Empty)
            {
                var soloDep = string.IsNullOrWhiteSpace(nombreLugar) ? string.Empty : nombreLugar.Trim();
                if (soloDep.Length > 0)
                    departamentos.Add(soloDep);
                continue;
            }

            zonasConRuta.TryGetValue(idZona, out var zr);
            var (ciu, dep) = ResumenIncentivosVentasMensualGeografiaHelper.ResolverCiudadDepartamentoDesdeRutaConNombresZona(
                zr.RutaJerarquia,
                nombreLugar,
                nombresZonaPorId);
            if (ciu.Length > 0)
                ciudades.Add(ciu);
            if (dep.Length > 0)
                departamentos.Add(dep);
        }

        var sep = ResumenIncentivosVentasMensualConstantes.SeparadorTextoMultiLugar;
        return (
            ResumenIncentivosVentasMensualGeografiaHelper.ConcatenarTextosOrdenados(ciudades, sep),
            ResumenIncentivosVentasMensualGeografiaHelper.ConcatenarTextosOrdenados(departamentos, sep));
    }

    private static RespuestaConsultaRepositorio<ResumenIncentivosVentasMensualFilaDto> AplicarPaginacion(
        List<ResumenIncentivosVentasMensualFilaDto> filasOrdenadas,
        ConsultarResumenIncentivosVentasMensualSolicitudDto solicitud)
    {
        if (solicitud.Pagina is not { } pagina || solicitud.TamanoPagina is not { } tamano || tamano <= 0 || pagina < 1)
            return RespuestaConsultaRepositorio<ResumenIncentivosVentasMensualFilaDto>.SinPaginacion(filasOrdenadas);

        var total = filasOrdenadas.Count;
        var slice = filasOrdenadas
            .Skip((pagina - 1) * tamano)
            .Take(tamano)
            .ToList();

        return RespuestaConsultaRepositorio<ResumenIncentivosVentasMensualFilaDto>.ConPaginacion(slice, total, pagina, tamano);
    }
}
