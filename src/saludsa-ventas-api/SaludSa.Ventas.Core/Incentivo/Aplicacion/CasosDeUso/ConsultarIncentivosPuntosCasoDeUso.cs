using Microsoft.Extensions.DependencyInjection;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso de incentivos por puntos: delega la agregación en <see cref="IIncentivosPuntosConsultaRepositorio"/> y aplica paginación opcional.
/// En resumen por mes, si <see cref="ConsultarIncentivosPuntosSolicitudDto.PaginarResumenPorVendedor"/> es verdadero, la paginación es por <c>IdVendedor</c> distinto.
/// En detalle listado, si <see cref="ConsultarIncentivosPuntosSolicitudDto.AgruparDetalleListadoPorVendedor"/> es verdadero, se agrupa por vendedor tras unir meses.
/// Varios meses en un mismo request consultan el repositorio en paralelo (máx. 4 a la vez), cada uno con su propio ámbito de DI para no compartir DbContext.
/// </summary>
public sealed class ConsultarIncentivosPuntosCasoDeUso : IConsultarIncentivosPuntosCasoDeUso
{
    /// <summary>
    /// Máximo de consultas por mes simultáneas (p. ej. un año completo se procesa en tandas de 4).
    /// </summary>
    private const int MaxGradoParalelismoConsultasMesIncentivosPuntos = 4;

    private readonly IIncentivosPuntosConsultaRepositorio _incentivosPuntosConsultaRepositorio;
    private readonly IServiceScopeFactory _serviceScopeFactory;

    /// <summary>
    /// Inicializa el caso de uso con el repositorio del request actual y la fábrica de ámbitos para consultas paralelas por mes.
    /// </summary>
    public ConsultarIncentivosPuntosCasoDeUso(
        IIncentivosPuntosConsultaRepositorio incentivosPuntosConsultaRepositorio,
        IServiceScopeFactory serviceScopeFactory)
    {
        _incentivosPuntosConsultaRepositorio = incentivosPuntosConsultaRepositorio
            ?? throw new ArgumentNullException(nameof(incentivosPuntosConsultaRepositorio));
        _serviceScopeFactory = serviceScopeFactory
            ?? throw new ArgumentNullException(nameof(serviceScopeFactory));
    }

    /// <inheritdoc />
    public async Task<RespuestaConsultaRepositorio<IncentivosPuntosResumenMesFilaDto>> ConsultarResumenPorMesAsync(
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        cancellationToken.ThrowIfCancellationRequested();
        ValidarFechasInicioFinObligatorias(solicitud);

        var inicio = solicitud.FechaInicio!.Value;
        var fin = solicitud.FechaFin!.Value;
        var tramos = IncentivosPuntosRangoMensualReporteHelper.ObtenerTramosPorMesCalendario(inicio, fin);

        var acumulado = await ConsultarPorTramosMensualesAsync(
                tramos,
                solicitud,
                cancellationToken,
                static (repo, sol, ct) => repo.ObtenerResumenPorMesAsync(sol, ct))
            .ConfigureAwait(false);

        var ordenadas = acumulado
            .OrderBy(x => x.Anio)
            .ThenBy(x => x.Mes)
            .ThenBy(x => x.IdVendedor)
            .ToList();

        return solicitud.PaginarResumenPorVendedor
            ? AplicarPaginacionResumenPorVendedorSiCorresponde(ordenadas, solicitud)
            : AplicarPaginacionSiCorresponde(ordenadas, solicitud);
    }

    /// <inheritdoc />
    public async Task<RespuestaConsultaRepositorio<IncentivosPuntosDetalleListadoFilaDto>> ConsultarDetalleListadoAsync(
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        cancellationToken.ThrowIfCancellationRequested();
        ValidarFechasInicioFinObligatorias(solicitud);

        var inicio = solicitud.FechaInicio!.Value;
        var fin = solicitud.FechaFin!.Value;
        var tramos = IncentivosPuntosRangoMensualReporteHelper.ObtenerTramosPorMesCalendario(inicio, fin);

        var acumulado = await ConsultarPorTramosMensualesAsync(
                tramos,
                solicitud,
                cancellationToken,
                static (repo, sol, ct) => repo.ObtenerDetalleListadoAsync(sol, ct))
            .ConfigureAwait(false);

        var filasParaPaginar = solicitud.AgruparDetalleListadoPorVendedor
            ? IncentivosPuntosDetalleListadoAgrupacionHelper.AgruparPorIdVendedorPreservandoOrden(acumulado)
            : acumulado;

        return AplicarPaginacionSiCorresponde(filasParaPaginar, solicitud);
    }

