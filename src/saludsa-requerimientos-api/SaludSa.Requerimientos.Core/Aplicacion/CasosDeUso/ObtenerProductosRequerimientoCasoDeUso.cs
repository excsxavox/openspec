using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Requerimientos.Core.Aplicacion.Contratos;
using SaludSa.Requerimientos.Core.Puertos;

namespace SaludSa.Requerimientos.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener productos de requerimiento desde Affinity API
/// </summary>
public class ObtenerProductosRequerimientoCasoDeUso
{
    private readonly IObtencionDatosEmpresaServicio _obtencionDatosEmpresaServicio;
    private readonly IConexionExternaGrpcClient _conexionExternaGrpcClient;

    /// <summary>
    /// Constructor del caso de uso
    /// </summary>
    /// <param name="obtencionDatosEmpresaServicio">Servicio para obtener IdAffinity desde IdTenant</param>
    /// <param name="conexionExternaGrpcClient">Cliente gRPC para Conexión Externa</param>
    public ObtenerProductosRequerimientoCasoDeUso(
        IObtencionDatosEmpresaServicio obtencionDatosEmpresaServicio,
        IConexionExternaGrpcClient conexionExternaGrpcClient)
    {
        _obtencionDatosEmpresaServicio = obtencionDatosEmpresaServicio ?? throw new ArgumentNullException(nameof(obtencionDatosEmpresaServicio));
        _conexionExternaGrpcClient = conexionExternaGrpcClient ?? throw new ArgumentNullException(nameof(conexionExternaGrpcClient));
    }

    /// <summary>
    /// Ejecuta la obtención de productos de requerimiento
    /// </summary>
    /// <param name="solicitud">Solicitud con identificación del cliente e IdTenant</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de productos de requerimiento</returns>
    /// <exception cref="ValidacionDominioException">Si hay errores de validación</exception>
    public async Task<List<ProductoRequerimientoItemDto>> EjecutarAsync(
        ObtenerProductosRequerimientoSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        ValidarSolicitud(solicitud);

        var idAffinity = await _obtencionDatosEmpresaServicio.ObtenerIdAffinityAsync(
            solicitud.IdTenant,
            cancellationToken);

        var response = await _conexionExternaGrpcClient.ObtenerProductosRequerimientoAsync(
            idAffinity.ToString(),
            solicitud.Identificacion,
            cancellationToken);

        if (!response.Exito)
        {
            throw new ValidacionDominioException(
                $"Error al obtener productos de requerimiento: {response.Mensaje}");
        }

        return MapearProductos(response);
    }

    /// <summary>
    /// Valida los datos de la solicitud
    /// </summary>
    /// <param name="solicitud">Solicitud a validar</param>
    /// <exception cref="ValidacionDominioException">Si hay errores de validación</exception>
    private static void ValidarSolicitud(ObtenerProductosRequerimientoSolicitud solicitud)
    {
        if (string.IsNullOrWhiteSpace(solicitud.Identificacion))
        {
            throw new ValidacionDominioException("La identificación es requerida");
        }

        if (solicitud.IdTenant == Guid.Empty)
        {
            throw new ValidacionDominioException("El IdTenant no puede ser vacío");
        }
    }

    /// <summary>
    /// Mapea los productos de la respuesta gRPC a DTOs
    /// </summary>
    /// <param name="response">Respuesta gRPC con productos</param>
    /// <returns>Lista de DTOs de productos</returns>
    private static List<ProductoRequerimientoItemDto> MapearProductos(
        SaludSa.Compartido.Grpc.ConexionExterna.ObtenerProductosRequerimientoResponse response)
    {
        return response.Productos.Select(p => new ProductoRequerimientoItemDto(
            Plan: p.Plan ?? string.Empty,
            ClientId: p.ClientId,
            StartDate: p.StartDate ?? string.Empty,
            EndDate: p.EndDate ?? string.Empty,
            ContractId: p.ContractId,
            CertificateNumber: p.CertificateNumber ?? string.Empty,
            ProductId: p.ProductId,
            ProductName: p.ProductName ?? string.Empty,
            ProductGroupId: p.ProductGroupId,
            ProductGroupName: p.ProductGroupName ?? string.Empty,
            PlanId: p.PlanId,
            PlanName: p.PlanName ?? string.Empty,
            StateContractName: p.StateContractName ?? string.Empty
        )).ToList();
    }
}
