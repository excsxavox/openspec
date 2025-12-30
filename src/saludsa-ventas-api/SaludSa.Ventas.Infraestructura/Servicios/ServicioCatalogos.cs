using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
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

            var respuesta = await _catalogosGrpcClient.ObtenerCatalogoCompletoAsync<CatalogoCompletoDto>(
                codigo,
                idEmpresa: null,
                cancellationToken);

            if (!respuesta.Exito)
            {
                _logger.LogError(
                    "Error al obtener catálogo completo {Codigo} vía gRPC. Exito: {Exito}, Mensaje: {Mensaje}",
                    codigo, respuesta.Exito, respuesta.Mensaje);
                return null;
            }

            if (respuesta.Datos == null)
            {
                _logger.LogError(
                    "El catálogo completo {Codigo} se obtuvo pero Datos es null. Mensaje: {Mensaje}",
                    codigo, respuesta.Mensaje);
                return null;
            }

            if (respuesta.Datos.Maestro == null)
            {
                _logger.LogWarning(
                    "El catálogo completo {Codigo} no tiene maestro definido",
                    codigo);
                return null;
            }

            var catalogo = new CatalogoCompleto
            {
                Codigo = respuesta.Datos.Maestro.Codigo,
                Variables = respuesta.Datos.Detalles?
                    .Where(d => d != null && d.EstaActivo)
                    .OrderBy(d => d.OrdenNivel)
                    .Select(d => new CatalogoVariable
                    {
                        CodigoVariable = d.CodigoDetalle,
                        Descripcion = d.Valor,
                        Orden = d.OrdenNivel,
                        EstaActiva = d.EstaActivo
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

