using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que consulta el reporte de incentivos: resuelve filtros, llama al orquestador,
/// enriquece con datos de vendedores y lugares (gRPC Usuarios) y el nombre de perfil por idPerfil (Function + gRPC Perfil).
/// </summary>
public class ConsultarReporteIncentivosCasoDeUso : IConsultarReporteIncentivosCasoDeUso
{
    /// <summary>Código de incentivo que requiere un único idVendedor o idGerente en el contexto.</summary>
    private const string CodigoDetalleInternacionalPorPersona = "DetalleIncentivosInternacionalPorPersona";

    private const string ClaveIdVendedor = "idVendedor";
    private const string ClaveIdPerfil = "idPerfil";
    private const string ClaveIdLugaresConcatenados = "idLugaresConcatenados";
    private const string ClaveIdGerentes = "idGerentes";

    private readonly IObtenerResumenIncentivosOrquestadoCasoDeUso _orquestador;
    private readonly IServicioUsuarios _servicioUsuarios;
    private readonly IObtenerNombrePerfilPorId _obtenerNombrePerfilPorId;

    /// <summary>
    /// Constructor del caso de uso de reporte de incentivos.
    /// </summary>
    /// <param name="orquestador">Caso de uso orquestador de incentivos.</param>
    /// <param name="servicioUsuarios">Servicio para expandir lugares con hijos y obtener nombres (gRPC Usuarios).</param>
    /// <param name="obtenerNombrePerfilPorId">Servicio para obtener el nombre del perfil a partir del idPerfil devuelto por la Function (gRPC Perfil).</param>
    public ConsultarReporteIncentivosCasoDeUso(
        IObtenerResumenIncentivosOrquestadoCasoDeUso orquestador,
        IServicioUsuarios servicioUsuarios,
        IObtenerNombrePerfilPorId obtenerNombrePerfilPorId)
    {
        _orquestador = orquestador ?? throw new ArgumentNullException(nameof(orquestador));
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

        if (string.Equals(codigoIncentivo, CodigoDetalleInternacionalPorPersona, StringComparison.OrdinalIgnoreCase))
        {
            ValidarUnSoloIdParaDetallePorPersona(contexto);
        }

        var listaCompleta = await ObtenerDatosDelOrquestadorAsync(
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
    /// Obtiene el nombre de perfil por cada idPerfil devuelto por la Function (gRPC Perfil).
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
    /// Obtiene la lista de registros del orquestador (resuelve vendedores/lugares y arma el request).
    /// </summary>
    private async Task<IReadOnlyList<IReadOnlyDictionary<string, object?>>> ObtenerDatosDelOrquestadorAsync(
        string companiaId,
        string codigoIncentivo,
        ContextoReporteIncentivosDto contexto,
        CancellationToken cancellationToken)
    {
        var idCompania = Guid.TryParse(companiaId, out var g) ? g : (Guid?)null;
        var idsVendedores = ExtraerIdsVendedores(contexto);
        var idsLugares = ExtraerIdsLugares(contexto);
        var idsGerentes = ExtraerIdsGerentes(contexto);

        if (idsVendedores.Count > 0)
        {
            var contextoOrq = ConstruirContextoParaOrquestador(contexto, idVendedores: idsVendedores, idLugares: null, idsGerentes);
            var request = new ResumenIncentivosOrquestadoRequest
            {
                IdCompania = companiaId,
                CodigoIncentivo = codigoIncentivo ?? string.Empty,
                Contexto = contextoOrq
            };
            return await _orquestador.EjecutarAsync(request, cancellationToken).ConfigureAwait(false);
        }

        if (idsLugares.Count > 0 && idCompania.HasValue && idCompania.Value != Guid.Empty)
        {
            var lugaresExpandidos = (await _servicioUsuarios
                .ObtenerIdsLugaresExpandidosConHijosAsync(idCompania.Value, idsLugares, cancellationToken)
                .ConfigureAwait(false)).ToList();

            if (lugaresExpandidos.Count == 0)
                return new List<Dictionary<string, object?>>();

            var idsLugaresExpandidos = lugaresExpandidos.Select(x => x.ToString()).ToList();
            var contextoOrq = ConstruirContextoParaOrquestador(contexto, idVendedores: null, idLugares: idsLugaresExpandidos, idsGerentes);
            var request = new ResumenIncentivosOrquestadoRequest
            {
                IdCompania = companiaId,
                CodigoIncentivo = codigoIncentivo ?? string.Empty,
                Contexto = contextoOrq
            };
            return await _orquestador.EjecutarAsync(request, cancellationToken).ConfigureAwait(false);
        }

        var contextoSinFiltro = ConstruirContextoParaOrquestador(contexto, idVendedores: null, idLugares: null, idsGerentes);
        var requestSinFiltro = new ResumenIncentivosOrquestadoRequest
        {
            IdCompania = companiaId,
            CodigoIncentivo = codigoIncentivo ?? string.Empty,
            Contexto = contextoSinFiltro
        };
        return await _orquestador.EjecutarAsync(requestSinFiltro, cancellationToken).ConfigureAwait(false);
    }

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
    /// Para DetalleIncentivosInternacionalPorPersona exige un único id: un vendedor o un gerente, no ambos ni varios.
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
            "El incentivo DetalleIncentivosInternacionalPorPersona requiere exactamente un id de vendedor o un id de gerente en el contexto.");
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

    /// <summary>
    /// Construye el diccionario Contexto para el orquestador (fechas, idCompania, idVendedores, idLugares, idGerentes).
    /// </summary>
    private static Dictionary<string, object?> ConstruirContextoParaOrquestador(
        ContextoReporteIncentivosDto contexto,
        List<Guid>? idVendedores,
        List<string>? idLugares,
        List<Guid>? idsGerentes)
    {
        var dict = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

        if (contexto.FechaInicio.HasValue)
            dict["fechaInicio"] = contexto.FechaInicio.Value;
        if (contexto.FechaFin.HasValue)
            dict["fechaFin"] = contexto.FechaFin.Value;
        if (!string.IsNullOrWhiteSpace(contexto.IdCompania))
            dict["idCompania"] = contexto.IdCompania;
        if (!string.IsNullOrWhiteSpace(contexto.IdTenant))
            dict["idTenant"] = contexto.IdTenant!.Trim();

        if (idVendedores != null && idVendedores.Count > 0)
            dict["idVendedores"] = idVendedores.Select(x => x.ToString()).ToList();

        if (idLugares != null && idLugares.Count > 0)
            dict["idLugares"] = idLugares;

        if (idsGerentes != null && idsGerentes.Count > 0)
            dict[ClaveIdGerentes] = idsGerentes.Select(x => x.ToString()).ToList();

        if (!string.IsNullOrWhiteSpace(contexto.CodigoPerfil))
            dict["codigoPerfil"] = contexto.CodigoPerfil.Trim();

        if (contexto.Pagina.HasValue)
            dict["pagina"] = contexto.Pagina.Value;
        if (contexto.TamanoPagina.HasValue)
            dict["tamanoPagina"] = contexto.TamanoPagina.Value;

        return dict;
    }
}
