using Microsoft.AspNetCore.Mvc;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using System.Reflection;

namespace SaludSa.Catalogos.Api.PuntosFinales.Catalogo.v1;

/// <summary>
/// Controlador para gestión de catálogos de Affinity
/// </summary>
[ApiController]
[Route("api/catalogos/v1")]
[Produces("application/json")]
public class CatalogoControlador : ControllerBase
{
    private readonly PrecargarCatalogosCasoDeUso _precargarCatalogos;
    private readonly ObtenerCatalogoCasoDeUso _obtenerCatalogo;
    private readonly ILogger<CatalogoControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;

    public CatalogoControlador(
        PrecargarCatalogosCasoDeUso precargarCatalogos,
        ObtenerCatalogoCasoDeUso obtenerCatalogo,
        ILogger<CatalogoControlador> logger,
        ILoggerPort loggerEventGrid)
    {
        _precargarCatalogos = precargarCatalogos;
        _obtenerCatalogo = obtenerCatalogo;
        _logger = logger;
        _loggerEventGrid = loggerEventGrid;
    }

    /// <summary>
    /// Precargar TODOS los catálogos de Affinity en Redis de forma automática.
    /// Precarga planes para todos los sponsors activos y zonificación para todas las empresas activas.
    /// </summary>
    [HttpPost("precargar")]
    [ProducesResponseType(typeof(RespuestaApi<PrecargarCatalogosDto>), 200)]
    [ProducesResponseType(typeof(RespuestaApi), 500)]
    public async Task<IActionResult> PrecargarCatalogos(
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Iniciando precarga COMPLETA de catálogos");

            _loggerEventGrid.Info("Iniciando precarga COMPLETA de catálogos de Affinity", new Dictionary<string, string>
            {
                { "Servicio", Assembly.GetEntryAssembly()?.GetName().Name ?? "Catalogos" },
                { "Endpoint", HttpContext.Request.Path.Value ?? "" }
            });

            var resultado = await _precargarCatalogos.EjecutarAsync(cancellationToken);

            _loggerEventGrid.Info($"Catálogos precargados exitosamente: {resultado.CatalogosActualizados}");

            return Ok(RespuestaApi<PrecargarCatalogosDto>.Exito(
                resultado,
                $"Precarga completada: {resultado.CatalogosActualizados} catálogos actualizados"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al precargar catálogos");
            _loggerEventGrid.Error($"Error en precarga: {ex.Message}", ex);

            return StatusCode(500, RespuestaApi.Error(
                500,
                "Error al precargar catálogos de Affinity",
                ex.Message
            ));
        }
    }

    /// <summary>
    /// Obtener cualquier catálogo desde caché de forma dinámica
    /// </summary>
    /// <param name="tipoCatalogo">Tipo: provincias, generos, tiposIdentificacion, empresas, estructurasPyme, partesPyme, materialesPyme, aceptacionesPyme, tiposCuenta, periodicidadesPago, ciudades, planes, zonificacion</param>
    /// <param name="id">ID opcional para catálogos que requieren filtro (ciudades por provincia, planes por sponsor, zonificacion por empresa)</param>
    [HttpGet("catalogo/{tipoCatalogo}/{id?}")]
    [ProducesResponseType(typeof(RespuestaApi<object>), 200)]
    [ProducesResponseType(typeof(RespuestaApi), 400)]
    [ProducesResponseType(typeof(RespuestaApi), 404)]
    public async Task<IActionResult> ObtenerCatalogoDinamico(
        string tipoCatalogo,
        long? id = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Diccionario de catálogos válidos y sus tipos
            var catalogosValidos = new Dictionary<string, Type>
            {
                { "provincias", typeof(List<Provincia>) },
                { "generos", typeof(List<Genero>) },
                { "tiposIdentificacion", typeof(List<TipoIdentificacion>) },
                { "empresas", typeof(List<Empresa>) },
                { "estructurasPyme", typeof(List<EstructuraPyme>) },
                { "partesPyme", typeof(List<PartePyme>) },
                { "materialesPyme", typeof(List<MaterialPyme>) },
                { "aceptacionesPyme", typeof(List<AceptacionPyme>) },
                { "tiposCuenta", typeof(List<TipoCuenta>) },
                { "periodicidadesPago", typeof(List<PeriodicidadPago>) },
                { "ciudades", typeof(List<Ciudad>) },
                { "planes", typeof(List<PlanProducto>) },
                { "zonificacion", typeof(List<Zona>) }
            };

            // Validar tipo de catálogo
            if (!catalogosValidos.ContainsKey(tipoCatalogo))
            {
                _loggerEventGrid.Warning($"Intento de acceso a catálogo inválido: {tipoCatalogo}", new Dictionary<string, string>
                {
                    { "Servicio", Assembly.GetEntryAssembly()?.GetName().Name ?? "Catalogos" },
                    { "Endpoint", HttpContext.Request.Path.Value ?? "" },
                    { "TipoCatalogo", tipoCatalogo }
                });

                return BadRequest(RespuestaApi.Error(
                    400,
                    "Tipo de catálogo no válido",
                    $"Los catálogos válidos son: {string.Join(", ", catalogosValidos.Keys)}"
                ));
            }

            // Construir clave según si tiene ID o no
            string clave;
            if (id.HasValue)
            {
                // Catálogos que requieren ID
                clave = tipoCatalogo switch
                {
                    "ciudades" => $"ciudades:{id.Value}",
                    "planes" => $"planes:{id.Value}",
                    "zonificacion" => $"zonificacion:{id.Value}",
                    _ => tipoCatalogo
                };
            }
            else
            {
                // Validar que catálogos específicos tengan ID
                if (tipoCatalogo is "ciudades" or "planes" or "zonificacion")
                {
                    _loggerEventGrid.Warning($"Catálogo {tipoCatalogo} requiere ID pero no se proporcionó", new Dictionary<string, string>
                    {
                        { "Servicio", Assembly.GetEntryAssembly()?.GetName().Name ?? "Catalogos" },
                        { "Endpoint", HttpContext.Request.Path.Value ?? "" },
                        { "TipoCatalogo", tipoCatalogo }
                    });

                    return BadRequest(RespuestaApi.Error(
                        400,
                        "Este catálogo requiere un ID",
                        $"Uso correcto: GET /api/catalogos/v1/catalogo/{tipoCatalogo}/{{id}}"
                    ));
                }
                clave = tipoCatalogo;
            }

            _logger.LogInformation("Obteniendo catálogo dinámico: {TipoCatalogo}, ID: {Id}, Clave: {Clave}",
                tipoCatalogo, id, clave);

            _loggerEventGrid.Info($"Consultando catálogo: {tipoCatalogo}" + (id.HasValue ? $" (ID: {id})" : ""), new Dictionary<string, string>
            {
                { "Servicio", Assembly.GetEntryAssembly()?.GetName().Name ?? "Catalogos" },
                { "Endpoint", HttpContext.Request.Path.Value ?? "" },
                { "TipoCatalogo", tipoCatalogo },
                { "ID", id?.ToString() ?? "N/A" }
            });

            // Obtener datos usando reflexión para el tipo genérico
            var tipo = catalogosValidos[tipoCatalogo];
            var metodo = typeof(ObtenerCatalogoCasoDeUso)
                .GetMethod(nameof(ObtenerCatalogoCasoDeUso.EjecutarAsync))
                ?.MakeGenericMethod(tipo);

            if (metodo == null)
            {
                _loggerEventGrid.Error("Error al obtener método genérico por reflexión", null, new Dictionary<string, string>
                {
                    { "TipoCatalogo", tipoCatalogo }
                });
                return StatusCode(500, RespuestaApi.Error(500, "Error interno al procesar solicitud"));
            }

            var tarea = metodo.Invoke(_obtenerCatalogo, new object[] { clave, cancellationToken });
            var datos = await (dynamic)tarea!;

            if (datos == null)
            {
                var mensaje = id.HasValue
                    ? $"{tipoCatalogo} con ID {id} no encontrado en caché"
                    : $"{tipoCatalogo} no encontrado en caché";

                _loggerEventGrid.Warning($"Catálogo no encontrado en caché: {tipoCatalogo}" + (id.HasValue ? $" (ID: {id})" : ""), new Dictionary<string, string>
                {
                    { "TipoCatalogo", tipoCatalogo },
                    { "ID", id?.ToString() ?? "N/A" }
                });

                return NotFound(RespuestaApi.Error(404, mensaje, "Ejecuta POST /precargar primero"));
            }

            var mensajeExito = id.HasValue
                ? $"{tipoCatalogo} con ID {id} obtenidos desde caché"
                : $"{tipoCatalogo} obtenidos desde caché";

            _loggerEventGrid.Info($"Catálogo {tipoCatalogo} obtenido exitosamente" + (id.HasValue ? $" (ID: {id})" : ""));

            return Ok(RespuestaApi<object>.Exito(datos, mensajeExito));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener catálogo dinámico: {TipoCatalogo}, ID: {Id}",
                tipoCatalogo, id);

            _loggerEventGrid.Error($"Error al obtener catálogo {tipoCatalogo}: {ex.Message}", ex, new Dictionary<string, string>
            {
                { "TipoCatalogo", tipoCatalogo },
                { "ID", id?.ToString() ?? "N/A" }
            });

            return StatusCode(500, RespuestaApi.Error(
                500,
                "Error al obtener catálogo",
                ex.Message
            ));
        }
    }
}


