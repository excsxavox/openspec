using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Contratos.NuevaVenta;
using SaludSa.Ventas.Core.Servicios;

namespace SaludSa.Ventas.Api.PuntosFinales.Configuracion.v1;

/// <summary>
/// Controlador para obtener configuraciones del sistema de ventas
/// </summary>
[ApiController]
[Route("configuracion")]
[Produces("application/json")]
public class ConfiguracionControlador : ControllerBase
{
    private readonly IConfiguracionNuevaVentaServicio _configuracionServicio;
    private readonly ILogger<ConfiguracionControlador> _logger;

    public ConfiguracionControlador(
        IConfiguracionNuevaVentaServicio configuracionServicio,
        ILogger<ConfiguracionControlador> logger)
    {
        _configuracionServicio = configuracionServicio;
        _logger = logger;
    }

    /// <summary>
    /// Obtiene los grupos de productos según el tipo de cliente
    /// </summary>
    /// <param name="tipoCliente">Tipo de cliente: individual, vip o empresas</param>
    /// <returns>Configuración de grupos de productos</returns>
    [HttpGet("grupos-productos")]
    [ProducesResponseType(typeof(Resultado<GruposProductosConfigRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado<string>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ObtenerGruposProductos([FromQuery] string tipoCliente = "individual")
    {
        _logger.LogInformation("Obteniendo grupos de productos para tipo cliente: {TipoCliente}", tipoCliente);

        try
        {
            // Validar tipo de cliente
            var tipoClienteNormalizado = tipoCliente.ToLowerInvariant();
            if (tipoClienteNormalizado != "individual" && tipoClienteNormalizado != "vip" && tipoClienteNormalizado != "empresas")
            {
                return BadRequest(Resultado<string>.Fallo($"Tipo de cliente '{tipoCliente}' no es válido. Tipos válidos: individual, vip, empresas"));
            }

            var config = await _configuracionServicio.ObtenerGruposProductosAsync(tipoClienteNormalizado);
            return Ok(Resultado<GruposProductosConfigRespuesta>.Exito(config));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener grupos de productos para tipo cliente: {TipoCliente}", tipoCliente);
            return StatusCode(500, Resultado<string>.Fallo("Error al obtener grupos de productos"));
        }
    }

    /// <summary>
    /// Obtiene la configuración del formulario de datos del contratante
    /// </summary>
    /// <param name="tipoCliente">Tipo de cliente: NATURAL o JURIDICO (default: NATURAL)</param>
    /// <returns>Configuración del formulario de datos del contratante</returns>
    [HttpGet("formulario/datosContratante")]
    [ProducesResponseType(typeof(Resultado<FormularioDinamicoConfigRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado<string>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ObtenerConfigFormularioDatosContratante([FromQuery] string tipoCliente = "NATURAL")
    {
        _logger.LogInformation("Obteniendo configuración del formulario de datos del contratante para tipo cliente: {TipoCliente}", tipoCliente);

        try
        {
            var config = await _configuracionServicio.ObtenerConfigFormularioAsync("datosContratante", tipoCliente);
            return Ok(Resultado<FormularioDinamicoConfigRespuesta>.Exito(config));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(Resultado<string>.Fallo(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener configuración del formulario de datos del contratante");
            return StatusCode(500, Resultado<string>.Fallo("Error al obtener configuración del formulario"));
        }
    }

    /// <summary>
    /// Obtiene la configuración del formulario de datos del bien
    /// </summary>
    /// <returns>Configuración del formulario de datos del bien</returns>
    [HttpGet("formulario/datosBien")]
    [ProducesResponseType(typeof(Resultado<FormularioDinamicoConfigRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado<string>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ObtenerConfigFormularioDatosBien()
    {
        _logger.LogInformation("Obteniendo configuración del formulario de datos del bien");

        try
        {
            var config = await _configuracionServicio.ObtenerConfigFormularioAsync("datosBien");
            return Ok(Resultado<FormularioDinamicoConfigRespuesta>.Exito(config));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(Resultado<string>.Fallo(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener configuración del formulario de datos del bien");
            return StatusCode(500, Resultado<string>.Fallo("Error al obtener configuración del formulario"));
        }
    }

    /// <summary>
    /// Obtiene la configuración del formulario de datos de facturación
    /// </summary>
    /// <returns>Configuración del formulario de datos de facturación</returns>
    [HttpGet("formulario/datosFacturacion")]
    [ProducesResponseType(typeof(Resultado<FormularioDinamicoConfigRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado<string>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ObtenerConfigFormularioDatosFacturacion()
    {
        _logger.LogInformation("Obteniendo configuración del formulario de datos de facturación");

        try
        {
            var config = await _configuracionServicio.ObtenerConfigFormularioAsync("datosFacturacion");
            return Ok(Resultado<FormularioDinamicoConfigRespuesta>.Exito(config));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(Resultado<string>.Fallo(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener configuración del formulario de datos de facturación");
            return StatusCode(500, Resultado<string>.Fallo("Error al obtener configuración del formulario"));
        }
    }

    /// <summary>
    /// Obtiene los planes disponibles para venta según el tipo de cliente
    /// </summary>
    /// <param name="tipoCliente">Tipo de cliente: individual, vip o empresas</param>
    /// <returns>Lista de planes disponibles</returns>
    [HttpGet("planes-disponibles")]
    [ProducesResponseType(typeof(Resultado<List<PlanDisponibleRespuesta>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado<string>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ObtenerPlanesDisponibles([FromQuery] string tipoCliente = "individual")
    {
        _logger.LogInformation("Obteniendo planes disponibles para tipo cliente: {TipoCliente}", tipoCliente);

        try
        {
            // Validar tipo de cliente
            var tipoClienteNormalizado = tipoCliente.ToLowerInvariant();
            if (tipoClienteNormalizado != "individual" && tipoClienteNormalizado != "vip" && tipoClienteNormalizado != "empresas")
            {
                return BadRequest(Resultado<string>.Fallo($"Tipo de cliente '{tipoCliente}' no es válido. Tipos válidos: individual, vip, empresas"));
            }

            var planes = await _configuracionServicio.ObtenerPlanesDisponiblesAsync(tipoClienteNormalizado);
            return Ok(Resultado<List<PlanDisponibleRespuesta>>.Exito(planes));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener planes disponibles para tipo cliente: {TipoCliente}", tipoCliente);
            return StatusCode(500, Resultado<string>.Fallo("Error al obtener planes disponibles"));
        }
    }

    /// <summary>
    /// Obtiene los planes de hogar disponibles según el tipo de cliente
    /// </summary>
    /// <param name="tipoCliente">Tipo de cliente: individual o empresas</param>
    /// <returns>Lista de planes de hogar disponibles</returns>
    [HttpGet("planes-hogar")]
    [ProducesResponseType(typeof(Resultado<List<PlanHogarRespuesta>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado<string>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ObtenerPlanesHogar([FromQuery] string tipoCliente = "individual")
    {
        _logger.LogInformation("Obteniendo planes de hogar para tipo cliente: {TipoCliente}", tipoCliente);

        try
        {
            // Validar tipo de cliente
            var tipoClienteNormalizado = tipoCliente.ToLowerInvariant();
            if (tipoClienteNormalizado != "individual" && tipoClienteNormalizado != "empresas")
            {
                return BadRequest(Resultado<string>.Fallo($"Tipo de cliente '{tipoCliente}' no es válido. Tipos válidos: individual, empresas"));
            }

            var planes = await _configuracionServicio.ObtenerPlanesHogarAsync(tipoClienteNormalizado);
            return Ok(Resultado<List<PlanHogarRespuesta>>.Exito(planes));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener planes de hogar para tipo cliente: {TipoCliente}", tipoCliente);
            return StatusCode(500, Resultado<string>.Fallo("Error al obtener planes de hogar"));
        }
    }
}