    /// <inheritdoc />
    public async Task<RespuestaConsultaRepositorio<IncentivosPuntosDetallePorPersonaDto>> ConsultarDetallePorPersonaAsync(
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        cancellationToken.ThrowIfCancellationRequested();
        ValidarUnSoloMes(solicitud);
        ValidarUnaSolaPersonaEnSolicitud(solicitud);
        var filas = await _incentivosPuntosConsultaRepositorio
            .ObtenerDetallePorPersonaAsync(solicitud, cancellationToken)
            .ConfigureAwait(false);
        return AplicarPaginacionSiCorresponde(filas, solicitud);
    }

    /// <summary>
    /// Un solo mes usa el repositorio del request; varios meses consultan en paralelo (tope 4) con un <see cref="IServiceScope"/> por mes.
    /// </summary>
    private async Task<List<T>> ConsultarPorTramosMensualesAsync<T>(
        List<(DateTime Inicio, DateTime Fin)> tramos,
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        CancellationToken cancellationToken,
        Func<IIncentivosPuntosConsultaRepositorio, ConsultarIncentivosPuntosSolicitudDto, CancellationToken, Task<List<T>>> consultarMesAsync)
    {
        if (tramos.Count == 0)
            return new List<T>();

        if (tramos.Count == 1)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (iniMes, finMes) = tramos[0];
            var solicitudMes = CopiarSolicitudConRango(solicitud, iniMes, finMes);
            return await consultarMesAsync(_incentivosPuntosConsultaRepositorio, solicitudMes, cancellationToken)
                .ConfigureAwait(false);
        }

        var bloques = new List<T>[tramos.Count];
        await Parallel.ForEachAsync(
                Enumerable.Range(0, tramos.Count),
                new ParallelOptions
                {
                    MaxDegreeOfParallelism = MaxGradoParalelismoConsultasMesIncentivosPuntos,
                    CancellationToken = cancellationToken
                },
                async (indice, ct) =>
                {
                    var (iniMes, finMes) = tramos[indice];
                    using var scope = _serviceScopeFactory.CreateScope();
                    var repo = scope.ServiceProvider.GetRequiredService<IIncentivosPuntosConsultaRepositorio>();
                    var solicitudMes = CopiarSolicitudConRango(solicitud, iniMes, finMes);
                    bloques[indice] = await consultarMesAsync(repo, solicitudMes, ct).ConfigureAwait(false);
                })
            .ConfigureAwait(false);

