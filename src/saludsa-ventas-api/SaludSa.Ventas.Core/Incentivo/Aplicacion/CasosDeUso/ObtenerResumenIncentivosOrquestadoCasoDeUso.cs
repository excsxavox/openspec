using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using System.Text.Json;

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
            var idCompania = Guid.TryParse(solicitud.CompaniaId, out var g) ? g : (Guid?)null;
            var fechaVigencia = DateOnly.FromDateTime(solicitud.Fecha);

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

            var contexto = ArmarContexto(solicitud, parametrizacion);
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

            var resultado = new List<IReadOnlyDictionary<string, object?>>();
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

                var item = ConstruirItemDesdeRecord(
                    registro,
                    parametrizacion.ApiParametrosSalida,
                    respuestaRegla.Resultado);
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
    /// Construye el contexto genérico (diccionario) de entrada para la API/GraphQL:
    /// claves según convención (CompaniaId, Fecha, Usuario, Perfil, Parametros).
    /// </summary>
    private static IReadOnlyDictionary<string, object?> ArmarContexto(
        ResumenIncentivosOrquestadoRequest solicitud,
        ParametrizacionIncentivoDto parametrizacion)
    {
        var parametrosApi = ConstruirParametrosPorTipo(parametrizacion.Parametros, TipoApi);

        return new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["CompaniaId"] = solicitud.CompaniaId,
            ["Fecha"] = solicitud.Fecha.ToString("O"),
            ["Usuario"] = solicitud.Usuario,
            ["Perfil"] = solicitud.Perfil,
            ["Parametros"] = parametrosApi.ToList()
        };
    }

    /// <summary>
    /// Construye la lista de parámetros (Valor, Parametro, TipoParametro, CalculoExtra) filtrada por tipo (REGLA o API).
    /// </summary>
    private static IReadOnlyList<ParametroItemDto> ConstruirParametrosPorTipo(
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
                CalculoExtra = p.CalculoExtra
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
    /// Construye el item de respuesta combinando claves del registro API y del resultado de la regla.
    /// </summary>
    private static IReadOnlyDictionary<string, object?> ConstruirItemDesdeRecord(
        IReadOnlyDictionary<string, object?> registro,
        string apiParametrosSalida,
        IReadOnlyDictionary<string, object?> resultadoRegla)
    {
        var nombresSalida = apiParametrosSalida
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var item = new Dictionary<string, object?>();

        foreach (var nombre in nombresSalida)
        {
            var clave = nombre.Trim();
            if (!string.IsNullOrEmpty(clave) && registro.TryGetValue(clave, out var valor))
            {
                item[clave] = valor;
            }
        }

        foreach (var kv in resultadoRegla)
        {
            item[kv.Key] = kv.Value;
        }

        return item;
    }
}
