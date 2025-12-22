using Microsoft.Extensions.Logging;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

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
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Consultando catálogo completo: {Codigo}", codigo);

            var url = $"/api/catalogos/v1/maestros/detalles/{codigo}";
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

            var url = $"/api/catalogos/v1/maestros/empresa/{idEmpresa}";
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

            var url = $"/api/catalogos/v1/maestros/{id}";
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

            var url = $"/api/catalogos/v1/detalles/maestro/{idCatalogoMaestro}";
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

    public async Task<List<string>?> ObtenerCertificadoAffinityAsync(
        int clientTypeId, 
        int planId, 
        int paymentTypeId, 
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Consultando certificado de Affinity - ClientType: {ClientTypeId}, Plan: {PlanId}, PaymentType: {PaymentTypeId}",
                clientTypeId, planId, paymentTypeId);

            // Llamar al endpoint de catálogos que internamente llama a Affinity
            var url = $"/api/catalogos/v1/catalogo/certificado?client_type_id={clientTypeId}&plan_id={planId}&payment_type_id={paymentTypeId}";
            var response = await _httpClient.GetAsync(url, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Error al obtener certificado. Status: {StatusCode}",
                    response.StatusCode);
                return null;
            }

            var contenido = await response.Content.ReadAsStringAsync(cancellationToken);
            var resultado = JsonSerializer.Deserialize<AffinityCatalogoResponse>(contenido);

            if (resultado?.Encontrado != true || resultado.Datos == null)
            {
                _logger.LogWarning("No se encontró el certificado en Affinity");
                return null;
            }

            // Parsear el JSON de "datos" que viene de Affinity
            var affinityData = JsonSerializer.Deserialize<AffinityCertificadoData>(
                resultado.Datos.ToString() ?? "{}");

            if (affinityData?.Data?.HtmlContent == null || affinityData.Data.HtmlContent.Count == 0)
            {
                _logger.LogWarning("El certificado no contiene HTML");
                return null;
            }

            // ✅ Retornar TODAS las plantillas del array (Affinity puede enviar múltiples)
            _logger.LogInformation(
                "Certificado obtenido exitosamente desde Affinity. Total de plantillas: {Count}",
                affinityData.Data.HtmlContent.Count);

            return affinityData.Data.HtmlContent;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener certificado desde Affinity");
            return null;
        }
    }

    // DTOs para parsear la respuesta de Affinity
    private class AffinityCatalogoResponse
    {
        [JsonPropertyName("encontrado")]
        public bool Encontrado { get; set; }

        [JsonPropertyName("datos")]
        public object? Datos { get; set; }
    }

    private class AffinityCertificadoData
    {
        [JsonPropertyName("status")]
        public bool Status { get; set; }

        [JsonPropertyName("data")]
        public AffinityHtmlData? Data { get; set; }
    }

    private class AffinityHtmlData
    {
        [JsonPropertyName("html_content")]
        public List<string> HtmlContent { get; set; } = new();
    }
}

