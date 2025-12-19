using Microsoft.Extensions.Logging;
using System.Net.Http.Json;

namespace SaludSa.Ventas.Infraestructura.Clientes;

/// <summary>
/// Cliente HTTP para consumir el API de Catálogos Maestros/Detalles
/// Permite al microservicio de Ventas consultar catálogos desde el microservicio de Catálogos
/// </summary>
public class CatalogosApiClient : ICatalogosApiClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<CatalogosApiClient> _logger;

    public CatalogosApiClient(HttpClient httpClient, ILogger<CatalogosApiClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<CatalogoCompletoResponse?> ObtenerCatalogoCompletoAsync(
        string codigo, 
        Guid idEmpresa, 
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Consultando catálogo completo: {Codigo} para empresa: {IdEmpresa}", 
                codigo, idEmpresa);

            var url = $"/api/v1/catalogos-maestros/completo/{codigo}/empresa/{idEmpresa}";
            var response = await _httpClient.GetFromJsonAsync<ResultadoResponse<CatalogoCompletoResponse>>(
                url, cancellationToken);

            if (response?.EsExitoso == true)
            {
                _logger.LogInformation(
                    "Catálogo obtenido exitosamente: {Codigo} con {Total} detalles", 
                    codigo, response.Valor?.TotalDetalles ?? 0);
                return response.Valor;
            }

            _logger.LogWarning("Error al obtener catálogo: {Mensaje}", response?.Error);
            return null;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Error HTTP al consultar catálogo completo: {Codigo}", codigo);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al consultar catálogo completo: {Codigo}", codigo);
            return null;
        }
    }

    public async Task<List<CatalogoMaestroResponse>?> ObtenerCatalogosMaestrosAsync(
        Guid idEmpresa, 
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Consultando catálogos maestros para empresa: {IdEmpresa}", idEmpresa);

            var url = $"/api/v1/catalogos-maestros/empresa/{idEmpresa}";
            var response = await _httpClient.GetFromJsonAsync<ResultadoResponse<List<CatalogoMaestroResponse>>>(
                url, cancellationToken);

            if (response?.EsExitoso == true)
            {
                _logger.LogInformation(
                    "Se obtuvieron {Total} catálogos maestros", 
                    response.Valor?.Count ?? 0);
                return response.Valor;
            }

            _logger.LogWarning("Error al obtener catálogos maestros: {Mensaje}", response?.Error);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar catálogos maestros");
            return null;
        }
    }

    public async Task<CatalogoMaestroResponse?> ObtenerCatalogoMaestroPorIdAsync(
        Guid id, 
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Consultando catálogo maestro por ID: {Id}", id);

            var url = $"/api/v1/catalogos-maestros/{id}";
            var response = await _httpClient.GetFromJsonAsync<ResultadoResponse<CatalogoMaestroResponse>>(
                url, cancellationToken);

            return response?.EsExitoso == true ? response.Valor : null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar catálogo maestro por ID: {Id}", id);
            return null;
        }
    }

    public async Task<List<CatalogoDetalleResponse>?> ObtenerDetallesPorMaestroAsync(
        Guid idCatalogoMaestro, 
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Consultando detalles para catálogo maestro: {IdMaestro}", idCatalogoMaestro);

            var url = $"/api/v1/catalogos-detalles/maestro/{idCatalogoMaestro}";
            var response = await _httpClient.GetFromJsonAsync<ResultadoResponse<List<CatalogoDetalleResponse>>>(
                url, cancellationToken);

            return response?.EsExitoso == true ? response.Valor : null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar detalles del catálogo maestro: {IdMaestro}", idCatalogoMaestro);
            return null;
        }
    }
}

