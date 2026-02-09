using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Aplicacion.DTOs;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Compartido.Infraestructura.Autorizacion;

/// <summary>
/// Servicio de validación de permisos que integra cache y gRPC
/// </summary>
public class ServicioValidacionPermisosCompartido
{
    private readonly IServicioCachePermisos _cachePermisos;
    private readonly IServicioValidacionPermisos _servicioValidacionPermisos;
    private readonly IServicioNormalizacionRutas _normalizacionRutas;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Constructor del servicio
    /// </summary>
    public ServicioValidacionPermisosCompartido(
        IServicioCachePermisos cachePermisos,
        IServicioValidacionPermisos servicioValidacionPermisos,
        IServicioNormalizacionRutas normalizacionRutas,
        ILoggerPort logger)
    {
        _cachePermisos = cachePermisos ?? throw new ArgumentNullException(nameof(cachePermisos));
        _servicioValidacionPermisos = servicioValidacionPermisos ?? throw new ArgumentNullException(nameof(servicioValidacionPermisos));
        _normalizacionRutas = normalizacionRutas ?? throw new ArgumentNullException(nameof(normalizacionRutas));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Valida si un usuario tiene permiso para acceder a una ruta API
    /// Primero consulta cache, si no existe consulta gRPC y cachea el resultado
    /// </summary>
    public async Task<ResultadoValidacionPermiso> ValidarPermisoAsync(
        Guid idUsuario,
        string rutaOriginal,
        string metodoHttp,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // 1. Normalizar ruta
            var rutaNormalizada = _normalizacionRutas.NormalizarRuta(rutaOriginal, metodoHttp);

            // 2. Consultar cache primero
            var resultadoCache = await _cachePermisos.ObtenerPermisoAsync(
                idUsuario,
                rutaNormalizada,
                cancellationToken);

            if (resultadoCache != null)
            {
                return new ResultadoValidacionPermiso
                {
                    Permitido = resultadoCache.Permitido,
                    Permiso = resultadoCache.Permiso,
                    Mensaje = resultadoCache.Mensaje
                };
            }

            // 3. Cache miss: consultar gRPC
            var resultado = await _servicioValidacionPermisos.ValidarPermisoAsync(
                idUsuario,
                rutaNormalizada,
                metodoHttp,
                cancellationToken);

            // 4. Cachear resultado (solo si fue exitoso)
            try
            {
                await _cachePermisos.GuardarPermisoAsync(
                    idUsuario,
                    rutaNormalizada,
                    resultado,
                    null, // Usar TTL por defecto
                    cancellationToken);
            }
            catch (Exception ex)
            {
                // No fallar si el cache falla, solo loguear
                _logger.Error(
                    $"Error al guardar permiso en cache para usuario {idUsuario} en ruta {rutaNormalizada}",
                    ex);
            }

            return resultado;
        }
        catch (Exception ex)
        {
            _logger.Error(
                $"Error al validar permiso para usuario {idUsuario} en ruta {rutaOriginal}",
                ex);
            
            return new ResultadoValidacionPermiso
            {
                Permitido = false,
                Permiso = null,
                Mensaje = "Error al validar permiso"
            };
        }
    }
}
