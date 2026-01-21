using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

namespace SaludSa.Ventas.Api.PuntosFinales.Venta.v1;

/// <summary>
/// Controlador para consultar datos de clientes agrupados por sponsor
/// </summary>
[ApiController]
[Route("api/ventas/v1")]
[Produces("application/json")]
public class DatosClientePorSponsorControlador : ControllerBase
{
    private static readonly Guid GuidDefaultDesarrollo = Guid.Parse("00000000-0000-0000-0000-000000000001");

    private readonly ILoggerPort _loggerEventGrid;
    private readonly ConsultarDatosClientePorSponsorCasoDeUso _consultarDatosClientePorSponsorCasoDeUso;

    public DatosClientePorSponsorControlador(
        ILoggerPort loggerEventGrid,
        ConsultarDatosClientePorSponsorCasoDeUso consultarDatosClientePorSponsorCasoDeUso)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _consultarDatosClientePorSponsorCasoDeUso = consultarDatosClientePorSponsorCasoDeUso ?? throw new ArgumentNullException(nameof(consultarDatosClientePorSponsorCasoDeUso));
    }

    /// <summary>
    /// Obtiene datos de clientes agrupados por sponsor
    /// </summary>
    /// <param name="numeroIdentificacion">Número de identificación del cliente (opcional)</param>
    /// <param name="idSponsor">ID del sponsor para filtrar (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de clientes agrupados por sponsor</returns>
    [HttpGet("datos-cliente-por-sponsor")]
    [ProducesResponseType(typeof(RespuestaApi<ConsultarDatosClientePorSponsorResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerDatosClientePorSponsor(
        [FromQuery] string? numeroIdentificacion = null,
        [FromQuery] Guid? idSponsor = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de datos de cliente por sponsor", new Dictionary<string, string>
            {
                { "Accion", "ObtenerDatosClientePorSponsor" },
                { "NumeroIdentificacion", numeroIdentificacion ?? "null" },
                { "IdSponsor", idSponsor?.ToString() ?? "null" }
            });

            // Si no se proporciona ningún filtro, intentar obtener el ID del sponsor del token JWT
            if (string.IsNullOrWhiteSpace(numeroIdentificacion) && !idSponsor.HasValue)
            {
                try
                {
                    var idCompaniaGuid = User.ObtenerIdCompania();
                    if (idCompaniaGuid.HasValue)
                    {
                        idSponsor = idCompaniaGuid.Value;
                    }
                }
                catch
                {
                    // Para desarrollo sin JWT, usar un GUID por defecto
                    idSponsor = GuidDefaultDesarrollo;
                }
            }

            var request = new ConsultarDatosClientePorSponsorRequest
            {
                NumeroIdentificacion = numeroIdentificacion,
                IdSponsor = idSponsor
            };

            var respuesta = await _consultarDatosClientePorSponsorCasoDeUso.EjecutarAsync(request, cancellationToken);

            return this.Ok(respuesta, "Datos del cliente por sponsor obtenidos exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener datos de cliente por sponsor",
                ex,
                new Dictionary<string, string>
                {
                    { "NumeroIdentificacion", numeroIdentificacion ?? "null" },
                    { "IdSponsor", idSponsor?.ToString() ?? "null" },
                    { "Mensaje", ex.Message }
                });

            return this.ErrorDesdeExcepcion(ex, "Error al obtener datos de cliente por sponsor");
        }
    }
}
