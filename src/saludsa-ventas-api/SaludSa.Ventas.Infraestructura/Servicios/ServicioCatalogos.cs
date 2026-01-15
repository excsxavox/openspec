using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Contratos;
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
    private readonly ICatalogosGrpcClient _catalogosGrpcClient;
    private readonly ILogger<ServicioCatalogos> _logger;

    public ServicioCatalogos(
        ICatalogosGrpcClient catalogosGrpcClient,
        ILogger<ServicioCatalogos> logger)
    {
        _catalogosGrpcClient = catalogosGrpcClient;
        _logger = logger;
    }

    public async Task<CatalogoCompleto?> ObtenerCatalogoCompletoAsync(
        string codigo,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Servicio Catalogos (gRPC): Consultando catálogo completo {Codigo}",
                codigo);

            // Obtener respuesta raw primero para poder ver el JSON si falla la deserialización
            var respuestaRaw = await _catalogosGrpcClient.ObtenerCatalogoPorCodigoAsync(codigo, idEmpresa: null, cancellationToken);

            // Log temporal para debug
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "Respuesta gRPC raw recibida - Exito: {Exito}, Mensaje: {Mensaje}, TotalRegistros: {Total}, JSON length: {JsonLength}",
                    respuestaRaw.Exito, respuestaRaw.Mensaje, respuestaRaw.TotalRegistros, respuestaRaw.DatosJson?.Length ?? 0);
            }

            if (!respuestaRaw.Exito)
            {
                _logger.LogError(
                    "Error al obtener catálogo completo {Codigo} vía gRPC. Exito: {Exito}, Mensaje: {Mensaje}",
                    codigo, respuestaRaw.Exito, respuestaRaw.Mensaje);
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
                        new System.Text.Json.JsonSerializerOptions 
                        { 
                            PropertyNameCaseInsensitive = true,
                            PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
                        });
                    
                    if (_logger.IsEnabled(LogLevel.Information))
                    {
                        _logger.LogInformation(
                            "Datos deserializados correctamente - Catalogo es null: {CatalogoNull}, TotalDetalles: {Total}, Detalles count: {DetallesCount}",
                            datos?.Catalogo == null, datos?.TotalDetalles ?? 0, datos?.Detalles?.Count ?? 0);
                    }
                }
                catch (System.Text.Json.JsonException ex)
                {
                    if (_logger.IsEnabled(LogLevel.Error))
                    {
                        var jsonPreview = respuestaRaw.DatosJson.Length > 1000 
                            ? respuestaRaw.DatosJson.Substring(0, 1000) + "..." 
                            : respuestaRaw.DatosJson;
                        _logger.LogError(
                            ex,
                            "Error al deserializar catálogo completo {Codigo}. JSON recibido (primeros 1000 chars): {JsonPreview}",
                            codigo, jsonPreview);
                    }
                    return null;
                }
            }

            if (datos == null)
            {
                _logger.LogError(
                    "El catálogo completo {Codigo} se obtuvo pero Datos es null después de deserializar. Mensaje: {Mensaje}, JSON recibido (primeros 500 chars): {JsonPreview}",
                    codigo, respuestaRaw.Mensaje, 
                    respuestaRaw.DatosJson?.Length > 500 
                        ? respuestaRaw.DatosJson.Substring(0, 500) + "..." 
                        : respuestaRaw.DatosJson ?? "null");
                return null;
            }

            if (datos.Catalogo == null)
            {
                _logger.LogWarning(
                    "El catálogo completo {Codigo} no tiene catálogo definido. TotalDetalles: {TotalDetalles}, Detalles count: {DetallesCount}",
                    codigo, datos.TotalDetalles, datos.Detalles?.Count ?? 0);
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

            _logger.LogInformation(
                "Servicio Catalogos (gRPC): Catálogo {Codigo} obtenido correctamente con {Total} variables",
                codigo, catalogo.Variables.Count);

            return catalogo;
        }
        catch (JsonException ex)
        {
            _logger.LogError(
                ex,
                "Error al parsear JSON de catálogo completo {Codigo}. JSON recibido puede estar mal formado.",
                codigo);
            return null;
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(
                ex,
                "Error de operación al obtener catálogo completo {Codigo}: {Mensaje}",
                codigo, ex.Message);
            return null;
        }
        catch (RpcException ex)
        {
            _logger.LogError(
                ex,
                "Error gRPC al obtener catálogo completo {Codigo}. Status: {Status}, Mensaje: {Mensaje}",
                codigo, ex.StatusCode, ex.Status.Detail);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error inesperado al obtener catálogo completo {Codigo} vía gRPC. Tipo: {Tipo}, Mensaje: {Mensaje}",
                codigo, ex.GetType().Name, ex.Message);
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
            _logger.LogInformation(
                "Servicio Catalogos (gRPC): Consultando plan {PlanId} para sponsor {SponsorId} (usando empresaId como sponsorId)",
                planId, empresaId);

            // Obtener el catálogo de planes desde Redis vía gRPC
            // Nota: empresaId se usa como sponsorId para obtener los planes
            var respuesta = await _catalogosGrpcClient.ObtenerPlanesAsync<PlanAffinityDto>(
                empresaId, // Este es el sponsorId según el endpoint /api/catalogos/v1/catalogo/planes?idSponsor=9
                cancellationToken);
            
            _logger.LogInformation(
                "Respuesta gRPC planes: Exito={Exito}, Total={Total}, Mensaje={Mensaje}",
                respuesta.Exito, respuesta.Datos?.Count ?? 0, respuesta.Mensaje);

            if (!respuesta.Exito || respuesta.Datos == null || !respuesta.Datos.Any())
            {
                _logger.LogWarning(
                    "No se pudo obtener el catálogo de planes para sponsor {SponsorId}. Mensaje: {Mensaje}. " +
                    "Asegúrate de que el catálogo de planes esté precargado ejecutando PrecargarCatalogos.",
                    empresaId, respuesta.Mensaje);
                return null;
            }

            // Buscar el plan específico
            var plan = respuesta.Datos.FirstOrDefault(p => p.Id == planId);
            
            if (plan == null)
            {
                _logger.LogWarning(
                    "Plan {PlanId} no encontrado en el catálogo de planes para sponsor {SponsorId}. Total planes recibidos: {Total}",
                    planId, empresaId, respuesta.Datos?.Count ?? 0);
                return null;
            }

            _logger.LogInformation(
                "Plan encontrado: Id={Id}, Name={Name}, Cost={Cost}, ImageCode={ImageCode}, Coverages presente={TieneCoverages}",
                plan.Id, plan.Name, plan.Cost, plan.ImageCode, plan.Coverages.HasValue);

            // Log del JSON completo del plan para debug
            if (_logger.IsEnabled(LogLevel.Information))
            {
                try
                {
                    var planJson = JsonSerializer.Serialize(plan, new JsonSerializerOptions { WriteIndented = false });
                    _logger.LogInformation(
                        "JSON completo del plan {PlanId} (primeros 500 chars): {JsonPreview}",
                        planId, planJson.Length > 500 ? planJson.Substring(0, 500) + "..." : planJson);
                }
                catch (Exception ex)
                {
                    if (_logger.IsEnabled(LogLevel.Warning))
                    {
                        _logger.LogWarning(ex, "No se pudo serializar el plan {PlanId} para log", planId);
                    }
                }
            }

            // Procesar coberturas: pueden venir como string HTML o como lista de objetos
            List<Cobertura>? coberturasLista = null;
            string? coberturasHtml = null;

            if (plan.Coverages.HasValue)
            {
                var jsonElement = plan.Coverages.Value;
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    var rawPreview = jsonElement.ValueKind != JsonValueKind.Null && jsonElement.ValueKind != JsonValueKind.Undefined
                        ? (jsonElement.GetRawText().Length > 200 
                            ? jsonElement.GetRawText().Substring(0, 200) + "..." 
                            : jsonElement.GetRawText())
                        : "null/undefined";
                    _logger.LogInformation(
                        "Procesando campo coverages para plan {PlanId}. ValueKind: {ValueKind}, RawText (primeros 200 chars): {RawPreview}",
                        planId, jsonElement.ValueKind, rawPreview);
                }
                
                if (jsonElement.ValueKind == JsonValueKind.String)
                {
                    // Es un string HTML
                    coberturasHtml = jsonElement.GetString();
                    if (_logger.IsEnabled(LogLevel.Information))
                    {
                        var preview = coberturasHtml?.Length > 100 ? coberturasHtml.Substring(0, 100) + "..." : coberturasHtml;
                        _logger.LogInformation(
                            "Plan {PlanId} encontrado: {NombrePlan} con coberturas como HTML (tamaño: {Tamaño} chars). Primeros 100 chars: {Preview}",
                            planId, plan.Name, coberturasHtml?.Length ?? 0, preview);
                    }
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
                        
                        _logger.LogInformation(
                            "Plan {PlanId} encontrado: {NombrePlan} con {TotalCoberturas} coberturas como lista",
                            planId, plan.Name, coberturasLista.Count);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Error al deserializar coberturas como lista para plan {PlanId}", planId);
                    }
                }
                else if (jsonElement.ValueKind == JsonValueKind.Null)
                {
                    _logger.LogInformation(
                        "Plan {PlanId} encontrado: {NombrePlan} sin coberturas (coverages es null)",
                        planId, plan.Name);
                }
                else
                {
                    _logger.LogWarning(
                        "Plan {PlanId} encontrado: {NombrePlan} con coverages en formato inesperado: {ValueKind}",
                        planId, plan.Name, jsonElement.ValueKind);
                }
            }
            else
            {
                _logger.LogWarning(
                    "Plan {PlanId} encontrado: {NombrePlan} sin campo coverages. " +
                    "Esto puede indicar que el campo no está presente en el JSON o no se deserializó correctamente.",
                    planId, plan.Name);
            }

            // Log final del resultado
            if (!string.IsNullOrWhiteSpace(coberturasHtml))
            {
                _logger.LogInformation(
                    "Coberturas HTML extraídas exitosamente para plan {PlanId}. Tamaño: {Tamaño} chars",
                    planId, coberturasHtml.Length);
            }
            else if (coberturasLista != null && coberturasLista.Any())
            {
                _logger.LogInformation(
                    "Coberturas como lista extraídas exitosamente para plan {PlanId}. Total: {Total}",
                    planId, coberturasLista.Count);
            }
            else
            {
                _logger.LogWarning(
                    "No se pudieron extraer coberturas para plan {PlanId}. HtmlCoberturas será null o vacío.",
                    planId);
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

            // Log final del resultado completo
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation(
                    "PlanDetalle retornado para plan {PlanId}: Id={Id}, Nombre={Nombre}, Precio={Precio}, " +
                    "TieneHtmlCoberturas={TieneHtml}, HtmlCoberturasLength={HtmlLength}, " +
                    "TieneCoberturasLista={TieneLista}, CoberturasCount={Count}",
                    planId, planDetalle.Id, planDetalle.Nombre, planDetalle.Precio,
                    !string.IsNullOrWhiteSpace(planDetalle.HtmlCoberturas),
                    planDetalle.HtmlCoberturas?.Length ?? 0,
                    planDetalle.Coberturas != null && planDetalle.Coberturas.Any(),
                    planDetalle.Coberturas?.Count ?? 0);
            }

            return planDetalle;
        }
        catch (JsonException ex)
        {
            _logger.LogError(
                ex,
                "Error al parsear JSON de planes para empresa {EmpresaId}",
                empresaId);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error al obtener plan {PlanId} para empresa {EmpresaId} vía gRPC",
                planId, empresaId);
            return null;
        }
    }

    // DTOs para parsear la respuesta de Affinity
    private class PlanAffinityDto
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

    private class CoberturaAffinityDto
    {
        public string? Name { get; set; }
        public string? Limit { get; set; }
        public string? InsuredCovered { get; set; }
    }
}

