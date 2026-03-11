using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.ConexionExterna;
using SaludSa.IncentivoFunction.Domain.Puertos;

namespace SaludSa.IncentivoFunction.Infrastructure.Adaptadores;

/// <summary>
/// Adaptador de salida que calcula el incentivo llamando a conexion-externa-api via gRPC.
/// Implementa ICalcularReglaIncentivoPort usando IConexionExternaGrpcClient.
/// </summary>
public class CalcularReglaIncentivoGrpcAdaptador : ICalcularReglaIncentivoPort
{
    private readonly IConexionExternaGrpcClient _grpcClient;
    private readonly ILogger<CalcularReglaIncentivoGrpcAdaptador> _logger;

    public CalcularReglaIncentivoGrpcAdaptador(
        IConexionExternaGrpcClient grpcClient,
        ILogger<CalcularReglaIncentivoGrpcAdaptador> logger)
    {
        _grpcClient = grpcClient ?? throw new ArgumentNullException(nameof(grpcClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<decimal> CalcularAsync(
        Dictionary<string, string> parametrosRegla,
        IEnumerable<ValidacionReglaItem> validaciones,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "[Incentivos] CalcularReglaIncentivoGrpcAdaptador: llamando a conexion-externa-api via gRPC");

        var validacionesDto = validaciones.Select(v => new ValidacionReglaItemDto
        {
            Meta = (double)v.Meta,
            Ganancia = (double)v.Ganancia,
            Nivel = v.Nivel
        });

        var respuesta = await _grpcClient
            .CalcularReglaIncentivoAsync(parametrosRegla, validacionesDto, cancellationToken)
            .ConfigureAwait(false);

        if (!respuesta.Exito)
        {
            _logger.LogWarning(
                "[Incentivos] CalcularReglaIncentivoGrpcAdaptador: respuesta con error: {Mensaje}",
                respuesta.Mensaje);
        }

        _logger.LogInformation(
            "[Incentivos] CalcularReglaIncentivoGrpcAdaptador: incentivo={Incentivo}",
            respuesta.Incentivo);

        return (decimal)respuesta.Incentivo;
    }
}
