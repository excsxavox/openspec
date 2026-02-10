using Grpc.Core;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio para obtener información de compañías mediante gRPC
/// </summary>
public class ServicioCompania : IServicioCompania
{
    private readonly IUsuariosGrpcClient _usuariosGrpcClient;
    private readonly ILoggerPort _loggerEventGrid;
    private const string ClaveLogIdTenant = "IdTenant";
    private const string ClaveLogMensaje = "Mensaje";

    public ServicioCompania(
        IUsuariosGrpcClient usuariosGrpcClient,
        ILoggerPort loggerEventGrid)
    {
        _usuariosGrpcClient = usuariosGrpcClient ?? throw new ArgumentNullException(nameof(usuariosGrpcClient));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Obtiene el nombre (RazonSocial) de una compañía por su IdTenant
    /// Usa gRPC para consultar el microservicio de Usuarios que realiza:
    /// 1. SELECT IdCompania FROM CompaniaNegocios WHERE IdTenant = @idTenant
    /// 2. SELECT RazonSocial FROM Companias WHERE IdCompania = @idCompania
    /// </summary>
    public async Task<string?> ObtenerNombreCompaniaAsync(Guid idTenant, CancellationToken cancellationToken = default)
    {
        try
        {
            var (idAffinity, encontrado, idCodigoRol, codigoRol, nombreCompania) = await _usuariosGrpcClient.ObtenerIdAffinityPorCompaniaAsync(
                idTenant,
                cancellationToken);

            if (!encontrado || string.IsNullOrWhiteSpace(nombreCompania))
            {
                _loggerEventGrid.Warning(
                    "Compania no encontrada o NombreCompania vacío",
                    new Dictionary<string, string>
                    {
                        { ClaveLogIdTenant, idTenant.ToString() }
                    });
                return null;
            }

            return nombreCompania;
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
            return null;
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
            throw;
        }
    }
}
