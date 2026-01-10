using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes.CasosDeUso;

namespace SaludSa.Ventas.Api.PuntosFinales.Cliente.v1;

/// <summary>
/// Controlador para gestión CRUD de clientes
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1/clientes")]
[Produces("application/json")]
public class ClienteControlador : ControllerBase
{
    private readonly ILogger<ClienteControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IAuditoriaPort _auditoria;
    private readonly ConsultarClientesCasoDeUso _consultarCasoDeUso;
    private readonly ObtenerClienteCasoDeUso _obtenerCasoDeUso;
    private readonly CrearClienteCasoDeUso _crearCasoDeUso;
    private readonly ActualizarClienteCasoDeUso _actualizarCasoDeUso;
    private readonly EliminarClienteCasoDeUso _eliminarCasoDeUso;

    public ClienteControlador(
        ILogger<ClienteControlador> logger,
        ILoggerPort loggerEventGrid,
        IAuditoriaPort auditoria,
        ConsultarClientesCasoDeUso consultarCasoDeUso,
        ObtenerClienteCasoDeUso obtenerCasoDeUso,
        CrearClienteCasoDeUso crearCasoDeUso,
        ActualizarClienteCasoDeUso actualizarCasoDeUso,
        EliminarClienteCasoDeUso eliminarCasoDeUso)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _auditoria = auditoria ?? throw new ArgumentNullException(nameof(auditoria));
        _consultarCasoDeUso = consultarCasoDeUso ?? throw new ArgumentNullException(nameof(consultarCasoDeUso));
        _obtenerCasoDeUso = obtenerCasoDeUso ?? throw new ArgumentNullException(nameof(obtenerCasoDeUso));
        _crearCasoDeUso = crearCasoDeUso ?? throw new ArgumentNullException(nameof(crearCasoDeUso));
        _actualizarCasoDeUso = actualizarCasoDeUso ?? throw new ArgumentNullException(nameof(actualizarCasoDeUso));
        _eliminarCasoDeUso = eliminarCasoDeUso ?? throw new ArgumentNullException(nameof(eliminarCasoDeUso));
    }

    /// <summary>
    /// Consulta clientes con filtros opcionales y paginación opcional
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<ClienteDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<ClienteDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarClientes(
        [FromQuery] ConsultarClientesRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de clientes", new Dictionary<string, string>
            {
                { "Accion", "ConsultarClientes" },
                { "Paginada", (pagina.HasValue && tamanoPagina.HasValue).ToString() }
            });

            var respuestaRepositorio = await _consultarCasoDeUso.EjecutarAsync(
                request,
                pagina,
                tamanoPagina,
                cancellationToken);

            return this.RespuestaDesdeRepositorio(respuestaRepositorio, "Consulta completada exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar clientes", ex);
            _logger.LogError(ex, "Error al consultar clientes: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al consultar clientes");
        }
    }

    /// <summary>
    /// Obtiene un cliente por su ID
    /// </summary>
    [HttpGet("{idClientes}")]
    [ProducesResponseType(typeof(RespuestaApi<ObtenerClienteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerCliente(
        Guid idClientes,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ObtenerClienteRequest(IdClientes: idClientes);
            var resultado = await _obtenerCasoDeUso.EjecutarAsync(request, cancellationToken);

            if (resultado.EsFallido)
            {
                return this.NotFound("Cliente no encontrado", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Cliente obtenido exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener cliente", ex);
            _logger.LogError(ex, "Error al obtener cliente: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al obtener cliente");
        }
    }

    /// <summary>
    /// Crea un nuevo cliente
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(RespuestaApi<CrearClienteResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CrearCliente(
        [FromBody] CrearClienteRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Creación de cliente", new Dictionary<string, string>
            {
                { "Accion", "CrearCliente" },
                { "IdPersonas", request.IdPersonas.ToString() }
            });

            var usuarioAuditoria = User.Identity?.Name ?? "sistema";

            var resultado = await _crearCasoDeUso.EjecutarAsync(
                request,
                usuarioAuditoria,
                cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest("Error al crear cliente", resultado.Errores);
            }

            return this.Created(resultado.Valor, "Cliente creado exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al crear cliente", ex);
            _logger.LogError(ex, "Error al crear cliente: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al crear cliente");
        }
    }

    /// <summary>
    /// Actualiza un cliente existente
    /// </summary>
    [HttpPut("{idClientes}")]
    [ProducesResponseType(typeof(RespuestaApi<ActualizarClienteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ActualizarCliente(
        Guid idClientes,
        [FromBody] ActualizarClienteRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (request.IdClientes != idClientes)
            {
                return this.BadRequest("El ID de la ruta no coincide con el del body");
            }

            var usuarioAuditoria = User.Identity?.Name ?? "sistema";

            var resultado = await _actualizarCasoDeUso.EjecutarAsync(
                request,
                usuarioAuditoria,
                cancellationToken);

            if (resultado.EsFallido)
            {
                if (resultado.Errores.Any(e => e.Contains("No se encontró")))
                {
                    return this.NotFound("Cliente no encontrado", resultado.Errores);
                }
                return this.BadRequest("Error al actualizar cliente", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Cliente actualizado exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al actualizar cliente", ex);
            _logger.LogError(ex, "Error al actualizar cliente: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al actualizar cliente");
        }
    }

    /// <summary>
    /// Elimina (soft delete) un cliente
    /// </summary>
    [HttpDelete("{idClientes}")]
    [ProducesResponseType(typeof(RespuestaApi<EliminarClienteResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> EliminarCliente(
        Guid idClientes,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new EliminarClienteRequest(IdClientes: idClientes);

            var usuarioAuditoria = User.Identity?.Name ?? "sistema";

            var resultado = await _eliminarCasoDeUso.EjecutarAsync(
                request,
                usuarioAuditoria,
                cancellationToken);

            if (resultado.EsFallido)
            {
                if (resultado.Errores.Any(e => e.Contains("No se encontró")))
                {
                    return this.NotFound("Cliente no encontrado", resultado.Errores);
                }
                return this.BadRequest("Error al eliminar cliente", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Cliente eliminado exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al eliminar cliente", ex);
            _logger.LogError(ex, "Error al eliminar cliente: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al eliminar cliente");
        }
    }
}
