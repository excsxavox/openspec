using Grpc.Core;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio que obtiene el nombre de compañía mediante gRPC
/// </summary>
public class ServicioCompania : IServicioCompania
{
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogIdTenant = "IdTenant";

    private readonly IUsuariosGrpcClient _usuariosGrpcClient;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del servicio
    /// </summary>
    public ServicioCompania(
        IUsuariosGrpcClient usuariosGrpcClient,
        ILoggerPort loggerEventGrid)
    {
        _usuariosGrpcClient = usuariosGrpcClient ?? throw new ArgumentNullException(nameof(usuariosGrpcClient));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<Resultado<string?>> ObtenerNombreCompaniaAsync(
        Guid idTenant,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var (_, encontrado, nombreCompania, _) = await _usuariosGrpcClient.ObtenerIdAffinityPorCompaniaAsync(
                idTenant, cancellationToken);

            if (!encontrado || string.IsNullOrWhiteSpace(nombreCompania))
            {
                _loggerEventGrid.Warning(
                    "Compania no encontrada o NombreCompania vacío",
                    new Dictionary<string, string> { { ClaveLogIdTenant, idTenant.ToString() } });
                return Resultado<string?>.Exito(null);
            }

            return Resultado<string?>.Exito(nombreCompania);
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            _loggerEventGrid.Warning(
                "Compania no encontrada por IdTenant mediante gRPC",
                new Dictionary<string, string>
                {
                    { ClaveLogIdTenant, idTenant.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            return Resultado<string?>.Exito(null);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener nombre de compañía mediante gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdTenant, idTenant.ToString() },
                    { ClaveLogMensaje, ex.Message }
                });
            return Resultado<string?>.Fallo(ex.Message);
        }
    }
}
