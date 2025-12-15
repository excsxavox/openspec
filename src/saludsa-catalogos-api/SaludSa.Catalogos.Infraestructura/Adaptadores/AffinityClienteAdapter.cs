using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Puertos;

namespace SaludSa.Catalogos.Infraestructura.Adaptadores;

/// <summary>
/// Adaptador para comunicación HTTP con API de Affinity
/// </summary>
public class AffinityClienteAdapter : IAffinityClientePort
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AffinityClienteAdapter> _logger;
    private string? _token;

    public AffinityClienteAdapter(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<AffinityClienteAdapter> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;

        // Configurar URL base
        var baseUrl = _configuration["Affinity:BaseUrl"] ?? 
            "https://servialamodesarrollo.southcentralus.cloudapp.azure.com:7007/api";
        _httpClient.BaseAddress = new Uri(baseUrl);
    }

    public async Task<string> AutenticarAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Autenticando en Affinity API");
            _logger.LogInformation("BaseUrl configurada: {BaseUrl}", _httpClient.BaseAddress);
            _logger.LogInformation("Endpoint de autenticación: /user/authenticate");

            var credenciales = new
            {
                Username = _configuration["Affinity:Username"] ,
                Password = _configuration["Affinity:Password"] 
            };

            _logger.LogInformation("Username: {Username}", credenciales.Username);
            _logger.LogInformation("URL completa: {FullUrl}", $"{_httpClient.BaseAddress}/user/authenticate");

            var content = new StringContent(
                JsonSerializer.Serialize(credenciales),
                Encoding.UTF8,
                "application/json");

            _logger.LogInformation("Enviando request POST a /user/authenticate");
            // URL completa porque BaseAddress no incluye el path completo
            var response = await _httpClient.PostAsync($"{_httpClient.BaseAddress}/user/authenticate", content, cancellationToken);
            
            _logger.LogInformation("Status Code recibido: {StatusCode}", response.StatusCode);
            
            response.EnsureSuccessStatusCode();

            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogInformation("Respuesta de autenticación: {Response}", responseContent);
            
            // Affinity devuelve directamente: {"token":"...", "expiration":3600}
            var tokenResponse = JsonSerializer.Deserialize<TokenResponse>(responseContent, 
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (!string.IsNullOrEmpty(tokenResponse?.Token))
            {
                _token = tokenResponse.Token;
                _httpClient.DefaultRequestHeaders.Authorization = 
                    new AuthenticationHeaderValue("Bearer", _token);
                
                _logger.LogInformation("Autenticación exitosa. Token expira en {Expiration} segundos", tokenResponse.Expiration);
                return _token;
            }

            throw new Exception("No se pudo obtener el token de autenticación");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al autenticar en Affinity");
            throw;
        }
    }

    public async Task<List<Provincia>> ObtenerProvinciasAsync(CancellationToken cancellationToken = default)
    {
        return await ObtenerCatalogoAsync<Provincia>("/catalogues/province", cancellationToken);
    }

    public async Task<List<Ciudad>> ObtenerCiudadesAsync(long provinciaId, CancellationToken cancellationToken = default)
    {
        return await ObtenerCatalogoAsync<Ciudad>($"/catalogues/city?province_id={provinciaId}", cancellationToken);
    }

    public async Task<List<Genero>> ObtenerGenerosAsync(CancellationToken cancellationToken = default)
    {
        return await ObtenerCatalogoAsync<Genero>("/catalogues/gender", cancellationToken);
    }

    public async Task<List<TipoIdentificacion>> ObtenerTiposIdentificacionAsync(CancellationToken cancellationToken = default)
    {
        return await ObtenerCatalogoAsync<TipoIdentificacion>("/catalogues/typeIdentification", cancellationToken);
    }

    public async Task<List<EstructuraPyme>> ObtenerEstructurasPymeAsync(CancellationToken cancellationToken = default)
    {
        return await ObtenerCatalogoAsync<EstructuraPyme>("/catalogues/structurePymes", cancellationToken);
    }

    public async Task<List<PartePyme>> ObtenerPartesPymeAsync(CancellationToken cancellationToken = default)
    {
        return await ObtenerCatalogoAsync<PartePyme>("/catalogues/partPymes", cancellationToken);
    }

    public async Task<List<MaterialPyme>> ObtenerMaterialesPymeAsync(CancellationToken cancellationToken = default)
    {
        return await ObtenerCatalogoAsync<MaterialPyme>("/catalogues/materialPymes", cancellationToken);
    }

    public async Task<List<AceptacionPyme>> ObtenerAceptacionesPymeAsync(CancellationToken cancellationToken = default)
    {
        return await ObtenerCatalogoAsync<AceptacionPyme>("/catalogues/acceptancePymes", cancellationToken);
    }

    public async Task<List<TipoCuenta>> ObtenerTiposCuentaAsync(CancellationToken cancellationToken = default)
    {
        return await ObtenerCatalogoAsync<TipoCuenta>("/catalogues/accountTypeCategories", cancellationToken);
    }

    public async Task<List<PeriodicidadPago>> ObtenerPeriodicidadesPagoAsync(CancellationToken cancellationToken = default)
    {
        return await ObtenerCatalogoAsync<PeriodicidadPago>("/catalogues/paymentPeriodicity", cancellationToken);
    }

    public async Task<List<PlanProducto>> ObtenerPlanesProductoAsync(long sponsorId, CancellationToken cancellationToken = default)
    {
        return await ObtenerCatalogoAsync<PlanProducto>($"/planProduct/all?sponsor_id={sponsorId}", cancellationToken);
    }

    public async Task<List<Zona>> ObtenerZonificacionAsync(long empresaId, CancellationToken cancellationToken = default)
    {
        return await ObtenerCatalogoAsync<Zona>($"/companies/zoning?company_id={empresaId}", cancellationToken);
    }

    public async Task<List<Empresa>> ObtenerEmpresasAsync(CancellationToken cancellationToken = default)
    {
        return await ObtenerCatalogoAsync<Empresa>("/companies", cancellationToken);
    }

    private async Task<List<T>> ObtenerCatalogoAsync<T>(string endpoint, CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("Obteniendo catálogo desde: {Endpoint}", endpoint);

            // Asegurar autenticación
            if (_token == null)
            {
                await AutenticarAsync(cancellationToken);
            }

            // URL completa igual que en autenticación
            var fullUrl = $"{_httpClient.BaseAddress}{endpoint}";
            _logger.LogInformation("URL completa: {FullUrl}", fullUrl);
            
            var response = await _httpClient.GetAsync(fullUrl, cancellationToken);
            
            // Si falla por autenticación, reintentar
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                _logger.LogWarning("Token expirado, reautenticando...");
                await AutenticarAsync(cancellationToken);
                response = await _httpClient.GetAsync(fullUrl, cancellationToken);
            }

            response.EnsureSuccessStatusCode();

            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            var resultado = JsonSerializer.Deserialize<AffinityRespuesta<List<T>>>(responseContent,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (resultado?.Status == true && resultado.Data != null)
            {
                _logger.LogInformation("Catálogo obtenido exitosamente: {Endpoint}, registros: {Cantidad}",
                    endpoint, resultado.Data.Count);
                return resultado.Data;
            }

            _logger.LogWarning("Respuesta vacía o error desde: {Endpoint}", endpoint);
            return new List<T>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener catálogo desde: {Endpoint}", endpoint);
            throw;
        }
    }

    // Clases auxiliares para deserialización
    private class AffinityRespuesta<T>
    {
        public bool Status { get; set; }
        public T? Data { get; set; }
        public object? Error { get; set; }
        public string? Message { get; set; }
    }

    private class TokenResponse
    {
        public string? Token { get; set; }
        public int Expiration { get; set; }
    }
}


