using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Helpers;

namespace SaludSa.Ventas.Api.PuntosFinales.Incentivos.v1;

/// <summary>
/// Mapea el cuerpo del reporte de incentivos a solicitud de agencia y construye filas por lugar a partir de la salida del caso de uso.
/// </summary>
internal static partial class IncentivosPorPuntosConsultarAgenciaTablaHelper
{
    private const string TipoPeriodoDefectoDesdeReporte = "RANGO";
    private const string TextoAgenciaConsolidado = "Consolidado";

    [GeneratedRegex(@"^\s*(\d+)", RegexOptions.CultureInvariant)]
    private static partial Regex PatronCodigoInicialNombre();

    /// <summary>
    /// Construye la solicitud de agencia a partir del request de reporte; <c>codigoIncentivo</c> y listas de vendedores/gerentes del reporte no aplican a esta tubería (misma que <c>consultar-total</c>).
    /// </summary>
    public static ConsultarIncentivosPorAgenciaRequest MapearReporteIncentivosAAgencia(
        ConsultarIncentivosPorVentasRequest origen)
    {
        ArgumentNullException.ThrowIfNull(origen);
        return new ConsultarIncentivosPorAgenciaRequest
        {
            IdTenant = origen.IdTenant ?? string.Empty,
            Periodo = string.Empty,
            TipoPeriodo = TipoPeriodoDefectoDesdeReporte,
            IdLugar = origen.IdLugar?.ToList(),
            Region = origen.Region?.ToList(),
            Zona = origen.Zona?.ToList(),
            Agencia = origen.Agencia?.ToList(),
            SeleccionadoTodos = origen.SeleccionadoTodos?.ToList(),
            FechaInicio = origen.FechaInicio,
            FechaFin = origen.FechaFin,
            IdCompania = origen.IdCompania,
            CompaniaId = origen.CompaniaId ?? string.Empty,
            Pagina = null,
            TamanoPagina = null,
            FiltrosDinamicos = origen.FiltrosDinamicos == null
                ? null
                : new Dictionary<string, JsonElement>(origen.FiltrosDinamicos)
        };
    }

    /// <summary>
    /// Clona la plantilla ya preparada para puntos, opcionalmente fijando un único <c>IdLugar</c> para la invocación al caso de uso.
    /// Mantiene <c>Region</c>, <c>Zona</c>, <c>Agencia</c> y <c>SeleccionadoTodos</c> de la plantilla (no se anulan al iterar por lugar).
    /// </summary>
    public static ConsultarIncentivosPorAgenciaRequest ClonarPlantillaParaLugarOpcional(
        ConsultarIncentivosPorAgenciaRequest plantilla,
        string? idLugarUnico)
    {
        ArgumentNullException.ThrowIfNull(plantilla);
        var filtrarSoloLugar = !string.IsNullOrWhiteSpace(idLugarUnico);
        return new ConsultarIncentivosPorAgenciaRequest
        {
            IdTenant = plantilla.IdTenant,
            IdAffinity = plantilla.IdAffinity,
            Periodo = plantilla.Periodo,
            TipoPeriodo = plantilla.TipoPeriodo,
            IdLugar = filtrarSoloLugar ? new List<string> { idLugarUnico! } : plantilla.IdLugar?.ToList(),
            Region = plantilla.Region?.ToList(),
            Zona = plantilla.Zona?.ToList(),
            Agencia = plantilla.Agencia?.ToList(),
            SeleccionadoTodos = plantilla.SeleccionadoTodos?.ToList(),
            FechaInicio = plantilla.FechaInicio,
            FechaFin = plantilla.FechaFin,
            IdCompania = plantilla.IdCompania,
            CompaniaId = plantilla.CompaniaId,
            Pagina = null,
            TamanoPagina = null,
            FiltrosDinamicos = plantilla.FiltrosDinamicos == null
                ? null
                : new Dictionary<string, System.Text.Json.JsonElement>(plantilla.FiltrosDinamicos),
            UsarEjecutivosDesdePresupuestoIncentivos = plantilla.UsarEjecutivosDesdePresupuestoIncentivos,
            IncluirDesgloseVentasRealizadasPorEjecutivo = plantilla.IncluirDesgloseVentasRealizadasPorEjecutivo,
            ExcluirCubEnPrecargaIncentivosPorAgencia = plantilla.ExcluirCubEnPrecargaIncentivosPorAgencia
        };
    }

    /// <summary>
    /// Filtra el desglose de ventas realizadas al <c>IdLugar</c> de la fila de agencia; si <paramref name="idLugarFila"/> está vacío, devuelve una copia de la lista completa (fila consolidada).
    /// </summary>
    public static List<IncentivoVentaRealizadaEjecutivoDto> FiltrarVentasRealizadasPorIdLugarFila(
        List<IncentivoVentaRealizadaEjecutivoDto>? origen,
        string idLugarFila)
    {
        if (origen == null || origen.Count == 0)
        {
            return new List<IncentivoVentaRealizadaEjecutivoDto>();
        }

        if (string.IsNullOrWhiteSpace(idLugarFila)
            || !Guid.TryParse(idLugarFila.Trim(), out var idLugar)
            || idLugar == Guid.Empty)
        {
            return origen.ToList();
        }

        return origen.Where(x => x.IdLugar == idLugar).ToList();
    }

