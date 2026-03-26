using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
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
    public IServicioUsuarios ServicioUsuarios { get; }
    public IInmuebleRepositorio InmuebleRepositorio { get; }

    public DependenciasAdicionalesEnriquecerCertificado(
        IRepositorioFactory repositorioFactory,
        IContactoRepositorio contactoRepositorio,
        IClienteRepositorio clienteRepositorio,
        IServicioCatalogos servicioCatalogos,
        IServicioUsuarios servicioUsuarios,
        IInmuebleRepositorio inmuebleRepositorio)
    {
        RepositorioFactory = repositorioFactory ?? throw new ArgumentNullException(nameof(repositorioFactory));
        ContactoRepositorio = contactoRepositorio ?? throw new ArgumentNullException(nameof(contactoRepositorio));
        ClienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        ServicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        ServicioUsuarios = servicioUsuarios ?? throw new ArgumentNullException(nameof(servicioUsuarios));
        InmuebleRepositorio = inmuebleRepositorio ?? throw new ArgumentNullException(nameof(inmuebleRepositorio));
    }
}
