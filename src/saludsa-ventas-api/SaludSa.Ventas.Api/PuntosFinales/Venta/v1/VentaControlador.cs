using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Infraestructura.Clientes;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

[ApiController]
[Route("api/v1/[controller]")]
public class VentaControlador : ControllerBase
{
    private readonly ICatalogosApiClient _catalogosClient;
    private readonly ILogger<VentaControlador> _logger;

    public VentaControlador(
        ICatalogosApiClient catalogosClient,
        ILogger<VentaControlador> logger)
    {
        _catalogosClient = catalogosClient;
        _logger = logger;
    }

    /// <summary>
    /// Ejemplo: Obtiene todos los catálogos maestros desde el microservicio de Catálogos
    /// </summary>
    [HttpGet("catalogos-maestros/empresa/{idEmpresa}")]
    [ProducesResponseType(typeof(Resultado<List<CatalogoMaestroResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerCatalogosMaestros(Guid idEmpresa)
    {
        _logger.LogInformation("Consumiendo catálogos maestros para empresa: {IdEmpresa}", idEmpresa);
        
        var catalogos = await _catalogosClient.ObtenerCatalogosMaestrosAsync(idEmpresa);
        
        if (catalogos == null || !catalogos.Any())
        {
            return NotFound(Resultado<string>.Fallo("No se encontraron catálogos para la empresa"));
        }
        
        return Ok(Resultado<List<CatalogoMaestroResponse>>.Exito(catalogos));
    }

    /// <summary>
    /// Ejemplo: Obtiene catálogo completo (maestro + detalles) desde el microservicio de Catálogos
    /// </summary>
    [HttpGet("catalogo-completo/{codigo}/empresa/{idEmpresa}")]
    [ProducesResponseType(typeof(Resultado<CatalogoCompletoResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado<string>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerCatalogoCompleto(string codigo, Guid idEmpresa)
    {
        _logger.LogInformation("Consumiendo catálogo completo: {Codigo} para empresa: {IdEmpresa}", 
            codigo, idEmpresa);
        
        var catalogo = await _catalogosClient.ObtenerCatalogoCompletoAsync(codigo, idEmpresa);
        
        if (catalogo == null)
        {
            return NotFound(Resultado<string>.Fallo($"Catálogo '{codigo}' no encontrado"));
        }
        
        return Ok(Resultado<CatalogoCompletoResponse>.Exito(catalogo));
    }

    /// <summary>
    /// Ejemplo: Obtiene detalles de un catálogo maestro desde el microservicio de Catálogos
    /// </summary>
    [HttpGet("catalogos-detalles/maestro/{idCatalogoMaestro}")]
    [ProducesResponseType(typeof(Resultado<List<CatalogoDetalleResponse>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerDetallesPorMaestro(Guid idCatalogoMaestro)
    {
        _logger.LogInformation("Consumiendo detalles para catálogo maestro: {IdMaestro}", idCatalogoMaestro);
        
        var detalles = await _catalogosClient.ObtenerDetallesPorMaestroAsync(idCatalogoMaestro);
        
        if (detalles == null || !detalles.Any())
        {
            return NotFound(Resultado<string>.Fallo("No se encontraron detalles para el catálogo"));
        }
        
        return Ok(Resultado<List<CatalogoDetalleResponse>>.Exito(detalles));
    }
}


