using Grpc.Core;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Requerimientos.Core.Puertos;

namespace SaludSa.Requerimientos.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio para obtener datos de empresa (IdAffinity)
/// </summary>
public class ObtencionDatosEmpresaServicio : IObtencionDatosEmpresaServicio
{
    private readonly IUsuariosGrpcClient _usuariosGrpcClient;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del servicio
    /// </summary>
    /// <param name="usuariosGrpcClient">Cliente gRPC de usuarios</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    public ObtencionDatosEmpresaServicio(
        IUsuariosGrpcClient usuariosGrpcClient,
        ILoggerPort loggerEventGrid)
    {
        _usuariosGrpcClient = usuariosGrpcClient ?? throw new ArgumentNullException(nameof(usuariosGrpcClient));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<int> ObtenerIdAffinityAsync(Guid idTenant, CancellationToken cancellationToken = default)
    {
        try
        {
            var (idAffinity, encontrado, _, _, _, _) = await _usuariosGrpcClient.ObtenerIdAffinityPorCompaniaAsync(
                idTenant,
                cancellationToken);

            if (encontrado && idAffinity.HasValue)
            {
                return idAffinity.Value;
            }

            throw new InvalidOperationException(
                $"No se pudo obtener el IdAffinity para el IdTenant {idTenant}. " +
                "El IdAffinity debe estar configurado en CompaniaNegocio.");
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound || ex.StatusCode == StatusCode.Unavailable)
        {
            _loggerEventGrid.Error(
                "Error gRPC al obtener IdAffinity desde CompaniaNegocio",
                ex);
            throw new InvalidOperationException(
                $"No se pudo obtener el IdAffinity para el IdTenant {idTenant}. " +
                "El servicio de usuarios no está disponible o no se encontró la compañía.",
                ex);
        }
    }
}
