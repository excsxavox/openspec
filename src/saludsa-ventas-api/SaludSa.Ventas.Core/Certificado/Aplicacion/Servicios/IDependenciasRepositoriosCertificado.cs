using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Dependencias agrupadas de repositorios para casos de uso de certificados
/// </summary>
public interface IDependenciasRepositoriosCertificado
{
    IVentaRepositorio VentaRepositorio { get; }
    IIntervinienteRepositorio IntervinienteRepositorio { get; }
    IDocumentoRepositorio DocumentoRepositorio { get; }
}
