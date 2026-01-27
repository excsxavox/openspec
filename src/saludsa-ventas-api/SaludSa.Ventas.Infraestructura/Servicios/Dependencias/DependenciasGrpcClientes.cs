using SaludSa.Compartido.Grpc.Clientes;

namespace SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

/// <summary>
/// Dependencias agrupadas de clientes gRPC para reducir parámetros del constructor
/// </summary>
public class DependenciasGrpcClientes
{
    public IUsuariosGrpcClient UsuariosGrpcClient { get; }
    public ICatalogosGrpcClient CatalogosGrpcClient { get; }

    public DependenciasGrpcClientes(
        IUsuariosGrpcClient usuariosGrpcClient,
        ICatalogosGrpcClient catalogosGrpcClient)
    {
        UsuariosGrpcClient = usuariosGrpcClient ?? throw new ArgumentNullException(nameof(usuariosGrpcClient));
        CatalogosGrpcClient = catalogosGrpcClient ?? throw new ArgumentNullException(nameof(catalogosGrpcClient));
    }
}
