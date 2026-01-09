using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos.CasosDeUso;

namespace SaludSa.Ventas.Api.PuntosFinales.Cliente.v1;

/// <summary>
/// Controlador para gestión CRUD de contactos
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/ventas/v1/clientes/{idClientes}/contactos")]
[Produces("application/json")]
public class ContactoControlador : ControllerBase
{
    private readonly ILogger<ContactoControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IAuditoriaPort _auditoria;
    private readonly ConsultarContactosCasoDeUso _consultarCasoDeUso;
    private readonly ObtenerContactoCasoDeUso _obtenerCasoDeUso;
    private readonly CrearContactoCasoDeUso _crearCasoDeUso;
    private readonly ActualizarContactoCasoDeUso _actualizarCasoDeUso;
    private readonly EliminarContactoCasoDeUso _eliminarCasoDeUso;

    public ContactoControlador(
        ILogger<ContactoControlador> logger,
        ILoggerPort loggerEventGrid,
        IAuditoriaPort auditoria,
        ConsultarContactosCasoDeUso consultarCasoDeUso,
        ObtenerContactoCasoDeUso obtenerCasoDeUso,
        CrearContactoCasoDeUso crearCasoDeUso,
        ActualizarContactoCasoDeUso actualizarCasoDeUso,
        EliminarContactoCasoDeUso eliminarCasoDeUso)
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
    /// Consulta contactos de un cliente con filtros opcionales y paginación opcional
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<ContactoDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<ContactoDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ConsultarContactos(
        Guid idClientes,
        [FromQuery] ConsultarContactosRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _loggerEventGrid.Info("Consulta de contactos", new Dictionary<string, string>
            {
                { "Accion", "ConsultarContactos" },
                { "IdClientes", idClientes.ToString() },
                { "Paginada", (pagina.HasValue && tamanoPagina.HasValue).ToString() }
            });

            var respuestaRepositorio = await _consultarCasoDeUso.EjecutarAsync(
                idClientes,
                request,
                pagina,
                tamanoPagina,
                cancellationToken);

            return this.RespuestaDesdeRepositorio(respuestaRepositorio, "Consulta completada exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al consultar contactos", ex);
            _logger.LogError(ex, "Error al consultar contactos: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al consultar contactos");
        }
    }

    /// <summary>
    /// Obtiene un contacto por su ID
    /// </summary>
    [HttpGet("{idContactos}")]
    [ProducesResponseType(typeof(RespuestaApi<ObtenerContactoResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerContacto(
        Guid idClientes,
        Guid idContactos,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ObtenerContactoRequest(IdContactos: idContactos);
            var resultado = await _obtenerCasoDeUso.EjecutarAsync(request, cancellationToken);

            if (resultado.EsFallido)
            {
                return this.NotFound("Contacto no encontrado", resultado.Errores);
            }

            // Validar que el contacto pertenezca al cliente
            if (resultado.Valor.Contacto.IdClientes != idClientes)
            {
                return this.NotFound("Contacto no encontrado para el cliente especificado");
            }

            return this.Ok(resultado.Valor, "Contacto obtenido exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener contacto", ex);
            _logger.LogError(ex, "Error al obtener contacto: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al obtener contacto");
        }
    }

    /// <summary>
    /// Crea un nuevo contacto
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(RespuestaApi<CrearContactoResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CrearContacto(
        Guid idClientes,
        [FromBody] CrearContactoRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (request.IdClientes != idClientes)
            {
                return this.BadRequest("El ID del cliente en la ruta no coincide con el del body");
            }

            _loggerEventGrid.Info("Creación de contacto", new Dictionary<string, string>
            {
                { "Accion", "CrearContacto" },
                { "IdClientes", idClientes.ToString() }
            });

            var usuarioAuditoria = User.Identity?.Name ?? "sistema";

            var resultado = await _crearCasoDeUso.EjecutarAsync(
                request,
                usuarioAuditoria,
                cancellationToken);

            if (resultado.EsFallido)
            {
                return this.BadRequest("Error al crear contacto", resultado.Errores);
            }

            return this.Created(resultado.Valor, "Contacto creado exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al crear contacto", ex);
            _logger.LogError(ex, "Error al crear contacto: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al crear contacto");
        }
    }

    /// <summary>
    /// Actualiza un contacto existente
    /// </summary>
    [HttpPut("{idContactos}")]
    [ProducesResponseType(typeof(RespuestaApi<ActualizarContactoResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ActualizarContacto(
        Guid idClientes,
        Guid idContactos,
        [FromBody] ActualizarContactoRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (request.IdContactos != idContactos)
            {
                return this.BadRequest("El ID del contacto en la ruta no coincide con el del body");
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
                    return this.NotFound("Contacto no encontrado", resultado.Errores);
                }
                return this.BadRequest("Error al actualizar contacto", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Contacto actualizado exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al actualizar contacto", ex);
            _logger.LogError(ex, "Error al actualizar contacto: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al actualizar contacto");
        }
    }

    /// <summary>
    /// Elimina (soft delete) un contacto
    /// </summary>
    [HttpDelete("{idContactos}")]
    [ProducesResponseType(typeof(RespuestaApi<EliminarContactoResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> EliminarContacto(
        Guid idClientes,
        Guid idContactos,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new EliminarContactoRequest(IdContactos: idContactos);

            var usuarioAuditoria = User.Identity?.Name ?? "sistema";

            var resultado = await _eliminarCasoDeUso.EjecutarAsync(
                request,
                usuarioAuditoria,
                cancellationToken);

            if (resultado.EsFallido)
            {
                if (resultado.Errores.Any(e => e.Contains("No se encontró")))
                {
                    return this.NotFound("Contacto no encontrado", resultado.Errores);
                }
                return this.BadRequest("Error al eliminar contacto", resultado.Errores);
            }

            return this.Ok(resultado.Valor, "Contacto eliminado exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al eliminar contacto", ex);
            _logger.LogError(ex, "Error al eliminar contacto: {Mensaje}", ex.Message);
            return this.ErrorDesdeExcepcion(ex, "Error al eliminar contacto");
        }
    }
}
