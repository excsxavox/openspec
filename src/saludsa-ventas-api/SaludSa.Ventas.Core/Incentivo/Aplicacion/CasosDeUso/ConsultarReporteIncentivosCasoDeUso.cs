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
/// Caso de uso que consulta el reporte de incentivos por puntos: delega en <see cref="IConsultarIncentivosPuntosCasoDeUso"/>,
/// enriquece con datos de vendedores y lugares (gRPC Usuarios) y el nombre de perfil por idPerfil (gRPC Perfil).
/// </summary>
public class ConsultarReporteIncentivosCasoDeUso : IConsultarReporteIncentivosCasoDeUso
{
    private const string ClaveIdVendedor = "idVendedor";
    private const string ClaveIdPerfil = "idPerfil";
    private const string ClaveIdLugaresConcatenados = "idLugaresConcatenados";
    private const string ClaveIdGerentes = "idGerentes";

    private readonly IConsultarIncentivosPuntosCasoDeUso _consultarIncentivosPuntos;
    private readonly IServicioUsuarios _servicioUsuarios;
    private readonly IObtenerNombrePerfilPorId _obtenerNombrePerfilPorId;

    /// <summary>
    /// Constructor del caso de uso de reporte de incentivos.
    /// </summary>
    /// <param name="consultarIncentivosPuntos">Consulta de incentivos por puntos (resumen, listado o detalle por persona).</param>
    /// <param name="servicioUsuarios">Servicio para expandir lugares con hijos y obtener nombres (gRPC Usuarios).</param>
    /// <param name="obtenerNombrePerfilPorId">Servicio para obtener el nombre del perfil a partir del idPerfil (gRPC Perfil).</param>
    public ConsultarReporteIncentivosCasoDeUso(
        IConsultarIncentivosPuntosCasoDeUso consultarIncentivosPuntos,
        IServicioUsuarios servicioUsuarios,
        IObtenerNombrePerfilPorId obtenerNombrePerfilPorId)
    {
        _consultarIncentivosPuntos = consultarIncentivosPuntos
            ?? throw new ArgumentNullException(nameof(consultarIncentivosPuntos));
        _servicioUsuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
        _obtenerNombrePerfilPorId = obtenerNombrePerfilPorId ?? throw new ArgumentNullException(nameof(obtenerNombrePerfilPorId));
    }

    /// <inheritdoc />
    public async Task<RespuestaConsultaRepositorio<Dictionary<string, object?>>> EjecutarAsync(
        string companiaId,
        string codigoIncentivo,
        ContextoReporteIncentivosDto contexto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contexto);

        if (EsDetallePorPersona(codigoIncentivo))
            ValidarUnSoloIdParaDetallePorPersona(contexto);

        var listaCompleta = await ObtenerFilasDesdeIncentivosPuntosAsync(
                companiaId,
                codigoIncentivo,
                contexto,
                cancellationToken)
            .ConfigureAwait(false);

        var datosComoDict = listaCompleta
            .Select(d => new Dictionary<string, object?>(d, StringComparer.OrdinalIgnoreCase))
            .ToList();

        var idCompania = Guid.TryParse(companiaId, out var g) ? g : (Guid?)null;
        await EnriquecerConDatosVendedoresYLugaresAsync(datosComoDict, idCompania, cancellationToken)
            .ConfigureAwait(false);