    /// <summary>
    /// Recolecta <c>IdLugar</c> distintos de las filas CUB por mes. Orden estable (GUID ascendente).
    /// Permite armar una fila por agencia cuando el cliente no envía <c>idLugar</c> y la tabla debe verse como «Ventas realizadas» por sucursal.
    /// </summary>
    /// <remarks>
    /// Agencias sin ventas CUB en el rango no aparecen aquí (no hay fila de venta que aporte <c>IdLugar</c>).
    /// </remarks>
    public static List<Guid> ObtenerIdsLugarOrdenadosDesdeVentasCubPorPeriodo(
        List<VentasPrimeraCuotaCubMesRespuestaDto>? mesesCub)
    {
        if (mesesCub == null || mesesCub.Count == 0)
        {
            return new List<Guid>();
        }

        return mesesCub
            .SelectMany(mes => mes.Filas)
            .Select(fila => fila.IdLugar)
            .Where(idLugar => idLugar != Guid.Empty)
            .Distinct()
            .OrderBy(idLugar => idLugar)
            .ToList();
    }

    /// <summary>
    /// Obtiene GUIDs válidos de <see cref="ConsultarIncentivosPorAgenciaSolicitudDto.IdLugar"/> en el orden enviado.
    /// </summary>
    public static List<Guid> ObtenerIdsLugarValidosEnOrden(ConsultarIncentivosPorAgenciaRequest solicitud)
    {
        ArgumentNullException.ThrowIfNull(solicitud);
        if (solicitud.IdLugar == null || solicitud.IdLugar.Count == 0)
        {
            return new List<Guid>();
        }

        var resultado = new List<Guid>();
        var vistos = new HashSet<Guid>();
        foreach (var raw in solicitud.IdLugar)
        {
            if (Guid.TryParse(raw?.Trim(), out var g) && g != Guid.Empty && vistos.Add(g))
            {
                resultado.Add(g);
            }
        }

        return resultado;
    }

    /// <summary>
    /// Construye una fila de API a partir de las filas mensuales y de totales del caso de uso.
    /// </summary>
    public static IncentivosPorPuntosConsultarAgenciaFilaDto ConstruirFilaDesdeFilasDominio(
        List<FilaTablaIncentivosPorAgenciaDto> filas,
        string idLugar,
        string textoAgenciaPredeterminado)
    {
        ArgumentNullException.ThrowIfNull(filas);
        var mensuales = filas.Where(f => !f.EsFilaTotales).ToList();
        var totales = filas.FirstOrDefault(f => f.EsFilaTotales);
        if (totales == null && mensuales.Count > 0)
        {
            var copia = new List<FilaTablaIncentivosPorAgenciaDto>(mensuales);
            IncentivosPorAgenciaTablaTotalesHelper.AgregarOReemplazarFilaTotales(copia);
            totales = copia.FirstOrDefault(f => f.EsFilaTotales);
        }

        var porMes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in mensuales)
        {
            porMes[f.Mes] = f.NumeroEjecutivos;
        }

