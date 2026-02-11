using Grpc.Core;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio para obtener información de compañías mediante gRPC
/// </summary>
public class ServicioCompania : IServicioCompania
{
    private readonly IUsuariosGrpcClient _usuariosGrpcClient;

    public ServicioCompania(
        IUsuariosGrpcClient usuariosGrpcClient)
    {
        _usuariosGrpcClient = usuariosGrpcClient ?? throw new ArgumentNullException(nameof(usuariosGrpcClient));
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
            var (_, encontrado, _, _, nombreCompania) = await _usuariosGrpcClient.ObtenerIdAffinityPorCompaniaAsync(
                idTenant,
                cancellationToken);

            if (!encontrado || string.IsNullOrWhiteSpace(nombreCompania))
            {
                return null;
            }

            return nombreCompania;
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound || ex.StatusCode == StatusCode.Unavailable)
        {
            return null;
        }
    }
}
