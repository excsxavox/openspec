using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Dependencias adicionales para el caso de uso EnriquecerCertificadoRequestDesdeVentaCasoDeUso
/// Agrupa repositorios adicionales para reducir el número de parámetros del constructor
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
    /// Servicio de catálogos para obtener información de planes (incluyendo propiedades de cobertura)
    /// </summary>
    IServicioCatalogos ServicioCatalogos { get; }

    /// <summary>
    /// Servicio de usuarios para obtener nombres de lugares y datos de asesores vía gRPC
    /// </summary>
    IServicioUsuarios ServicioUsuarios { get; }

    /// <summary>
    /// Repositorio de inmuebles para obtener datos del inmueble asegurado
    /// </summary>
    IInmuebleRepositorio InmuebleRepositorio { get; }
}
