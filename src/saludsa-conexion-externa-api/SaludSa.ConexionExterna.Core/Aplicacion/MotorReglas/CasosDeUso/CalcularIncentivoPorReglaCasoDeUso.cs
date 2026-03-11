using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.ConexionExterna.Core.Aplicacion.MotorReglas.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.MotorReglas.Puertos;
using SaludSa.ConexionExterna.Core.Aplicacion.Util;

namespace SaludSa.ConexionExterna.Core.Aplicacion.MotorReglas.CasosDeUso;

/// <summary>
/// Caso de uso que envía parámetros y validaciones al Motor de Reglas y devuelve el incentivo calculado.
/// Delega al adaptador IMotorReglasCliente que decide si llamar al motor externo o calcular localmente.
/// </summary>
public class CalcularIncentivoPorReglaCasoDeUso : ICalcularIncentivoPorReglaCasoDeUso
{
    private const string CLAVE_LOG_VENTAS = "Ventas";
    private const string CLAVE_LOG_VALIDACIONES = "ValidacionesCount";
    private const string CLAVE_LOG_INCENTIVO = "Incentivo";

    private readonly IMotorReglasCliente _motorReglasCliente;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa el caso de uso con el cliente del Motor de Reglas.
    /// </summary>
    public CalcularIncentivoPorReglaCasoDeUso(
        IMotorReglasCliente motorReglasCliente,
        ILoggerPort logger)
    {
        _motorReglasCliente = motorReglasCliente
            ?? throw new ArgumentNullException(nameof(motorReglasCliente));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<CalcularIncentivoReglaRespuesta> EjecutarAsync(
        CalcularIncentivoReglaRequest solicitud,
        CancellationToken cancellationToken = default)
    {
        if (solicitud == null)
            throw new ArgumentNullException(nameof(solicitud));

        var ventas = ParametrosReglaHelper.ObtenerDecimal(solicitud.ParametrosRegla, "ventas");

        _logger.Info(
            "[Incentivos] CalcularIncentivoPorReglaCasoDeUso: ejecutando cálculo",
            new Dictionary<string, string>
            {
                { CLAVE_LOG_VENTAS, ventas.ToString() },
                { CLAVE_LOG_VALIDACIONES, (solicitud.Validaciones?.Count ?? 0).ToString() }
            });

        var respuesta = await _motorReglasCliente
            .CalcularAsync(solicitud, cancellationToken)
            .ConfigureAwait(false);

        _logger.Info(
            "[Incentivos] CalcularIncentivoPorReglaCasoDeUso: incentivo calculado",
            new Dictionary<string, string>
            {
                { CLAVE_LOG_INCENTIVO, respuesta.Incentivo.ToString() }
            });

        return respuesta;
    }
}
