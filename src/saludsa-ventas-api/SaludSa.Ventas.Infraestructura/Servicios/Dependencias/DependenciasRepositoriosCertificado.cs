using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

/// <summary>
/// Dependencias agrupadas de repositorios para casos de uso de certificados
/// </summary>
public class DependenciasRepositoriosCertificado : IDependenciasRepositoriosCertificado
{
    public IVentaRepositorio VentaRepositorio { get; }
    public IIntervinienteRepositorio IntervinienteRepositorio { get; }
    public IDocumentoRepositorio DocumentoRepositorio { get; }

    public DependenciasRepositoriosCertificado(
        IVentaRepositorio ventaRepositorio,
        IIntervinienteRepositorio intervinienteRepositorio,
        IDocumentoRepositorio documentoRepositorio)
    {
        VentaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        IntervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        DocumentoRepositorio = documentoRepositorio ?? throw new ArgumentNullException(nameof(documentoRepositorio));
    }
}
