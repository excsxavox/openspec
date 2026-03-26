using System.Diagnostics.CodeAnalysis;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Helper gen├®rico para consultas con paginaci├│n opcional
/// Elimina duplicaci├│n de c├│digo entre casos de uso similares
/// </summary>
public static class ConsultarConPaginacionHelper
{
    /// <summary>
    /// Configuraci├│n de la consulta con filtros y paginaci├│n
    /// </summary>
    public sealed class ConfiguracionConsulta<TFiltros>
    {
        public TFiltros Filtros { get; set; } = default!;
        public int? Pagina { get; set; }
        public int? TamanoPagina { get; set; }
    }

    /// <summary>
    /// Encapsula el par Entity/Dto para reducir par├ímetros gen├®ricos
    /// </summary>
    public sealed class ConsultaMapeable<TEntity, TDto>
    {
        public Func<TEntity, TDto> MapearADto { get; set; } = null!;
    }

    /// <summary>
    /// Funciones de consulta y mapeo
    /// TFiltros se usa para mantener type safety aunque no aparezca directamente en las propiedades
    /// </summary>
    [SuppressMessage(
        "Major Code Smell",
        "S2326:Unused type parameters should be removed",
        Justification = "TFiltros es necesario para mantener el type safety en el m├®todo EjecutarConsultaAsync y para la inferencia de tipos. Aunque no se use directamente en las propiedades de la clase, es requerido para el casting seguro de las funciones almacenadas como object.")]
    public sealed class FuncionesConsulta<TFiltros>
    {
        internal object ConsultarPaginado { get; set; } = null!;
        internal object ConsultarTodos { get; set; } = null!;
        internal object ConsultaMapeable { get; set; } = null!;
    }

    /// <summary>
    /// Factory para crear FuncionesConsulta con type safety
    /// </summary>
    public static class FuncionesConsultaFactory
    {
        public static FuncionesConsulta<TFiltros> Crear<TEntity, TDto, TFiltros>(
            Func<TFiltros, int, int, CancellationToken, Task<(List<TEntity> Datos, int TotalRegistros)>> consultarPaginado,
            Func<TFiltros, CancellationToken, Task<List<TEntity>>> consultarTodos,
            Func<TEntity, TDto> mapearADto)
        {
            return new FuncionesConsulta<TFiltros>
            {
                ConsultarPaginado = consultarPaginado,
                ConsultarTodos = consultarTodos,
                ConsultaMapeable = new ConsultaMapeable<TEntity, TDto> { MapearADto = mapearADto }
            };
        }
    }

    /// <summary>
    /// Contexto de logging para errores
    /// </summary>
    public sealed class LoggingContext
    {
        public ILoggerPort Logger { get; set; } = null!;
        public string NombreEntidad { get; set; } = string.Empty;
    }

    /// <summary>
    /// Ejecuta una consulta con paginaci├│n opcional
    /// </summary>
    /// <typeparam name="TEntity">Tipo de entidad del dominio</typeparam>
    /// <typeparam name="TDto">Tipo de DTO de respuesta</typeparam>
    /// <typeparam name="TFiltros">Tipo de filtros del repositorio</typeparam>
    /// <param name="configuracionConsulta">Configuraci├│n de filtros y paginaci├│n</param>
    /// <param name="funcionesConsulta">Funciones para consultar y mapear datos</param>
    /// <param name="loggingContext">Contexto de logging para errores</param>
    /// <param name="cancellationToken">Token de cancelaci├│n</param>
    /// <returns>Respuesta con datos paginados o sin paginaci├│n</returns>
    public static async Task<RespuestaConsultaRepositorio<TDto>> EjecutarConsultaAsync<TEntity, TDto, TFiltros>(
        ConfiguracionConsulta<TFiltros> configuracionConsulta,
        FuncionesConsulta<TFiltros> funcionesConsulta,
        LoggingContext loggingContext,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var consultarPaginado = (Func<TFiltros, int, int, CancellationToken, Task<(List<TEntity> Datos, int TotalRegistros)>>)funcionesConsulta.ConsultarPaginado;
            var consultarTodos = (Func<TFiltros, CancellationToken, Task<List<TEntity>>>)funcionesConsulta.ConsultarTodos;
            var consultaMapeable = (ConsultaMapeable<TEntity, TDto>)funcionesConsulta.ConsultaMapeable;

            RespuestaConsultaRepositorio<TDto> respuestaRepositorio;

            if (configuracionConsulta.Pagina.HasValue && configuracionConsulta.TamanoPagina.HasValue)
            {
                // Consulta paginada
                var (entidades, totalRegistros) = await consultarPaginado(
                    configuracionConsulta.Filtros,
                    configuracionConsulta.Pagina.Value,
                    configuracionConsulta.TamanoPagina.Value,
                    cancellationToken);

                var dtos = entidades.Select(consultaMapeable.MapearADto).ToList();

                respuestaRepositorio = RespuestaConsultaRepositorio<TDto>.ConPaginacion(
                    datos: dtos,
                    totalRegistros: totalRegistros,
                    pagina: configuracionConsulta.Pagina.Value,
                    tamanoPagina: configuracionConsulta.TamanoPagina.Value);
            }
            else
            {
                // Consulta sin paginaci├│n (todos los registros)
                var entidades = await consultarTodos(
                    configuracionConsulta.Filtros,
                    cancellationToken);

                var dtos = entidades.Select(consultaMapeable.MapearADto).ToList();

                respuestaRepositorio = RespuestaConsultaRepositorio<TDto>.SinPaginacion(dtos);
            }

            return respuestaRepositorio;
        }
        catch (Exception ex)
        {
            loggingContext.Logger.Error(
                $"Error al consultar {loggingContext.NombreEntidad}",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            throw;
        }
    }
}
