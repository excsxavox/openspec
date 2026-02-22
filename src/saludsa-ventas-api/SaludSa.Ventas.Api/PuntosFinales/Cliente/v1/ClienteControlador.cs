using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes.CasosDeUso;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Puertos;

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
    private const string AccionBuscarContratanteTitular = "BuscarClientePorContratanteTitular";
    private const string MensajeBusquedaCompletada = "Búsqueda completada exitosamente";
    private const string MensajeErrorBuscarClientes = "Error al buscar clientes";
    private const string MensajeErrorBuscarContratanteTitular = "Error al buscar cliente por contratante/titular";
    private static readonly Guid GuidDefaultDesarrollo = Guid.Parse("00000000-0000-0000-0000-000000000001");

    private readonly ILoggerPort _loggerEventGrid;
    private readonly BuscarClientesCasoDeUso _buscarClientesCasoDeUso;
    private readonly IBuscarClientePorContratanteTitularCasoDeUso _buscarClientePorContratanteTitularCasoDeUso;

    /// <summary>
    /// Inicializa el controlador de búsqueda de clientes
    /// </summary>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    /// <param name="buscarClientesCasoDeUso">Caso de uso para buscar clientes por interviniente</param>
    /// <param name="buscarClientePorContratanteTitularCasoDeUso">Caso de uso para buscar clientes por contratante/titular</param>
    public ClienteControlador(
        ILoggerPort loggerEventGrid,
        BuscarClientesCasoDeUso buscarClientesCasoDeUso,
        IBuscarClientePorContratanteTitularCasoDeUso buscarClientePorContratanteTitularCasoDeUso)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _buscarClientesCasoDeUso = buscarClientesCasoDeUso ?? throw new ArgumentNullException(nameof(buscarClientesCasoDeUso));
        _buscarClientePorContratanteTitularCasoDeUso = buscarClientePorContratanteTitularCasoDeUso ?? throw new ArgumentNullException(nameof(buscarClientePorContratanteTitularCasoDeUso));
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

    /// <summary>
    /// Busca clientes que aparecen como contratante O titular en ventas.
    /// Busca por identificación, nombre completo o razón social.
    /// Retorna: IdClientes, NombreCompleto, NumeroIdentificacion.
    /// Soporta paginación opcional para infinite scroll.
    /// </summary>
    /// <param name="busqueda">Texto de búsqueda: identificación, nombre completo o razón social</param>
    /// <param name="pagina">Número de página (opcional, inicia en 1)</param>
    /// <param name="tamanoPagina">Cantidad de registros por página (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de clientes encontrados con paginación si se especifica</returns>
    /// <response code="200">Búsqueda completada exitosamente</response>
    /// <response code="400">Criterio de búsqueda no proporcionado</response>
    /// <response code="500">Error interno al buscar clientes</response>
    [HttpGet("buscar")]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<ClienteSimpleDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<ClienteSimpleDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> BuscarClientePorContratanteTitular(
        [FromQuery] string? busqueda = null,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(busqueda))
            {
                return this.BadRequest("Debe proporcionar un criterio de búsqueda (identificación, nombre o razón social)");
            }

            var idCompania = User.ObtenerIdCompania() ?? GuidDefaultDesarrollo;

            var respuestaRepositorio = await _buscarClientePorContratanteTitularCasoDeUso.EjecutarAsync(
                idCompania,
                busqueda,
                pagina,
                tamanoPagina,
                cancellationToken);

            return this.RespuestaDesdeRepositorio(respuestaRepositorio, MensajeBusquedaCompletada);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(MensajeErrorBuscarContratanteTitular, ex);
            return this.ErrorDesdeExcepcion(ex, MensajeErrorBuscarContratanteTitular);
        }
    }
}
