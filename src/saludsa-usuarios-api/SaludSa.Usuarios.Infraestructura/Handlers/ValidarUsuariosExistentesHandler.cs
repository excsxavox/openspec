using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Infraestructura.Servicios;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Infraestructura.Handlers;

/// <summary>
/// Handler que valida si los usuarios ya existen en la base de datos
/// Este handler debe ejecutarse ANTES de crear cualquier usuario
/// </summary>
public class ValidarUsuariosExistentesHandler : ProcesamientoHandlerBase
{
    protected override async Task<ResultadoProcesamiento> ProcesarEspecificoAsync(
        List<FilaCargaMasivaDto> filas,
        ContextoProcesamiento contexto,
        CancellationToken cancellationToken)
    {
        var usuariosExistentes = new List<ErrorValidacionDto>();

        if (contexto.Logger.IsEnabled(LogLevel.Information))
        {
            contexto.Logger.LogInformation("=== VALIDACIÓN DE USUARIOS EXISTENTES INICIADA ===");
            contexto.Logger.LogInformation("Total filas a validar: {TotalFilas}", filas.Count);
            if (contexto.FilasValidadas != null)
            {
                contexto.Logger.LogInformation("Filas validadas disponibles: {FilasValidadas}", contexto.FilasValidadas.Count);
            }
        }

        // Actualizar progreso
        await ActualizarProgresoAsync(contexto, 44, 
            $"Validando usuarios existentes en la base de datos... ({filas.Count} filas totales)", 
            cancellationToken);

        foreach (var fila in filas)
        {
            var erroresFila = new List<string>();

            // Validar por email si existe
            if (!string.IsNullOrWhiteSpace(fila.Email))
            {
                try
                {
                    var emailTrimmed = fila.Email.Trim();
                    
                    if (contexto.Logger.IsEnabled(LogLevel.Debug))
                    {
                        contexto.Logger.LogDebug("Validando existencia por EMAIL. Fila: {Fila}, Email: {Email}",
                            fila.NumeroFila, emailTrimmed);
                    }
                    
                    var existePorEmail = await contexto.UsuarioRepositorio.ExistePorCorreoAsync(
                        emailTrimmed, cancellationToken);

                    if (existePorEmail)
                    {
                        var mensaje = $"El usuario con correo '{emailTrimmed}' ya existe en la base de datos";
                        erroresFila.Add(mensaje);
                        usuariosExistentes.Add(new ErrorValidacionDto(fila.NumeroFila, "Usuario Existente", mensaje));
                        
                        contexto.Logger.LogWarning("*** USUARIO EXISTENTE ENCONTRADO POR EMAIL *** Fila: {Fila}, Email: {Email}",
                            fila.NumeroFila, emailTrimmed);
                    }
                    else
                    {
                        if (contexto.Logger.IsEnabled(LogLevel.Debug))
                        {
                            contexto.Logger.LogDebug("Usuario NO existe por EMAIL. Fila: {Fila}, Email: {Email}",
                                fila.NumeroFila, emailTrimmed);
                        }
                    }
                }
                catch (Exception ex)
                {
                    contexto.Logger.LogError(ex, "Error al validar existencia por email. Fila: {Fila}, Email: {Email}",
                        fila.NumeroFila, fila.Email);
                    var mensajeError = $"Error al validar existencia por email: {ex.Message}";
                    erroresFila.Add(mensajeError);
                    usuariosExistentes.Add(new ErrorValidacionDto(fila.NumeroFila, "Usuario Existente", mensajeError));
                }
            }

            // Validar por identificación si existe
            if (!string.IsNullOrWhiteSpace(fila.Identificacion))
            {
                try
                {
                    var identificacionTrimmed = fila.Identificacion.Trim();
                    
                    if (contexto.Logger.IsEnabled(LogLevel.Debug))
                    {
                        contexto.Logger.LogDebug("Validando existencia por IDENTIFICACIÓN. Fila: {Fila}, Identificación: {Identificacion}",
                            fila.NumeroFila, identificacionTrimmed);
                    }
                    
                    var existePorIdentificacion = await contexto.UsuarioRepositorio.ExistePorIdentificacionAsync(
                        identificacionTrimmed, cancellationToken);

                    if (existePorIdentificacion)
                    {
                        var mensaje = $"El usuario con identificación '{identificacionTrimmed}' ya existe en la base de datos";
                        erroresFila.Add(mensaje);
                        usuariosExistentes.Add(new ErrorValidacionDto(fila.NumeroFila, "Usuario Existente", mensaje));
                        
                        contexto.Logger.LogWarning("*** USUARIO EXISTENTE ENCONTRADO POR IDENTIFICACIÓN *** Fila: {Fila}, Identificación: {Identificacion}",
                            fila.NumeroFila, identificacionTrimmed);
                    }
                    else
                    {
                        if (contexto.Logger.IsEnabled(LogLevel.Debug))
                        {
                            contexto.Logger.LogDebug("Usuario NO existe por IDENTIFICACIÓN. Fila: {Fila}, Identificación: {Identificacion}",
                                fila.NumeroFila, identificacionTrimmed);
                        }
                    }
                }
                catch (Exception ex)
                {
                    contexto.Logger.LogError(ex, "Error al validar existencia por identificación. Fila: {Fila}, Identificación: {Identificacion}",
                        fila.NumeroFila, fila.Identificacion);
                    var mensajeError = $"Error al validar existencia por identificación: {ex.Message}";
                    erroresFila.Add(mensajeError);
                    usuariosExistentes.Add(new ErrorValidacionDto(fila.NumeroFila, "Usuario Existente", mensajeError));
                }
            }
        }

        if (usuariosExistentes.Count > 0)
        {
            var mensaje = $"VALIDACIÓN DE USUARIOS EXISTENTES: Se encontraron {usuariosExistentes.Count} usuario(s) existente(s) en la base de datos. " +
                $"EL PROCESO SE HA DETENIDO COMPLETAMENTE. NO SE CREARÁ NINGÚN USUARIO. " +
                $"Revise la lista de usuarios existentes antes de continuar.";

            contexto.Logger.LogWarning("=== VALIDACIÓN DE USUARIOS EXISTENTES: SE ENCONTRARON {Count} USUARIO(S) EXISTENTE(S) ===", usuariosExistentes.Count);
            contexto.Logger.LogWarning("EL PROCESO SE DETENDRÁ COMPLETAMENTE. NO SE CREARÁ NINGÚN USUARIO.");
            
            foreach (var error in usuariosExistentes)
            {
                contexto.Logger.LogWarning("Usuario existente - Fila: {Fila}, Campo: {Campo}, Mensaje: {Mensaje}", 
                    error.Fila, error.Campo, error.Mensaje);
            }

            // Actualizar job con error
            contexto.Job.ErroresJson = System.Text.Json.JsonSerializer.Serialize(usuariosExistentes);
            contexto.Job.FilasConErrores = usuariosExistentes.Count;
            contexto.Job.FilasExitosas = 0;
            contexto.Job.TotalFilas = filas.Count;
            contexto.Job.Progreso = 45;
            contexto.Job.Estado = EstadoBulkLoadJob.Fallido;
            contexto.Job.FechaFinalizacion = DateTime.UtcNow;
            contexto.Job.Mensaje = mensaje;

            await contexto.JobRepositorio.ActualizarAsync(contexto.Job, cancellationToken);
            await contexto.ServiceBusService.PublicarEventoFallidoAsync(
                contexto.Job.Id, mensaje, usuariosExistentes, cancellationToken);

            contexto.Logger.LogError("=== RETORNANDO RESULTADO FALLIDO - NO SE CREARÁ NINGÚN USUARIO ===");
            contexto.Logger.LogError("Total usuarios existentes encontrados: {Count}", usuariosExistentes.Count);
            
            var resultado = new ResultadoProcesamiento(false, usuariosExistentes, mensaje);
            contexto.Logger.LogError("Resultado.Exitoso = {Exitoso}, Resultado.Errores.Count = {ErroresCount}", 
                resultado.Exitoso, resultado.Errores.Count);
            
            return resultado;
        }

        if (contexto.Logger.IsEnabled(LogLevel.Information))
        {
            contexto.Logger.LogInformation("Validación de usuarios existentes completada. No se encontraron usuarios existentes.");
        }

        return new ResultadoProcesamiento(true, new List<ErrorValidacionDto>(), "Validación de usuarios existentes completada exitosamente");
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
