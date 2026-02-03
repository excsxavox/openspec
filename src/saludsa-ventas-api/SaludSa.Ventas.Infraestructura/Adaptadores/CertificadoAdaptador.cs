using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;

namespace SaludSa.Ventas.Infraestructura.Adaptadores;

/// <summary>
/// Adaptador que implementa ICatalogoCertificadosServicio
/// Obtiene el catálogo de variables de certificados desde el servicio de catálogos
/// </summary>
public class CertificadoAdaptador : ICatalogoCertificadosServicio
{
    private const string CodigoCatalogoCertificados = "CERTIFICADOS";
    
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly ILoggerPort _loggerEventGrid;

    public CertificadoAdaptador(
        IServicioCatalogos servicioCatalogos,
        ILoggerPort loggerEventGrid)
    {
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<CatalogoCompleto?> ObtenerCatalogoAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            var catalogoCompleto = await _servicioCatalogos.ObtenerCatalogoCompletoAsync(
                CodigoCatalogoCertificados,
                cancellationToken);

            if (catalogoCompleto == null || catalogoCompleto.Variables.Count == 0)
            {
                _loggerEventGrid.Warning(
                    "El catálogo de certificados está vacío o no se pudo obtener",
                    new Dictionary<string, string>
                    {
                        { "CodigoCatalogo", CodigoCatalogoCertificados }
                    });
                return null;
            }

            return catalogoCompleto;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener el catálogo de certificados",
                ex,
                new Dictionary<string, string>
                {
                    { "CodigoCatalogo", CodigoCatalogoCertificados }
                });
            return null;
        }
    }
}
