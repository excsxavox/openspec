using System.Text.Json;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Infraestructura.Servicios;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Infraestructura.Handlers;

/// <summary>
/// Handler que crea los usuarios en la base de datos
/// Este handler solo se ejecuta si no hay usuarios existentes (validado por el handler anterior)
/// </summary>
public class CrearUsuariosHandler : ProcesamientoHandlerBase
{
    protected override async Task<ResultadoProcesamiento> ProcesarEspecificoAsync(
        List<FilaCargaMasivaDto> filas,
        ContextoProcesamiento contexto,
        CancellationToken cancellationToken)
    {
        contexto.Logger.LogInformation("=== CREACIÓN DE USUARIOS HANDLER - INICIANDO ===");
        contexto.Logger.LogInformation("Este handler SOLO debe ejecutarse si NO hay usuarios existentes.");
        
        // IMPORTANTE: Usar solo las filas validadas, no todas las filas
        // Si no hay filas validadas especificadas, usar todas las filas (compatibilidad hacia atrás)
        var filasAProcesar = contexto.FilasValidadas ?? filas;

        LogInicioProcesamiento(contexto, filasAProcesar, filas);

        // Validación de seguridad: Si no hay filas validadas para procesar, retornar éxito vacío
        if (filasAProcesar.Count == 0)
        {
            contexto.Logger.LogWarning("No hay filas validadas para procesar. Saltando creación de usuarios.");
            return new ResultadoProcesamiento(true, new List<ErrorValidacionDto>(), "No hay filas validadas para procesar");
        }

        // Actualizar progreso inicial
        await ActualizarProgresoAsync(contexto, 50, 
            $"Procesando {filasAProcesar.Count} filas válidas...", 
            cancellationToken);

        var resultado = await ProcesarFilasAsync(filasAProcesar, contexto, cancellationToken);
        
        ConsolidarErrores(contexto, resultado.Errores);
        contexto.Job.FilasExitosas = resultado.UsuariosCreados;
        
        // Asegurar que el progreso se actualice al 90% después de procesar todas las filas
        // (por si acaso no se actualizó en la última iteración)
        if (contexto.Job.Progreso < 90)
        {
            await ActualizarProgresoAsync(contexto, 90, 
                $"Procesadas {filasAProcesar.Count} de {filasAProcesar.Count} filas", 
                cancellationToken);
        }
        
        var mensaje = resultado.Errores.Count > 0
            ? $"Proceso completado con errores. Exitosas: {resultado.UsuariosCreados}, Con errores: {resultado.Errores.Count}"
            : $"Proceso completado exitosamente. Usuarios creados: {resultado.UsuariosCreados}";

        return new ResultadoProcesamiento(resultado.Errores.Count == 0, resultado.Errores, mensaje);
    }

    private static void LogInicioProcesamiento(
        ContextoProcesamiento contexto,
        List<FilaCargaMasivaDto> filasAProcesar,
        List<FilaCargaMasivaDto> filas)
    {
        if (!contexto.Logger.IsEnabled(LogLevel.Information))
            return;

        contexto.Logger.LogInformation("=== CREACIÓN DE USUARIOS INICIADA ===");
        contexto.Logger.LogInformation("Total filas a procesar: {TotalFilas} (de {TotalFilasOriginales} filas originales)", 
            filasAProcesar.Count, filas.Count);
        
        if (filasAProcesar.Count != filas.Count)
        {
            contexto.Logger.LogInformation("Usando solo filas validadas para creación. Filas validadas: {FilasValidadas}, Filas totales: {FilasTotales}",
                filasAProcesar.Count, filas.Count);
        }
    }

    private static async Task<(int UsuariosCreados, List<ErrorValidacionDto> Errores)> ProcesarFilasAsync(
        List<FilaCargaMasivaDto> filasAProcesar,
        ContextoProcesamiento contexto,
        CancellationToken cancellationToken)
    {
        int usuariosCreados = 0;
        int procesadas = 0;
        var errores = new List<ErrorValidacionDto>();

        foreach (var fila in filasAProcesar)
        {
            var resultadoFila = await ProcesarFilaAsync(fila, contexto, cancellationToken);
            
            if (resultadoFila.Exitoso)
            {
                usuariosCreados++;
            }
            else
            {
                errores.AddRange(resultadoFila.Errores);
            }

            procesadas++;
            await ActualizarProgresoSiNecesarioAsync(
                procesadas, 
                filasAProcesar.Count, 
                usuariosCreados, 
                contexto, 
                cancellationToken);
        }

        return (usuariosCreados, errores);
    }

