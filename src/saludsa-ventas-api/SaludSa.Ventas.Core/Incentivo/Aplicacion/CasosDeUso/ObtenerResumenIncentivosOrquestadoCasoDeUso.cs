using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Core.Incentivo.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que orquesta la obtención del resumen de incentivos: parametrización, API y motor de reglas.
/// </summary>
public class ObtenerResumenIncentivosOrquestadoCasoDeUso : IObtenerResumenIncentivosOrquestadoCasoDeUso
{
    private const string TipoRegla = "REGLA";
    private const string TipoApi = "API";

    private readonly IParametrizacionIncentivoRepositorio _parametrizacionRepositorio;
    private readonly IResumenIncentivosFunctionCliente _resumenFunctionCliente;
    private readonly ICalcularIncentivoReglaCliente _calcularReglaCliente;
    private readonly ILoggerPort _loggerPort;

    /// <summary>
    /// Constructor del caso de uso orquestador de incentivos
    /// </summary>
    public ObtenerResumenIncentivosOrquestadoCasoDeUso(
        IParametrizacionIncentivoRepositorio parametrizacionRepositorio,
        IResumenIncentivosFunctionCliente resumenFunctionCliente,
        ICalcularIncentivoReglaCliente calcularReglaCliente,
        ILoggerPort loggerPort)
    {
        _parametrizacionRepositorio = parametrizacionRepositorio
            ?? throw new ArgumentNullException(nameof(parametrizacionRepositorio));
        _resumenFunctionCliente = resumenFunctionCliente
            ?? throw new ArgumentNullException(nameof(resumenFunctionCliente));
        _calcularReglaCliente = calcularReglaCliente
            ?? throw new ArgumentNullException(nameof(calcularReglaCliente));
        _loggerPort = loggerPort ?? throw new ArgumentNullException(nameof(loggerPort));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<IReadOnlyDictionary<string, object?>>> EjecutarAsync(
        ResumenIncentivosOrquestadoRequest solicitud,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(solicitud);

        try
        {
            var idCompania = Guid.TryParse(solicitud.IdCompania, out var g) ? g : (Guid?)null;
            var fechaVigencia = DateOnly.FromDateTime(DateTime.UtcNow);

            var parametrizacion = await _parametrizacionRepositorio
                .ObtenerPorCodigoAsync(
                    solicitud.CodigoIncentivo,
                    idCompania,
                    fechaVigencia,
                    cancellationToken)
                .ConfigureAwait(false);

            if (parametrizacion == null)
            {
                throw new EntidadNoEncontradaException("Incentivo", solicitud.CodigoIncentivo);
            }

            var contexto = ConstruirContextoParaApi(solicitud.Contexto, parametrizacion);
            var registrosApi = await _resumenFunctionCliente
                .ObtenerResumenAsync(
                    parametrizacion.ApiRuta,
                    contexto,
                    parametrizacion.ApiParametrosEntrada,
                    parametrizacion.ApiQuery,
                    parametrizacion.ApiTipo,
                    cancellationToken)
                .ConfigureAwait(false);

            var parametrosParaRegla = ConstruirParametrosPorTipo(parametrizacion.Parametros, TipoRegla);

            var resultado = new List<Dictionary<string, object?>>();
            foreach (var registro in registrosApi)
            {
                var parametrosRegla = ArmarParametrosReglaDesdeMapeo(registro, parametrizacion.MapeoApiRegla);

                var solicitudRegla = new CalcularReglaRequest
                {
                    ParametrosRegla = parametrosRegla,
                    Parametros = parametrosParaRegla,
                    XStageCode = parametrizacion.XStageCode,
                    XPlan = parametrizacion.XPlan
                };
                var respuestaRegla = await _calcularReglaCliente
                    .CalcularAsync(solicitudRegla, cancellationToken)
                    .ConfigureAwait(false);

                var item = ConstruirItemDesdeRecord(registro, respuestaRegla.Resultado);
                resultado.Add(item);
            }

            return resultado;
        }
        catch (Exception ex)
        {
            _loggerPort.Error("Error al obtener resumen de incentivos orquestado", ex);
            throw new ErrorOperacionException("Error al obtener resumen de incentivos orquestado", ex);
        }
    }

    /// <summary>
    /// Construye el contexto para la API/GraphQL: contexto del request más Parametros (tipo API) desde parametrización.
    /// </summary>
    private static Dictionary<string, object?> ConstruirContextoParaApi(
        IReadOnlyDictionary<string, object?>? contextoRequest,
        ParametrizacionIncentivoDto parametrizacion)
    {
        var parametrosApi = ConstruirParametrosPorTipo(parametrizacion.Parametros, TipoApi);
        var resultado = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

        if (contextoRequest != null)
        {
            foreach (var kv in contextoRequest)
            {
                resultado[kv.Key] = kv.Value;
            }
        }

        resultado["Parametros"] = parametrosApi.ToList();
        return resultado;
    }

    /// <summary>
    /// Construye la lista de parámetros (Valor, Parametro, TipoParametro, CalculoExtra) filtrada por tipo (REGLA o API).
    /// </summary>
    private static List<ParametroItemDto> ConstruirParametrosPorTipo(
        List<ParametroIncentivoDto> parametros,
        string tipo)
    {
        return parametros
            .Where(p => string.Equals(p.Tipo, tipo, StringComparison.OrdinalIgnoreCase))
            .Select(p => new ParametroItemDto
            {
                Valor = p.Valor ?? string.Empty,
                Parametro = p.Parametro ?? string.Empty,
                TipoParametro = p.TipoParametro,
                CalculoExtra = p.CalculoExtra,
                Descripcion = p.Descripcion ?? string.Empty
            })
            .ToList();
    }

    /// <summary>
    /// Mapea los valores del registro de la API a los parámetros de la regla según MapeoApiRegla.
    /// </summary>
    private static Dictionary<string, object?> ArmarParametrosReglaDesdeMapeo(
        IReadOnlyDictionary<string, object?> registro,
        List<MapeoApiReglaDto> mapeoApiRegla)
    {
        var parametrosRegla = new Dictionary<string, object?>();
        foreach (var mapeo in mapeoApiRegla)
        {
            if (registro.TryGetValue(mapeo.ParametroApi, out var valor))
            {
                parametrosRegla[mapeo.ParametroRegla] = valor;
            }
        }

        return parametrosRegla;
    }

    /// <summary>
    /// Construye el item de respuesta con el registro completo de la consulta (API) más el resultado de la regla.
    /// Primero se copian todas las claves del registro; luego se agregan o sobrescriben con las de la regla.
    /// </summary>
    private static Dictionary<string, object?> ConstruirItemDesdeRecord(
        IReadOnlyDictionary<string, object?> registro,
        IReadOnlyDictionary<string, object?> resultadoRegla)
    {
        var item = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

        foreach (var kv in registro)
        {
            item[kv.Key] = kv.Value;
        }

        foreach (var kv in resultadoRegla)
        {
            item[kv.Key] = kv.Value;
        }

        return item;
    }
}
