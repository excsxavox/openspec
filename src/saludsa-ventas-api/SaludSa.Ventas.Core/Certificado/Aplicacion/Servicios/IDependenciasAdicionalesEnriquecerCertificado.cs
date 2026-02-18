using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Shared.Aplicacion.UnidadTrabajo;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Dependencias adicionales para el caso de uso EnriquecerCertificadoRequestDesdeVentaCasoDeUso
/// Agrupa repositorios y clientes gRPC adicionales para reducir el número de parámetros del constructor
/// </summary>
public interface IDependenciasAdicionalesEnriquecerCertificado
{
    /// <summary>
    /// Factory para crear repositorios con instancias separadas de DbContext
    /// </summary>
    IRepositorioFactory RepositorioFactory { get; }
    
    /// <summary>
    /// Repositorio de contactos para consultar contactos del cliente
    /// </summary>
    IContactoRepositorio ContactoRepositorio { get; }
    
    /// <summary>
    /// Repositorio de clientes para consultar datos del cliente
    /// </summary>
    IClienteRepositorio ClienteRepositorio { get; }
    
    /// <summary>
    /// Cliente gRPC para consultar catálogos
    /// </summary>
    ICatalogosGrpcClient CatalogosGrpcClient { get; }
}