        return bloques.SelectMany(b => b).ToList();
    }

    private static void ValidarUnaSolaPersonaEnSolicitud(ConsultarIncentivosPuntosSolicitudDto solicitud)
    {
        var nV = solicitud.Vendedores?.Count(v => !string.IsNullOrWhiteSpace(v)) ?? 0;
        var nG = solicitud.Gerentes?.Count(v => !string.IsNullOrWhiteSpace(v)) ?? 0;
        if (nV + nG > 1)
        {
            throw new InvalidOperationException(
                "Detalle por persona admite como máximo un vendedor o un gerente en la solicitud.");
        }
    }

    private static void ValidarFechasInicioFinObligatorias(ConsultarIncentivosPuntosSolicitudDto solicitud)
    {
        if (!solicitud.FechaInicio.HasValue || !solicitud.FechaFin.HasValue)
        {
            throw new ValidacionDominioException("FechaInicio y FechaFin son obligatorias.");
        }
    }

    private static void ValidarUnSoloMes(ConsultarIncentivosPuntosSolicitudDto solicitud)
    {
        ValidarFechasInicioFinObligatorias(solicitud);

        var inicio = solicitud.FechaInicio!.Value;
        var fin = solicitud.FechaFin!.Value;
        if (inicio.Year != fin.Year || inicio.Month != fin.Month)
        {
            throw new ValidacionDominioException(
                "El rango de fechas debe corresponder a un único mes calendario (mismo año y mes).");
        }
    }

    private static ConsultarIncentivosPuntosSolicitudDto CopiarSolicitudConRango(
        ConsultarIncentivosPuntosSolicitudDto origen,
        DateTime fechaInicio,
        DateTime fechaFin)
    {
        return new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = origen.CompaniaId,
            IdCompania = origen.IdCompania,
            FechaInicio = fechaInicio,
            FechaFin = fechaFin,
            CodigoPerfil = origen.CodigoPerfil,
            IdLugar = origen.IdLugar?.ToList(),
            Vendedores = origen.Vendedores?.ToList(),
            Gerentes = origen.Gerentes?.ToList(),
            CodigoIncentivoParametros = origen.CodigoIncentivoParametros,
            Pagina = origen.Pagina,
            TamanoPagina = origen.TamanoPagina,
            PaginarResumenPorVendedor = origen.PaginarResumenPorVendedor,
            AgruparDetalleListadoPorVendedor = origen.AgruparDetalleListadoPorVendedor
        };
    }

    private static RespuestaConsultaRepositorio<T> AplicarPaginacionSiCorresponde<T>(
        List<T> filasCompletas,
        ConsultarIncentivosPuntosSolicitudDto solicitud)
    {
        if (solicitud.Pagina is not { } pagina || solicitud.TamanoPagina is not { } tamanoPagina)
        {
            return RespuestaConsultaRepositorio<T>.SinPaginacion(filasCompletas);
        }

        var total = filasCompletas.Count;
        var indiceBaseCero = pagina < 1 ? 0 : pagina - 1;
        var slice = filasCompletas
            .Skip(indiceBaseCero * tamanoPagina)
            .Take(tamanoPagina)
            .ToList();

        return RespuestaConsultaRepositorio<T>.ConPaginacion(slice, total, pagina, tamanoPagina);
    }

    /// <summary>
    /// Paginación del resumen por <see cref="IncentivosPuntosResumenMesFilaDto.IdVendedor"/> distintos (orden de primera aparición
    /// en <paramref name="filasCompletasOrdenadas"/>). Cada página devuelve todas las filas de los vendedores incluidos en la página.
    /// </summary>
    private static RespuestaConsultaRepositorio<IncentivosPuntosResumenMesFilaDto> AplicarPaginacionResumenPorVendedorSiCorresponde(
        List<IncentivosPuntosResumenMesFilaDto> filasCompletasOrdenadas,
        ConsultarIncentivosPuntosSolicitudDto solicitud)
    {
        if (solicitud.Pagina is not { } pagina || solicitud.TamanoPagina is not { } tamanoPagina)
        {
            return RespuestaConsultaRepositorio<IncentivosPuntosResumenMesFilaDto>.SinPaginacion(filasCompletasOrdenadas);
        }

        var ordenVendedores = ObtenerOrdenIdVendedoresPrimeraAparicionResumen(filasCompletasOrdenadas);
        var totalVendedores = ordenVendedores.Count;
        var indiceBaseCero = pagina < 1 ? 0 : pagina - 1;
        var idsEnPagina = ordenVendedores
            .Skip(indiceBaseCero * tamanoPagina)
            .Take(tamanoPagina)
            .ToHashSet();
        var slice = filasCompletasOrdenadas
            .Where(f => idsEnPagina.Contains(f.IdVendedor))
            .ToList();

        return RespuestaConsultaRepositorio<IncentivosPuntosResumenMesFilaDto>.ConPaginacion(
            slice,
            totalVendedores,
            pagina,
            tamanoPagina);
    }

    /// <summary>
    /// Lista de <see cref="IncentivosPuntosResumenMesFilaDto.IdVendedor"/> en el orden en que aparecen por primera vez al recorrer las filas.
    /// </summary>
    private static List<Guid> ObtenerOrdenIdVendedoresPrimeraAparicionResumen(
        List<IncentivosPuntosResumenMesFilaDto> filasOrdenadas)
    {
        var orden = new List<Guid>();
        var visto = new HashSet<Guid>();
        foreach (var fila in filasOrdenadas)
        {
            if (visto.Add(fila.IdVendedor))
            {
                orden.Add(fila.IdVendedor);
            }
        }

        return orden;
    }
}