        return new IncentivosPorPuntosConsultarAgenciaFilaDto
        {
            IdLugar = idLugar,
            CodigoAgencia = string.Empty,
            TextoAgencia = textoAgenciaPredeterminado,
            NumeroVendedoresPorMes = porMes,
            MetaAgenciaEnElPeriodo = totales?.MetaPeriodo ?? 0m,
            MetaDelPeriodoEsEnPuntos = totales?.MetaPeriodoEsMetaEnPuntos ?? false,
            NumeroVentasAgenciasDelPeriodo = totales?.VentasPeriodo ?? 0m,
            PuntosCobradosEnElPeriodo = totales?.PuntosCobradosPeriodo ?? 0m,
            PuntosNoDigitalizadosEnElPeriodo = totales?.PuntosNoDigitalizadosPeriodo ?? 0m,
            Cumplimiento = totales?.Cumplimiento ?? "0%"
        };
    }

    /// <summary>
    /// Rellena <c>CodigoAgencia</c> y <c>TextoAgencia</c> vía Usuarios (jerarquía padre / hijo cuando exista).
    /// </summary>
    public static async Task CompletarEtiquetasLugarAsync(
        List<IncentivosPorPuntosConsultarAgenciaFilaDto> filas,
        Guid? idCompaniaVentas,
        IServicioUsuarios servicioUsuarios,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(filas);
        ArgumentNullException.ThrowIfNull(servicioUsuarios);
        var ids = ObtenerIdsLugarDistintosValidos(filas);
        if (ids.Count == 0)
        {
            return;
        }

        var hijos = await servicioUsuarios
            .ObtenerLugaresNombreEIdLugarPadreAsync(ids, idCompaniaVentas, cancellationToken)
            .ConfigureAwait(false);
        var nombresPadres = await ObtenerNombresLugaresPadreAsync(
                servicioUsuarios,
                hijos,
                idCompaniaVentas,
                cancellationToken)
            .ConfigureAwait(false);

        foreach (var fila in filas)
        {
            AplicarEtiquetasLugarSiCorresponde(fila, hijos, nombresPadres);
        }
    }

    private static List<Guid> ObtenerIdsLugarDistintosValidos(
        List<IncentivosPorPuntosConsultarAgenciaFilaDto> filas)
    {
        return filas
            .Select(f => Guid.TryParse(f.IdLugar, out var g) ? g : Guid.Empty)
            .Where(g => g != Guid.Empty)
            .Distinct()
            .ToList();
    }

    private static async Task<Dictionary<Guid, string>> ObtenerNombresLugaresPadreAsync(
        IServicioUsuarios servicioUsuarios,
        Dictionary<Guid, (string NombreLugar, Guid? IdLugarPadre)> hijosPorIdLugar,
        Guid? idCompaniaVentas,
        CancellationToken cancellationToken)
    {
        var idsPadres = hijosPorIdLugar.Values
            .Select(t => t.IdLugarPadre)
            .Where(p => p.HasValue && p.Value != Guid.Empty)
            .Select(p => p!.Value)
            .Distinct()
            .ToList();
        if (idsPadres.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        return await servicioUsuarios
            .ObtenerNombresLugaresAsync(idsPadres, idCompaniaVentas, cancellationToken)
            .ConfigureAwait(false);
    }

    private static void AplicarEtiquetasLugarSiCorresponde(
        IncentivosPorPuntosConsultarAgenciaFilaDto fila,
        Dictionary<Guid, (string NombreLugar, Guid? IdLugarPadre)> hijosPorIdLugar,
        Dictionary<Guid, string> nombresPadres)
    {
        if (!Guid.TryParse(fila.IdLugar, out var idLugar) || idLugar == Guid.Empty)
        {
            return;
        }

        if (!hijosPorIdLugar.TryGetValue(idLugar, out var tuplaHijo))
        {
            return;
        }

        var nombreHijo = tuplaHijo.NombreLugar.Trim();
        var codigo = ExtraerCodigoAgenciaDesdeNombre(nombreHijo);
        if (!string.IsNullOrEmpty(codigo))
        {
            fila.CodigoAgencia = codigo;
        }

        if (tuplaHijo.IdLugarPadre is { } idPadre
            && idPadre != Guid.Empty
            && nombresPadres.TryGetValue(idPadre, out var nombrePadre)
            && !string.IsNullOrWhiteSpace(nombrePadre))
        {
            fila.TextoAgencia = $"{nombrePadre.Trim()} / {nombreHijo}";
        }
        else
        {
            fila.TextoAgencia = nombreHijo;
        }
    }

    /// <summary>
    /// Aplica paginación (base 1) sobre las filas de agencia ya construidas.
    /// </summary>
    public static (List<IncentivosPorPuntosConsultarAgenciaFilaDto> Slice, InformacionPaginacion? Paginado) AplicarPaginacionFilasAgencia(
        List<IncentivosPorPuntosConsultarAgenciaFilaDto> filasCompletas,
        int? pagina,
        int? tamanoPagina)
    {
        ArgumentNullException.ThrowIfNull(filasCompletas);
        if (!pagina.HasValue || !tamanoPagina.HasValue)
        {
            return (filasCompletas, null);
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
        var paginado = new InformacionPaginacion(total, pagina.Value, tamano, totalPaginas);
        return (slice, paginado);
    }

    /// <summary>
    /// Construye metadatos de paginación cuando el cliente no envía <c>pagina</c>/<c>tamanoPagina</c>: una sola página con todas las filas de agencia.
    /// </summary>
    /// <param name="totalFilasAgencia">Cantidad de filas de agencia en la respuesta.</param>
    public static InformacionPaginacion CrearPaginadoUnaSolaPaginaTodasLasFilas(int totalFilasAgencia)
    {
        if (totalFilasAgencia <= 0)
        {
            return new InformacionPaginacion(0, 1, 1, 0);
        }

        return new InformacionPaginacion(totalFilasAgencia, 1, totalFilasAgencia, 1);
    }

    /// <summary>
    /// Texto por defecto cuando no hay filtro por lugar (una sola fila agregada).
    /// </summary>
    public static string TextoConsolidado() => TextoAgenciaConsolidado;

    private static string? ExtraerCodigoAgenciaDesdeNombre(string nombre)
    {
        var m = PatronCodigoInicialNombre().Match(nombre);
        return m.Success ? m.Groups[1].Value : null;
    }
}
