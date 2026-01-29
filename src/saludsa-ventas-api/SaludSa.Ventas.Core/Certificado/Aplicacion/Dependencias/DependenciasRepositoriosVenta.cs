using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Dependencias;

/// <summary>
/// Dependencias agrupadas de repositorios para reducir parámetros del constructor
/// Esta clase sigue el patrón de agrupación de dependencias para cumplir con la regla S107 (máximo 7 parámetros)
/// </summary>
public class DependenciasRepositoriosVenta
{
    public IVentaRepositorio VentaRepositorio { get; }
    public IClienteRepositorio ClienteRepositorio { get; }
    public IIntervinienteRepositorio IntervinienteRepositorio { get; }
    public IDocumentoRepositorio DocumentoRepositorio { get; }
    public IMetodoPagoClienteRepositorio MetodoPagoClienteRepositorio { get; }
    public IContactoRepositorio ContactoRepositorio { get; }
    public IInmuebleRepositorio InmuebleRepositorio { get; }

    public DependenciasRepositoriosVenta(
        IVentaRepositorio ventaRepositorio,
        IClienteRepositorio clienteRepositorio,
        IIntervinienteRepositorio intervinienteRepositorio,
        IDocumentoRepositorio documentoRepositorio,
        IMetodoPagoClienteRepositorio metodoPagoClienteRepositorio,
        IContactoRepositorio contactoRepositorio,
        IInmuebleRepositorio inmuebleRepositorio)
    {
        VentaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        ClienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        IntervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        DocumentoRepositorio = documentoRepositorio ?? throw new ArgumentNullException(nameof(documentoRepositorio));
        MetodoPagoClienteRepositorio = metodoPagoClienteRepositorio ?? throw new ArgumentNullException(nameof(metodoPagoClienteRepositorio));
        ContactoRepositorio = contactoRepositorio ?? throw new ArgumentNullException(nameof(contactoRepositorio));
        InmuebleRepositorio = inmuebleRepositorio ?? throw new ArgumentNullException(nameof(inmuebleRepositorio));
    }
}