    private static async Task<(bool Exitoso, List<ErrorValidacionDto> Errores)> ProcesarFilaAsync(
        FilaCargaMasivaDto fila,
        ContextoProcesamiento contexto,
        CancellationToken cancellationToken)
    {
        try
        {
            var crearUsuarioRequest = await contexto.MapperService.MapearFilaAUsuarioAsync(
                fila, contexto.IdCompania, cancellationToken);

            if (crearUsuarioRequest == null)
            {
                return ManejarErrorMapeo(fila, contexto);
            }

            await contexto.CrearUsuarioCasoDeUso.EjecutarAsync(crearUsuarioRequest, cancellationToken);
            return (true, new List<ErrorValidacionDto>());
        }
        catch (Exception ex)
        {
            return ManejarErrorProcesamiento(fila, contexto, ex);
        }
    }

    private static (bool Exitoso, List<ErrorValidacionDto> Errores) ManejarErrorMapeo(
        FilaCargaMasivaDto fila,
        ContextoProcesamiento contexto)
    {
        contexto.Logger.LogWarning("No se pudo mapear la fila {Fila} a CrearUsuarioSolicitud", fila.NumeroFila);
        contexto.Job.FilasConErrores++;
        contexto.Job.FilasExitosas--;

        var errores = new List<ErrorValidacionDto>
        {
            new ErrorValidacionDto(fila.NumeroFila, "Mapeo", "No se pudo mapear la fila a CrearUsuarioSolicitud")
        };

        return (false, errores);
    }

    private static (bool Exitoso, List<ErrorValidacionDto> Errores) ManejarErrorProcesamiento(
        FilaCargaMasivaDto fila,
        ContextoProcesamiento contexto,
        Exception ex)
    {
        contexto.Logger.LogError(ex, "Error al procesar fila {Fila}: {Error}", fila.NumeroFila, ex.Message);
        contexto.Job.FilasConErrores++;
        contexto.Job.FilasExitosas--;

        var errores = new List<ErrorValidacionDto>
        {
            new ErrorValidacionDto(fila.NumeroFila, "Procesamiento", $"Error al crear usuario: {ex.Message}")
        };

        return (false, errores);
    }

    private static async Task ActualizarProgresoSiNecesarioAsync(
        int procesadas,
        int totalFilas,
        int usuariosCreados,
        ContextoProcesamiento contexto,
        CancellationToken cancellationToken)
    {
        var progreso = 50 + (int)((procesadas / (double)totalFilas) * 40);
        contexto.Job.Progreso = progreso;
        contexto.Job.FilasExitosas = usuariosCreados;

        // Actualizar progreso cada 10 filas o cuando se procesa la última fila
        if (procesadas % 10 == 0 || procesadas == totalFilas)
        {
            var mensajeProgreso = $"Procesadas {procesadas} de {totalFilas} filas";
            contexto.PasosProgreso.Add(new ProgresoPasoDto(contexto.Job.Progreso, mensajeProgreso, DateTime.UtcNow));
            
            if (contexto.Logger.IsEnabled(LogLevel.Information))
            {
                contexto.Logger.LogInformation("Actualizando progreso: {Progreso}%, Procesadas: {Procesadas}/{Total}", 
                    contexto.Job.Progreso, procesadas, totalFilas);
            }
            
            await contexto.JobRepositorio.ActualizarAsync(contexto.Job, cancellationToken);
            
            try
            {
                await contexto.ServiceBusService.PublicarEventoProgresoAsync(
                    new PublicarEventoProgresoRequest(
                        contexto.Job.Id,
                        contexto.Job.Estado.ToString(),
                        contexto.Job.Progreso,
                        contexto.Job.TotalFilas,
                        contexto.Job.FilasExitosas,
                        contexto.Job.FilasConErrores,
                        mensajeProgreso,
                        contexto.PasosProgreso),
                    cancellationToken);
                
                if (contexto.Logger.IsEnabled(LogLevel.Information))
                {
                    contexto.Logger.LogInformation("Evento de progreso publicado exitosamente: {Progreso}%", contexto.Job.Progreso);
                }
            }
            catch (Exception ex)
            {
                // Loggear el error pero no fallar el proceso
                if (contexto.Logger.IsEnabled(LogLevel.Warning))
                {
                    contexto.Logger.LogWarning(ex, "Error al publicar evento de progreso. Continuando con el procesamiento. Progreso: {Progreso}%", 
                        contexto.Job.Progreso);
                }
            }
        }
    }

    private static void ConsolidarErrores(
        ContextoProcesamiento contexto,
        List<ErrorValidacionDto> erroresNuevos)
    {
        if (erroresNuevos.Count == 0)
            return;

        var erroresActuales = string.IsNullOrWhiteSpace(contexto.Job.ErroresJson)
            ? new List<ErrorValidacionDto>()
            : JsonSerializer.Deserialize<List<ErrorValidacionDto>>(contexto.Job.ErroresJson) ?? new List<ErrorValidacionDto>();
        
        erroresActuales.AddRange(erroresNuevos);
        contexto.Job.ErroresJson = JsonSerializer.Serialize(erroresActuales);
    }

}
