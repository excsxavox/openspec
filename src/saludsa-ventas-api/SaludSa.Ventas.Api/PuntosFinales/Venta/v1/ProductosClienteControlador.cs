using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para consultar productos (planes/pólizas) de un cliente
/// </summary>
[ApiController]
[Route("api/ventas/v1")]
[Produces("application/json")]
public class ProductosClienteControlador : ControllerBase
{
    private readonly ILoggerPort _loggerEventGrid;
    private readonly ConsultarProductosClienteCasoDeUso _consultarProductosClienteCasoDeUso;

    public ProductosClienteControlador(
        ILoggerPort loggerEventGrid,
        ConsultarProductosClienteCasoDeUso consultarProductosClienteCasoDeUso)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _consultarProductosClienteCasoDeUso = consultarProductosClienteCasoDeUso ?? throw new ArgumentNullException(nameof(consultarProductosClienteCasoDeUso));
    }

    /// <summary>
    /// Obtiene los productos (planes/pólizas) de un cliente
    /// </summary>
    /// <param name="numeroIdentificacion">Número de identificación del cliente (opcional)</param>
    /// <param name="idCliente">ID del cliente (opcional, alternativa a numeroIdentificacion)</param>
    /// <param name="soloActivos">Solo productos activos (default: false)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de productos del cliente</returns>
    [HttpGet("productos-cliente")]
    [ProducesResponseType(typeof(RespuestaApi<ConsultarProductosClienteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerProductosCliente(
        [FromQuery] string? numeroIdentificacion = null,
        [FromQuery] Guid? idCliente = null,
        [FromQuery] bool soloActivos = false,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de productos del cliente", new Dictionary<string, string>
            {
                { "Accion", "ObtenerProductosCliente" },
                { "NumeroIdentificacion", numeroIdentificacion ?? "null" },
                { "IdCliente", idCliente?.ToString() ?? "null" },
                { "SoloActivos", soloActivos.ToString() }
            });

            // Validar que al menos uno de los parámetros esté presente
            if (string.IsNullOrWhiteSpace(numeroIdentificacion) && !idCliente.HasValue)
            {
                return this.BadRequest("Debe proporcionar numeroIdentificacion o idCliente");
            }

            var request = new ConsultarProductosClienteRequest
            {
                NumeroIdentificacion = numeroIdentificacion,
                IdCliente = idCliente,
                SoloActivos = soloActivos
            };

            var respuesta = await _consultarProductosClienteCasoDeUso.EjecutarAsync(request, cancellationToken);

            return this.Ok(respuesta, "Productos del cliente obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener productos del cliente",
                ex,
                new Dictionary<string, string>
                {
                    { "NumeroIdentificacion", numeroIdentificacion ?? "null" },
                    { "IdCliente", idCliente?.ToString() ?? "null" },
                    { "Mensaje", ex.Message }
                });

            return this.ErrorDesdeExcepcion(ex, "Error al obtener productos del cliente");
        }
    }
}
