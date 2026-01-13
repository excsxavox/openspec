using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Nucleo.Venta.Aplicacion.Contratos;
using SaludSa.Ventas.Nucleo.Venta.Aplicacion.Puertos;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para operaciones de venta en Affinity
/// Endpoints para registrar personas y propiedades directamente en Affinity
/// </summary>
[ApiController]
[Route("api/ventas/v1")]
[Produces("application/json")]
public class AffinityVentasControlador : ControllerBase
{
    private readonly IRegistrarPersonaAffinityCasoDeUso _registrarPersonaCasoDeUso;
    private readonly IRegistrarPropiedadAffinityCasoDeUso _registrarPropiedadCasoDeUso;
    private readonly ILogger<AffinityVentasControlador> _logger;

    public AffinityVentasControlador(
        IRegistrarPersonaAffinityCasoDeUso registrarPersonaCasoDeUso,
        IRegistrarPropiedadAffinityCasoDeUso registrarPropiedadCasoDeUso,
        ILogger<AffinityVentasControlador> logger)
    {
        _registrarPersonaCasoDeUso = registrarPersonaCasoDeUso;
        _registrarPropiedadCasoDeUso = registrarPropiedadCasoDeUso;
        _logger = logger;
    }

    /// <summary>
    /// Registra una persona/venta en Affinity
    /// Llama a Affinity: POST /api/sales/person
    /// </summary>
    /// <remarks>
    /// Ejemplo de request:
    /// 
    ///     POST /api/ventas/v1/registrar-persona
    ///     {
    ///         "tipoIdentificacionId": 1,
    ///         "identificacion": "0912345678",
    ///         "nombre": "Juan Carlos",
    ///         "apellido": "Pérez López",
    ///         "generoId": 1,
    ///         "fechaNacimiento": "1990-05-15T00:00:00Z",
    ///         "provinciaId": 11,
    ///         "vendedorId": 1,
    ///         "zonificacionId": 1,
    ///         "ciudadId": 1,
    ///         "direccion": "Av. Principal 123",
    ///         "telefono": "0991234567",
    ///         "email": "juan.perez@email.com",
    ///         "detallePlanId": 26,
    ///         "tipoCuentaId": 1,
    ///         "numeroCuenta": "1234567890",
    ///         "aceptacionDigital": true,
    ///         "titular": null
    ///     }
    /// 
    /// </remarks>
    /// <param name="request">Datos de la persona a registrar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado del registro en Affinity</returns>
    [HttpPost("registrar-persona")]
    [ProducesResponseType(typeof(RespuestaApi<RegistrarPersonaAffinityResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaError), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> RegistrarPersona(
        [FromBody] RegistrarPersonaAffinityRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("POST /api/ventas/v1/registrar-persona - Identificación: {Identificacion}", request.Identificacion);

        var resultado = await _registrarPersonaCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (!resultado.Exitoso)
        {
            _logger.LogWarning("Error al registrar persona en Affinity: {Error}", resultado.MensajeError);

            var respuestaError = new RespuestaError(resultado.MensajeError ?? "Error", "AFFINITY_ERROR")
            {
                IdTraza = Activity.Current?.TraceId.ToString()
            };

            if (resultado.Errores != null)
            {
                foreach (var error in resultado.Errores)
                {
                    respuestaError.Errores.Add(new ErrorDetalle(error, "ERROR_AFFINITY"));
                }
            }

            return BadRequest(respuestaError);
        }

        _logger.LogInformation("Persona registrada exitosamente - VentaId: {VentaId}", resultado.Data?.VentaId);
        return Ok(RespuestaApi<RegistrarPersonaAffinityResponse>.Exito(resultado.Data!, "Persona registrada exitosamente"));
    }

    /// <summary>
    /// Registra una propiedad/venta en Affinity
    /// Llama a Affinity: POST /api/sales/property
    /// </summary>
    /// <remarks>
    /// Ejemplo de request:
    /// 
    ///     POST /api/ventas/v1/registrar-propiedad
    ///     {
    ///         "tipoIdentificacionId": 3,
    ///         "identificacion": "1792345678001",
    ///         "nombre": "Comercial El Éxito",
    ///         "apellido": "Cía. Ltda.",
    ///         "fechaNacimiento": "2010-03-20T00:00:00Z",
    ///         "vendedorId": 1,
    ///         "detallePlanId": 42,
    ///         "provinciaId": 11,
    ///         "ciudadId": 1,
    ///         "tipoCuentaId": 1,
    ///         "tieneCoberturaContenido": true,
    ///         "tieneCoberturaEstructura": true,
    ///         "estructuraId": 1,
    ///         "nombreNegocio": "Comercial El Éxito Cía. Ltda.",
    ///         "direccion": "Av. Amazonas N24-03 y Colón",
    ///         "email": "ventas@elexito.com.ec",
    ///         "cuentaOnlineId": 1,
    ///         "anoConstruccion": "2015",
    ///         "numeroPisos": 3,
    ///         "telefono": "022234567",
    ///         "tipoTelefonoId": 1,
    ///         "callesPrincipales": "Av. Amazonas",
    ///         "numeracion": "N24-03",
    ///         "facturacion": null,
    ///         "sucursales": []
    ///     }
    /// 
    /// </remarks>
    /// <param name="request">Datos de la propiedad a registrar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado del registro en Affinity</returns>
    [HttpPost("registrar-propiedad")]
    [ProducesResponseType(typeof(RespuestaApi<RegistrarPropiedadAffinityResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaError), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaError), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> RegistrarPropiedad(
        [FromBody] RegistrarPropiedadAffinityRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("POST /api/ventas/v1/registrar-propiedad - Identificación: {Identificacion}", request.Identificacion);

        var resultado = await _registrarPropiedadCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (!resultado.Exitoso)
        {
            _logger.LogWarning("Error al registrar propiedad en Affinity: {Error}", resultado.MensajeError);

            var respuestaError = new RespuestaError(resultado.MensajeError ?? "Error", "AFFINITY_ERROR")
            {
                IdTraza = Activity.Current?.TraceId.ToString()
            };

            if (resultado.Errores != null)
            {
                foreach (var error in resultado.Errores)
                {
                    respuestaError.Errores.Add(new ErrorDetalle(error, "ERROR_AFFINITY"));
                }
            }

            return BadRequest(respuestaError);
        }

        _logger.LogInformation("Propiedad registrada exitosamente - ContratoId: {ContratoId}", resultado.Data?.ContratoId);
        return Ok(RespuestaApi<RegistrarPropiedadAffinityResponse>.Exito(resultado.Data!, "Propiedad registrada exitosamente"));
    }
}

