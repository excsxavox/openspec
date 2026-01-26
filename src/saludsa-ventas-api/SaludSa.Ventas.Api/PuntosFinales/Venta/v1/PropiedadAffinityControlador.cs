using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Nucleo.Venta.Aplicacion.Contratos;
using SaludSa.Ventas.Nucleo.Venta.Aplicacion.Puertos;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para registro de propiedades en Affinity
/// </summary>
[ApiController]
[Route("api/ventas/v1")]
[Produces("application/json")]
public class PropiedadAffinityControlador : ControllerBase
{
    private readonly IRegistrarPropiedadAffinityCasoDeUso _registrarPropiedadCasoDeUso;
    private readonly ILogger<PropiedadAffinityControlador> _logger;

    public PropiedadAffinityControlador(
        IRegistrarPropiedadAffinityCasoDeUso registrarPropiedadCasoDeUso,
        ILogger<PropiedadAffinityControlador> logger)
    {
        _registrarPropiedadCasoDeUso = registrarPropiedadCasoDeUso;
        _logger = logger;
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
    ///         "codigoIdentificacion": "RUC",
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
    /// Códigos de identificación válidos: "CED" (Cédula), "PAS" (Pasaporte), "RUC" (RUC)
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
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("POST /api/ventas/v1/registrar-propiedad - Identificación: {Identificacion}", request.Identificacion);
        }

        var resultado = await _registrarPropiedadCasoDeUso.EjecutarAsync(request, cancellationToken);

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

        return Ok(RespuestaApi<RegistrarPropiedadAffinityResponse>.Exito(resultado.Data!, "Propiedad registrada exitosamente"));
    }
}
