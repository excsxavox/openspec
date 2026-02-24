using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

/// <summary>
/// Dependencias agrupadas para DigitalizacionServicioGrpc.
/// Cumple con la regla S107 (máximo 7 parámetros en constructor).
/// </summary>
public class DependenciasDigitalizacionGrpc
{
    /// <summary>
    /// Repositorio de intervinientes.
    /// </summary>
    public IIntervinienteRepositorio IntervinienteRepositorio { get; }

    /// <summary>
    /// Repositorio de clientes.
    /// </summary>
    public IClienteRepositorio ClienteRepositorio { get; }

    /// <summary>
    /// Repositorio de documentos.
    /// </summary>
    public IDocumentoRepositorio DocumentoRepositorio { get; }

    /// <summary>
    /// Servicio de catálogos para resolución de estados.
    /// </summary>
    public IServicioCatalogos ServicioCatalogos { get; }

    /// <summary>
    /// Constructor.
    /// </summary>
    public DependenciasDigitalizacionGrpc(
        IIntervinienteRepositorio intervinienteRepositorio,
        IClienteRepositorio clienteRepositorio,
        IDocumentoRepositorio documentoRepositorio,
        IServicioCatalogos servicioCatalogos)
    {
        IntervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        ClienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        DocumentoRepositorio = documentoRepositorio ?? throw new ArgumentNullException(nameof(documentoRepositorio));
        ServicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
    }
}
