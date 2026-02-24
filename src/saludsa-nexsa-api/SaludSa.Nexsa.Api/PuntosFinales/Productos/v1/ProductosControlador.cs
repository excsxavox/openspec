using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Filtros;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Nexsa.Core.Aplicacion.CasosDeUso;
using SaludSa.Nexsa.Core.Aplicacion.Contratos;

namespace SaludSa.Nexsa.Api.PuntosFinales.Productos.v1;

/// <summary>
/// Controlador para listar, crear, modificar y eliminar productos.
/// Incluye listado dinámico con paginación y filtros.
/// </summary>
[ApiController]
[ValidarPaginacion]
[Route("api/nexsa/v1/productos")]
[Produces("application/json")]
public class ProductosControlador : ControllerBase
{
    private const string MensajeProductoCreado = "Producto creado correctamente.";
    private const string MensajeProductoActualizado = "Producto actualizado correctamente.";
    private const string MensajeProductoEliminado = "Producto eliminado correctamente.";
    private const string MensajeProductoNoEncontrado = "Producto no encontrado.";
    private const string MensajeErrorValidacion = "Error de validación.";

    private readonly ListarProductosCasoDeUso _listarProductosCasoDeUso;
    private readonly CrearProductoCasoDeUso _crearProductoCasoDeUso;
    private readonly ActualizarProductoCasoDeUso _actualizarProductoCasoDeUso;
    private readonly EliminarProductoCasoDeUso _eliminarProductoCasoDeUso;
    private readonly ObtenerProductoPorIdCasoDeUso _obtenerProductoPorIdCasoDeUso;

    /// <summary>
    /// Inicializa el controlador.
    /// </summary>
    public ProductosControlador(
        ListarProductosCasoDeUso listarProductosCasoDeUso,
        CrearProductoCasoDeUso crearProductoCasoDeUso,
        ActualizarProductoCasoDeUso actualizarProductoCasoDeUso,
        EliminarProductoCasoDeUso eliminarProductoCasoDeUso,
        ObtenerProductoPorIdCasoDeUso obtenerProductoPorIdCasoDeUso)
    {
        _listarProductosCasoDeUso = listarProductosCasoDeUso ?? throw new ArgumentNullException(nameof(listarProductosCasoDeUso));
        _crearProductoCasoDeUso = crearProductoCasoDeUso ?? throw new ArgumentNullException(nameof(crearProductoCasoDeUso));
        _actualizarProductoCasoDeUso = actualizarProductoCasoDeUso ?? throw new ArgumentNullException(nameof(actualizarProductoCasoDeUso));
        _eliminarProductoCasoDeUso = eliminarProductoCasoDeUso ?? throw new ArgumentNullException(nameof(eliminarProductoCasoDeUso));
        _obtenerProductoPorIdCasoDeUso = obtenerProductoPorIdCasoDeUso ?? throw new ArgumentNullException(nameof(obtenerProductoPorIdCasoDeUso));
    }

    /// <summary>
    /// Lista productos con filtros dinámicos y paginación opcional.
    /// </summary>
    /// <param name="request">Filtros (IdProducto, Nombre, Codigo, PrecioMinimo, PrecioMaximo, SoloActivos).</param>
    /// <param name="pagina">Página (opcional; si se envía, tamanoPagina es requerido).</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    [HttpGet]
    [ProducesResponseType(typeof(RespuestaApi<DatosPaginados<ProductoDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi<List<ProductoDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(
        [FromQuery] ConsultarProductosRequest request,
        [FromQuery] int? pagina = null,
        [FromQuery] int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        var respuesta = await _listarProductosCasoDeUso.EjecutarAsync(request, pagina, tamanoPagina, cancellationToken);
        return this.RespuestaDesdeRepositorio(respuesta);
    }

    /// <summary>
    /// Obtiene un producto por su identificador.
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(RespuestaApi<ProductoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerPorId(Guid id, CancellationToken cancellationToken = default)
    {
        var producto = await _obtenerProductoPorIdCasoDeUso.EjecutarAsync(id, cancellationToken);
        if (producto == null)
        {
            return this.NotFound(MensajeProductoNoEncontrado);
        }

        return this.Ok(producto);
    }

    /// <summary>
    /// Crea un nuevo producto.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(RespuestaApi<ProductoDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Crear(
        [FromBody] CrearProductoSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var usuario = ObtenerUsuarioAuditoria();
            var creado = await _crearProductoCasoDeUso.EjecutarAsync(solicitud, usuario, cancellationToken);
            return this.Created(creado, MensajeProductoCreado);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return this.BadRequest(MensajeErrorValidacion, ex.Message);
        }
    }

    /// <summary>
    /// Actualiza un producto existente.
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(RespuestaApi<ProductoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Actualizar(
        Guid id,
        [FromBody] ActualizarProductoSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var usuario = ObtenerUsuarioAuditoria();
            var actualizado = await _actualizarProductoCasoDeUso.EjecutarAsync(id, solicitud, usuario, cancellationToken);
            return this.Ok(actualizado, MensajeProductoActualizado);
        }
        catch (EntidadNoEncontradaException)
        {
            return this.NotFound(MensajeProductoNoEncontrado);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return this.BadRequest(MensajeErrorValidacion, ex.Message);
        }
    }

    /// <summary>
    /// Elimina (soft delete) un producto.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Eliminar(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            var usuario = ObtenerUsuarioAuditoria();
            await _eliminarProductoCasoDeUso.EjecutarAsync(id, usuario, cancellationToken);
            return this.Ok(MensajeProductoEliminado);
        }
        catch (EntidadNoEncontradaException)
        {
            return this.NotFound(MensajeProductoNoEncontrado);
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
