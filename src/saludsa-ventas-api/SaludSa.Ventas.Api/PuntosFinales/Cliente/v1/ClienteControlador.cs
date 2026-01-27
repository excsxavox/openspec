using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes.CasosDeUso;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;

namespace SaludSa.Ventas.Api.PuntosFinales.Cliente.v1;

/// <summary>
/// Controlador para operaciones de búsqueda de clientes
/// </summary>
[ApiController]
[Route("api/ventas/v1/clientes")]
[Produces("application/json")]
public class ClienteControlador : ControllerBase
{
    private const string ClaveLogMensaje = "Mensaje";
    private const string ClaveLogAccion = "Accion";
    private const string ClaveLogPaginada = "Paginada";
    private const string ClaveLogIdCompania = "IdCompania";
    private const string AccionBuscarClientes = "BuscarClientes";
    private const string MensajeBusquedaCompletada = "Búsqueda completada exitosamente";
    private const string MensajeErrorBuscarClientes = "Error al buscar clientes";
    private static readonly Guid GuidDefaultDesarrollo = Guid.Parse("00000000-0000-0000-0000-000000000001");

    private readonly ILoggerPort _loggerEventGrid;
    private readonly BuscarClientesCasoDeUso _buscarClientesCasoDeUso;

    public ClienteControlador(
        ILoggerPort loggerEventGrid,
        BuscarClientesCasoDeUso buscarClientesCasoDeUso)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _buscarClientesCasoDeUso = buscarClientesCasoDeUso ?? throw new ArgumentNullException(nameof(buscarClientesCasoDeUso));
    }

    /// <summary>
    /// Busca clientes por nombres/apellidos y número de identificación (búsqueda LIKE)
    /// Retorna solo la información del Interviniente relacionado
    /// Los filtros se envían en el body (JSON) y la paginación en query parameters
    /// </summary>
    [HttpPost("buscar")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<IntervinienteDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<IntervinienteDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> BuscarClientes(
        [FromBody] BuscarClientesRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Búsqueda de clientes", new Dictionary<string, string>
            {
                { ClaveLogAccion, AccionBuscarClientes },
                { ClaveLogPaginada, (pagina.HasValue && tamanoPagina.HasValue).ToString() },
                { ClaveLogIdCompania, request.IdCompania.ToString() }
            });

            // Obtener IdCompania del token JWT si no viene en el request
            var idCompania = request.IdCompania == Guid.Empty
                ? User.ObtenerIdCompania() ?? GuidDefaultDesarrollo
                : request.IdCompania;

            // Crear request con IdCompania ajustado
            var requestAjustado = new BuscarClientesRequest(
                IdCompania: idCompania,
                NombresApellidos: request.NombresApellidos,
                NumeroIdentificacion: request.NumeroIdentificacion);

            var respuestaRepositorio = await _buscarClientesCasoDeUso.EjecutarAsync(
                requestAjustado,
                pagina,
                tamanoPagina,
                cancellationToken);

            return this.RespuestaDesdeRepositorio(respuestaRepositorio, MensajeBusquedaCompletada);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                MensajeErrorBuscarClientes,
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogMensaje, ex.Message }
                });
            return this.ErrorDesdeExcepcion(ex, MensajeErrorBuscarClientes);
        }
    }
}
