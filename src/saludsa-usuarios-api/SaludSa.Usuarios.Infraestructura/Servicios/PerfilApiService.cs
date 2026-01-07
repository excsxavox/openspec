using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Infraestructura.Servicios;

/// <summary>
/// DTO local para representar un perfil desde el API de Perfiles
/// </summary>
public record PerfilItemDtoLocal(
    [property: JsonPropertyName("idPerfil")]
    Guid IdPerfil,
    
    [property: JsonPropertyName("codigoPerfil")]
    string CodigoPerfil,
    
    [property: JsonPropertyName("nombrePerfil")]
    string NombrePerfil,
    
    [property: JsonPropertyName("descripcionPerfil")]
    string? DescripcionPerfil,
    
    [property: JsonPropertyName("activo")]
    bool Activo,
    
    [property: JsonPropertyName("idCompania")]
    Guid IdCompania
);

/// <summary>
/// Servicio para consultar perfiles desde el API de Perfiles
/// </summary>
public class PerfilApiService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<PerfilApiService> _logger;
    private readonly string _perfilApiBaseUrl;

    public PerfilApiService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<PerfilApiService> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        
        _perfilApiBaseUrl = configuration["PerfilApi:BaseUrl"] 
            ?? "https://app-perfil-dev-caccdhdpdre2brfw.eastus2-01.azurewebsites.net";
        
        if (!_perfilApiBaseUrl.EndsWith("/"))
        {
            _perfilApiBaseUrl = _perfilApiBaseUrl.TrimEnd('/');
        }
    }

    /// <summary>
    /// Obtiene todos los perfiles de una compañía
    /// </summary>
    public async Task<List<PerfilItemDtoLocal>> ObtenerPerfilesPorCompaniaAsync(
        Guid idCompania, 
        CancellationToken cancellationToken = default)
    {
        try
        {
            var url = $"{_perfilApiBaseUrl}/api/perfil/v1/perfiles?idCompania={idCompania}";
            _logger.LogInformation("Consultando perfiles desde: {Url}", url);

            var response = await _httpClient.GetAsync(url, cancellationToken);
            
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("Error al consultar perfiles. Status: {Status}, Response: {Response}", 
                    response.StatusCode, errorContent);
                throw new HttpRequestException(
                    $"Error al consultar perfiles: {response.StatusCode}. {errorContent}");
            }

            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            var respuesta = JsonSerializer.Deserialize<RespuestaApi<List<PerfilItemDtoLocal>>>(
                content, 
                new JsonSerializerOptions 
                { 
                    PropertyNameCaseInsensitive = true 
                });

            if (respuesta?.Data == null)
            {
                _logger.LogWarning("La respuesta del API de perfiles no contiene datos");
                return new List<PerfilItemDtoLocal>();
            }

            _logger.LogInformation("Se obtuvieron {Count} perfiles para la compañía {IdCompania}", 
                respuesta.Data.Count, idCompania);
            
            return respuesta.Data;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener perfiles para la compañía {IdCompania}", idCompania);
            throw;
        }
    }

    /// <summary>
    /// Valida que los códigos de perfil del Excel existan en la compañía
    /// </summary>
    public async Task<List<(int Fila, string CodigoPerfil, string Mensaje)>> ValidarCodigosPerfilAsync(
        List<FilaCargaMasivaDto> filas,
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        var errores = new List<(int Fila, string CodigoPerfil, string Mensaje)>();

        // Obtener todos los perfiles de la compañía
        var perfiles = await ObtenerPerfilesPorCompaniaAsync(idCompania, cancellationToken);
        var codigosPerfilValidos = perfiles
            .Where(p => p.Activo) // Solo perfiles activos
            .Select(p => p.CodigoPerfil.ToUpperInvariant())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // Validar cada fila
        foreach (var fila in filas)
        {
            if (string.IsNullOrWhiteSpace(fila.CodPerfil))
            {
                continue; // Si no tiene código de perfil, se valida en otro lugar
            }

            var codigoPerfilNormalizado = fila.CodPerfil.Trim().ToUpperInvariant();
            
            if (!codigosPerfilValidos.Contains(codigoPerfilNormalizado))
            {
                errores.Add((
                    fila.NumeroFila,
                    fila.CodPerfil,
                    $"El código de perfil '{fila.CodPerfil}' no existe o no está activo en la compañía"
                ));
            }
        }

        return errores;
    }
}