using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Menu.Core.Aplicacion.DTOs;
using SaludSa.Menu.Core.Puertos.Entrada;

namespace SaludSa.Menu.Api.PuntosFinales.Menu.v1;

/// <summary>
/// Controlador para operaciones de menú
/// </summary>
[ApiController]
[Route("api/menu/v1")]
[Produces("application/json")]
public class MenuControlador : ControllerBase
{
    private readonly IObtenerMenuCompletoServicio _obtenerMenuCompletoServicio;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del controlador
    /// </summary>
    /// <param name="obtenerMenuCompletoServicio">Servicio para obtener el menú completo</param>
    /// <param name="loggerEventGrid">Logger para registro de excepciones</param>
    public MenuControlador(
        IObtenerMenuCompletoServicio obtenerMenuCompletoServicio,
        ILoggerPort loggerEventGrid)
    {
        _obtenerMenuCompletoServicio = obtenerMenuCompletoServicio ?? throw new ArgumentNullException(nameof(obtenerMenuCompletoServicio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Obtiene el menú completo con estructura jerárquica recursiva.
    /// Retorna todos los componentes UI activos y visibles organizados en una estructura de árbol.
    /// </summary>
    /// <remarks>
    /// Este endpoint retorna el menú completo del sistema con todos los componentes UI organizados jerárquicamente.
    /// La estructura es recursiva, permitiendo componentes anidados a cualquier nivel.
    /// Solo se incluyen componentes activos y visibles.
    /// </remarks>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>
    /// Respuesta con código 200 OK que incluye:
    /// - success: true
    /// - statusCode: 200
    /// - message: "Menú obtenido exitosamente"
    /// - data: Lista de MenuItemDto con estructura jerárquica recursiva. Cada MenuItemDto contiene:
    ///   - Id (Guid): ID único del componente
    ///   - Codigo (string): Código identificador del componente
    ///   - Label (string): Etiqueta/nombre del componente
    ///   - Icon (string?): Icono del componente (opcional)
    ///   - Route (string?): Ruta del componente (opcional)
    ///   - Orden (int): Orden de visualización
    ///   - EsVisible (bool): Indica si el componente es visible
    ///   - Children (List&lt;MenuItemDto&gt;): Lista recursiva de componentes hijos (puede estar vacía)
    /// - errors: null
    /// </returns>
    /// <response code="200">Menú obtenido exitosamente. Retorna RespuestaApi con lista de MenuItemDto en formato jerárquico recursivo.</response>
    /// <response code="500">Error interno del servidor. Retorna RespuestaApi con:
    /// - success: false
    /// - statusCode: 500
    /// - message: "Error al obtener el menú completo"
    /// - data: null
    /// - errors: Lista con detalles del error
    /// </response>
    [HttpGet("menu")]
    [ProducesResponseType(typeof(RespuestaApi<List<MenuItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObtenerMenuCompleto(CancellationToken cancellationToken)
    {
        try
        {
            var menu = await _obtenerMenuCompletoServicio.ObtenerMenuCompletoAsync(cancellationToken);

            return this.Ok(menu, "Menú obtenido exitosamente");
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener menu completo", ex);
            return this.ErrorDesdeExcepcion(ex, "Error al obtener el menú completo");
        }
    }
}

