using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que consulta el reporte de incentivos: resuelve filtros, llama al orquestador,
/// aplica paginación y devuelve la respuesta lista para el controlador.
/// </summary>
public class ConsultarReporteIncentivosCasoDeUso : IConsultarReporteIncentivosCasoDeUso
{
    private readonly IObtenerResumenIncentivosOrquestadoCasoDeUso _orquestador;
    private readonly IServicioUsuarios _servicioUsuarios;

    /// <summary>
    /// Constructor del caso de uso de reporte de incentivos.
    /// </summary>
    /// <param name="orquestador">Caso de uso orquestador de incentivos.</param>
    /// <param name="servicioUsuarios">Servicio para expandir lugares con hijos (gRPC Usuarios).</param>
    public ConsultarReporteIncentivosCasoDeUso(
        IObtenerResumenIncentivosOrquestadoCasoDeUso orquestador,
        IServicioUsuarios servicioUsuarios)
    {
        _orquestador = orquestador ?? throw new ArgumentNullException(nameof(orquestador));
        _servicioUsuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
    }

    /// <inheritdoc />
    public async Task<RespuestaConsultaRepositorio<Dictionary<string, object?>>> EjecutarAsync(
        string companiaId,
        string codigoIncentivo,
        ContextoReporteIncentivosDto contexto,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(contexto);

        var listaCompleta = await ObtenerDatosDelOrquestadorAsync(
            companiaId,
            codigoIncentivo,
            contexto,
            cancellationToken)
            .ConfigureAwait(false);

        var datosComoDict = listaCompleta
            .Select(d => new Dictionary<string, object?>(d))
            .ToList();

        return AplicarPaginacion(datosComoDict, contexto);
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

        if (idsVendedores.Count > 0)
        {
            var contextoOrq = ConstruirContextoParaOrquestador(contexto, idVendedores: idsVendedores, idLugares: null);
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
                return Array.Empty<IReadOnlyDictionary<string, object?>>();

            var idsLugaresExpandidos = lugaresExpandidos.Select(x => x.ToString()).ToList();
            var contextoOrq = ConstruirContextoParaOrquestador(contexto, idVendedores: null, idLugares: idsLugaresExpandidos);
            var request = new ResumenIncentivosOrquestadoRequest
            {
                IdCompania = companiaId,
                CodigoIncentivo = codigoIncentivo ?? string.Empty,
                Contexto = contextoOrq
            };
            return await _orquestador.EjecutarAsync(request, cancellationToken).ConfigureAwait(false);
        }

        var contextoSinFiltro = ConstruirContextoParaOrquestador(contexto, idVendedores: null, idLugares: null);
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
    /// Construye el diccionario Contexto para el orquestador (fechas, idCompania, idVendedores o idLugares).
    /// </summary>
    private static IReadOnlyDictionary<string, object?> ConstruirContextoParaOrquestador(
        ContextoReporteIncentivosDto contexto,
        IReadOnlyList<Guid>? idVendedores,
        IReadOnlyList<string>? idLugares)
    {
        var dict = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

        if (contexto.FechaInicio.HasValue)
            dict["fechaInicio"] = contexto.FechaInicio.Value;
        if (contexto.FechaFin.HasValue)
            dict["fechaFin"] = contexto.FechaFin.Value;
        if (!string.IsNullOrWhiteSpace(contexto.IdCompania))
            dict["idCompania"] = contexto.IdCompania;

        if (idVendedores != null && idVendedores.Count > 0)
            dict["idVendedores"] = idVendedores.Select(x => x.ToString()).ToList();

        if (idLugares != null && idLugares.Count > 0)
            dict["idLugares"] = idLugares;

        if (contexto.Pagina.HasValue)
            dict["pagina"] = contexto.Pagina.Value;
        if (contexto.TamanoPagina.HasValue)
            dict["tamanoPagina"] = contexto.TamanoPagina.Value;

        return dict;
    }
}
