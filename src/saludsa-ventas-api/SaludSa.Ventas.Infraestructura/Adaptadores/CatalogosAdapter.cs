using Microsoft.Extensions.Logging;
using SaludSa.Ventas.Core.Certificado.Dominio.Puertos;
using SaludSa.Ventas.Infraestructura.Clientes;

namespace SaludSa.Ventas.Infraestructura.Adaptadores;

/// <summary>
/// Adaptador que implementa ICatalogosPort
/// Conecta la lógica de negocio con el cliente HTTP de Catalogos
/// </summary>
public class CatalogosAdapter : ICatalogosPort
{
    private readonly ICatalogosApiClient _catalogosApiClient;
    private readonly ILogger<CatalogosAdapter> _logger;

    public CatalogosAdapter(
        ICatalogosApiClient catalogosApiClient,
        ILogger<CatalogosAdapter> logger)
    {
        _catalogosApiClient = catalogosApiClient;
        _logger = logger;
    }

    public async Task<CatalogoCompleto?> ObtenerCatalogoCompletoAsync(
        string codigo,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Adaptador Catalogos: Consultando catálogo {Codigo}",
            codigo);

        var catalogoResponse = await _catalogosApiClient.ObtenerCatalogoCompletoAsync(
            codigo,
            cancellationToken);

        if (catalogoResponse == null)
        {
            _logger.LogWarning(
                "Adaptador Catalogos: No se pudo obtener el catálogo {Codigo}",
                codigo);
            return null;
        }

        // Mapear de la respuesta HTTP al modelo del dominio
        var catalogo = new CatalogoCompleto
        {
            Codigo = catalogoResponse.Maestro.Codigo,
            Variables = catalogoResponse.Detalles
                .Where(d => d.EstaActivo) // Solo variables activas
                .OrderBy(d => d.OrdenNivel)
                .Select(d => new CatalogoVariable
                {
                    CodigoVariable = d.CodigoDetalle,
                    Descripcion = d.Valor,
                    Orden = d.OrdenNivel,
                    EstaActiva = d.EstaActivo
                })
                .ToList()
        };

        _logger.LogInformation(
            "Adaptador Catalogos: Catálogo {Codigo} obtenido correctamente con {Total} variables",
            codigo, catalogo.Variables.Count);

        return catalogo;
    }
}

