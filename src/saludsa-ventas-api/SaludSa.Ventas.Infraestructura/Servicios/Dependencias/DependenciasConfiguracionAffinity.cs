using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Http;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

namespace SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

/// <summary>
/// Dependencias agrupadas de configuración y servicios de Affinity para reducir parámetros del constructor
/// </summary>
public class DependenciasConfiguracionAffinity
{
    public IHttpClientFactory HttpClientFactory { get; }
    public IConfiguration Configuration { get; }
    public IObtencionEmailContactoServicio ObtencionEmailContactoServicio { get; }
    public IObtencionVendedorAffinityServicio ObtencionVendedorAffinityServicio { get; }

    public DependenciasConfiguracionAffinity(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        IObtencionEmailContactoServicio obtencionEmailContactoServicio,
        IObtencionVendedorAffinityServicio obtencionVendedorAffinityServicio)
    {
        HttpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        Configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        ObtencionEmailContactoServicio = obtencionEmailContactoServicio ?? throw new ArgumentNullException(nameof(obtencionEmailContactoServicio));
        ObtencionVendedorAffinityServicio = obtencionVendedorAffinityServicio ?? throw new ArgumentNullException(nameof(obtencionVendedorAffinityServicio));
    }
}
