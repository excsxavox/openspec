using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Nucleo.Venta.Aplicacion.Contratos;
using SaludSa.Ventas.Nucleo.Venta.Aplicacion.Puertos;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para registro de personas en Affinity
/// </summary>
[ApiController]
[Route("api/ventas/v1")]
[Produces("application/json")]
public class PersonaAffinityControlador : ControllerBase
{
    private readonly IRegistrarPersonaAffinityCasoDeUso _registrarPersonaCasoDeUso;
    private readonly ILogger<PersonaAffinityControlador> _logger;

    public PersonaAffinityControlador(
        IRegistrarPersonaAffinityCasoDeUso registrarPersonaCasoDeUso,
        ILogger<PersonaAffinityControlador> logger)
    {
        _registrarPersonaCasoDeUso = registrarPersonaCasoDeUso;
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
        var resultado = await _registrarPersonaCasoDeUso.EjecutarAsync(request, cancellationToken);

        if (!resultado.Exitoso)
        {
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

        return Ok(RespuestaApi<RegistrarPersonaAffinityResponse>.Exito(resultado.Data!, "Persona registrada exitosamente"));
    }
}
