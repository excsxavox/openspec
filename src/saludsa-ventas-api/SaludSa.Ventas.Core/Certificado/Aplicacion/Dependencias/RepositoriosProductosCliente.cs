using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Dependencias;

/// <summary>
/// Dependencias agrupadas de repositorios para ConsultarProductosClienteCasoDeUso
/// Esta clase sigue el patrón de agrupación de dependencias para cumplir con la regla S107 (máximo 7 parámetros)
/// </summary>
public class RepositoriosProductosCliente
{
    public IVentaRepositorio VentaRepositorio { get; }
    public IDocumentoRepositorio DocumentoRepositorio { get; }
    public IIntervinienteRepositorio IntervinienteRepositorio { get; }
    public IClienteRepositorio ClienteRepositorio { get; }

    public RepositoriosProductosCliente(
        IVentaRepositorio ventaRepositorio,
        IDocumentoRepositorio documentoRepositorio,
        IIntervinienteRepositorio intervinienteRepositorio,
        IClienteRepositorio clienteRepositorio)
    {
        VentaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        DocumentoRepositorio = documentoRepositorio ?? throw new ArgumentNullException(nameof(documentoRepositorio));
        IntervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        ClienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
    }
}
