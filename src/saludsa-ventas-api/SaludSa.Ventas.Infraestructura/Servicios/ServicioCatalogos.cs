using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.Clientes;
using System.Text.Json;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Servicio que implementa IServicioCatalogos
/// Usa gRPC para catálogos de Redis/Affinity (alta performance)
/// Usa REST HTTP para catálogos maestros/detalles de BD (casos específicos)
/// </summary>
public class ServicioCatalogos : IServicioCatalogos
{
    private readonly ICatalogosGrpcClient _catalogosGrpcClient;
    private readonly ICatalogosApiCliente? _catalogosApiClient;
    private readonly ILogger<ServicioCatalogos> _logger;

    public ServicioCatalogos(
        ICatalogosGrpcClient catalogosGrpcClient,
        ILogger<ServicioCatalogos> logger,
        ICatalogosApiCliente? catalogosApiClient = null)
    {
        _catalogosGrpcClient = catalogosGrpcClient;
        _catalogosApiClient = catalogosApiClient;
        _logger = logger;
    }

    public async Task<CatalogoCompleto?> ObtenerCatalogoCompletoAsync(
        string codigo,
        CancellationToken cancellationToken = default)
    {
        if (_catalogosApiClient == null)
        {
            _logger.LogError(
                "ICatalogosApiCliente no está registrado. No se puede obtener catálogo maestro/detalle: {Codigo}",
                codigo);
            return null;
        }

        _logger.LogInformation(
            "Servicio Catalogos (REST): Consultando catálogo maestro/detalle {Codigo}",
            codigo);

        var catalogoResponse = await _catalogosApiClient.ObtenerCatalogoCompletoAsync(
            codigo,
            cancellationToken);

        if (catalogoResponse == null)
        {
            _logger.LogWarning(
                "Servicio Catalogos (REST): No se pudo obtener el catálogo {Codigo}",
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
            "Servicio Catalogos (REST): Catálogo {Codigo} obtenido correctamente con {Total} variables",
            codigo, catalogo.Variables.Count);

        return catalogo;
    }

    public async Task<PlanDetalle?> ObtenerPlanPorIdAsync(
        long planId,
        long empresaId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Servicio Catalogos (gRPC): Consultando plan {PlanId} para empresa {EmpresaId}",
                planId, empresaId);

            // Obtener el catálogo de planes desde Redis vía gRPC
            var respuesta = await _catalogosGrpcClient.ObtenerPlanesAsync<PlanAffinityDto>(
                empresaId,
                cancellationToken);

            if (!respuesta.Exito || respuesta.Datos == null || !respuesta.Datos.Any())
            {
                _logger.LogWarning(
                    "No se pudo obtener el catálogo de planes para empresa {EmpresaId}. Mensaje: {Mensaje}",
                    empresaId, respuesta.Mensaje);
                return null;
            }

            // Buscar el plan específico
            var plan = respuesta.Datos.FirstOrDefault(p => p.Id == planId);
            
            if (plan == null)
            {
                _logger.LogWarning(
                    "Plan {PlanId} no encontrado en el catálogo de planes para empresa {EmpresaId}",
                    planId, empresaId);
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
                "Error al obtener plan {PlanId} para empresa {EmpresaId} vía gRPC",
                planId, empresaId);
            return null;
        }
    }

    // DTOs para parsear la respuesta de Affinity
    private class PlanAffinityDto
    {
        public long Id { get; set; }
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

