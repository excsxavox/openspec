using Microsoft.Extensions.Logging;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.Clientes;
using System.Text.Json;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio que implementa IServicioCatalogos
/// Conecta la lógica de negocio con el cliente HTTP de Catalogos
/// </summary>
public class ServicioCatalogos : IServicioCatalogos
{
    private readonly ICatalogosApiCliente _catalogosApiClient;
    private readonly ILogger<ServicioCatalogos> _logger;

    public ServicioCatalogos(
        ICatalogosApiCliente catalogosApiClient,
        ILogger<ServicioCatalogos> logger)
    {
        _catalogosApiClient = catalogosApiClient;
        _logger = logger;
    }

    public async Task<CatalogoCompleto?> ObtenerCatalogoCompletoAsync(
        string codigo,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Servicio Catalogos: Consultando catálogo {Codigo}",
            codigo);

        var catalogoResponse = await _catalogosApiClient.ObtenerCatalogoCompletoAsync(
            codigo,
            cancellationToken);

        if (catalogoResponse == null)
        {
            _logger.LogWarning(
                "Servicio Catalogos: No se pudo obtener el catálogo {Codigo}",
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
            "Servicio Catalogos: Catálogo {Codigo} obtenido correctamente con {Total} variables",
            codigo, catalogo.Variables.Count);

        return catalogo;
    }

    public async Task<PlanDetalle?> ObtenerPlanPorIdAsync(
        int planId,
        int empresaId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Servicio Catalogos: Consultando plan {PlanId} para empresa {EmpresaId}",
                planId, empresaId);

            // Obtener el catálogo de planes desde Redis/Catalogos
            var parametros = new Dictionary<string, string>
            {
                { "sponsor_id", empresaId.ToString() }
            };

            var jsonPlanes = await _catalogosApiClient.ObtenerCatalogoAffinityAsync(
                "planes",
                parametros,
                cancellationToken);

            if (string.IsNullOrEmpty(jsonPlanes))
            {
                _logger.LogWarning(
                    "No se pudo obtener el catálogo de planes para empresa {EmpresaId}",
                    empresaId);
                return null;
            }

            // Parsear el JSON para obtener la lista de planes
            var planes = JsonSerializer.Deserialize<List<PlanAffinityDto>>(jsonPlanes, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (planes == null || !planes.Any())
            {
                _logger.LogWarning(
                    "El catálogo de planes está vacío para empresa {EmpresaId}",
                    empresaId);
                return null;
            }

            // Buscar el plan específico
            var plan = planes.FirstOrDefault(p => p.Id == planId);
            
            if (plan == null)
            {
                _logger.LogWarning(
                    "Plan {PlanId} no encontrado en el catálogo de planes",
                    planId);
                return null;
            }

            _logger.LogInformation(
                "Plan {PlanId} encontrado: {NombrePlan} con {TotalCoberturas} coberturas",
                planId, plan.Name, plan.Coverages?.Count ?? 0);

            // Mapear al modelo del dominio
            var planDetalle = new PlanDetalle
            {
                Id = plan.Id,
                Nombre = plan.Name ?? string.Empty,
                Precio = plan.Cost,
                CodigoImagen = plan.ImageCode,
                Coberturas = plan.Coverages?
                    .Select(c => new Cobertura
                    {
                        Nombre = c.Name ?? string.Empty,
                        Limite = c.Limit ?? string.Empty,
                        AseguradoCubierto = c.InsuredCovered
                    })
                    .ToList() ?? new List<Cobertura>()
            };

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
                "Error al obtener plan {PlanId} para empresa {EmpresaId}",
                planId, empresaId);
            return null;
        }
    }

    // DTOs para parsear la respuesta de Affinity
    private class PlanAffinityDto
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public decimal Cost { get; set; }
        public string? ImageCode { get; set; }
        public List<CoberturaAffinityDto>? Coverages { get; set; }
    }

    private class CoberturaAffinityDto
    {
        public string? Name { get; set; }
        public string? Limit { get; set; }
        public string? InsuredCovered { get; set; }
    }
}


