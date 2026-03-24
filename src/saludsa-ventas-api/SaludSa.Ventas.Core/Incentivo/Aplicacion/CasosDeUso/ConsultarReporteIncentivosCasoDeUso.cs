using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que consulta el reporte de incentivos: resuelve filtros, llama al orquestador,
/// enriquece con datos de vendedores y lugares (gRPC Usuarios/Perfil), aplica paginación y devuelve la respuesta.
/// </summary>
public class ConsultarReporteIncentivosCasoDeUso : IConsultarReporteIncentivosCasoDeUso
{
    /// <summary>Código de incentivo que requiere un único idVendedor o idGerente en el contexto.</summary>
    private const string CodigoDetalleInternacionalPorPersona = "DetalleIncentivosInternacionalPorPersona";

    private const string ClaveIdVendedor = "idVendedor";
    private const string ClaveIdLugaresConcatenados = "idLugaresConcatenados";
    private const string ClaveIdGerentes = "idGerentes";
    private const string ClaveGerentesVendedores = "gerentesVendedores";
    private const string ClaveIdGerente = "idGerente";
    private const string ClaveVendedores = "vendedores";

    private readonly IObtenerResumenIncentivosOrquestadoCasoDeUso _orquestador;
    private readonly IServicioUsuarios _servicioUsuarios;
    private readonly IObtenerNombrePerfilPorUsuario _obtenerNombrePerfilPorUsuario;

