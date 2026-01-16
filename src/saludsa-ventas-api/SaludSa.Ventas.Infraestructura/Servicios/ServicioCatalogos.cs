using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using Grpc.Core;
using System.Text.Json;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio que implementa IServicioCatalogos
/// Usa gRPC para todos los catálogos (Redis/Affinity y BD)
/// </summary>
public class ServicioCatalogos : IServicioCatalogos
{
    private const string ClaveLogCodigo = "Codigo";
    private const string ClaveLogMensaje = "Mensaje";
    
    private readonly ICatalogosGrpcClient _catalogosGrpcClient;
    private readonly ILoggerPort _loggerEventGrid;
    private static readonly System.Text.Json.JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
    };

    public ServicioCatalogos(
        ICatalogosGrpcClient catalogosGrpcClient,
        ILoggerPort loggerEventGrid)
    {
        _catalogosGrpcClient = catalogosGrpcClient;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<CatalogoCompleto?> ObtenerCatalogoCompletoAsync(
        string codigo,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Obtener respuesta raw primero para poder ver el JSON si falla la deserialización
            var respuestaRaw = await _catalogosGrpcClient.ObtenerCatalogoPorCodigoAsync(codigo, idEmpresa: null, cancellationToken);

            if (!respuestaRaw.Exito)
            {
                _loggerEventGrid.Error(
                    "Error al obtener catálogo completo vía gRPC",
                    null,
                    new Dictionary<string, string>
                    {
                        { ClaveLogCodigo, codigo },
                        { "Exito", respuestaRaw.Exito.ToString() },
                        { ClaveLogMensaje, respuestaRaw.Mensaje ?? string.Empty }
                    });
                return null;
            }

            // Intentar deserializar
            CatalogoCompletoDto? datos = null;
            if (!string.IsNullOrEmpty(respuestaRaw.DatosJson))
            {
                try
                {
                    datos = System.Text.Json.JsonSerializer.Deserialize<CatalogoCompletoDto>(
                        respuestaRaw.DatosJson!, 
                        JsonOptions);
                }
                catch (System.Text.Json.JsonException ex)
                {
                    var jsonPreview = respuestaRaw.DatosJson.Length > 1000 
                        ? string.Concat(respuestaRaw.DatosJson.AsSpan(0, 1000), "...") 
                        : respuestaRaw.DatosJson;
                    _loggerEventGrid.Error(
                        "Error al deserializar catálogo completo",
                        ex,
                        new Dictionary<string, string>
                        {
                            { ClaveLogCodigo, codigo },
                            { "JsonPreview", jsonPreview }
                        });
                    return null;
                }
            }

            if (datos == null)
            {
                var jsonPreview = respuestaRaw.DatosJson?.Length > 500 
                    ? string.Concat(respuestaRaw.DatosJson.AsSpan(0, 500), "...") 
                    : respuestaRaw.DatosJson ?? "null";
                _loggerEventGrid.Error(
                    "El catálogo completo se obtuvo pero Datos es null después de deserializar",
                    null,
                    new Dictionary<string, string>
                    {
                        { ClaveLogCodigo, codigo },
                        { ClaveLogMensaje, respuestaRaw.Mensaje ?? string.Empty },
                        { "JsonPreview", jsonPreview }
                    });
                return null;
            }

            if (datos.Catalogo == null)
            {
                return null;
            }

            var catalogo = new CatalogoCompleto
            {
                Codigo = datos.Catalogo.Codigo,
                Variables = datos.Detalles?
                    .Where(d => d != null && d.Activo)
                    .OrderBy(d => d.Orden)
                    .Select(d => new CatalogoVariable
                    {
                        CodigoVariable = d.Codigo,
                        Descripcion = d.Valor,
                        Orden = d.Orden,
                        EstaActiva = d.Activo
                    })
                    .ToList() ?? new List<CatalogoVariable>()
            };

            return catalogo;
        }
        catch (JsonException ex)
        {
            _loggerEventGrid.Error(
                "Error al parsear JSON de catálogo completo. JSON recibido puede estar mal formado",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogCodigo, codigo }
                });
            return null;
        }
        catch (InvalidOperationException ex)
        {
            _loggerEventGrid.Error(
                "Error de operación al obtener catálogo completo",
                ex,
                new Dictionary<string, string>
                {
                        { ClaveLogCodigo, codigo },
                    { ClaveLogMensaje, ex.Message }
                });
            return null;
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al obtener catálogo completo",
                ex,
                new Dictionary<string, string>
                {
                        { ClaveLogCodigo, codigo },
                    { "Status", ex.StatusCode.ToString() },
                    { ClaveLogMensaje, ex.Status.Detail ?? string.Empty }
                });
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al obtener catálogo completo vía gRPC",
                ex,
                new Dictionary<string, string>
                {
                        { ClaveLogCodigo, codigo },
                    { "Tipo", ex.GetType().Name },
                    { ClaveLogMensaje, ex.Message }
                });
            return null;
        }
    }

    public async Task<PlanDetalle?> ObtenerPlanPorIdAsync(
        long planId,
        long empresaId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Obtener el catálogo de planes desde Redis vía gRPC
            // Nota: empresaId se usa como sponsorId para obtener los planes
            var respuesta = await _catalogosGrpcClient.ObtenerPlanesAsync<PlanAffinityDto>(
                empresaId, // Este es el sponsorId según el endpoint /api/catalogos/v1/catalogo/planes?idSponsor=9
                cancellationToken);

            if (!respuesta.Exito || respuesta.Datos?.Count == 0)
            {
                return null;
            }

            // Buscar el plan específico
            var plan = respuesta.Datos.FirstOrDefault(p => p.Id == planId);
            
            if (plan == null)
            {
                return null;
            }

            // Procesar coberturas: pueden venir como string HTML o como lista de objetos
            List<Cobertura>? coberturasLista = null;
            string? coberturasHtml = null;

            if (plan.Coverages.HasValue)
            {
                var jsonElement = plan.Coverages.Value;
                
                if (jsonElement.ValueKind == JsonValueKind.String)
                {
                    // Es un string HTML
                    coberturasHtml = jsonElement.GetString();
                }
                else if (jsonElement.ValueKind == JsonValueKind.Array)
                {
                    // Es una lista de objetos
                    try
                    {
                        var coberturasDto = JsonSerializer.Deserialize<List<CoberturaAffinityDto>>(jsonElement.GetRawText());
                        coberturasLista = coberturasDto?
                            .Select(c => new Cobertura
                            {
                                Nombre = c.Name ?? string.Empty,
                                Limite = c.Limit ?? string.Empty,
                                AseguradoCubierto = c.InsuredCovered
                            })
                            .ToList() ?? new List<Cobertura>();
                    }
                    catch (Exception ex)
                    {
                        _loggerEventGrid.Warning(
                            "Error al deserializar coberturas como lista para plan",
                            new Dictionary<string, string>
                            {
                                { "PlanId", planId.ToString() },
                                { ClaveLogMensaje, ex.Message }
                            });
                    }
                }
            }

            // Mapear al modelo del dominio
            var planDetalle = new PlanDetalle
            {
                Id = plan.Id,
                Nombre = plan.Name ?? string.Empty,
                Precio = plan.Cost,
                CodigoImagen = plan.ImageCode,
                Coberturas = coberturasLista ?? new List<Cobertura>(),
                HtmlCoberturas = coberturasHtml // Agregar HTML de coberturas si existe
            };

            return planDetalle;
        }
        catch (JsonException ex)
        {
            _loggerEventGrid.Error(
                "Error al parsear JSON de planes para empresa",
                ex,
                new Dictionary<string, string>
                {
                    { "EmpresaId", empresaId.ToString() }
                });
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener plan para empresa vía gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { "PlanId", planId.ToString() },
                    { "EmpresaId", empresaId.ToString() }
                });
            return null;
        }
    }

    // DTOs para parsear la respuesta de Affinity
    private sealed class PlanAffinityDto
    {
        [System.Text.Json.Serialization.JsonPropertyName("plan_id")]
        public long Id { get; set; }
        
        [System.Text.Json.Serialization.JsonPropertyName("plan_name")]
        public string? Name { get; set; }
        
        [System.Text.Json.Serialization.JsonPropertyName("price")]
        public decimal Cost { get; set; }
        
        [System.Text.Json.Serialization.JsonPropertyName("image_code")]
        public string? ImageCode { get; set; }
        
        // Coverages puede venir como string HTML o como lista de objetos
        // Usar JsonElement para manejar ambos casos dinámicamente
        [System.Text.Json.Serialization.JsonPropertyName("coverages")]
        public System.Text.Json.JsonElement? Coverages { get; set; }
    }

    private sealed class CoberturaAffinityDto
    {
        public string? Name { get; init; }
        public string? Limit { get; init; }
        public string? InsuredCovered { get; init; }
    }
}