        return AplicarPaginacion(datosComoDict, contexto);
    }

    /// <summary>
    /// Extrae idVendedor, idLugar e idPerfil distintos; llama a gRPC (Usuarios y Perfil por idPerfil) y agrega nombre, identificación, nombre de perfil y nombres de lugares.
    /// </summary>
    private async Task EnriquecerConDatosVendedoresYLugaresAsync(
        List<Dictionary<string, object?>> items,
        Guid? idCompania,
        CancellationToken cancellationToken)
    {
        if (items.Count == 0)
            return;

        var idsVendedores = ExtraerIdsDistintosDeItems(items, ClaveIdVendedor);
        var idsLugares = ExtraerIdsLugaresDistintosDeItems(items, ClaveIdLugaresConcatenados);
        var idsPerfiles = ExtraerIdsDistintosDeItems(items, ClaveIdPerfil);

        var usuariosYLugares = ObtenerUsuariosYLugaresAsync(idsVendedores, idsLugares, idCompania, cancellationToken);
        var nombresPerfil = ObtenerNombresPerfilPorIdsAsync(idsPerfiles, cancellationToken);
        await Task.WhenAll(usuariosYLugares, nombresPerfil).ConfigureAwait(false);

        var (usuariosDict, lugaresDict) = await usuariosYLugares.ConfigureAwait(false);
        var perfilesPorIdDict = await nombresPerfil.ConfigureAwait(false);

        foreach (var item in items)
            EnriquecerUnItem(item, usuariosDict, perfilesPorIdDict, lugaresDict);
    }

    /// <summary>
    /// Obtiene en paralelo los diccionarios de usuarios y lugares desde gRPC.
    /// </summary>
    private async Task<(
        Dictionary<Guid, (string? NombreCompleto, string? NumeroIdentificacion, string? Usuario)>,
        Dictionary<Guid, string>)> ObtenerUsuariosYLugaresAsync(
        HashSet<Guid> idsVendedores,
        HashSet<Guid> idsLugares,
        Guid? idCompania,
        CancellationToken cancellationToken)
    {
        var usuariosTask = idsVendedores.Count > 0
            ? _servicioUsuarios.ObtenerInformacionUsuariosAsync(idsVendedores, idCompania, cancellationToken)
            : Task.FromResult(new Dictionary<Guid, (string? NombreCompleto, string? NumeroIdentificacion, string? Usuario)>());
        var lugaresTask = idsLugares.Count > 0
            ? _servicioUsuarios.ObtenerNombresLugaresAsync(idsLugares, idCompania, cancellationToken)
            : Task.FromResult(new Dictionary<Guid, string>());

        await Task.WhenAll(usuariosTask, lugaresTask).ConfigureAwait(false);
        var usuariosDict = await usuariosTask.ConfigureAwait(false);
        var lugaresDict = await lugaresTask.ConfigureAwait(false);
        return (usuariosDict, lugaresDict);
    }

    /// <summary>
    /// Obtiene el nombre de perfil por cada idPerfil (gRPC Perfil).
    /// </summary>
    private async Task<Dictionary<Guid, string?>> ObtenerNombresPerfilPorIdsAsync(
        HashSet<Guid> idsPerfiles,
        CancellationToken cancellationToken)
    {
        if (idsPerfiles.Count == 0)
            return new Dictionary<Guid, string?>();

        var tareas = idsPerfiles.Select(async id =>
        {
            var nombre = await _obtenerNombrePerfilPorId.ObtenerNombrePerfilAsync(id, cancellationToken).ConfigureAwait(false);
            return (id, nombre);
        });
        var resultados = await Task.WhenAll(tareas).ConfigureAwait(false);
        var dict = new Dictionary<Guid, string?>();
        foreach (var (id, nombre) in resultados)
            dict[id] = nombre;
        return dict;
    }

    /// <summary>
    /// Enriquece un ítem del reporte con nombre/identificación del vendedor, nombre de perfil (por idPerfil) y nombres de lugares.
    /// </summary>
    private static void EnriquecerUnItem(
        Dictionary<string, object?> item,
        Dictionary<Guid, (string? NombreCompleto, string? NumeroIdentificacion, string? Usuario)> usuariosDict,
        Dictionary<Guid, string?> nombresPerfilPorIdPerfil,
        Dictionary<Guid, string> lugaresDict)
    {
        var idVendedor = ObtenerGuidDeItem(item, ClaveIdVendedor);
        if (idVendedor.HasValue && usuariosDict.TryGetValue(idVendedor.Value, out var usuario))
        {
            item["nombreVendedor"] = usuario.NombreCompleto;
            item["identificacionVendedor"] = usuario.NumeroIdentificacion;
        }

        var idPerfil = ObtenerGuidDeItem(item, ClaveIdPerfil);
        if (idPerfil.HasValue && idPerfil.Value != Guid.Empty
            && nombresPerfilPorIdPerfil.TryGetValue(idPerfil.Value, out var nombrePerfil))
            item["nombrePerfil"] = nombrePerfil;

        var idsLugaresItem = ObtenerIdsLugaresDeItem(item, ClaveIdLugaresConcatenados);
        if (idsLugaresItem.Count == 0)
            return;

        var nombres = idsLugaresItem
            .Select(id => lugaresDict.TryGetValue(id, out var n) ? n : null)
            .Where(n => !string.IsNullOrEmpty(n))
            .ToList();
        item["nombresLugaresConcatenados"] = nombres.Count > 0 ? string.Join(", ", nombres) : null;
    }

    private static HashSet<Guid> ExtraerIdsDistintosDeItems(IEnumerable<Dictionary<string, object?>> items, string clave)
    {
        var set = new HashSet<Guid>();
        foreach (var item in items)
        {
            var guid = ObtenerGuidDeItem(item, clave);
            if (guid.HasValue && guid.Value != Guid.Empty)
                set.Add(guid.Value);
        }

        return set;
    }

    private static HashSet<Guid> ExtraerIdsLugaresDistintosDeItems(IEnumerable<Dictionary<string, object?>> items, string clave)
    {
        var set = new HashSet<Guid>();
        foreach (var item in items)
        {
            var ids = ObtenerIdsLugaresDeItem(item, clave);
            foreach (var id in ids)
                if (id != Guid.Empty)
                    set.Add(id);
        }

        return set;
    }

    private static Guid? ObtenerGuidDeItem(Dictionary<string, object?> item, string clave)
    {
        if (!item.TryGetValue(clave, out var valor) || valor == null)
            return null;
        if (valor is Guid g)
            return g;
        if (valor is string s && Guid.TryParse(s, out var parsed))
            return parsed;
        return null;
    }

    private static List<Guid> ObtenerIdsLugaresDeItem(Dictionary<string, object?> item, string clave)
    {
        if (!item.TryGetValue(clave, out var valor) || valor == null || valor is not string s || string.IsNullOrWhiteSpace(s))
            return new List<Guid>();
        var list = new List<Guid>();
        foreach (var parte in s.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            if (Guid.TryParse(parte, out var g))
                list.Add(g);
        return list;
    }

    /// <summary>
    /// Resuelve filtros, invoca incentivos por puntos por cada mes del rango y devuelve filas como diccionarios.
    /// </summary>
    private async Task<List<Dictionary<string, object?>>> ObtenerFilasDesdeIncentivosPuntosAsync(
        string companiaId,
        string codigoIncentivo,
        ContextoReporteIncentivosDto contexto,
        CancellationToken cancellationToken)
    {
        ValidarCodigoYFechasParaReportePuntos(codigoIncentivo, contexto);

        var idCompania = Guid.TryParse(companiaId, out var g) ? g : (Guid?)null;
        var idsVendedores = ExtraerIdsVendedores(contexto);
        var idsLugares = ExtraerIdsLugares(contexto);
        var idsGerentes = ExtraerIdsGerentes(contexto);

        var (finSinDatos, idLugaresParam) = await ResolverIdLugaresParaSolicitudAsync(
            idCompania,
            idsVendedores,
            idsLugares,
            cancellationToken).ConfigureAwait(false);
        if (finSinDatos)
            return new List<Dictionary<string, object?>>();

        return await AcumularFilasPorTramosMensualesAsync(
            companiaId,
            codigoIncentivo.Trim(),
            contexto,
            idLugaresParam,
            idsVendedores,
            idsGerentes,
            cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Valida código de incentivo soportado y fechas obligatorias del contexto.
    /// </summary>
    private static void ValidarCodigoYFechasParaReportePuntos(string codigoIncentivo, ContextoReporteIncentivosDto contexto)
    {
        if (!EsCodigoSoportado(codigoIncentivo))
            throw new ValidacionDominioException(ReporteIncentivosPorPuntosCodigosConstantes.MensajeCodigoNoSoportado);
        if (!contexto.FechaInicio.HasValue || !contexto.FechaFin.HasValue)
            throw new ValidacionDominioException("FechaInicio y FechaFin son obligatorias.");
    }

    /// <summary>
    /// Sin vendedores y con lugares: expande jerarquía de lugares; si no hay expansión, el informe queda vacío.
    /// En otros casos no modifica <c>IdLugar</c> de la solicitud (retorna <c>null</c>).
    /// </summary>
    private async Task<(bool FinSinDatos, List<string>? IdLugaresParam)> ResolverIdLugaresParaSolicitudAsync(
        Guid? idCompania,
        List<Guid> idsVendedores,
        List<Guid> idsLugares,
        CancellationToken cancellationToken)
    {
        if (idsVendedores.Count != 0 || idsLugares.Count == 0)
            return (FinSinDatos: false, IdLugaresParam: null);

        if (!idCompania.HasValue || idCompania.Value == Guid.Empty)
            throw new ValidacionDominioException("Se requiere compañía válida cuando se filtra por lugares.");

        var lugaresExpandidos = (await _servicioUsuarios
            .ObtenerIdsLugaresExpandidosConHijosAsync(idCompania.Value, idsLugares, cancellationToken)
            .ConfigureAwait(false)).ToList();

        if (lugaresExpandidos.Count == 0)
            return (FinSinDatos: true, IdLugaresParam: null);

        return (
            FinSinDatos: false,
            IdLugaresParam: lugaresExpandidos.ConvertAll(x => x.ToString()));
    }

    /// <summary>
    /// Por cada tramo mensual del rango, consulta incentivos según el tipo de reporte y acumula filas materializadas.
    /// </summary>
    private async Task<List<Dictionary<string, object?>>> AcumularFilasPorTramosMensualesAsync(
        string companiaId,
        string codigoNormalizado,
        ContextoReporteIncentivosDto contexto,
        List<string>? idLugaresParam,
        List<Guid> idsVendedores,
        List<Guid> idsGerentes,
        CancellationToken cancellationToken)
    {
        var tramos = IncentivosPuntosRangoMensualReporteHelper.ObtenerTramosPorMesCalendario(
            contexto.FechaInicio!.Value,
            contexto.FechaFin!.Value);

        var vendedoresStr = idsVendedores.Count > 0 ? idsVendedores.ConvertAll(x => x.ToString()) : null;
        var gerentesStr = idsGerentes.Count > 0 ? idsGerentes.ConvertAll(x => x.ToString()) : null;

        var acumulado = new List<Dictionary<string, object?>>();
        foreach (var (inicioTramo, finTramo) in tramos)
        {
            var solicitud = ConstruirSolicitudPuntos(
                companiaId,
                contexto,
                idLugaresParam,
                vendedoresStr,
                gerentesStr,
                inicioTramo,
                finTramo);
            var filasMes = await ConsultarFilasIncentivosPuntosParaTramoAsync(
                codigoNormalizado,
                solicitud,
                cancellationToken).ConfigureAwait(false);
            acumulado.AddRange(filasMes);
        }

        return acumulado;
    }

    /// <summary>
    /// Delega en resumen, listado o detalle por persona según <paramref name="codigoNormalizado"/>.
    /// </summary>
    private async Task<List<Dictionary<string, object?>>> ConsultarFilasIncentivosPuntosParaTramoAsync(
        string codigoNormalizado,
        ConsultarIncentivosPuntosSolicitudDto solicitud,
        CancellationToken cancellationToken)
    {
        if (EsResumenPorMes(codigoNormalizado))
        {
            var respuesta = await _consultarIncentivosPuntos
                .ConsultarResumenPorMesAsync(solicitud, cancellationToken)
                .ConfigureAwait(false);
            return IncentivosPuntosReporteDiccionarioHelper.MaterializarFilas(respuesta.Datos);
        }

        if (EsDetalleListado(codigoNormalizado))
        {
            var respuesta = await _consultarIncentivosPuntos
                .ConsultarDetalleListadoAsync(solicitud, cancellationToken)
                .ConfigureAwait(false);
            return IncentivosPuntosReporteDiccionarioHelper.MaterializarFilas(respuesta.Datos);
        }

        var respuestaDetalle = await _consultarIncentivosPuntos
            .ConsultarDetallePorPersonaAsync(solicitud, cancellationToken)
            .ConfigureAwait(false);
        return IncentivosPuntosReporteDiccionarioHelper.MaterializarFilas(respuestaDetalle.Datos);
    }

    private static bool EsCodigoSoportado(string codigoIncentivo)
    {
        if (string.IsNullOrWhiteSpace(codigoIncentivo))
            return false;
        var c = codigoIncentivo.Trim();
        return EsResumenPorMes(c)
            || EsDetalleListado(c)
            || EsDetallePorPersona(c);
    }

    private static bool EsResumenPorMes(string codigoNormalizadoTrim) =>
        string.Equals(codigoNormalizadoTrim, ReporteIncentivosPorPuntosCodigosConstantes.ResumenIncentivoPuntos, StringComparison.OrdinalIgnoreCase)
        || string.Equals(codigoNormalizadoTrim, ReporteIncentivosPorPuntosCodigosConstantes.ResumenIncentivosPuntos, StringComparison.OrdinalIgnoreCase)
        || string.Equals(codigoNormalizadoTrim, ReporteIncentivosPorPuntosCodigosConstantes.ResumenIncentivosInternacional, StringComparison.OrdinalIgnoreCase);

    private static bool EsDetalleListado(string c) =>
        string.Equals(c, ReporteIncentivosPorPuntosCodigosConstantes.DetalleIncentivosPuntos, StringComparison.OrdinalIgnoreCase)
        || string.Equals(c, ReporteIncentivosPorPuntosCodigosConstantes.DetalleIncentivosInternacional, StringComparison.OrdinalIgnoreCase);

    private static bool EsDetallePorPersona(string c) =>
        string.Equals(c, ReporteIncentivosPorPuntosCodigosConstantes.DetalleIncentivosPuntosPorPersona, StringComparison.OrdinalIgnoreCase)
        || string.Equals(c, ReporteIncentivosPorPuntosCodigosConstantes.DetalleIncentivosInternacionalPorPersona, StringComparison.OrdinalIgnoreCase);

    private static ConsultarIncentivosPuntosSolicitudDto ConstruirSolicitudPuntos(
        string companiaId,
        ContextoReporteIncentivosDto contexto,
        List<string>? idLugar,
        List<string>? vendedores,
        List<string>? gerentes,
        DateTime fechaInicio,
        DateTime fechaFin) =>
        new()
        {
            CompaniaId = companiaId,
            IdCompania = string.IsNullOrWhiteSpace(contexto.IdCompania) ? null : contexto.IdCompania.Trim(),
            FechaInicio = fechaInicio,
            FechaFin = fechaFin,
            CodigoPerfil = string.IsNullOrWhiteSpace(contexto.CodigoPerfil) ? null : contexto.CodigoPerfil.Trim(),
            IdLugar = idLugar,
            Vendedores = vendedores,
            Gerentes = gerentes,
            CodigoIncentivoParametros = IncentivosPuntosParametrizacionConstantes.CodigoIncentivoParametrosPorDefecto,
            Pagina = null,
            TamanoPagina = null
        };

    /// <summary>
    /// Aplica paginación según el contexto y devuelve RespuestaConsultaRepositorio.
    /// </summary>
    private static RespuestaConsultaRepositorio<Dictionary<string, object?>> AplicarPaginacion(
        List<Dictionary<string, object?>> datosCompletos,
        ContextoReporteIncentivosDto contexto)
    {
        if (contexto.Pagina.HasValue && contexto.TamanoPagina.HasValue && contexto.TamanoPagina.Value > 0)
        {
            var pagina = Math.Max(1, contexto.Pagina.Value);
            var tamanoPagina = Math.Max(1, contexto.TamanoPagina.Value);
            var totalRegistros = datosCompletos.Count;
            var datosPagina = datosCompletos
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToList();
            return RespuestaConsultaRepositorio<Dictionary<string, object?>>.ConPaginacion(
                datosPagina,
                totalRegistros,
                pagina,
                tamanoPagina);
        }

        return RespuestaConsultaRepositorio<Dictionary<string, object?>>.SinPaginacion(datosCompletos);
    }

    /// <summary>
    /// Para el detalle por persona (códigos DetalleIncentivosPuntosPorPersona / DetalleIncentivosInternacionalPorPersona) exige un único id: un vendedor o un gerente, no ambos ni varios.
    /// </summary>
    private static void ValidarUnSoloIdParaDetallePorPersona(ContextoReporteIncentivosDto contexto)
    {
        var idsVendedores = ExtraerIdsVendedores(contexto);
        var idsGerentes = ExtraerIdsGerentes(contexto);
        var tieneUnVendedor = idsVendedores.Count == 1;
        var tieneUnGerente = idsGerentes.Count == 1;
        if (tieneUnVendedor && idsGerentes.Count == 0)
            return;
        if (tieneUnGerente && idsVendedores.Count == 0)
            return;
        throw new ValidacionDominioException(
            "El incentivo de detalle por persona requiere exactamente un id de vendedor o un id de gerente en el contexto.");
    }

    private static List<Guid> ExtraerIdsVendedores(ContextoReporteIncentivosDto contexto)
    {
        if (contexto.Vendedores == null || contexto.Vendedores.Count == 0)
            return new List<Guid>();
        var resultado = new HashSet<Guid>();
        foreach (var s in contexto.Vendedores.Where(x => !string.IsNullOrWhiteSpace(x)))
        {
            if (Guid.TryParse(s!.Trim(), out var guid) && guid != Guid.Empty)
                resultado.Add(guid);
        }

        return resultado.ToList();
    }

    private static List<Guid> ExtraerIdsLugares(ContextoReporteIncentivosDto contexto)
    {
        if (contexto.IdLugar == null || contexto.IdLugar.Count == 0)
            return new List<Guid>();
        var resultado = new HashSet<Guid>();
        foreach (var s in contexto.IdLugar.Where(x => !string.IsNullOrWhiteSpace(x)))
        {
            if (Guid.TryParse(s!.Trim(), out var guid) && guid != Guid.Empty)
                resultado.Add(guid);
        }

        return resultado.ToList();
    }

    /// <summary>
    /// Extrae los IDs de gerentes del contexto (campo Gerentes del request).
    /// </summary>
    private static List<Guid> ExtraerIdsGerentes(ContextoReporteIncentivosDto contexto)
    {
        if (contexto.Gerentes == null || contexto.Gerentes.Count == 0)
            return new List<Guid>();
        var resultado = new HashSet<Guid>();
        foreach (var s in contexto.Gerentes.Where(x => !string.IsNullOrWhiteSpace(x)))
        {
            if (Guid.TryParse(s!.Trim(), out var guid) && guid != Guid.Empty)
                resultado.Add(guid);
        }

        return resultado.ToList();
    }
}
