using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.helpers;

/// <summary>
/// Helper genérico para consultas con paginación opcional
/// Elimina duplicación de código entre casos de uso similares
/// </summary>
public static class ConsultarConPaginacionHelper
{
    /// <summary>
    /// Ejecuta una consulta con paginación opcional
    /// </summary>
    /// <typeparam name="TEntity">Tipo de entidad del dominio</typeparam>
    /// <typeparam name="TDto">Tipo de DTO de respuesta</typeparam>
    /// <typeparam name="TFiltros">Tipo de filtros del repositorio</typeparam>
    /// <param name="filtros">Filtros para la consulta</param>
    /// <param name="pagina">Número de página (opcional)</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional)</param>
    /// <param name="consultarPaginado">Función para consulta paginada</param>
    /// <param name="consultarTodos">Función para consulta sin paginación</param>
    /// <param name="mapearADto">Función para mapear entidad a DTO</param>
    /// <param name="logger">Logger para errores</param>
    /// <param name="nombreEntidad">Nombre de la entidad para mensajes de error</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta con datos paginados o sin paginación</returns>
    public static async Task<RespuestaConsultaRepositorio<TDto>> EjecutarConsultaAsync<TEntity, TDto, TFiltros>(
        TFiltros filtros,
        int? pagina,
        int? tamanoPagina,
        Func<TFiltros, int, int, CancellationToken, Task<(List<TEntity> Datos, int TotalRegistros)>> consultarPaginado,
        Func<TFiltros, CancellationToken, Task<List<TEntity>>> consultarTodos,
        Func<TEntity, TDto> mapearADto,
        ILoggerPort logger,
        string nombreEntidad,
        CancellationToken cancellationToken = default)
    {
        try
        {
            RespuestaConsultaRepositorio<TDto> respuestaRepositorio;

            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                // Consulta paginada
                var (entidades, totalRegistros) = await consultarPaginado(
                    filtros,
                    pagina.Value,
                    tamanoPagina.Value,
                    cancellationToken);

                var dtos = entidades.Select(mapearADto).ToList();

                respuestaRepositorio = RespuestaConsultaRepositorio<TDto>.ConPaginacion(
                    datos: dtos,
                    totalRegistros: totalRegistros,
                    pagina: pagina.Value,
                    tamanoPagina: tamanoPagina.Value);
            }
            else
            {
                // Consulta sin paginación (todos los registros)
                var entidades = await consultarTodos(filtros, cancellationToken);

                var dtos = entidades.Select(mapearADto).ToList();

                respuestaRepositorio = RespuestaConsultaRepositorio<TDto>.SinPaginacion(dtos);
            }

            return respuestaRepositorio;
        }
        catch (Exception ex)
        {
            logger.Error(
                $"Error al consultar {nombreEntidad}",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }
}
