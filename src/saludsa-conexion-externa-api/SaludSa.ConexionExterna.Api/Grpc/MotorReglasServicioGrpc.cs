using Grpc.Core;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.ConexionExterna.Core.Aplicacion.MotorReglas.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.MotorReglas.Puertos;

namespace SaludSa.ConexionExterna.Api.Grpc;

/// <summary>
/// Servicio gRPC del Motor de Reglas. Recibe body_json y lo reenvía tal cual al API del Motor de Reglas (sin parsear).
/// </summary>
public class MotorReglasServicioGrpc : SaludSa.Compartido.Grpc.MotorReglas.MotorReglasGrpc.MotorReglasGrpcBase
{
    private readonly ICalcularIncentivoPorReglaCasoDeUso _calcularIncentivoPorReglaCasoDeUso;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Inicializa el servicio gRPC del Motor de Reglas.
    /// </summary>
    public MotorReglasServicioGrpc(
        ICalcularIncentivoPorReglaCasoDeUso calcularIncentivoPorReglaCasoDeUso,
        ILoggerPort logger)
    {
        _calcularIncentivoPorReglaCasoDeUso = calcularIncentivoPorReglaCasoDeUso
            ?? throw new ArgumentNullException(nameof(calcularIncentivoPorReglaCasoDeUso));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public override async Task<SaludSa.Compartido.Grpc.MotorReglas.CalcularReglaIncentivoResponse> CalcularReglaIncentivo(
        SaludSa.Compartido.Grpc.MotorReglas.CalcularReglaIncentivoRequest request,
        ServerCallContext context)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.BodyJson))
            {
                return new SaludSa.Compartido.Grpc.MotorReglas.CalcularReglaIncentivoResponse
                {
                    Exito = false,
                    Mensaje = "body_json es requerido.",
                    ResultadoJson = "{}"
                };
            }

            var solicitud = new CalcularIncentivoReglaRequest
            {
                DataJson = request.BodyJson,
                XStageCode = request.XStageCode,
                XPlan = request.XPlan
            };
            var respuesta = await _calcularIncentivoPorReglaCasoDeUso
                .EjecutarAsync(solicitud, context.CancellationToken)
                .ConfigureAwait(false);

            return new SaludSa.Compartido.Grpc.MotorReglas.CalcularReglaIncentivoResponse
            {
                Exito = true,
                Mensaje = "OK",
                ResultadoJson = respuesta.ResultadoJson ?? "{}"
            };
        }
        catch (Exception ex)
        {
            _logger.Error("[MotorReglas] Error al calcular regla incentivo en gRPC", ex, new Dictionary<string, string>());
            return new SaludSa.Compartido.Grpc.MotorReglas.CalcularReglaIncentivoResponse
            {
                Exito = false,
                Mensaje = "Error al calcular el incentivo.",
                ResultadoJson = "{}"
            };
        }
    }

}