    /// <summary>
    /// Constructor del caso de uso de reporte de incentivos.
    /// </summary>
    /// <param name="orquestador">Caso de uso orquestador de incentivos.</param>
    /// <param name="servicioUsuarios">Servicio para expandir lugares con hijos y obtener nombres (gRPC Usuarios).</param>
    /// <param name="obtenerNombrePerfilPorUsuario">Servicio para obtener nombre del perfil del vendedor (gRPC Perfil o stub si no está configurado).</param>
    public ConsultarReporteIncentivosCasoDeUso(
        IObtenerResumenIncentivosOrquestadoCasoDeUso orquestador,
        IServicioUsuarios servicioUsuarios,
        IObtenerNombrePerfilPorUsuario obtenerNombrePerfilPorUsuario)
    {
        _orquestador = orquestador ?? throw new ArgumentNullException(nameof(orquestador));
        _servicioUsuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
        _obtenerNombrePerfilPorUsuario = obtenerNombrePerfilPorUsuario ?? throw new ArgumentNullException(nameof(obtenerNombrePerfilPorUsuario));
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
    /// Extrae todos los idVendedor e idLugar distintos de la lista, llama a gRPC (Usuarios/Perfil) y agrega nombre, identificación, perfil y nombres de lugares a cada ítem.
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

        var (usuariosDict, lugaresDict) = await ObtenerUsuariosYLugaresAsync(idsVendedores, idsLugares, idCompania, cancellationToken)
            .ConfigureAwait(false);
        var perfilesDict = await ObtenerPerfilesPorVendedorAsync(idsVendedores, cancellationToken).ConfigureAwait(false);

        foreach (var item in items)
            EnriquecerUnItem(item, usuariosDict, perfilesDict, lugaresDict);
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
    /// Obtiene el nombre de perfil por cada id de vendedor desde el servicio de perfil.
    /// </summary>
    private async Task<Dictionary<Guid, string?>> ObtenerPerfilesPorVendedorAsync(
        HashSet<Guid> idsVendedores,
        CancellationToken cancellationToken)
    {
        if (idsVendedores.Count == 0)
            return new Dictionary<Guid, string?>();

        var tareasPerfil = idsVendedores.Select(async id =>
        {
            var nombre = await _obtenerNombrePerfilPorUsuario.ObtenerNombrePerfilAsync(id, cancellationToken).ConfigureAwait(false);
            return (id, nombre);
        });
        var resultadosPerfil = await Task.WhenAll(tareasPerfil).ConfigureAwait(false);
        var perfilesDict = new Dictionary<Guid, string?>();
        foreach (var (id, nombre) in resultadosPerfil)
            perfilesDict[id] = nombre;
        return perfilesDict;
    }

    /// <summary>
    /// Enriquece un ítem del reporte con nombre/identificación/perfil del vendedor y nombres de lugares.
    /// </summary>
    private static void EnriquecerUnItem(
        Dictionary<string, object?> item,
        Dictionary<Guid, (string? NombreCompleto, string? NumeroIdentificacion, string? Usuario)> usuariosDict,
        Dictionary<Guid, string?> perfilesDict,
        Dictionary<Guid, string> lugaresDict)
    {
        var idVendedor = ObtenerGuidDeItem(item, ClaveIdVendedor);
        if (idVendedor.HasValue && usuariosDict.TryGetValue(idVendedor.Value, out var usuario))
        {
            item["nombreVendedor"] = usuario.NombreCompleto;
            item["identificacionVendedor"] = usuario.NumeroIdentificacion;
        }
        if (idVendedor.HasValue && perfilesDict.TryGetValue(idVendedor.Value, out var nombrePerfil))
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
        var gerentesVendedores = ConstruirGerentesVendedores(contexto);

        if (idsVendedores.Count > 0)
        {
            var contextoOrq = ConstruirContextoParaOrquestador(contexto, idVendedores: idsVendedores, idLugares: null, idsGerentes, gerentesVendedores);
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
            var contextoOrq = ConstruirContextoParaOrquestador(contexto, idVendedores: null, idLugares: idsLugaresExpandidos, idsGerentes, gerentesVendedores);
            var request = new ResumenIncentivosOrquestadoRequest
            {
                IdCompania = companiaId,
                CodigoIncentivo = codigoIncentivo ?? string.Empty,
                Contexto = contextoOrq
            };
            return await _orquestador.EjecutarAsync(request, cancellationToken).ConfigureAwait(false);
        }

        var contextoSinFiltro = ConstruirContextoParaOrquestador(contexto, idVendedores: null, idLugares: null, idsGerentes, gerentesVendedores);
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
    /// Construye la lista gerentesVendedores para el contexto: un elemento por cada gerente con idGerente y lista de vendedores.
    /// Cuando Gerentes no es null ni vacío, se incluye en el contexto enviado a todas las Functions.
    /// Por ahora la lista de vendedores por gerente queda vacía; se completará con gRPC a usuarios (mismo lugar + COMISIONA) en una fase posterior.
    /// </summary>
    private static List<Dictionary<string, object>> ConstruirGerentesVendedores(ContextoReporteIncentivosDto contexto)
    {
        var idsGerentes = ExtraerIdsGerentes(contexto);
        if (idsGerentes.Count == 0)
            return new List<Dictionary<string, object>>();

        return idsGerentes
            .Select(idGerente => new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase)
            {
                [ClaveIdGerente] = idGerente.ToString(),
                [ClaveVendedores] = new List<string>()
            })
            .ToList();
    }

    /// <summary>
    /// Construye el diccionario Contexto para el orquestador (fechas, idCompania, idVendedores, idLugares, idGerentes, gerentesVendedores).
    /// </summary>
    private static Dictionary<string, object?> ConstruirContextoParaOrquestador(
        ContextoReporteIncentivosDto contexto,
        List<Guid>? idVendedores,
        List<string>? idLugares,
        List<Guid>? idsGerentes,
        List<Dictionary<string, object>>? gerentesVendedores)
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

        if (gerentesVendedores != null && gerentesVendedores.Count > 0)
            dict[ClaveGerentesVendedores] = gerentesVendedores;

        if (!string.IsNullOrWhiteSpace(contexto.CodigoPerfil))
            dict["codigoPerfil"] = contexto.CodigoPerfil.Trim();

        if (contexto.Pagina.HasValue)
            dict["pagina"] = contexto.Pagina.Value;
        if (contexto.TamanoPagina.HasValue)
            dict["tamanoPagina"] = contexto.TamanoPagina.Value;

        return dict;
    }
}
