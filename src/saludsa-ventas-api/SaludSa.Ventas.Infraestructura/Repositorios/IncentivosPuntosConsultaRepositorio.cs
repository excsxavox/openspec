using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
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
    private const string MensajeErrorComisionMotorPerfil =
        "Error al calcular comisión del motor de reglas para un perfil en incentivos por puntos.";
    private const string SUFIJO_PROPIEDAD_DEPENDENCIA_NULA = " no puede ser nulo.";

    private readonly IZonificacionVentaRepositorio _zonificacionVentaRepositorio;
    private readonly IParametrizacionIncentivoRepositorio _parametrizacionIncentivoRepositorio;
    private readonly IIncentivosVentasRepositorio _incentivosVentasRepositorio;
    private readonly IServicioUsuarios _servicioUsuarios;
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly ICalcularIncentivoReglaCliente _calcularIncentivoReglaCliente;
    private readonly IObtenerNombresPerfilesPorIds _obtenerNombresPerfilesPorIds;
    private readonly IPresupuestoIncentivosConsultaRepositorio _presupuestoIncentivosConsulta;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el repositorio con dependencias de zonificación, parametrización, ventas e incentivos.
    /// </summary>
    public IncentivosPuntosConsultaRepositorio(
        IncentivosPuntosConsultaRepositorioDependencias dependencias,
        ILoggerPort loggerEventGrid)
    {
        ArgumentNullException.ThrowIfNull(dependencias);
        _zonificacionVentaRepositorio = dependencias.ZonificacionVentaRepositorio
            ?? throw new ArgumentNullException(
                nameof(dependencias),
                $"{nameof(IncentivosPuntosConsultaRepositorioDependencias.ZonificacionVentaRepositorio)}{SUFIJO_PROPIEDAD_DEPENDENCIA_NULA}");
        _parametrizacionIncentivoRepositorio = dependencias.ParametrizacionIncentivoRepositorio
            ?? throw new ArgumentNullException(
                nameof(dependencias),
                $"{nameof(IncentivosPuntosConsultaRepositorioDependencias.ParametrizacionIncentivoRepositorio)}{SUFIJO_PROPIEDAD_DEPENDENCIA_NULA}");
        _incentivosVentasRepositorio = dependencias.IncentivosVentasRepositorio
            ?? throw new ArgumentNullException(
                nameof(dependencias),
                $"{nameof(IncentivosPuntosConsultaRepositorioDependencias.IncentivosVentasRepositorio)}{SUFIJO_PROPIEDAD_DEPENDENCIA_NULA}");
        _servicioUsuarios = dependencias.ServicioUsuarios
            ?? throw new ArgumentNullException(
                nameof(dependencias),
                $"{nameof(IncentivosPuntosConsultaRepositorioDependencias.ServicioUsuarios)}{SUFIJO_PROPIEDAD_DEPENDENCIA_NULA}");
        _servicioCatalogos = dependencias.ServicioCatalogos
            ?? throw new ArgumentNullException(
                nameof(dependencias),
                $"{nameof(IncentivosPuntosConsultaRepositorioDependencias.ServicioCatalogos)}{SUFIJO_PROPIEDAD_DEPENDENCIA_NULA}");
        _calcularIncentivoReglaCliente = dependencias.CalcularIncentivoReglaCliente
            ?? throw new ArgumentNullException(
                nameof(dependencias),
                $"{nameof(IncentivosPuntosConsultaRepositorioDependencias.CalcularIncentivoReglaCliente)}{SUFIJO_PROPIEDAD_DEPENDENCIA_NULA}");
        _obtenerNombresPerfilesPorIds = dependencias.ObtenerNombresPerfilesPorIds
            ?? throw new ArgumentNullException(
                nameof(dependencias),
                $"{nameof(IncentivosPuntosConsultaRepositorioDependencias.ObtenerNombresPerfilesPorIds)}{SUFIJO_PROPIEDAD_DEPENDENCIA_NULA}");
        _presupuestoIncentivosConsulta = dependencias.PresupuestoIncentivosConsulta
            ?? throw new ArgumentNullException(
                nameof(dependencias),
                $"{nameof(IncentivosPuntosConsultaRepositorioDependencias.PresupuestoIncentivosConsulta)}{SUFIJO_PROPIEDAD_DEPENDENCIA_NULA}");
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
            var idCompania = RequerirIdCompaniaValido(solicitud);
            AsegurarFechasInicioFinPresentes(solicitud);

            var idsLugar = await ResolverIdsLugarAsync(idCompania, solicitud, cancellationToken)
                .ConfigureAwait(false);
            if (idsLugar.Count == 0)
            {
                return new List<IncentivosPuntosResumenMesFilaDto>();
            }

            var (inicioMesInforme, finMesInformeExcl) = ObtenerInicioMesYFinExcluido(solicitud.FechaInicio!.Value);
            var idsPerfilFiltro = IncentivosVentasPerfilesZonificacionHelper.ObtenerIdsPerfilZonificacionDesdePerfilesYPorRaiz(
                solicitud.Perfiles,
                solicitud.CodigoPerfil);
            var debeAgregarEquipoGerente = IncentivosPuntosGerenteAgregacionHelper.DebeAgregarVentasEquipoBajoAgregadoGerente(
                null,
                solicitud.CodigoPerfil);
            var (paresUsuarioLugarZonaEnMes, zonificacionesAgregadoGerente) =
                await ResolverParesZonaYZonificacionesGerenteResumenMesAsync(
                        new ParametrosResolverZonificacionResumenMes(
                            idCompania,
                            solicitud,
                            idsLugar,
                            inicioMesInforme,
                            finMesInformeExcl,
                            idsPerfilFiltro,
                            debeAgregarEquipoGerente),
                        cancellationToken)
                    .ConfigureAwait(false);

            var idsGerentesExplicitos = ParsearGuidsDesdeCadenas(solicitud.Gerentes);
            var idsGerentesAlcanceInforme = debeAgregarEquipoGerente && zonificacionesAgregadoGerente is { Count: > 0 }
                ? IncentivosPuntosGerenteAgregacionHelper.ResolverIdsGerentesAlcanceIncentivosPuntos(
                    idsGerentesExplicitos,
                    zonificacionesAgregadoGerente,
                    idCompania,
                    idsLugar,
                    inicioMesInforme,
                    finMesInformeExcl)
                : new List<Guid>();

            var contexto = await CargarContextoParametrosAsync(idCompania, solicitud, cancellationToken)
                .ConfigureAwait(false);
            var filtroVendedores = ConstruirFiltroVendedores(solicitud);
            var procesadas = await RecolectarVentasProcesadasAsync(
                    idCompania,
                    idsLugar,
                    solicitud,
                    contexto,
                    filtroVendedores,
                    paresUsuarioLugarZonaEnMes,
                    cancellationToken)
                .ConfigureAwait(false);
            var primerDiaReglaMotor = DateOnly.FromDateTime(inicioMesInforme);
            var ultimoDiaReglaMotor = DateOnly.FromDateTime(finMesInformeExcl.AddDays(-1));
            var mapasReglaMotor = IncentivosPuntosReglaTotalPuntosHelper.ConstruirMapasPuntosPorProducto(
                contexto.ParametrosLista,
                idCompania,
                primerDiaReglaMotor,
                ultimoDiaReglaMotor);

            var mapasCalculoUnitario =
                VentaRealizadaPuntosMapasCalculoUnitario.DesdeContextoIncentivosPuntos(contexto);
            var acum = AcumularTotalesResumenMesDesdeVentasProcesadas(
                procesadas,
                debeAgregarEquipoGerente,
                zonificacionesAgregadoGerente,
                idsGerentesAlcanceInforme,
                idCompania,
                mapasCalculoUnitario,
                mapasReglaMotor);

            var lista = ConstruirListaOrdenadaResumenMesDesdeAcumulacion(acum);

            await PostProcesarListaResumenMesAsync(
                    new PostProcesarListaResumenMesParametros(
                        new PostProcesarListaResumenMesContexto(
                            lista,
                            procesadas,
                            idCompania,
                            solicitud,
                            contexto,
                            inicioMesInforme),
                        new PostProcesarListaResumenMesFiltrosGerente(
                            debeAgregarEquipoGerente,
                            idsGerentesAlcanceInforme,
                            zonificacionesAgregadoGerente,
                            idsPerfilFiltro)),
                    cancellationToken)
                .ConfigureAwait(false);

            return lista;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(MensajeErrorConsulta, ex);
            throw new ErrorOperacionException(MensajeErrorConsulta, ex);
        }
    }

    /// <summary>
    /// Resuelve pares usuario-lugar de zonificación y, si aplica, las zonas usadas para agregación por gerente en resumen mensual.
    /// </summary>
    private async Task<(
        HashSet<(Guid IdUsuario, Guid IdLugar)>? ParesUsuarioLugarZonaEnMes,
        IReadOnlyList<ZonificacionVentaEntidad>? ZonificacionesAgregadoGerente)> ResolverParesZonaYZonificacionesGerenteResumenMesAsync(
        ParametrosResolverZonificacionResumenMes parametros,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(parametros);
        var idCompania = parametros.IdCompania;
        var solicitud = parametros.Solicitud;
        var idsLugar = parametros.IdsLugar;
        var inicioMesInforme = parametros.InicioMesInforme;
        var finMesInformeExcl = parametros.FinMesInformeExcl;
        var idsPerfilFiltro = parametros.IdsPerfilFiltro;
        var debeAgregarEquipoGerente = parametros.DebeAgregarEquipoGerente;

        HashSet<(Guid IdUsuario, Guid IdLugar)>? paresUsuarioLugarZonaEnMes = null;
        IReadOnlyList<ZonificacionVentaEntidad>? zonificacionesAgregadoGerente = null;
        if (idsPerfilFiltro is { Count: > 0 })
        {
            List<ZonificacionVentaEntidad> zonasParaFiltroVentas;
            if (debeAgregarEquipoGerente)
            {
                zonasParaFiltroVentas = await _zonificacionVentaRepositorio
                    .ConsultarTodosAsync(new ConsultarZonificacionVentaFiltros(IdCompania: idCompania), cancellationToken)
                    .ConfigureAwait(false);
                zonasParaFiltroVentas = zonasParaFiltroVentas
                    .Where(z => IncentivosVentasZonificacionHelper.IntervaloReporteSolapaFila(
                        inicioMesInforme,
                        finMesInformeExcl,
                        z))
                    .Where(z => idsLugar.Contains(z.IdLugar))
                    .Where(z => IncentivosVentasZonificacionHelper.FilaZonificacionCuentaParaResolucionVendedoresPorPerfil(
                        z,
                        solicitud.CodigoPerfil))
                    .ToList();
                zonificacionesAgregadoGerente = zonasParaFiltroVentas;
            }
            else
            {
                zonasParaFiltroVentas = await CargarZonificacionesFiltradasAsync(
                        idCompania,
                        codigoPerfilFiltroIgualdad: null,
                        solicitudParaFiltroIdPerfil: solicitud,
                        cancellationToken)
                    .ConfigureAwait(false);
            }

            paresUsuarioLugarZonaEnMes = ConstruirParesUsuarioLugarZonificacionSolapanMes(
                zonasParaFiltroVentas,
                idCompania,
                inicioMesInforme,
                finMesInformeExcl,
                zonificacionesPreFiltradasParaPares: debeAgregarEquipoGerente);
        }
        else if (debeAgregarEquipoGerente)
        {
            var zonasAg = await _zonificacionVentaRepositorio
                .ConsultarTodosAsync(new ConsultarZonificacionVentaFiltros(IdCompania: idCompania), cancellationToken)
                .ConfigureAwait(false);
            zonificacionesAgregadoGerente = zonasAg
                .Where(z => IncentivosVentasZonificacionHelper.IntervaloReporteSolapaFila(
                    inicioMesInforme,
                    finMesInformeExcl,
                    z))
                .Where(z => idsLugar.Contains(z.IdLugar))
                .Where(z => IncentivosVentasZonificacionHelper.FilaZonificacionCuentaParaResolucionVendedoresPorPerfil(
                    z,
                    solicitud.CodigoPerfil))
                .ToList();
        }

        return (paresUsuarioLugarZonaEnMes, zonificacionesAgregadoGerente);
    }

    /// <summary>
    /// Agrega puntos ganados, digitalizados y de regla motor por vendedor (o clave agregada por gerente) a partir de ventas procesadas.
    /// </summary>
    private static Dictionary<(int Anio, int Mes, Guid IdVendedor), (decimal Ganados, decimal Dig, decimal ReglaMotor)>
        AcumularTotalesResumenMesDesdeVentasProcesadas(
            List<IncentivosPuntosVentaProcesada> procesadas,
            bool debeAgregarEquipoGerente,
            IReadOnlyList<ZonificacionVentaEntidad>? zonificacionesAgregadoGerente,
            List<Guid> idsGerentesAlcanceInforme,
            Guid idCompania,
            VentaRealizadaPuntosMapasCalculoUnitario mapasCalculoUnitario,
            (Dictionary<int, decimal> PuntosPorIdProducto, Dictionary<int, decimal> PuntosUpgradePorIdProducto) mapasReglaMotor)
    {
        var acum = new Dictionary<(int Anio, int Mes, Guid IdVendedor), (decimal Ganados, decimal Dig, decimal ReglaMotor)>();
        foreach (var item in procesadas)
        {
            var mes = item.PrimerDiaMes;
            var idClaveVendedor = item.Venta.IdVendedor;
            if (debeAgregarEquipoGerente
                && zonificacionesAgregadoGerente is { Count: > 0 }
                && idsGerentesAlcanceInforme.Count > 0)
            {
                var fechaVenta = item.Venta.FechaVenta ?? mes;
                idClaveVendedor = IncentivosPuntosGerenteAgregacionHelper.ResolverIdVendedorAgregadoGerenteIncentivosPuntos(
                    zonificacionesAgregadoGerente,
                    idCompania,
                    item.Venta.IdVendedor,
                    item.Venta.IdLugar,
                    fechaVenta,
                    idsGerentesAlcanceInforme);
            }

            var clave = (mes.Year, mes.Month, idClaveVendedor);
            var cobrado = item.Dto.PuntosCobrados + item.Dto.PuntosCobradosMesesAnteriores;
            acum.TryGetValue(clave, out var prev);
            var ganados = prev.Ganados + cobrado;
            var dig = prev.Dig;
            var reglaMotor = prev.ReglaMotor;
            if (item.Digitalizada && cobrado > 0m)
            {
                dig += VentaRealizadaPuntosCalculadora.ObtenerPuntosUnitariosPlan(
                    item.Venta,
                    mapasCalculoUnitario);
                reglaMotor += IncentivosPuntosReglaTotalPuntosHelper.ObtenerPuntosVentaParaReglaMotor(
                    item.Venta,
                    mapasReglaMotor.PuntosPorIdProducto,
                    mapasReglaMotor.PuntosUpgradePorIdProducto);
            }

            acum[clave] = (ganados, dig, reglaMotor);
        }

        return acum;
    }

    /// <summary>
    /// Construye la lista ordenada de filas de resumen mensual a partir del diccionario acumulado.
    /// </summary>
    private static List<IncentivosPuntosResumenMesFilaDto> ConstruirListaOrdenadaResumenMesDesdeAcumulacion(
        Dictionary<(int Anio, int Mes, Guid IdVendedor), (decimal Ganados, decimal Dig, decimal ReglaMotor)> acum)
    {
        return acum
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
    }

    /// <summary>
    /// Ordena filas de resumen por año, mes e id de vendedor (orden estable equivalente a OrderBy/ThenBy).
    /// </summary>
    private static void OrdenarFilasResumenMes(List<IncentivosPuntosResumenMesFilaDto> lista) =>
        lista.Sort(static (a, b) =>
        {
            var c = a.Anio.CompareTo(b.Anio);
            if (c != 0)
            {
                return c;
            }

            c = a.Mes.CompareTo(b.Mes);
            return c != 0 ? c : a.IdVendedor.CompareTo(b.IdVendedor);
        });

    /// <summary>
    /// Construye el selector de id vendedor para claves de lugares cuando el informe agrega bajo gerente.
    /// </summary>
    private static Func<IncentivosPuntosVentaProcesada, Guid>? CrearIdVendedorParaClaveLugaresResumenMesSiAplica(
        bool debeAgregarEquipoGerente,
        IReadOnlyList<ZonificacionVentaEntidad>? zonificacionesAgregadoGerente,
        List<Guid> idsGerentesAlcanceInforme,
        Guid idCompania)
    {
        if (!debeAgregarEquipoGerente
            || zonificacionesAgregadoGerente is not { Count: > 0 }
            || idsGerentesAlcanceInforme.Count == 0)
        {
            return null;
        }

        return item =>
        {
            var fechaVenta = item.Venta.FechaVenta ?? item.PrimerDiaMes;
            return IncentivosPuntosGerenteAgregacionHelper.ResolverIdVendedorAgregadoGerenteIncentivosPuntos(
                zonificacionesAgregadoGerente,
                idCompania,
                item.Venta.IdVendedor,
                item.Venta.IdLugar,
                fechaVenta,
                idsGerentesAlcanceInforme);
        };
    }

    /// <summary>
    /// Completa perfil, lugares, filtros de alcance, comisión motor y datos de persona en el resumen mensual.
    /// </summary>
    private async Task PostProcesarListaResumenMesAsync(
        PostProcesarListaResumenMesParametros parametros,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(parametros);
        var lista = parametros.ContextoLista.Lista;
        var procesadas = parametros.ContextoLista.Procesadas;
        var idCompania = parametros.ContextoLista.IdCompania;
        var solicitud = parametros.ContextoLista.Solicitud;
        var contexto = parametros.ContextoLista.Contexto;
        var inicioMesInforme = parametros.ContextoLista.InicioMesInforme;
        var debeAgregarEquipoGerente = parametros.FiltrosGerente.DebeAgregarEquipoGerente;
        var idsGerentesAlcanceInforme = parametros.FiltrosGerente.IdsGerentesAlcanceInforme;
        var zonificacionesAgregadoGerente = parametros.FiltrosGerente.ZonificacionesAgregadoGerente;
        var idsPerfilFiltro = parametros.FiltrosGerente.IdsPerfilFiltro;

        if (debeAgregarEquipoGerente && idsGerentesAlcanceInforme.Count > 0)
        {
            AsegurarFilasResumenMesPorGerenteSinVentasProcesadas(
                lista,
                idsGerentesAlcanceInforme,
                inicioMesInforme.Year,
                inicioMesInforme.Month);
            OrdenarFilasResumenMes(lista);
        }

        var idVendedorParaClaveLugares = CrearIdVendedorParaClaveLugaresResumenMesSiAplica(
            debeAgregarEquipoGerente,
            zonificacionesAgregadoGerente,
            idsGerentesAlcanceInforme,
            idCompania);

        await PoblarPerfilYLugaresResumenMesAsync(
                lista,
                procesadas,
                idCompania,
                solicitud,
                cancellationToken,
                idVendedorParaClaveLugares)
            .ConfigureAwait(false);

        if (debeAgregarEquipoGerente && idsGerentesAlcanceInforme.Count > 0)
        {
            var setGerentesAlcance = idsGerentesAlcanceInforme.ToHashSet();
            lista.RemoveAll(f => !setGerentesAlcance.Contains(f.IdVendedor));
        }

        if (idsPerfilFiltro is { Count: > 0 })
        {
            lista.RemoveAll(f =>
                f.IdPerfil is { } idP && !idsPerfilFiltro.Contains(idP));
        }

        await AsignarComisionVendedorMotorResumenMesAsync(
                lista,
                idCompania,
                solicitud,
                contexto,
                debeAgregarEquipoGerente,
                cancellationToken)
            .ConfigureAwait(false);

        await EnriquecerFilasResumenMesConPersonaPerfilYLugaresAsync(lista, idCompania, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<List<IncentivosPuntosDetalleListadoFilaDto>> ObtenerDetalleListadoAsync(
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        try
        {
            var idCompania = RequerirIdCompaniaValido(solicitud);
            AsegurarFechasInicioFinPresentes(solicitud);

            var idsLugar = await ResolverIdsLugarAsync(idCompania, solicitud, cancellationToken)
                .ConfigureAwait(false);
            if (idsLugar.Count == 0)
            {
                return new List<IncentivosPuntosDetalleListadoFilaDto>();
            }

            var contexto = await CargarContextoParametrosAsync(idCompania, solicitud, cancellationToken)
                .ConfigureAwait(false);
            var (inicioMesDetalle, finMesDetalleExcl) = ObtenerInicioMesYFinExcluido(solicitud.FechaInicio!.Value);
            var idsPerfilDetalle = IncentivosVentasPerfilesZonificacionHelper.ObtenerIdsPerfilZonificacionDesdePerfilesYPorRaiz(
                solicitud.Perfiles,
                solicitud.CodigoPerfil);
            var debeAgregarEquipoGerenteDetalle = IncentivosPuntosGerenteAgregacionHelper.DebeAgregarVentasEquipoBajoAgregadoGerente(
                null,
                solicitud.CodigoPerfil);

            List<ZonificacionVentaEntidad> zonificacionesParaFilas;
            if (debeAgregarEquipoGerenteDetalle)
            {
                zonificacionesParaFilas = await _zonificacionVentaRepositorio
                    .ConsultarTodosAsync(new ConsultarZonificacionVentaFiltros(IdCompania: idCompania), cancellationToken)
                    .ConfigureAwait(false);
                zonificacionesParaFilas = zonificacionesParaFilas
                    .Where(z => IncentivosVentasZonificacionHelper.IntervaloReporteSolapaFila(
                        inicioMesDetalle,
                        finMesDetalleExcl,
                        z))
                    .Where(z => idsLugar.Contains(z.IdLugar))
                    .Where(z => IncentivosVentasZonificacionHelper.FilaZonificacionCuentaParaResolucionVendedoresPorPerfil(
                        z,
                        solicitud.CodigoPerfil))
                    .ToList();
            }
            else
            {
                zonificacionesParaFilas = await CargarZonificacionesFiltradasAsync(
                        idCompania,
                        codigoPerfilFiltroIgualdad: null,
                        solicitudParaFiltroIdPerfil: solicitud,
                        cancellationToken)
                    .ConfigureAwait(false);
            }

            HashSet<(Guid IdUsuario, Guid IdLugar)>? paresUsuarioLugarDetalle = null;
            if (idsPerfilDetalle is { Count: > 0 } || debeAgregarEquipoGerenteDetalle)
            {
                paresUsuarioLugarDetalle = ConstruirParesUsuarioLugarZonificacionSolapanMes(
                    zonificacionesParaFilas,
                    idCompania,
                    inicioMesDetalle,
                    finMesDetalleExcl,
                    zonificacionesPreFiltradasParaPares: debeAgregarEquipoGerenteDetalle);
            }

            var idsGerentesAlcanceDetalle = debeAgregarEquipoGerenteDetalle && zonificacionesParaFilas.Count > 0
                ? IncentivosPuntosGerenteAgregacionHelper.ResolverIdsGerentesAlcanceIncentivosPuntos(
                    ParsearGuidsDesdeCadenas(solicitud.Gerentes),
                    zonificacionesParaFilas,
                    idCompania,
                    idsLugar,
                    inicioMesDetalle,
                    finMesDetalleExcl)
                : new List<Guid>();

            var filtroVendedores = ConstruirFiltroVendedores(solicitud);
            var procesadas = await RecolectarVentasProcesadasAsync(
                    idCompania,
                    idsLugar,
                    solicitud,
                    contexto,
                    filtroVendedores,
                    paresUsuarioLugarDetalle,
                    cancellationToken)
                .ConfigureAwait(false);

            Func<IncentivosPuntosVentaProcesada, Guid>? idVendedorParaAgrupacion = null;
            if (debeAgregarEquipoGerenteDetalle
                && zonificacionesParaFilas.Count > 0
                && idsGerentesAlcanceDetalle.Count > 0)
            {
                idVendedorParaAgrupacion = item =>
                {
                    var fechaVenta = item.Venta.FechaVenta ?? item.PrimerDiaMes;
                    return IncentivosPuntosGerenteAgregacionHelper.ResolverIdVendedorAgregadoGerenteIncentivosPuntos(
                        zonificacionesParaFilas,
                        idCompania,
                        item.Venta.IdVendedor,
                        item.Venta.IdLugar,
                        fechaVenta,
                        idsGerentesAlcanceDetalle);
                };
            }

            var construirSlicesInformeGerente = debeAgregarEquipoGerenteDetalle
                && zonificacionesParaFilas.Count > 0
                && idsGerentesAlcanceDetalle.Count > 0;
            var filas = ConstruirFilasListadoDesdeVentasProcesadas(
                procesadas,
                contexto,
                zonificacionesParaFilas,
                idCompania,
                idVendedorParaAgrupacion,
                construirSlicesInformeGerente);
            if (debeAgregarEquipoGerenteDetalle && idsGerentesAlcanceDetalle.Count > 0)
            {
                AsegurarFilasDetalleListadoGerentesSinVentasProcesadas(filas, idsGerentesAlcanceDetalle, contexto);
                var setGerentesDetalle = idsGerentesAlcanceDetalle.ToHashSet();
                filas.RemoveAll(f => !setGerentesDetalle.Contains(f.IdVendedor));
            }

            if (debeAgregarEquipoGerenteDetalle && zonificacionesParaFilas.Count > 0)
            {
                CompletarLugaresYPerfilDetalleGerenteSinVentasDesdeZonificacion(
                    filas,
                    zonificacionesParaFilas,
                    idCompania,
                    inicioMesDetalle,
                    finMesDetalleExcl);
            }

            await EnriquecerFilasDetalleListadoConPersonasYLugaresAsync(filas, idCompania, cancellationToken)
                .ConfigureAwait(false);
            await AsignarComisionVendedorMotorDetalleListadoAsync(
                    filas,
                    idCompania,
                    solicitud,
                    contexto,
                    debeAgregarEquipoGerenteDetalle,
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
                DetallePorAgencia = f.DetallePorAgencia.ToList(),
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

        var (puntosPorPlan, puntosUpgradePorPlan, puntosPorGrupoNueva, puntosPorGrupoUpgrade, puntosPorProductoNueva, puntosPorProductoUpgrade) =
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
            puntosPorGrupoNueva,
            puntosPorGrupoUpgrade,
            puntosPorProductoNueva,
            puntosPorProductoUpgrade,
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

    /// <summary>
    /// Exige <see cref="ConsultarIncentivosPuntosSolicitudDto.CompaniaId"/> o <c>IdCompania</c> parseable a <see cref="Guid"/> no vacío.
    /// </summary>
    private static Guid RequerirIdCompaniaValido(ConsultarIncentivosPuntosSolicitudDto solicitud)
    {
        if (!IntentarResolverIdCompania(solicitud, out var idCompania))
        {
            throw new InvalidOperationException(
                "Se requiere un identificador de compañía válido (CompaniaId o IdCompania).");
        }

        return idCompania;
    }

    /// <summary>
    /// Exige <see cref="ConsultarIncentivosPuntosSolicitudDto.FechaInicio"/> y <c>FechaFin</c> informadas.
    /// </summary>
    private static void AsegurarFechasInicioFinPresentes(ConsultarIncentivosPuntosSolicitudDto solicitud)
    {
        if (!solicitud.FechaInicio.HasValue || !solicitud.FechaFin.HasValue)
            throw new InvalidOperationException("FechaInicio y FechaFin son obligatorias.");
    }

    /// <summary>
    /// Primer instante del mes calendario de <paramref name="fechaCualquierDiaEnMes"/> y límite exclusivo del mes siguiente.
    /// </summary>
    private static (DateTime InicioMes, DateTime FinExcluido) ObtenerInicioMesYFinExcluido(DateTime fechaCualquierDiaEnMes)
    {
        var inicioMes = new DateTime(
            fechaCualquierDiaEnMes.Year,
            fechaCualquierDiaEnMes.Month,
            1,
            0,
            0,
            0,
            DateTimeKind.Unspecified);
        return (inicioMes, inicioMes.AddMonths(1));
    }

    private async Task<List<Guid>> ResolverIdsLugarAsync(
        Guid idCompania,
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        CancellationToken cancellationToken)
    {
        var solicitados = ParsearGuidsDesdeCadenas(solicitud.IdLugar);
        var (inicioMes, finExcl) = ObtenerInicioMesYFinExcluido(solicitud.FechaInicio!.Value);
        var idsPerfilZona = IncentivosVentasPerfilesZonificacionHelper.ObtenerIdsPerfilZonificacionDesdePerfilesYPorRaiz(
            solicitud.Perfiles,
            solicitud.CodigoPerfil);

        if (idsPerfilZona is { Count: > 0 })
        {
            var debeAmpliarZonaGerenteSolo = IncentivosPuntosGerenteAgregacionHelper.DebeAgregarVentasEquipoBajoAgregadoGerente(
                null,
                solicitud.CodigoPerfil);

            List<ZonificacionVentaEntidad> zonas;
            if (debeAmpliarZonaGerenteSolo)
            {
                zonas = await _zonificacionVentaRepositorio
                    .ConsultarTodosAsync(new ConsultarZonificacionVentaFiltros(IdCompania: idCompania), cancellationToken)
                    .ConfigureAwait(false);
            }
            else
            {
                var filtroZona = new ConsultarZonificacionVentaFiltros(
                    IdCompania: idCompania,
                    IdsPerfilIncluidos: idsPerfilZona.ToList());
                zonas = await _zonificacionVentaRepositorio
                    .ConsultarTodosAsync(filtroZona, cancellationToken)
                    .ConfigureAwait(false);
            }

            IEnumerable<ZonificacionVentaEntidad> zonasEnMes = zonas
                .Where(z => IncentivosVentasZonificacionHelper.IntervaloReporteSolapaFila(inicioMes, finExcl, z));
            if (debeAmpliarZonaGerenteSolo)
            {
                zonasEnMes = zonasEnMes.Where(z =>
                    IncentivosVentasZonificacionHelper.FilaZonificacionCuentaParaResolucionVendedoresPorPerfil(
                        z,
                        solicitud.CodigoPerfil));
            }

            var lugaresPermitidosEnMes = zonasEnMes
                .Select(z => z.IdLugar)
                .Where(id => id != Guid.Empty)
                .Distinct()
                .ToList();
            if (solicitados.Count == 0)
            {
                return lugaresPermitidosEnMes;
            }

            var permitidos = lugaresPermitidosEnMes.ToHashSet();
            return solicitados.Where(id => permitidos.Contains(id)).Distinct().ToList();
        }

        if (solicitados.Count > 0)
        {
            return solicitados;
        }

        var todasSinFiltroPerfil = await _zonificacionVentaRepositorio
            .ConsultarTodosAsync(new ConsultarZonificacionVentaFiltros(IdCompania: idCompania), cancellationToken)
            .ConfigureAwait(false);

        return todasSinFiltroPerfil
            .Where(z => IncentivosVentasZonificacionHelper.IntervaloReporteSolapaFila(inicioMes, finExcl, z))
            .Select(z => z.IdLugar)
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();
    }

    /// <summary>
    /// Pares (usuario, lugar) con fila de zonificación que solapa el mes.
    /// Si <paramref name="zonificacionesPreFiltradasParaPares"/> es verdadero, la lista ya restringe roles y lugares;
    /// si es falso, se exige <c>IdPerfil</c> o código de perfil de incentivos (alineado al repositorio de zonificación).
    /// </summary>
    private static HashSet<(Guid IdUsuario, Guid IdLugar)> ConstruirParesUsuarioLugarZonificacionSolapanMes(
        IReadOnlyList<ZonificacionVentaEntidad> zonificaciones,
        Guid idCompania,
        DateTime inicioMes,
        DateTime finExcl,
        bool zonificacionesPreFiltradasParaPares)
    {
        var set = new HashSet<(Guid IdUsuario, Guid IdLugar)>();
        foreach (var z in zonificaciones)
        {
            if (z.IdCompania != idCompania)
            {
                continue;
            }

            if (z.IdUsuario == Guid.Empty || z.IdLugar == Guid.Empty)
            {
                continue;
            }

            if (!zonificacionesPreFiltradasParaPares)
            {
                var tieneIdPerfil = z.IdPerfil.HasValue && z.IdPerfil.Value != Guid.Empty;
                if (!tieneIdPerfil
                    && !IncentivosVentasZonificacionHelper.CodigoPerfilIndicaRolIncentivoVentas(z.CodigoPerfil))
                {
                    continue;
                }
            }

            if (!IncentivosVentasZonificacionHelper.IntervaloReporteSolapaFila(inicioMes, finExcl, z))
            {
                continue;
            }

            set.Add((z.IdUsuario, z.IdLugar));
        }

        return set;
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
        string? codigoPerfilFiltroIgualdad,
        ConsultarIncentivosPuntosSolicitudDto? solicitudParaFiltroIdPerfil,
        CancellationToken cancellationToken)
    {
        var idsPermitidos = IncentivosVentasPerfilesZonificacionHelper.ObtenerIdsPerfilZonificacionDesdePerfilesYPorRaiz(
            solicitudParaFiltroIdPerfil?.Perfiles,
            solicitudParaFiltroIdPerfil?.CodigoPerfil);

        if (idsPermitidos is { Count: > 0 })
        {
            return await _zonificacionVentaRepositorio
                .ConsultarTodosAsync(
                    new ConsultarZonificacionVentaFiltros(
                        IdCompania: idCompania,
                        IdsPerfilIncluidos: idsPermitidos.ToList()),
                    cancellationToken)
                .ConfigureAwait(false);
        }

        var todas = await _zonificacionVentaRepositorio
            .ConsultarTodosAsync(
                new ConsultarZonificacionVentaFiltros(IdCompania: idCompania),
                cancellationToken)
            .ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(codigoPerfilFiltroIgualdad))
        {
            return todas;
        }

        var codigo = codigoPerfilFiltroIgualdad.Trim();
        return todas
            .Where(z =>
                z.CodigoPerfil != null
                && string.Equals(z.CodigoPerfil.Trim(), codigo, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    /// <summary>
    /// Acumula por (año, mes, vendedor) los puntos cobrados, digitalizados y de regla motor a partir de ventas ya calculadas.
    /// </summary>
    private static Dictionary<(int Anio, int Mes, Guid IdVendedor), (decimal Ganados, decimal Dig, decimal ReglaMotor)>
        AcumularTotalesResumenMesDesdeProcesadas(
            IReadOnlyList<IncentivosPuntosVentaProcesada> procesadas,
            IncentivosPuntosContextoParametros contexto,
            (Dictionary<int, decimal> PuntosPorIdProducto, Dictionary<int, decimal> PuntosUpgradePorIdProducto) mapasReglaMotor)
    {
        var mapasCalculoUnitario =
            VentaRealizadaPuntosMapasCalculoUnitario.DesdeContextoIncentivosPuntos(contexto);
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
                    mapasCalculoUnitario);
                reglaMotor += IncentivosPuntosReglaTotalPuntosHelper.ObtenerPuntosVentaParaReglaMotor(
                    item.Venta,
                    mapasReglaMotor.PuntosPorIdProducto,
                    mapasReglaMotor.PuntosUpgradePorIdProducto);
            }

            acum[clave] = (ganados, dig, reglaMotor);
        }

        return acum;
    }

    private async Task<List<IncentivosPuntosVentaProcesada>> RecolectarVentasProcesadasAsync(
        Guid idCompania,
        List<Guid> idsLugar,
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        IncentivosPuntosContextoParametros contexto,
        HashSet<Guid>? filtroVendedores,
        HashSet<(Guid IdUsuario, Guid IdLugar)>? paresUsuarioLugarZonificacionPermitidosEnMes,
        CancellationToken cancellationToken)
    {
        var salidaVacia = new List<IncentivosPuntosVentaProcesada>();
        if (idsLugar.Count == 0)
            return salidaVacia;

        cancellationToken.ThrowIfCancellationRequested();

        // El caso de uso parte el rango en tramos mensuales; aquí cada solicitud corresponde a un mes (FechaInicio dentro del mes).
        var (inicioMes, finExcl) = ObtenerInicioMesYFinExcluido(solicitud.FechaInicio!.Value);

        // PASO 1: CUB-first - Obtener cobros de primera cuota en el mes.
        var cobros = await _incentivosVentasRepositorio
            .ObtenerContratosConCobrosEnPeriodoAsync(inicioMes, finExcl, cancellationToken)
            .ConfigureAwait(false);
        if (cobros.Count == 0)
            return salidaVacia;

        // PASO 2: Listar ventas para los contratos cobrados en el mes, filtradas por lugares.
        var ventas = await _incentivosVentasRepositorio
            .ListarVentasPorContratosEnLugaresAsync(
                cobros.Keys,
                idsLugar,
                idCompania,
                cancellationToken)
            .ConfigureAwait(false);
        if (ventas.Count == 0)
            return salidaVacia;

        var catalogoAgrupacion = IncentivosPuntosAgrupacionCatalogo.Crear(
            contexto.ParametrosLista,
            idCompania,
            DateOnly.FromDateTime(inicioMes),
            DateOnly.FromDateTime(finExcl.AddDays(-1)));

        // PASO 3: Filtro de vendedores/gerentes y catálogo de agrupación.
        ventas = AplicarFiltroVendedoresYCatalogoAgrupacion(ventas, filtroVendedores, catalogoAgrupacion);
        if (ventas.Count == 0)
            return salidaVacia;

        if (paresUsuarioLugarZonificacionPermitidosEnMes is { Count: > 0 })
        {
            ventas = ventas
                .Where(v =>
                    v.IdLugar != Guid.Empty
                    && paresUsuarioLugarZonificacionPermitidosEnMes.Contains((v.IdVendedor, v.IdLugar)))
                .ToList();
            if (ventas.Count == 0)
            {
                return salidaVacia;
            }
        }

        // PASO 4: Ventas digitalizadas en el mes.
        var idsVentasLista = ventas.Select(v => v.IdVentas).ToList();
        var digitalizadas = await _incentivosVentasRepositorio
            .ObtenerVentasConDigitalizacionEnPeriodoAsync(idsVentasLista, inicioMes, finExcl, cancellationToken)
            .ConfigureAwait(false);

        // PASO 5: Calcular puntos por venta.
        return MaterializarVentasProcesadasDesdeVentas(ventas, cobros, digitalizadas, inicioMes, finExcl, contexto);
    }

    /// <summary>
    /// Restringe por conjunto de vendedores (si viene) y por <see cref="IncentivosPuntosAgrupacionCatalogo.PermiteVenta"/>.
    /// </summary>
    private static List<Venta> AplicarFiltroVendedoresYCatalogoAgrupacion(
        List<Venta> ventas,
        HashSet<Guid>? filtroVendedores,
        IncentivosPuntosAgrupacionCatalogo catalogoAgrupacion)
    {
        if (filtroVendedores is { Count: > 0 })
        {
            ventas = ventas.Where(v => filtroVendedores.Contains(v.IdVendedor)).ToList();
            if (ventas.Count == 0)
                return ventas;
        }

        return ventas.Where(v => catalogoAgrupacion.PermiteVenta(v)).ToList();
    }

    /// <summary>
    /// Arma <see cref="IncentivosPuntosVentaProcesada"/> por cada venta elegible con CUB sintético y puntos calculados.
    /// </summary>
    private static List<IncentivosPuntosVentaProcesada> MaterializarVentasProcesadasDesdeVentas(
        IReadOnlyList<Venta> ventas,
        Dictionary<long, DateTime> cobros,
        HashSet<Guid> digitalizadas,
        DateTime inicioMes,
        DateTime finExcl,
        IncentivosPuntosContextoParametros contexto)
    {
        var salida = new List<IncentivosPuntosVentaProcesada>();
        foreach (var venta in ventas)
        {
            if (venta.IdVendedor == Guid.Empty)
                continue;
            if (!venta.IdContratoAffinity.HasValue || venta.IdContratoAffinity.Value <= 0)
                continue;

            cobros.TryGetValue(venta.IdContratoAffinity.Value, out var maxFechaPago);
            var cub = new PrimeraCuotaPorContratoAffinityLectura(
                venta.IdContratoAffinity.Value,
                ExisteFilaPrincipal: true,
                MaxCmpFechaPagadaPrincipal: maxFechaPago,
                ExisteFilaInt: false,
                MaxCmpFechaPagadaInt: null);

            var esDigitalizada = digitalizadas.Contains(venta.IdVentas);
            var dto = VentaRealizadaPuntosCalculadora.Calcular(
                venta,
                new VentaRealizadaPuntosCalculoParametros(
                new PeriodoVentasRealizadas(inicioMes, finExcl),
                contexto.PuntosPorPlan,
                contexto.PuntosUpgradePorPlan,
                contexto.MetaPuntosNivel1,
                cub,
                    esDigitalizada,
                    contexto.PuntosVentaNuevaPorGrupoProducto,
                    contexto.PuntosUpgradePorGrupoProducto,
                    contexto.PuntosVentaNuevaPorProducto,
                    contexto.PuntosUpgradePorProducto));

            salida.Add(new IncentivosPuntosVentaProcesada(venta, dto, esDigitalizada, inicioMes));
        }

        return salida;
    }

    private static List<IncentivosPuntosDetalleListadoFilaDto> ConstruirFilasListadoDesdeVentasProcesadas(
        List<IncentivosPuntosVentaProcesada> procesadas,
        IncentivosPuntosContextoParametros contexto,
        List<ZonificacionVentaEntidad> zonificaciones,
        Guid idCompania,
        Func<IncentivosPuntosVentaProcesada, Guid>? idVendedorParaAgrupacion = null,
        bool construirSlicesInformeGerente = false)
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

        var zonasPorUsuarioLugar = ConstruirZonasPorUsuarioLugarMasReciente(zonificaciones, idCompania);

        var parametrosFila = new ParametrosConstruccionFilaDetalleListado(
            referenciasCatalogo,
            contexto,
            catalogoAgrupacion,
            mapasReglaMotor,
            zonasPorUsuarioLugar,
            zonificaciones,
            idCompania);
        var porVendedor = idVendedorParaAgrupacion is null
            ? procesadas.GroupBy(p => p.Venta.IdVendedor)
            : procesadas.GroupBy(idVendedorParaAgrupacion);
        var filas = porVendedor
            .Select(grupo => ConstruirFilaDetalleListadoParaGrupoVendedor(
                grupo,
                parametrosFila,
                construirSlicesInformeGerente))
            .OrderBy(f => f.IdVendedor)
            .ToList();

        return filas;
    }

    /// <summary>
    /// Desglose por agrupación para informe gerente: ámbito agencias (lugares donde es gerente). Propias del gerente en
    /// <c>detallePorPlan</c> se construyen aparte.
    /// </summary>
    private static List<IncentivosPuntosDetallePlanDto> ConstruirDetalleAgenciaInformeGerenteSiAplica(
        IGrouping<Guid, IncentivosPuntosVentaProcesada> grupo,
        ParametrosConstruccionFilaDetalleListado p,
        bool construirSlicesInformeGerente)
    {
        if (!construirSlicesInformeGerente)
        {
            return [];
        }

        var idCompania = p.IdCompania;
        var idGerente = grupo.Key;
        var zonas = p.Zonificaciones;
        var primerDiaMesGrupo = grupo.First().PrimerDiaMes;
        var finMesExclGrupo = primerDiaMesGrupo.AddMonths(1);

        var lugaresGerente = IncentivosVentasZonificacionHelper.ObtenerIdLugaresDondeUsuarioEsGerenteEnPeriodo(
            zonas, idCompania, idGerente, primerDiaMesGrupo, finMesExclGrupo);

        return ConstruirDetallePlanDesdeSubconjunto(
            grupo.Where(x => lugaresGerente.Contains(x.Venta.IdLugar)),
            p);
    }

    private static List<IncentivosPuntosDetallePlanDto> ConstruirDetallePlanDesdeSubconjunto(
        IEnumerable<IncentivosPuntosVentaProcesada> items,
        ParametrosConstruccionFilaDetalleListado p)
    {
        var catalogoAgrupacion = p.CatalogoAgrupacion;
        var contexto = p.Contexto;
        var mapasCalculoUnitario =
            VentaRealizadaPuntosMapasCalculoUnitario.DesdeContextoIncentivosPuntos(contexto);
        var buckets = new Dictionary<Guid, IncentivosPuntosBucketAgrupacionAcumulado>();
        foreach (var item in items)
        {
            AcumularEnBucketAgrupacion(
                catalogoAgrupacion,
                buckets,
                item.Venta,
                item.Dto,
                item.Digitalizada,
                item.PrimerDiaMes,
                mapasCalculoUnitario);
        }

        return buckets.Values
            .Select(b => b.ToDto())
            .OrderBy(d => d.NombreProductoParametrizado ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .ThenBy(d => d.IdParametroAgrupacion)
            .ToList();
    }

    /// <summary>
    /// Agrega totales y buckets de agrupación para un vendedor y arma la fila de detalle listado.
    /// </summary>
    private static IncentivosPuntosDetalleListadoFilaDto ConstruirFilaDetalleListadoParaGrupoVendedor(
        IGrouping<Guid, IncentivosPuntosVentaProcesada> grupo,
        ParametrosConstruccionFilaDetalleListado p,
        bool construirSlicesInformeGerente)
    {
        var referenciasCatalogo = p.ReferenciasCatalogo;
        var contexto = p.Contexto;
        var catalogoAgrupacion = p.CatalogoAgrupacion;
        var mapasReglaMotor = p.MapasReglaMotor;
        var zonasPorUsuarioLugar = p.ZonasPorUsuarioLugar;
        var zonificaciones = p.Zonificaciones;
        var idCompania = p.IdCompania;
        var mapasCalculoUnitario =
            VentaRealizadaPuntosMapasCalculoUnitario.DesdeContextoIncentivosPuntos(contexto);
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
                    mapasCalculoUnitario);
                totalReglaMotor += IncentivosPuntosReglaTotalPuntosHelper.ObtenerPuntosVentaParaReglaMotor(
                    v,
                    mapasReglaMotor.PuntosPorIdProducto,
                    mapasReglaMotor.PuntosUpgradePorIdProducto);
            }

            if (!construirSlicesInformeGerente)
            {
                AcumularEnBucketAgrupacion(
                    catalogoAgrupacion,
                    buckets,
                    v,
                    item.Dto,
                    item.Digitalizada,
                    item.PrimerDiaMes,
                    mapasCalculoUnitario);
            }
        }

        var detallePorPlan = construirSlicesInformeGerente
            ? ConstruirDetallePlanDesdeSubconjunto(
                grupo.Where(x => x.Venta.IdVendedor == idVendedor),
                p)
            : buckets.Values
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
            ZonificacionesMismaCompania(zonificaciones, idCompania));

        var detallePorAgencia =
            ConstruirDetalleAgenciaInformeGerenteSiAplica(grupo, p, construirSlicesInformeGerente);

        return new IncentivosPuntosDetalleListadoFilaDto
        {
            IdVendedor = idVendedor,
            IdPerfil = idPerfil,
            IdLugaresConcatenados = idLugaresConcatenados,
            LugaresConVigenciaZonificacion = lugaresVigencia,
            DetallePorPlan = detallePorPlan,
            DetallePorAgencia = detallePorAgencia,
            ReferenciasCatalogo = referenciasCatalogo.ToList(),
            TotalPuntosGanados = totalGanados,
            TotalPuntosDigitalizados = totalDig,
            TotalPuntosReglaMotor = totalReglaMotor,
            NumeroVendedores = 0
        };
    }

    /// <summary>
    /// Asigna <see cref="IncentivosPuntosResumenMesFilaDto.IdPerfil"/> y <see cref="IncentivosPuntosResumenMesFilaDto.IdLugaresConcatenados"/>
    /// por mes y vendedor desde ventas procesadas y zonificación.
    /// </summary>
    private async Task PoblarPerfilYLugaresResumenMesAsync(
        List<IncentivosPuntosResumenMesFilaDto> filas,
        IReadOnlyList<IncentivosPuntosVentaProcesada> procesadas,
        Guid idCompania,
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        CancellationToken cancellationToken,
        Func<IncentivosPuntosVentaProcesada, Guid>? idVendedorParaClaveLugares = null)
    {
        if (filas.Count == 0)
        {
            return;
        }

        var lugaresPorClave = new Dictionary<(int Anio, int Mes, Guid IdVendedor), HashSet<Guid>>();
        foreach (var item in procesadas)
        {
            var mes = item.PrimerDiaMes;
            var idClave = idVendedorParaClaveLugares?.Invoke(item) ?? item.Venta.IdVendedor;
            var clave = (mes.Year, mes.Month, idClave);
            if (!lugaresPorClave.TryGetValue(clave, out var set))
            {
                set = new HashSet<Guid>();
                lugaresPorClave[clave] = set;
            }

            var idLugar = item.Venta.IdLugar;
            if (idLugar != Guid.Empty)
            {
                set.Add(idLugar);
            }
        }

        var zonificaciones = await CargarZonificacionesFiltradasAsync(
                idCompania,
                codigoPerfilFiltroIgualdad: null,
                solicitudParaFiltroIdPerfil: solicitud,
                cancellationToken)
            .ConfigureAwait(false);

        var zonasPorUsuarioLugar = ConstruirZonasPorUsuarioLugarMasReciente(zonificaciones, idCompania);
        var zonificacionesCompania = ZonificacionesMismaCompania(zonificaciones, idCompania);

        foreach (var fila in filas)
        {
            var inicioMes = new DateTime(
                fila.Anio,
                fila.Mes,
                1,
                0,
                0,
                0,
                DateTimeKind.Unspecified);
            var finExcl = inicioMes.AddMonths(1);
            fila.IdPerfil = IncentivosPuntosComisionVendedorMotorHelper.ResolverIdPerfilUsuarioEnPeriodo(
                fila.IdVendedor,
                idCompania,
                inicioMes,
                finExcl,
                zonificacionesCompania);

            var claveFila = (fila.Anio, fila.Mes, fila.IdVendedor);
            if (lugaresPorClave.TryGetValue(claveFila, out var lugares) && lugares.Count > 0)
            {
                var idLugaresOrdenados = lugares.OrderBy(x => x).ToList();
                fila.IdLugaresConcatenados = string.Join(",", idLugaresOrdenados);
                fila.LugaresConVigenciaZonificacion = idLugaresOrdenados
                    .Select(idL =>
                    {
                        zonasPorUsuarioLugar.TryGetValue((fila.IdVendedor, idL), out var z);
                        return new IncentivoPuntosLugarVigenciaDto
                        {
                            IdLugar = idL,
                            FechaInicioCambio = z?.FechaInicioCambio,
                            FechaFinCambio = z?.FechaFinCambio
                        };
                    })
                    .ToList();
            }
            else
            {
                var lugaresGerentePeriodo = IncentivosVentasZonificacionHelper.ObtenerIdLugaresDondeUsuarioEsGerenteEnPeriodo(
                    zonificacionesCompania,
                    idCompania,
                    fila.IdVendedor,
                    inicioMes,
                    finExcl);
                var idLugaresGerenteOrdenados = lugaresGerentePeriodo
                    .Where(id => id != Guid.Empty)
                    .OrderBy(x => x)
                    .ToList();
                if (idLugaresGerenteOrdenados.Count > 0)
                {
                    fila.IdLugaresConcatenados = string.Join(",", idLugaresGerenteOrdenados);
                    fila.LugaresConVigenciaZonificacion = idLugaresGerenteOrdenados
                        .Select(idL =>
                        {
                            zonasPorUsuarioLugar.TryGetValue((fila.IdVendedor, idL), out var z);
                            return new IncentivoPuntosLugarVigenciaDto
                            {
                                IdLugar = idL,
                                FechaInicioCambio = z?.FechaInicioCambio,
                                FechaFinCambio = z?.FechaFinCambio
                            };
                        })
                        .ToList();
                }
                else
                {
                    fila.LugaresConVigenciaZonificacion = new List<IncentivoPuntosLugarVigenciaDto>();
                }
            }
        }
    }

    /// <summary>
    /// Garantiza una fila por gerente en alcance para el mes, con totales en cero, cuando no hubo ventas procesadas.
    /// </summary>
    private static void AsegurarFilasResumenMesPorGerenteSinVentasProcesadas(
        List<IncentivosPuntosResumenMesFilaDto> lista,
        List<Guid> idsGerentesEnAlcance,
        int anio,
        int mes)
    {
        if (idsGerentesEnAlcance.Count == 0)
        {
            return;
        }

        foreach (var idGerente in idsGerentesEnAlcance)
        {
            if (idGerente == Guid.Empty)
            {
                continue;
            }

            if (lista.Exists(f => f.Anio == anio && f.Mes == mes && f.IdVendedor == idGerente))
            {
                continue;
            }

            lista.Add(new IncentivosPuntosResumenMesFilaDto
            {
                Anio = anio,
                Mes = mes,
                EtiquetaMes = FormatearEtiquetaMes(anio, mes),
                IdVendedor = idGerente,
                TotalPuntosGanados = 0m,
                TotalPuntosDigitalizados = 0m,
                TotalPuntosReglaMotor = 0m,
                NumeroVendedores = 0
            });
        }
    }

    /// <summary>
    /// Garantiza una fila de detalle por gerente en alcance con totales en cero cuando no hubo ventas procesadas o falta el gerente.
    /// </summary>
    private static void AsegurarFilasDetalleListadoGerentesSinVentasProcesadas(
        List<IncentivosPuntosDetalleListadoFilaDto> filas,
        List<Guid> idsGerentesEnAlcance,
        IncentivosPuntosContextoParametros contexto)
    {
        if (idsGerentesEnAlcance.Count == 0)
        {
            return;
        }

        var referenciasCatalogo = ConstruirReferenciasCatalogo(contexto.ParametrosLista);
        foreach (var idGerente in idsGerentesEnAlcance)
        {
            if (idGerente == Guid.Empty)
            {
                continue;
            }

            if (filas.Exists(f => f.IdVendedor == idGerente))
            {
                continue;
            }

            filas.Add(new IncentivosPuntosDetalleListadoFilaDto
            {
                IdVendedor = idGerente,
                IdPerfil = null,
                IdLugaresConcatenados = string.Empty,
                LugaresConVigenciaZonificacion = new List<IncentivoPuntosLugarVigenciaDto>(),
                DetallePorPlan = new List<IncentivosPuntosDetallePlanDto>(),
                ReferenciasCatalogo = referenciasCatalogo.ToList(),
                TotalPuntosGanados = 0m,
                TotalPuntosDigitalizados = 0m,
                TotalPuntosReglaMotor = 0m,
                NumeroVendedores = 0,
                Comision = 0m
            });
        }
    }

    /// <summary>
    /// Completa perfil y lugares del detalle para filas gerente sin ventas en el mes, usando la zonificación ya cargada.
    /// </summary>
    private static void CompletarLugaresYPerfilDetalleGerenteSinVentasDesdeZonificacion(
        List<IncentivosPuntosDetalleListadoFilaDto> filas,
        IReadOnlyList<ZonificacionVentaEntidad> zonificaciones,
        Guid idCompania,
        DateTime inicioMes,
        DateTime finExcl)
    {
        if (filas.Count == 0)
        {
            return;
        }

        var zComp = ZonificacionesMismaCompania(zonificaciones, idCompania);
        var zonasPorUsuarioLugar = ConstruirZonasPorUsuarioLugarMasReciente(zonificaciones, idCompania);
        foreach (var fila in filas)
        {
            if (!string.IsNullOrWhiteSpace(fila.IdLugaresConcatenados))
            {
                continue;
            }

            if (!fila.IdPerfil.HasValue || fila.IdPerfil.Value == Guid.Empty)
            {
                fila.IdPerfil = IncentivosPuntosComisionVendedorMotorHelper.ResolverIdPerfilUsuarioEnPeriodo(
                    fila.IdVendedor,
                    idCompania,
                    inicioMes,
                    finExcl,
                    zComp);
            }

            var idLugaresGerente = IncentivosVentasZonificacionHelper.ObtenerIdLugaresDondeUsuarioEsGerenteEnPeriodo(
                zComp,
                idCompania,
                fila.IdVendedor,
                inicioMes,
                finExcl);
            var ordenados = idLugaresGerente.Where(id => id != Guid.Empty).OrderBy(x => x).ToList();
            if (ordenados.Count == 0)
            {
                continue;
            }

            fila.IdLugaresConcatenados = string.Join(",", ordenados);
            fila.LugaresConVigenciaZonificacion = ordenados
                .Select(idL =>
                {
                    zonasPorUsuarioLugar.TryGetValue((fila.IdVendedor, idL), out var z);
                    return new IncentivoPuntosLugarVigenciaDto
                    {
                        IdLugar = idL,
                        FechaInicioCambio = z?.FechaInicioCambio,
                        FechaFinCambio = z?.FechaFinCambio
                    };
                })
                .ToList();
        }
    }

    /// <summary>
    /// Filtra por compañía y devuelve solo filas de <see cref="ZonificacionVentaEntidad"/> con ese <c>IdCompania</c>.
    /// </summary>
    private static List<ZonificacionVentaEntidad> ZonificacionesMismaCompania(
        IReadOnlyList<ZonificacionVentaEntidad> zonificaciones,
        Guid idCompania) =>
        zonificaciones.Where(z => z.IdCompania == idCompania).ToList();

    /// <summary>
    /// Por cada par (usuario, lugar), la fila de zonificación con <see cref="ZonificacionVentaEntidad.FechaInicioCambio"/> más reciente
    /// (solo filas de la compañía indicada).
    /// </summary>
    private static Dictionary<(Guid IdUsuario, Guid IdLugar), ZonificacionVentaEntidad> ConstruirZonasPorUsuarioLugarMasReciente(
        IReadOnlyList<ZonificacionVentaEntidad> zonificaciones,
        Guid idCompania) =>
        zonificaciones
            .Where(z => z.IdCompania == idCompania)
            .GroupBy(z => (z.IdUsuario, z.IdLugar))
            .ToDictionary(
                g => g.Key,
                g => g.OrderByDescending(x => x.FechaInicioCambio ?? DateTime.MinValue).First());

    /// <summary>
    /// Completa nombre, identificación, usuario, perfil y nombres de lugares (mismo criterio que el detalle listado).
    /// </summary>
    private async Task EnriquecerFilasResumenMesConPersonaPerfilYLugaresAsync(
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

        var idsLugares = new HashSet<Guid>();
        foreach (var fila in filas)
        {
            AgregarIdsLugaresDesdeCsvYVigencia(idsLugares, fila.IdLugaresConcatenados, fila.LugaresConVigenciaZonificacion);
        }

        var idsPerfiles = filas
            .Where(f => f.IdPerfil is { } p && p != Guid.Empty)
            .Select(f => f.IdPerfil!.Value)
            .ToHashSet();

        try
        {
            var (usuarios, lugares, nombresPerfilPorId) = await CargarDiccionariosUsuariosLugaresPerfilesAsync(
                    idsVendedores,
                    idsLugares,
                    idsPerfiles,
                    idCompania,
                    cancellationToken)
                .ConfigureAwait(false);
            AplicarEnriquecimientoResumenMesEnFilas(filas, usuarios, lugares, nombresPerfilPorId);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "No se pudo enriquecer el resumen por mes con persona, perfil y lugares (Usuarios/Perfil); se devuelve el resumen sin esos textos.",
                ex);
        }
    }

    /// <summary>
    /// Carga diccionarios de usuarios, nombres de lugar y perfiles (compartido por resumen mes y detalle listado).
    /// </summary>
    private async Task<(
        Dictionary<Guid, (string? NombreCompleto, string? NumeroIdentificacion, string? Usuario)> Usuarios,
        Dictionary<Guid, string> Lugares,
        Dictionary<Guid, string?> NombresPerfilPorId)> CargarDiccionariosUsuariosLugaresPerfilesAsync(
        HashSet<Guid> idsVendedores,
        HashSet<Guid> idsLugares,
        HashSet<Guid> idsPerfiles,
        Guid idCompania,
        CancellationToken cancellationToken)
    {
        var usuariosTask = idsVendedores.Count > 0
            ? _servicioUsuarios.ObtenerInformacionUsuariosAsync(idsVendedores, idCompania, cancellationToken)
            : Task.FromResult(new Dictionary<Guid, (string? NombreCompleto, string? NumeroIdentificacion, string? Usuario)>());
        var lugaresTask = idsLugares.Count > 0
            ? _servicioUsuarios.ObtenerNombresLugaresAsync(idsLugares, idCompania, cancellationToken)
            : Task.FromResult(new Dictionary<Guid, string>());

        var perfilesTask = idsPerfiles.Count > 0
            ? _obtenerNombresPerfilesPorIds.ObtenerNombresPerfilesAsync(idsPerfiles.ToList(), cancellationToken)
            : Task.FromResult<IReadOnlyDictionary<Guid, string?>>(new Dictionary<Guid, string?>());

        await Task.WhenAll(usuariosTask, lugaresTask, perfilesTask).ConfigureAwait(false);
        var nombresPerfilPorId = (await perfilesTask.ConfigureAwait(false))
            .ToDictionary(kv => kv.Key, kv => kv.Value);
        var usuarios = await usuariosTask.ConfigureAwait(false);
        var lugares = await lugaresTask.ConfigureAwait(false);
        return (usuarios, lugares, nombresPerfilPorId);
    }

    private static void AplicarEnriquecimientoResumenMesEnFilas(
        List<IncentivosPuntosResumenMesFilaDto> filas,
        Dictionary<Guid, (string? NombreCompleto, string? NumeroIdentificacion, string? Usuario)> usuarios,
        Dictionary<Guid, string> lugares,
        Dictionary<Guid, string?> nombresPerfilPorId)
    {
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
            if (idsFila.Count > 0)
            {
                var nombres = idsFila
                    .Select(id => lugares.TryGetValue(id, out var n) ? n : null)
                    .Where(s => !string.IsNullOrEmpty(s))
                    .ToList();
                fila.NombresLugaresConcatenados = nombres.Count > 0 ? string.Join(", ", nombres) : null;
            }

            AsignarNombresLugaresEnVigencias(fila.LugaresConVigenciaZonificacion, lugares);
        }
    }

    private static void AsignarNombresLugaresEnVigencias(
        IReadOnlyCollection<IncentivoPuntosLugarVigenciaDto> vigencias,
        Dictionary<Guid, string> lugares)
    {
        foreach (var (vig, nombreLugar) in vigencias.Select(
                     v => (v, lugares.TryGetValue(v.IdLugar, out var n) ? n : null)))
        {
            vig.NombreLugar = nombreLugar;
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
            AgregarIdsLugaresDesdeCsvYVigencia(idsLugares, fila.IdLugaresConcatenados, fila.LugaresConVigenciaZonificacion);
        }

        var idsPerfiles = filas
            .Where(f => f.IdPerfil is { } p && p != Guid.Empty)
            .Select(f => f.IdPerfil!.Value)
            .ToHashSet();

        var (usuarios, lugares, nombresPerfilPorId) = await CargarDiccionariosUsuariosLugaresPerfilesAsync(
                idsVendedores,
                idsLugares,
                idsPerfiles,
                idCompania,
                cancellationToken)
            .ConfigureAwait(false);
        AplicarEnriquecimientoDetalleListadoEnFilas(filas, usuarios, lugares, nombresPerfilPorId);
    }

    private static void AplicarEnriquecimientoDetalleListadoEnFilas(
        List<IncentivosPuntosDetalleListadoFilaDto> filas,
        Dictionary<Guid, (string? NombreCompleto, string? NumeroIdentificacion, string? Usuario)> usuarios,
        Dictionary<Guid, string> lugares,
        Dictionary<Guid, string?> nombresPerfilPorId)
    {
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
            if (idsFila.Count > 0)
            {
                var nombres = idsFila
                    .Select(id => lugares.TryGetValue(id, out var n) ? n : null)
                    .Where(s => !string.IsNullOrEmpty(s))
                    .ToList();
                fila.NombresLugaresConcatenados = nombres.Count > 0 ? string.Join(", ", nombres) : null;
            }

            AsignarNombresLugaresEnVigencias(fila.LugaresConVigenciaZonificacion, lugares);
        }
    }

    private static void AgregarIdsLugaresDesdeCsvYVigencia(
        HashSet<Guid> destino,
        string? idLugaresConcatenados,
        IReadOnlyCollection<IncentivoPuntosLugarVigenciaDto> lugaresVigencia)
    {
        foreach (var id in ExtraerGuidsDesdeCsv(idLugaresConcatenados))
        {
            destino.Add(id);
        }

        foreach (var id in lugaresVigencia.Select(v => v.IdLugar).Where(id => id != Guid.Empty))
        {
            destino.Add(id);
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

    private async Task<(decimal TotalPuntosParaMotor, int NumeroVendedores)> CalcularTotalPuntosMotorYNumeroVendedoresResumenMesFilaAsync(
        IncentivosPuntosResumenMesFilaDto fila,
        List<IncentivosPuntosResumenMesFilaDto> todasLasFilas,
        IReadOnlyList<ZonificacionVentaEntidad> zonificacionesMotor,
        ComisionMotorPeriodoCalculo periodo,
        bool informeAgregaVentasEquipoEnFilaGerente,
        CancellationToken cancellationToken)
    {
        var esGerente = IncentivosVentasZonificacionHelper.UsuarioEsGerenteEnPeriodoSegunZonificacion(
            zonificacionesMotor,
            periodo.IdCompania,
            fila.IdVendedor,
            periodo.InicioMes,
            periodo.FinExcl);

        if (!esGerente)
        {
            return (fila.TotalPuntosReglaMotor, 0);
        }

        if (informeAgregaVentasEquipoEnFilaGerente)
        {
            var lugaresGerenteInforme = IncentivosVentasZonificacionHelper.ObtenerIdLugaresDondeUsuarioEsGerenteEnPeriodo(
                zonificacionesMotor,
                periodo.IdCompania,
                fila.IdVendedor,
                periodo.InicioMes,
                periodo.FinExcl);
            var idLugarPresupuestoInforme = lugaresGerenteInforme.Where(g => g != Guid.Empty).OrderBy(g => g).FirstOrDefault();
            if (idLugarPresupuestoInforme == Guid.Empty)
            {
                return (fila.TotalPuntosReglaMotor, 0);
            }

            var numVInforme = await _presupuestoIncentivosConsulta
                .ObtenerNumeroVendedoresAsync(periodo.IdCompania, idLugarPresupuestoInforme, periodo.PrimerDia, cancellationToken)
                .ConfigureAwait(false);
            var numeroVendedoresInforme = numVInforme ?? 0;
            var totalPuntosParaMotorInforme = numVInforme is > 0
                ? fila.TotalPuntosReglaMotor / numVInforme.Value
                : 0m;
            return (totalPuntosParaMotorInforme, numeroVendedoresInforme);
        }

        var lugaresGerente = IncentivosVentasZonificacionHelper.ObtenerIdLugaresDondeUsuarioEsGerenteEnPeriodo(
            zonificacionesMotor,
            periodo.IdCompania,
            fila.IdVendedor,
            periodo.InicioMes,
            periodo.FinExcl);
        var idLugarPresupuesto = lugaresGerente.Where(g => g != Guid.Empty).OrderBy(g => g).FirstOrDefault();
        if (idLugarPresupuesto == Guid.Empty)
        {
            return (fila.TotalPuntosReglaMotor, 0);
        }

        var equipo = IncentivosVentasZonificacionHelper.ObtenerEquipoGerenteIncentivosVentas(
            zonificacionesMotor,
            periodo.IdCompania,
            fila.IdVendedor,
            periodo.InicioMes,
            periodo.FinExcl);
        var sumaEquipo = SumarTotalPuntosReglaMotorResumenMismoMes(todasLasFilas, fila.Anio, fila.Mes, equipo);
        var numV = await _presupuestoIncentivosConsulta
            .ObtenerNumeroVendedoresAsync(periodo.IdCompania, idLugarPresupuesto, periodo.PrimerDia, cancellationToken)
            .ConfigureAwait(false);
        var numeroVendedores = numV ?? 0;
        var totalPuntosParaMotor = numV is > 0 ? sumaEquipo / numV.Value : 0m;
        return (totalPuntosParaMotor, numeroVendedores);
    }

    private async Task<(decimal TotalPuntosParaMotor, int NumeroVendedores)> CalcularTotalPuntosMotorYNumeroVendedoresDetalleListadoFilaAsync(
        IncentivosPuntosDetalleListadoFilaDto fila,
        List<IncentivosPuntosDetalleListadoFilaDto> todasLasFilas,
        IReadOnlyList<ZonificacionVentaEntidad> zonificacionesMotor,
        ComisionMotorPeriodoCalculo periodo,
        bool informeAgregaVentasEquipoEnFilaGerente,
        CancellationToken cancellationToken)
    {
        var esGerente = IncentivosVentasZonificacionHelper.UsuarioEsGerenteEnPeriodoSegunZonificacion(
            zonificacionesMotor,
            periodo.IdCompania,
            fila.IdVendedor,
            periodo.InicioMes,
            periodo.FinExcl);

        if (!esGerente)
        {
            return (fila.TotalPuntosReglaMotor, 0);
        }

        if (informeAgregaVentasEquipoEnFilaGerente)
        {
            var lugaresGerenteInforme = IncentivosVentasZonificacionHelper.ObtenerIdLugaresDondeUsuarioEsGerenteEnPeriodo(
                zonificacionesMotor,
                periodo.IdCompania,
                fila.IdVendedor,
                periodo.InicioMes,
                periodo.FinExcl);
            var idLugarPresupuestoInforme = lugaresGerenteInforme.Where(g => g != Guid.Empty).OrderBy(g => g).FirstOrDefault();
            if (idLugarPresupuestoInforme == Guid.Empty)
            {
                return (fila.TotalPuntosReglaMotor, 0);
            }

            var numVInforme = await _presupuestoIncentivosConsulta
                .ObtenerNumeroVendedoresAsync(periodo.IdCompania, idLugarPresupuestoInforme, periodo.PrimerDia, cancellationToken)
                .ConfigureAwait(false);
            var numeroVendedoresInforme = numVInforme ?? 0;
            var totalPuntosParaMotorInforme = numVInforme is > 0
                ? fila.TotalPuntosReglaMotor / numVInforme.Value
                : 0m;
            return (totalPuntosParaMotorInforme, numeroVendedoresInforme);
        }

        var lugaresGerente = IncentivosVentasZonificacionHelper.ObtenerIdLugaresDondeUsuarioEsGerenteEnPeriodo(
            zonificacionesMotor,
            periodo.IdCompania,
            fila.IdVendedor,
            periodo.InicioMes,
            periodo.FinExcl);
        var idLugarPresupuesto = lugaresGerente.Where(g => g != Guid.Empty).OrderBy(g => g).FirstOrDefault();
        if (idLugarPresupuesto == Guid.Empty)
        {
            return (fila.TotalPuntosReglaMotor, 0);
        }

        var sumaEquipo = SumarTotalPuntosReglaMotorDetalleEquipoEnLugaresGerente(
            todasLasFilas,
            fila.IdVendedor,
            lugaresGerente);
        var numV = await _presupuestoIncentivosConsulta
            .ObtenerNumeroVendedoresAsync(periodo.IdCompania, idLugarPresupuesto, periodo.PrimerDia, cancellationToken)
            .ConfigureAwait(false);
        var numeroVendedores = numV ?? 0;
        var totalPuntosParaMotor = numV is > 0 ? sumaEquipo / numV.Value : 0m;
        return (totalPuntosParaMotor, numeroVendedores);
    }

    private async Task AsignarComisionVendedorMotorResumenMesAsync(
        List<IncentivosPuntosResumenMesFilaDto> filas,
        Guid idCompania,
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        IncentivosPuntosContextoParametros contexto,
        bool informeAgregaVentasEquipoEnFilaGerente,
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

        var zonificacionesMotor = await CargarZonificacionesFiltradasAsync(
                idCompania,
                codigoPerfilFiltroIgualdad: null,
                solicitudParaFiltroIdPerfil: solicitud,
                cancellationToken)
            .ConfigureAwait(false);
        var zonificacionesMotorCompania = ZonificacionesMismaCompania(zonificacionesMotor, idCompania);

        foreach (var fila in filas)
        {
            var inicioMes = new DateTime(fila.Anio, fila.Mes, 1, 0, 0, 0, DateTimeKind.Unspecified);
            var finExcl = inicioMes.AddMonths(1);
            var primerDia = DateOnly.FromDateTime(inicioMes);
            var ultimoDia = DateOnly.FromDateTime(finExcl.AddDays(-1));
            var periodo = new ComisionMotorPeriodoCalculo(idCompania, inicioMes, finExcl, primerDia);

            var (totalPuntosParaMotor, numeroVendedores) = await CalcularTotalPuntosMotorYNumeroVendedoresResumenMesFilaAsync(
                    fila,
                    filas,
                    zonificacionesMotorCompania,
                    periodo,
                    informeAgregaVentasEquipoEnFilaGerente,
                    cancellationToken)
                .ConfigureAwait(false);
            fila.NumeroVendedores = numeroVendedores;

            if (totalPuntosParaMotor == 0m)
            {
                fila.Comision = 0m;
                continue;
            }

            var idPerfil = IncentivosPuntosComisionVendedorMotorHelper.ResolverIdPerfilUsuarioEnPeriodo(
                fila.IdVendedor,
                idCompania,
                inicioMes,
                finExcl,
                zonificacionesMotorCompania);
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
                    totalPuntosParaMotor,
                    cancellationToken)
                .ConfigureAwait(false);
        }
    }

    private async Task AsignarComisionVendedorMotorDetalleListadoAsync(
        List<IncentivosPuntosDetalleListadoFilaDto> filas,
        Guid idCompania,
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        IncentivosPuntosContextoParametros contexto,
        bool informeAgregaVentasEquipoEnFilaGerente,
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

        var (inicioMes, finExcl) = ObtenerInicioMesYFinExcluido(solicitud.FechaInicio!.Value);
        var primerDia = DateOnly.FromDateTime(inicioMes);
        var ultimoDia = DateOnly.FromDateTime(finExcl.AddDays(-1));

        var zonificacionesMotor = await CargarZonificacionesFiltradasAsync(
                idCompania,
                codigoPerfilFiltroIgualdad: null,
                solicitudParaFiltroIdPerfil: solicitud,
                cancellationToken)
            .ConfigureAwait(false);
        var zonificacionesMotorCompania = ZonificacionesMismaCompania(zonificacionesMotor, idCompania);

        var periodo = new ComisionMotorPeriodoCalculo(idCompania, inicioMes, finExcl, primerDia);
        foreach (var fila in filas)
        {
            var (totalPuntosParaMotor, numeroVendedores) = await CalcularTotalPuntosMotorYNumeroVendedoresDetalleListadoFilaAsync(
                    fila,
                    filas,
                    zonificacionesMotorCompania,
                    periodo,
                    informeAgregaVentasEquipoEnFilaGerente,
                    cancellationToken)
                .ConfigureAwait(false);
            fila.NumeroVendedores = numeroVendedores;

            if (totalPuntosParaMotor == 0m)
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
                    totalPuntosParaMotor,
                    cancellationToken)
                .ConfigureAwait(false);
        }
    }

    private static decimal SumarTotalPuntosReglaMotorResumenMismoMes(
        List<IncentivosPuntosResumenMesFilaDto> filas,
        int anio,
        int mes,
        HashSet<Guid> idsVendedoresEquipo)
    {
        if (idsVendedoresEquipo.Count == 0)
            return 0m;

        return filas
            .Where(f => f.Anio == anio && f.Mes == mes && idsVendedoresEquipo.Contains(f.IdVendedor))
            .Sum(f => f.TotalPuntosReglaMotor);
    }

    private static decimal SumarTotalPuntosReglaMotorDetalleEquipoEnLugaresGerente(
        List<IncentivosPuntosDetalleListadoFilaDto> filas,
        Guid idGerente,
        HashSet<Guid> lugaresGerente)
    {
        if (lugaresGerente.Count == 0)
            return 0m;

        return filas
            .Where(f => f.IdVendedor != idGerente)
            .Where(f => ExtraerGuidsDesdeCsv(f.IdLugaresConcatenados).Any(lugaresGerente.Contains))
            .Sum(f => f.TotalPuntosReglaMotor);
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
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _loggerEventGrid.Error(
                MensajeErrorComisionMotorPerfil,
                ex,
                new Dictionary<string, string>
                {
                    { "IdCompania", idCompania.ToString() },
                    { "IdPerfilVendedor", idPerfilVendedor.ToString() },
                    {
                        "PrimerDiaMesCalendario",
                        primerDiaMesCalendario.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                    },
                    {
                        "UltimoDiaMesCalendario",
                        ultimoDiaMesCalendario.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                    }
                });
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
        VentaRealizadaPuntosMapasCalculoUnitario mapasCalculoUnitario)
    {
        var filaAgrup = catalogoAgrupacion.ResolverAgrupacionParaVenta(venta);
        if (filaAgrup == null)
            return;

        if (!buckets.TryGetValue(filaAgrup.Id, out var b))
        {
            b = new IncentivosPuntosBucketAgrupacionAcumulado(filaAgrup);
            buckets[filaAgrup.Id] = b;
        }

        ActualizarIdGrupoProductoDesdeVentaSiAplica(b, venta);

        var inicioMes = primerDiaMes.Date;
        var finExcl = inicioMes.AddMonths(1);
        var fv = venta.FechaVenta;
        var ventaEnMes = fv.HasValue && fv.Value >= inicioMes && fv.Value < finExcl;
        var esUpgrade = venta.IdVentasPadre.HasValue && venta.IdVentasPadre.Value != Guid.Empty;
        var cobrado = dto.PuntosCobrados + dto.PuntosCobradosMesesAnteriores;

        if (cobrado <= 0m)
            return;

        if (esUpgrade)
            AcumularCobradoUpgradeEnBucket(b, cobrado, ventaEnMes, dto, digitalizada);
        else
            AcumularCobradoVentaNuevaEnBucket(b, cobrado, dto, digitalizada);

        SumarDigitalizadosPlanAlBucketSiAplica(b, venta, digitalizada, cobrado, mapasCalculoUnitario);
    }

    private static void ActualizarIdGrupoProductoDesdeVentaSiAplica(
        IncentivosPuntosBucketAgrupacionAcumulado b,
        Venta venta)
    {
        if (!string.Equals(
                b.TipoParametroAgrupacion,
                IncentivosPuntosParametrizacionConstantes.TipoParametroAgrupacionPorProducto,
                StringComparison.OrdinalIgnoreCase))
            return;
        if (b.IdGrupoProductoDesdeVentas is not null)
            return;
        if (venta.IdGrupoProducto == 0)
            return;
        b.IdGrupoProductoDesdeVentas = venta.IdGrupoProducto;
    }

    private static void AcumularCobradoUpgradeEnBucket(
        IncentivosPuntosBucketAgrupacionAcumulado b,
        decimal cobrado,
        bool ventaEnMes,
        VentaRealizadaPuntosDto dto,
        bool digitalizada)
        {
            b.PuntosGanadosUpgrades += cobrado;
            if (ventaEnMes)
                b.UpgradesMesActualCobradas++;
            else if (dto.PuntosCobradosMesesAnteriores > 0m)
                b.UpgradesMesesAnterioresCobradas++;
            if (digitalizada)
                b.UpgradesCobradasDigitalizadas++;
            }

    private static void AcumularCobradoVentaNuevaEnBucket(
        IncentivosPuntosBucketAgrupacionAcumulado b,
        decimal cobrado,
        VentaRealizadaPuntosDto dto,
        bool digitalizada)
        {
            b.PuntosGanadosVentas += cobrado;
            b.VentasNuevasCobradas++;
        if (dto.PuntosCobradosMesesAnteriores > 0m)
            b.VentasNuevasMesesAnterioresCobradas++;
        if (digitalizada)
            b.VentasNuevasCobradasDigitalizadas++;
    }

    private static void SumarDigitalizadosPlanAlBucketSiAplica(
        IncentivosPuntosBucketAgrupacionAcumulado b,
        Venta venta,
        bool digitalizada,
        decimal cobrado,
        VentaRealizadaPuntosMapasCalculoUnitario mapasCalculoUnitario)
    {
        if (!digitalizada || cobrado <= 0m)
            return;
            b.TotalPuntosDigitalizadosPlan += VentaRealizadaPuntosCalculadora.ObtenerPuntosUnitariosPlan(
                venta,
                mapasCalculoUnitario);
    }

    /// <summary>
    /// Catálogo de referencias para detalle por puntos: solo filas <c>Tipo=AGRUPACION</c>;
    /// <see cref="ReferenciasCatalogoPuntosDto.Id"/> = <c>Parametro</c>, <see cref="ReferenciasCatalogoPuntosDto.Nombre"/> = <c>Valor</c>,
    /// <see cref="ReferenciasCatalogoPuntosDto.TipoParametro"/> = columna <c>TipoParametro</c> (si viene vacía, <c>Tipo</c>);
    /// <see cref="ReferenciasCatalogoPuntosDto.Multiplicador"/> = primer <c>Valor</c> resoluble: tokens del CSV de la agrupación en orden;
    /// por cada token, primero fila <c>PUNTO</c> con <c>Parametro=CANTIDAD</c>, <c>NUMERO_PUNTOS</c> y <c>RelacionId</c> igual al token; si no hay, misma regla con <c>NUMERO_PUNTOS_UPGRADE</c>.
    /// </summary>
    private static List<ReferenciasCatalogoPuntosDto> ConstruirReferenciasCatalogo(
        IReadOnlyList<ParametroIncentivoDto> parametros) =>
        IncentivosReferenciasCatalogoPuntosDesdeParametrosHelper.ConstruirLista(
            parametros,
            FiltroTipoFilaCatalogoAgrupacionPuntos.TipoCoincideAgrupacion);

    private static string FormatearEtiquetaMes(int anio, int mes)
    {
        var primerDia = new DateTime(anio, mes, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var cultura = CultureInfo.GetCultureInfo("es-ES");
        var abreviatura = cultura.DateTimeFormat.GetAbbreviatedMonthName(primerDia.Month);
        var mesMayusculas = cultura.TextInfo.ToUpper(abreviatura.TrimEnd('.'));
        return $"{mesMayusculas} - {primerDia.Year}";
    }
}
