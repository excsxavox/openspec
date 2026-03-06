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

    public CatalogosVentasControlador(
        IConfiguracionNuevaVentaServicio configuracionServicio)
    {
        _configuracionServicio = configuracionServicio;
    }

    // ============ ENDPOINTS DE CONFIGURACIÓN NUEVA VENTA ============

    /// <summary>
    /// Obtiene la configuración del formulario para consultar cliente.
    /// </summary>
    /// <param name="codigo">Código de parametrización (ej: "CONSULTAR CLIENTE"). Obligatorio cuando la configuración viene de base (ParametrizacionVentana).</param>
    [HttpGet("configuracion/consultar-cliente")]
    [ProducesResponseType(typeof(Resultado<ConsultarClienteConfigRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado<string>), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerConfigConsultarCliente([FromQuery] string? codigo = null)
    {
        try
        {
            var config = await _configuracionServicio.ObtenerConfigConsultarClienteAsync(codigo);
            return Ok(Resultado<ConsultarClienteConfigRespuesta>.Exito(config));
        }
        catch (Exception ex)
        {
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                Resultado<string>.Fallo(ex.Message));
        }
    }

    /// <summary>
    /// Obtiene la configuración del card de agencia.
    /// </summary>
    /// <param name="codigo">Código de parametrización (ej: "AGENCIA CARD"). Obligatorio cuando la configuración viene de base (ParametrizacionVentana).</param>
    [HttpGet("configuracion/agencia-card")]
    [ProducesResponseType(typeof(Resultado<AgenciaCardConfigRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado<string>), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerConfigAgenciaCard([FromQuery] string? codigo = null)
    {
        try
        {
            var config = await _configuracionServicio.ObtenerConfigAgenciaCardAsync(codigo);
            return Ok(Resultado<AgenciaCardConfigRespuesta>.Exito(config));
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, Resultado<string>.Fallo(ex.Message));
        }
    }

    /// <summary>
    /// Obtiene los grupos de productos según el tipo de cliente.
    /// </summary>
    /// <param name="tipoCliente">Tipo de cliente: individual, vip, empresas</param>
    /// <param name="codigo">Código de parametrización (ej: "GRUPOS PRODUCTOS"). Obligatorio cuando la configuración viene de base (ParametrizacionVentana).</param>
    [HttpGet("configuracion/grupos-productos")]
    [ProducesResponseType(typeof(Resultado<GruposProductosConfigRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado<string>), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerGruposProductos([FromQuery] string tipoCliente = "individual", [FromQuery] string? codigo = null)
    {
        try
        {
            var config = await _configuracionServicio.ObtenerGruposProductosAsync(tipoCliente, codigo);
            return Ok(Resultado<GruposProductosConfigRespuesta>.Exito(config));
        }
        catch (Exception ex)
        {
            return StatusCode(StatusCodes.Status500InternalServerError, Resultado<string>.Fallo(ex.Message));
        }
    }

    /// <summary>
    /// Obtiene la configuración de un formulario dinámico.
    /// </summary>
    /// <param name="tipo">Tipo de formulario: datosContratante, datosBien, datosFacturacion</param>
    /// <param name="tipoCliente">Tipo de cliente: NATURAL o JURIDICO (default: NATURAL)</param>
    /// <param name="tipoProducto">Tipo de producto: PERSONA o BIENES. Solo aplica para cliente JURIDICO</param>
    /// <param name="codigo">Código de parametrización (ej: "DATOS BIEN", "DATOS CONTRATANTE"). Obligatorio cuando la configuración viene de base (ParametrizacionVentana).</param>
    [HttpGet("configuracion/formulario/{tipo}")]
    [ProducesResponseType(typeof(Resultado<FormularioDinamicoConfigRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Resultado<string>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Resultado<string>), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerConfigFormulario(
        string tipo,
        [FromQuery] string tipoCliente = "NATURAL",
        [FromQuery] string? tipoProducto = null,
        [FromQuery] string? codigo = null)
    {
        try
        {
            var config = await _configuracionServicio.ObtenerConfigFormularioAsync(tipo, tipoCliente, tipoProducto, codigo);
            return Ok(Resultado<FormularioDinamicoConfigRespuesta>.Exito(config));
        }
        catch (Exception ex)
        {
            if (ex is ArgumentException)
                return BadRequest(Resultado<string>.Fallo(ex.Message));
            return StatusCode(500, Resultado<string>.Fallo(ex.Message));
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
        
        var planes = await _configuracionServicio.ObtenerPlanesHogarAsync(tipoCliente);
        return Ok(Resultado<List<PlanHogarRespuesta>>.Exito(planes));
    }
}
