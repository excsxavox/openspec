using System.Text.Json;
using System.Linq;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Infraestructura.Servicios;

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
        var filasAProcesar = contexto.FilasValidadas ?? filas;

        if (filasAProcesar.Count == 0)
        {
            
            if (contexto.Job.Progreso < 90)
            {
                contexto.Job.Progreso = 90;
                var mensajeProgresoSinFilas = "No hay filas válidas para procesar";
                contexto.PasosProgreso.Add(new ProgresoPasoDto(90, mensajeProgresoSinFilas, DateTime.UtcNow));
                await contexto.JobRepositorio.ActualizarAsync(contexto.Job, cancellationToken);
                await contexto.ServiceBusService.PublicarEventoProgresoAsync(
                    new PublicarEventoProgresoRequest(
                        contexto.Job.Id,
                        contexto.Job.Estado.ToString(),
                        90,
                        contexto.Job.TotalFilas,
                        contexto.Job.FilasExitosas,
                        contexto.Job.FilasConErrores,
                        mensajeProgresoSinFilas,
                        contexto.PasosProgreso),
                    cancellationToken);
            }
            
            return new ResultadoProcesamiento(true, new List<ErrorValidacionDto>(), "No hay filas validadas para procesar");
        }

        await ActualizarProgresoAsync(contexto, 50, 
            $"Procesando {filasAProcesar.Count} filas válidas...", 
            cancellationToken);

        var resultado = await ProcesarFilasAsync(filasAProcesar, contexto, cancellationToken);
        
        contexto.Job.Progreso = 90;
        var mensajeProgreso = $"Procesadas {filasAProcesar.Count} de {filasAProcesar.Count} filas";
        
        var yaExistePaso90 = contexto.PasosProgreso.Any(p => p.Porcentaje == 90);
        if (!yaExistePaso90)
        {
            contexto.PasosProgreso.Add(new ProgresoPasoDto(90, mensajeProgreso, DateTime.UtcNow));
        }
        
        await contexto.JobRepositorio.ActualizarAsync(contexto.Job, cancellationToken);
        await contexto.ServiceBusService.PublicarEventoProgresoAsync(
            new PublicarEventoProgresoRequest(
                contexto.Job.Id,
                contexto.Job.Estado.ToString(),
                90,
                contexto.Job.TotalFilas,
                contexto.Job.FilasExitosas,
                contexto.Job.FilasConErrores,
                mensajeProgreso,
                contexto.PasosProgreso),
            cancellationToken);
        
        ConsolidarErrores(contexto, resultado.Errores);
        contexto.Job.FilasExitosas = resultado.UsuariosCreados;
        
        var mensaje = resultado.Errores.Count > 0
            ? $"Proceso completado con errores. Exitosas: {resultado.UsuariosCreados}, Con errores: {resultado.Errores.Count}"
            : $"Proceso completado exitosamente. Usuarios creados: {resultado.UsuariosCreados}";

        return new ResultadoProcesamiento(resultado.Errores.Count == 0, resultado.Errores, mensaje);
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

        if (procesadas % 10 == 0 || procesadas == totalFilas)
        {
            var mensajeProgreso = $"Procesadas {procesadas} de {totalFilas} filas";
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
