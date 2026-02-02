using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Perfil.Core.Aplicacion.Contratos;
using SaludSa.Perfil.Core.Puertos;

namespace SaludSa.Perfil.Core.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para buscar perfiles del sistema con filtros avanzados (nombre y estado activo) y paginación opcional
/// </summary>
public class BuscarPerfilesCasoDeUso
{
    private readonly IRepositorioPerfil _repositorio;
    private readonly ILogger<BuscarPerfilesCasoDeUso> _logger;

    /// <summary>
    /// Constructor del caso de uso
    /// </summary>
    /// <param name="repositorio">Repositorio para operaciones de perfil</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public BuscarPerfilesCasoDeUso(
        IRepositorioPerfil repositorio,
        ILogger<BuscarPerfilesCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Ejecuta la búsqueda de perfiles con filtros avanzados. Determina automáticamente si debe ser paginada o no
    /// basado en los parámetros opcionales de paginación.
    /// </summary>
    /// <param name="idCompania">Filtro opcional por ID de compañía</param>
    /// <param name="nombre">Filtro opcional por nombre de perfil (búsqueda parcial)</param>
    /// <param name="esActivo">Filtro opcional por estado activo (true = activos, false = inactivos, null = todos)</param>
    /// <param name="pagina">Página solicitada (opcional, null si no hay paginación)</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional, null si no hay paginación)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>RespuestaConsultaRepositorio que encapsula todos los datos necesarios para construir la respuesta API</returns>
    public async Task<RespuestaConsultaRepositorio<PerfilItemDto>> EjecutarAsync(
        Guid? idCompania = null,
        string? nombre = null,
        bool? esActivo = null,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            RespuestaConsultaRepositorio<PerfilItemDto> respuestaRepositorio;

            // Determinar si es consulta paginada o no
            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    var paginaVal = pagina.Value;
                    var tamanoPaginaVal = tamanoPagina.Value;
                    _logger.LogInformation(
                        "Ejecutando búsqueda CON paginación - IdCompania: {IdCompania}, Nombre: {Nombre}, EsActivo: {EsActivo}, Página: {Pagina}, Tamaño: {TamanoPagina}",
                        idCompania, nombre, esActivo, paginaVal, tamanoPaginaVal);
                }

                var (datos, totalRegistros) = await _repositorio.BuscarPerfilesAsync(
                    idCompania,
                    nombre,
                    esActivo,
                    pagina.Value,
                    tamanoPagina.Value,
                    cancellationToken);

                respuestaRepositorio = RespuestaConsultaRepositorio<PerfilItemDto>.ConPaginacion(
                    datos: datos,
                    totalRegistros: totalRegistros,
                    pagina: pagina.Value,
                    tamanoPagina: tamanoPagina.Value
                );

                if (_logger.IsEnabled(LogLevel.Information))
                {
                    var paginaVal = pagina.Value;
                    _logger.LogInformation(
                        "Búsqueda completada CON paginación - Total registros: {Total}, Página: {Pagina}",
                        totalRegistros, paginaVal);
                }
            }
            else
            {
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    _logger.LogInformation("Ejecutando búsqueda SIN paginación - IdCompania: {IdCompania}, Nombre: {Nombre}, EsActivo: {EsActivo}",
                        idCompania, nombre, esActivo);
                }

                var datos = await _repositorio.BuscarTodosLosPerfilesAsync(idCompania, nombre, esActivo, cancellationToken);

                respuestaRepositorio = RespuestaConsultaRepositorio<PerfilItemDto>.SinPaginacion(datos);

                if (_logger.IsEnabled(LogLevel.Information))
                {
                    var total = datos.Count;
                    _logger.LogInformation(
                        "Búsqueda completada SIN paginación - Total registros: {Total}",
                        total);
                }
            }

            // Retornar la respuesta del repositorio encapsulada
            // El helper en el controlador construirá la respuesta API apropiada
            return respuestaRepositorio;
        }
        catch (Exception ex)
        {
            var mensaje = ex.Message;
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Error al buscar perfiles: {Mensaje}", mensaje);
            }
            throw;
        }
    }
}

