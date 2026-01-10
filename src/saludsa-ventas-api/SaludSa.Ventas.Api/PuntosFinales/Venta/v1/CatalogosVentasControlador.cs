using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Contratos.NuevaVenta;
using SaludSa.Ventas.Core.Servicios;
using SaludSa.Ventas.Infraestructura.Clientes;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

[ApiController]
[Route("api/ventas/v1")]
public class CatalogosVentasControlador : ControllerBase
{
    private readonly ICatalogosApiCliente _catalogosClient;
    private readonly IConfiguracionNuevaVentaServicio _configuracionServicio;
    private readonly ILogger<CatalogosVentasControlador> _logger;

    public CatalogosVentasControlador(
        ICatalogosApiCliente catalogosClient,
        IConfiguracionNuevaVentaServicio configuracionServicio,
        ILogger<CatalogosVentasControlador> logger)
    {
        _catalogosClient = catalogosClient;
        _configuracionServicio = configuracionServicio;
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
        
        var catalogo = await _catalogosClient.ObtenerCatalogoCompletoAsync(codigo);
        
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

    // ============ ENDPOINTS DE CONFIGURACIÓN NUEVA VENTA ============

    /// <summary>
    /// Obtiene la configuración del formulario para consultar cliente
    /// </summary>
    [HttpGet("configuracion/consultar-cliente")]
    [ProducesResponseType(typeof(Resultado<ConsultarClienteConfigRespuesta>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerConfigConsultarCliente()
    {
        _logger.LogInformation("Obteniendo configuración de consultar cliente");
        
        var config = await _configuracionServicio.ObtenerConfigConsultarClienteAsync();
        return Ok(Resultado<ConsultarClienteConfigRespuesta>.Exito(config));
    }

    /// <summary>
    /// Obtiene la configuración del card de agencia
    /// </summary>
    [HttpGet("configuracion/agencia-card")]
    [ProducesResponseType(typeof(Resultado<AgenciaCardConfigRespuesta>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerConfigAgenciaCard()
    {
        _logger.LogInformation("Obteniendo configuración del card de agencia");
        
        var config = await _configuracionServicio.ObtenerConfigAgenciaCardAsync();
        return Ok(Resultado<AgenciaCardConfigRespuesta>.Exito(config));
    }

    /// <summary>
    /// Obtiene los grupos de productos según el tipo de cliente
    /// </summary>
    /// <param name="tipoCliente">Tipo de cliente: individual, vip, empresas</param>
    [HttpGet("configuracion/grupos-productos")]
    [ProducesResponseType(typeof(Resultado<GruposProductosConfigRespuesta>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerGruposProductos([FromQuery] string tipoCliente = "individual")
    {
        _logger.LogInformation("Obteniendo grupos de productos para tipo cliente: {TipoCliente}", tipoCliente);
        
        var config = await _configuracionServicio.ObtenerGruposProductosAsync(tipoCliente);
        return Ok(Resultado<GruposProductosConfigRespuesta>.Exito(config));
    }

    /// <summary>
    /// Obtiene la configuración de un formulario dinámico
    /// </summary>
    /// <param name="tipo">Tipo de formulario: datosContratante, datosBien, datosFacturacion</param>
    [HttpGet("configuracion/formulario/{tipo}")]
    [ProducesResponseType(typeof(Resultado<FormularioDinamicoConfigRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado<string>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ObtenerConfigFormulario(string tipo)
    {
        _logger.LogInformation("Obteniendo configuración de formulario: {Tipo}", tipo);
        
        try
        {
            var config = await _configuracionServicio.ObtenerConfigFormularioAsync(tipo);
            return Ok(Resultado<FormularioDinamicoConfigRespuesta>.Exito(config));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(Resultado<string>.Fallo(ex.Message));
        }
    }

    /// <summary>
    /// Obtiene los planes disponibles según el tipo de cliente
    /// </summary>
    /// <param name="tipoCliente">Tipo de cliente: individual, vip, empresas</param>
    [HttpGet("configuracion/planes-disponibles")]
    [ProducesResponseType(typeof(Resultado<List<PlanDisponibleRespuesta>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerPlanesDisponibles([FromQuery] string tipoCliente = "individual")
    {
        _logger.LogInformation("Obteniendo planes disponibles para tipo cliente: {TipoCliente}", tipoCliente);
        
        var planes = await _configuracionServicio.ObtenerPlanesDisponiblesAsync(tipoCliente);
        return Ok(Resultado<List<PlanDisponibleRespuesta>>.Exito(planes));
    }

    /// <summary>
    /// Obtiene los planes de hogar según el tipo de cliente
    /// </summary>
    /// <param name="tipoCliente">Tipo de cliente: individual, empresas</param>
    [HttpGet("configuracion/planes-hogar")]
    [ProducesResponseType(typeof(Resultado<List<PlanHogarRespuesta>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerPlanesHogar([FromQuery] string tipoCliente = "individual")
    {
        _logger.LogInformation("Obteniendo planes de hogar para tipo cliente: {TipoCliente}", tipoCliente);
        
        var planes = await _configuracionServicio.ObtenerPlanesHogarAsync(tipoCliente);
        return Ok(Resultado<List<PlanHogarRespuesta>>.Exito(planes));
    }
}
