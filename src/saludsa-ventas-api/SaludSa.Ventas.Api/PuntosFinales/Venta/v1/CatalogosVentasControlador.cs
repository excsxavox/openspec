using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Contratos.NuevaVenta;
using SaludSa.Ventas.Core.Servicios;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador de configuración para el flujo de nueva venta
/// </summary>
[ApiController]
[Route("api/ventas/v1")]
public class CatalogosVentasControlador : ControllerBase
{
    private readonly IConfiguracionNuevaVentaServicio _configuracionServicio;
    private readonly ILogger<CatalogosVentasControlador> _logger;

    public CatalogosVentasControlador(
        IConfiguracionNuevaVentaServicio configuracionServicio,
        ILogger<CatalogosVentasControlador> logger)
    {
        _configuracionServicio = configuracionServicio;
        _logger = logger;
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
    /// <param name="tipoCliente">Tipo de cliente: NATURAL o JURIDICO (default: NATURAL)</param>
    [HttpGet("configuracion/formulario/{tipo}")]
    [ProducesResponseType(typeof(Resultado<FormularioDinamicoConfigRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado<string>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ObtenerConfigFormulario(string tipo, [FromQuery] string tipoCliente = "NATURAL")
    {
        _logger.LogInformation("Obteniendo configuración de formulario: {Tipo} para tipo cliente: {TipoCliente}", tipo, tipoCliente);
        
        try
        {
            var config = await _configuracionServicio.ObtenerConfigFormularioAsync(tipo, tipoCliente);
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
