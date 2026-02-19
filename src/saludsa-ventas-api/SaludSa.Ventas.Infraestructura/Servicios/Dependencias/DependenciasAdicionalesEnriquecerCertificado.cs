using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

/// <summary>
/// Implementación de dependencias adicionales para EnriquecerCertificadoRequestDesdeVentaCasoDeUso
/// </summary>
public class DependenciasAdicionalesEnriquecerCertificado : IDependenciasAdicionalesEnriquecerCertificado
{
    public IRepositorioFactory RepositorioFactory { get; }
    public IContactoRepositorio ContactoRepositorio { get; }
    public IClienteRepositorio ClienteRepositorio { get; }
    public IServicioCatalogos ServicioCatalogos { get; }

    public DependenciasAdicionalesEnriquecerCertificado(
        IRepositorioFactory repositorioFactory,
        IContactoRepositorio contactoRepositorio,
        IClienteRepositorio clienteRepositorio,
        IServicioCatalogos servicioCatalogos)
    {
        RepositorioFactory = repositorioFactory ?? throw new ArgumentNullException(nameof(repositorioFactory));
        ContactoRepositorio = contactoRepositorio ?? throw new ArgumentNullException(nameof(contactoRepositorio));
        ClienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        ServicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
    }
}
