using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Nexsa.Core.Aplicacion.CasosDeUso;
using SaludSa.Nexsa.Core.Aplicacion.Contratos;

namespace SaludSa.Nexsa.Api.PuntosFinales.Transacciones.v1;

/// <summary>
/// Controlador para listar, crear, modificar y eliminar transacciones.
/// Incluye listado dinámico con paginación y filtros.
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/nexsa/v1/transacciones")]
[Produces("application/json")]
public class TransaccionesControlador : ControllerBase
{
    private const string MensajeTransaccionCreada = "Transacción creada correctamente.";
    private const string MensajeTransaccionActualizada = "Transacción actualizada correctamente.";
    private const string MensajeTransaccionEliminada = "Transacción eliminada correctamente.";
    private const string MensajeTransaccionNoEncontrada = "Transacción no encontrada.";
    private const string MensajeErrorValidacion = "Error de validación.";

    private readonly ListarTransaccionesCasoDeUso _listarTransaccionesCasoDeUso;
    private readonly CrearTransaccionCasoDeUso _crearTransaccionCasoDeUso;
    private readonly ActualizarTransaccionCasoDeUso _actualizarTransaccionCasoDeUso;
    private readonly EliminarTransaccionCasoDeUso _eliminarTransaccionCasoDeUso;
    private readonly ObtenerTransaccionPorIdCasoDeUso _obtenerTransaccionPorIdCasoDeUso;

    /// <summary>
    /// Inicializa el controlador.
    /// </summary>
    public TransaccionesControlador(
        ListarTransaccionesCasoDeUso listarTransaccionesCasoDeUso,
        CrearTransaccionCasoDeUso crearTransaccionCasoDeUso,
        ActualizarTransaccionCasoDeUso actualizarTransaccionCasoDeUso,
        EliminarTransaccionCasoDeUso eliminarTransaccionCasoDeUso,
        ObtenerTransaccionPorIdCasoDeUso obtenerTransaccionPorIdCasoDeUso)
    {
        _listarTransaccionesCasoDeUso = listarTransaccionesCasoDeUso ?? throw new ArgumentNullException(nameof(listarTransaccionesCasoDeUso));
        _crearTransaccionCasoDeUso = crearTransaccionCasoDeUso ?? throw new ArgumentNullException(nameof(crearTransaccionCasoDeUso));
        _actualizarTransaccionCasoDeUso = actualizarTransaccionCasoDeUso ?? throw new ArgumentNullException(nameof(actualizarTransaccionCasoDeUso));
        _eliminarTransaccionCasoDeUso = eliminarTransaccionCasoDeUso ?? throw new ArgumentNullException(nameof(eliminarTransaccionCasoDeUso));
        _obtenerTransaccionPorIdCasoDeUso = obtenerTransaccionPorIdCasoDeUso ?? throw new ArgumentNullException(nameof(obtenerTransaccionPorIdCasoDeUso));
    }

    /// <summary>
    /// Lista transacciones con filtros dinámicos y paginación opcional.
    /// </summary>
    /// <param name="request">Filtros (IdTransaccion, IdProducto, MontoMinimo, MontoMaximo, Estado, FechaDesde, FechaHasta, SoloActivos).</param>
    /// <param name="pagina">Página (opcional).</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    [HttpGet]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<TransaccionDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<TransaccionDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(
        [FromQuery] ConsultarTransaccionesRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        var respuesta = await _listarTransaccionesCasoDeUso.EjecutarAsync(request, pagina, tamanoPagina, cancellationToken);
        return this.RespuestaDesdeRepositorio(respuesta);
    }

    /// <summary>
    /// Obtiene una transacción por su identificador.
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(RespuestaApi<TransaccionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerPorId(Guid id, CancellationToken cancellationToken = default)
    {
        var transaccion = await _obtenerTransaccionPorIdCasoDeUso.EjecutarAsync(id, cancellationToken);
        if (transaccion == null)
        {
            return this.NotFound(MensajeTransaccionNoEncontrada);
        }

        return this.Ok(transaccion);
    }

    /// <summary>
    /// Crea una nueva transacción.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(RespuestaApi<TransaccionDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Crear(
        [FromBody] CrearTransaccionSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var usuario = ObtenerUsuarioAuditoria();
            var creada = await _crearTransaccionCasoDeUso.EjecutarAsync(solicitud, usuario, cancellationToken);
            return this.Created(creada, MensajeTransaccionCreada);
        }
        catch (EntidadNoEncontradaException)
        {
            return this.NotFound("Producto no encontrado. No se puede crear la transacción.");
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return this.BadRequest(MensajeErrorValidacion, ex.Message);
        }
    }

    /// <summary>
    /// Actualiza una transacción existente.
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(RespuestaApi<TransaccionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Actualizar(
        Guid id,
        [FromBody] ActualizarTransaccionSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var usuario = ObtenerUsuarioAuditoria();
            var actualizada = await _actualizarTransaccionCasoDeUso.EjecutarAsync(id, solicitud, usuario, cancellationToken);
            return this.Ok(actualizada, MensajeTransaccionActualizada);
        }
        catch (EntidadNoEncontradaException)
        {
            return this.NotFound(MensajeTransaccionNoEncontrada);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return this.BadRequest(MensajeErrorValidacion, ex.Message);
        }
    }

    /// <summary>
    /// Elimina (soft delete) una transacción.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Eliminar(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            var usuario = ObtenerUsuarioAuditoria();
            await _eliminarTransaccionCasoDeUso.EjecutarAsync(id, usuario, cancellationToken);
            return this.Ok(MensajeTransaccionEliminada);
        }
        catch (EntidadNoEncontradaException)
        {
            return this.NotFound(MensajeTransaccionNoEncontrada);
        }
    }

    private string ObtenerUsuarioAuditoria()
    {
        try
        {
            return User.ObtenerIdUsuario().ToString();
        }
        catch (UnauthorizedAccessException)
        {
            return "sistema";
        }
    }
}
