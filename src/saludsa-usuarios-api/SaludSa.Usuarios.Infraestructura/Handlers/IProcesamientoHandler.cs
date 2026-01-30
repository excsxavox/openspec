using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Infraestructura.Servicios;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Infraestructura.Handlers;

/// <summary>
/// Interface para handlers de procesamiento (Chain of Responsibility)
/// Maneja el flujo completo: validación de usuarios existentes y creación
/// </summary>
public interface IProcesamientoHandler
{
    /// <summary>
    /// Establece el siguiente handler en la cadena
    /// </summary>
    IProcesamientoHandler SetNext(IProcesamientoHandler handler);

    /// <summary>
    /// Procesa las filas y pasa al siguiente handler si es exitoso
    /// </summary>
    Task<ResultadoProcesamiento> ProcesarAsync(
        List<FilaCargaMasivaDto> filas,
        ContextoProcesamiento contexto,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Resultado del procesamiento de filas
/// </summary>
/// <param name="Exitoso">Indica si el procesamiento fue exitoso</param>
/// <param name="Errores">Lista de errores encontrados durante el procesamiento</param>
/// <param name="Mensaje">Mensaje descriptivo del resultado del procesamiento</param>
public record ResultadoProcesamiento(
    bool Exitoso,
    List<ErrorValidacionDto> Errores,
    string? Mensaje = null);

/// <summary>
/// Contexto compartido para el procesamiento de carga masiva
/// </summary>
/// <param name="IdCompania">ID de la compañía para la cual se está procesando la carga masiva</param>
/// <param name="Job">Job de carga masiva que se está procesando</param>
/// <param name="JobRepositorio">Repositorio para actualizar el estado del job</param>
/// <param name="ServiceBusService">Servicio para publicar eventos de progreso y finalización</param>
/// <param name="MapperService">Servicio para mapear filas del Excel a solicitudes de creación</param>
/// <param name="CrearUsuarioCasoDeUso">Caso de uso para crear usuarios</param>
/// <param name="UsuarioRepositorio">Repositorio para consultar usuarios existentes</param>
/// <param name="PasosProgreso">Lista de pasos de progreso del job</param>
/// <param name="Logger">Logger para registrar eventos del procesamiento</param>
/// <param name="FilasValidadas">Filas que pasaron todas las validaciones previas (opcional)</param>
public record ContextoProcesamiento(
    Guid IdCompania,
    BulkLoadJob Job,
    IBulkLoadJobRepositorio JobRepositorio,
    BulkLoadServiceBusService ServiceBusService,
    BulkLoadMapperService MapperService,
    CrearUsuarioCasoDeUso CrearUsuarioCasoDeUso,
    IUsuarioRepositorio UsuarioRepositorio,
    List<ProgresoPasoDto> PasosProgreso,
    ILogger Logger,
    List<FilaCargaMasivaDto>? FilasValidadas = null);

/// <summary>
/// Handler base abstracto para procesamiento
/// </summary>
public abstract class ProcesamientoHandlerBase : IProcesamientoHandler
{
    private IProcesamientoHandler? _nextHandler;

    /// <summary>
    /// Establece el siguiente handler en la cadena de responsabilidad
    /// </summary>
    /// <param name="handler">Handler siguiente en la cadena</param>
    /// <returns>El handler establecido para permitir encadenamiento</returns>
    public IProcesamientoHandler SetNext(IProcesamientoHandler handler)
    {
        _nextHandler = handler;
        return handler;
    }

    /// <summary>
    /// Procesa las filas y pasa al siguiente handler si el procesamiento es exitoso
    /// </summary>
    /// <param name="filas">Lista de filas a procesar</param>
    /// <param name="contexto">Contexto de procesamiento</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado del procesamiento</returns>
    public async Task<ResultadoProcesamiento> ProcesarAsync(
        List<FilaCargaMasivaDto> filas,
        ContextoProcesamiento contexto,
        CancellationToken cancellationToken = default)
    {
        // Ejecutar procesamiento específico del handler
        var resultado = await ProcesarEspecificoAsync(filas, contexto, cancellationToken);

        // Si el procesamiento falló, retornar inmediatamente sin pasar al siguiente handler
        if (!resultado.Exitoso)
        {
            if (contexto.Logger.IsEnabled(LogLevel.Warning))
            {
                contexto.Logger.LogWarning("Handler {HandlerType} falló. NO se ejecutará el siguiente handler. Errores: {Errores}",
                    GetType().Name, resultado.Errores.Count);
            }
            return resultado;
        }

        // Pasar al siguiente handler si existe
        if (_nextHandler != null)
        {
            if (contexto.Logger.IsEnabled(LogLevel.Information))
            {
                contexto.Logger.LogInformation("Handler {HandlerType} exitoso. Pasando al siguiente handler: {NextHandlerType}",
                    GetType().Name, _nextHandler.GetType().Name);
            }
            return await _nextHandler.ProcesarAsync(filas, contexto, cancellationToken);
        }

        // Si no hay más handlers y el procesamiento fue exitoso
        if (contexto.Logger.IsEnabled(LogLevel.Information))
        {
            contexto.Logger.LogInformation("Handler {HandlerType} exitoso. No hay más handlers en la cadena.",
                GetType().Name);
        }
        return resultado;
    }

    /// <summary>
    /// Método abstracto que cada handler debe implementar
    /// </summary>
    protected abstract Task<ResultadoProcesamiento> ProcesarEspecificoAsync(
        List<FilaCargaMasivaDto> filas,
        ContextoProcesamiento contexto,
        CancellationToken cancellationToken);

    /// <summary>
    /// Actualiza el progreso del job y publica el evento de progreso
    /// </summary>
    protected static async Task ActualizarProgresoAsync(
        ContextoProcesamiento contexto,
        int progreso,
        string mensaje,
        CancellationToken cancellationToken)
    {
        contexto.Job.Progreso = progreso;
        contexto.Job.Mensaje = mensaje;
        contexto.PasosProgreso.Add(new ProgresoPasoDto(progreso, mensaje, DateTime.UtcNow));
        await contexto.JobRepositorio.ActualizarAsync(contexto.Job, cancellationToken);
        await contexto.ServiceBusService.PublicarEventoProgresoAsync(
            new PublicarEventoProgresoRequest(
                contexto.Job.Id,
                contexto.Job.Estado.ToString(),
                progreso,
                contexto.Job.TotalFilas,
                contexto.Job.FilasExitosas,
                contexto.Job.FilasConErrores,
                mensaje,
                contexto.PasosProgreso),
            cancellationToken);
    }
}
