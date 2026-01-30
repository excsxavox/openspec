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

        if (contexto.Logger.IsEnabled(LogLevel.Information))
        {
            contexto.Logger.LogInformation("=== CREACIÓN DE USUARIOS INICIADA ===");
            contexto.Logger.LogInformation("Total filas a procesar: {TotalFilas} (de {TotalFilasOriginales} filas originales)", 
                filasAProcesar.Count, filas.Count);
            
            if (filasAProcesar.Count != filas.Count)
            {
                contexto.Logger.LogInformation("Usando solo filas validadas para creación. Filas validadas: {FilasValidadas}, Filas totales: {FilasTotales}",
                    filasAProcesar.Count, filas.Count);
            }
        }

        // Validación de seguridad: Si no hay filas validadas para procesar, retornar éxito vacío
        if (filasAProcesar.Count == 0)
        {
            contexto.Logger.LogWarning("No hay filas validadas para procesar. Saltando creación de usuarios.");
            return new ResultadoProcesamiento(true, new List<ErrorValidacionDto>(), "No hay filas validadas para procesar");
        }

        // Actualizar progreso
        await ActualizarProgresoAsync(contexto, 50, 
            $"Procesando {filasAProcesar.Count} filas válidas...", 
            cancellationToken);

        int usuariosCreados = 0;
        int procesadas = 0;
        var errores = new List<ErrorValidacionDto>();

        foreach (var fila in filasAProcesar)
        {
            try
            {
                var crearUsuarioRequest = await contexto.MapperService.MapearFilaAUsuarioAsync(
                    fila, contexto.IdCompania, cancellationToken);

                if (crearUsuarioRequest == null)
                {
                    contexto.Logger.LogWarning("No se pudo mapear la fila {Fila} a CrearUsuarioSolicitud", fila.NumeroFila);
                    contexto.Job.FilasConErrores++;
                    contexto.Job.FilasExitosas--;

                    errores.Add(new ErrorValidacionDto(fila.NumeroFila, "Mapeo", "No se pudo mapear la fila a CrearUsuarioSolicitud"));
                    continue;
                }

                await contexto.CrearUsuarioCasoDeUso.EjecutarAsync(crearUsuarioRequest, cancellationToken);
                usuariosCreados++;

                procesadas++;
                var progreso = 50 + (int)((procesadas / (double)filasAProcesar.Count) * 40);
                contexto.Job.Progreso = progreso;
                contexto.Job.FilasExitosas = usuariosCreados;

                if (procesadas % 10 == 0 || procesadas == filasAProcesar.Count)
                {
                    var mensajeProgreso = $"Procesadas {procesadas} de {filasAProcesar.Count} filas";
                    contexto.PasosProgreso.Add(new ProgresoPasoDto(contexto.Job.Progreso, mensajeProgreso, DateTime.UtcNow));
                    await contexto.JobRepositorio.ActualizarAsync(contexto.Job, cancellationToken);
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
                }
            }
            catch (Exception ex)
            {
                contexto.Logger.LogError(ex, "Error al procesar fila {Fila}: {Error}", fila.NumeroFila, ex.Message);
                contexto.Job.FilasConErrores++;
                contexto.Job.FilasExitosas--;

                errores.Add(new ErrorValidacionDto(fila.NumeroFila, "Procesamiento", $"Error al crear usuario: {ex.Message}"));
            }
        }

        contexto.Job.FilasExitosas = usuariosCreados;
        
        if (errores.Count > 0)
        {
            var erroresActuales = string.IsNullOrWhiteSpace(contexto.Job.ErroresJson)
                ? new List<ErrorValidacionDto>()
                : JsonSerializer.Deserialize<List<ErrorValidacionDto>>(contexto.Job.ErroresJson) ?? new List<ErrorValidacionDto>();
            erroresActuales.AddRange(errores);
            contexto.Job.ErroresJson = JsonSerializer.Serialize(erroresActuales);
        }

        var mensaje = errores.Count > 0
            ? $"Proceso completado con errores. Exitosas: {usuariosCreados}, Con errores: {errores.Count}"
            : $"Proceso completado exitosamente. Usuarios creados: {usuariosCreados}";

        return new ResultadoProcesamiento(errores.Count == 0, errores, mensaje);
    }

    private static async Task ActualizarProgresoAsync(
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
