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
    private const string CampoErrorUsuarioExistente = "Usuario Existente";
    protected override async Task<ResultadoProcesamiento> ProcesarEspecificoAsync(
        List<FilaCargaMasivaDto> filas,
        ContextoProcesamiento contexto,
        CancellationToken cancellationToken)
    {
        var usuariosExistentes = new List<ErrorValidacionDto>();

        LogInicioValidacion(contexto, filas);

        // Actualizar progreso
        await ActualizarProgresoAsync(contexto, 44, 
            $"Validando usuarios existentes en la base de datos... ({filas.Count} filas totales)", 
            cancellationToken);

        foreach (var fila in filas)
        {
            var erroresFila = await ValidarFilaAsync(fila, contexto, cancellationToken);
            usuariosExistentes.AddRange(erroresFila);
        }

        if (usuariosExistentes.Count > 0)
        {
            return await ManejarUsuariosExistentesEncontradosAsync(
                usuariosExistentes, filas, contexto, cancellationToken);
        }

        return RetornarResultadoExitoso(contexto);
    }

    private static void LogInicioValidacion(
        ContextoProcesamiento contexto,
        List<FilaCargaMasivaDto> filas)
    {
        if (!contexto.Logger.IsEnabled(LogLevel.Information))
            return;

        contexto.Logger.LogInformation("=== VALIDACIÓN DE USUARIOS EXISTENTES INICIADA ===");
        contexto.Logger.LogInformation("Total filas a validar: {TotalFilas}", filas.Count);
        
        if (contexto.FilasValidadas != null)
        {
            contexto.Logger.LogInformation("Filas validadas disponibles: {FilasValidadas}", contexto.FilasValidadas.Count);
        }
    }

    private static async Task<List<ErrorValidacionDto>> ValidarFilaAsync(
        FilaCargaMasivaDto fila,
        ContextoProcesamiento contexto,
        CancellationToken cancellationToken)
    {
        var erroresFila = new List<ErrorValidacionDto>();

        if (!string.IsNullOrWhiteSpace(fila.Email))
        {
            var errorEmail = await ValidarPorEmailAsync(fila, contexto, cancellationToken);
            if (errorEmail != null)
            {
                erroresFila.Add(errorEmail);
            }
        }

        if (!string.IsNullOrWhiteSpace(fila.Identificacion))
        {
            var errorIdentificacion = await ValidarPorIdentificacionAsync(fila, contexto, cancellationToken);
            if (errorIdentificacion != null)
            {
                erroresFila.Add(errorIdentificacion);
            }
        }

        return erroresFila;
    }

    private static async Task<ErrorValidacionDto?> ValidarPorEmailAsync(
        FilaCargaMasivaDto fila,
        ContextoProcesamiento contexto,
        CancellationToken cancellationToken)
    {
        try
        {
            var emailTrimmed = fila.Email?.Trim() ?? string.Empty;
            
            LogDebugValidacion(contexto, "EMAIL", fila.NumeroFila, emailTrimmed);
            
            var existePorEmail = await contexto.UsuarioRepositorio.ExistePorCorreoAsync(
                emailTrimmed, cancellationToken);

            if (existePorEmail)
            {
                return ManejarUsuarioExistentePorEmail(fila, emailTrimmed, contexto);
            }

            LogDebugNoExiste(contexto, "EMAIL", fila.NumeroFila, emailTrimmed);
            return null;
        }
        catch (Exception ex)
        {
            return ManejarErrorValidacion(fila, "email", fila.Email ?? string.Empty, ex, contexto);
        }
    }

    private static async Task<ErrorValidacionDto?> ValidarPorIdentificacionAsync(
        FilaCargaMasivaDto fila,
        ContextoProcesamiento contexto,
        CancellationToken cancellationToken)
    {
        try
        {
            var identificacionTrimmed = fila.Identificacion?.Trim() ?? string.Empty;
            
            LogDebugValidacion(contexto, "IDENTIFICACIÓN", fila.NumeroFila, identificacionTrimmed);
            
            var existePorIdentificacion = await contexto.UsuarioRepositorio.ExistePorIdentificacionAsync(
                identificacionTrimmed, cancellationToken);

            if (existePorIdentificacion)
            {
                return ManejarUsuarioExistentePorIdentificacion(fila, identificacionTrimmed, contexto);
            }

            LogDebugNoExiste(contexto, "IDENTIFICACIÓN", fila.NumeroFila, identificacionTrimmed);
            return null;
        }
        catch (Exception ex)
        {
            return ManejarErrorValidacion(fila, "identificación", fila.Identificacion ?? string.Empty, ex, contexto);
        }
    }

    private static void LogDebugValidacion(
        ContextoProcesamiento contexto,
        string tipo,
        int numeroFila,
        string valor)
    {
        if (contexto.Logger.IsEnabled(LogLevel.Debug))
        {
            contexto.Logger.LogDebug("Validando existencia por {Tipo}. Fila: {Fila}, Valor: {Valor}",
                tipo, numeroFila, valor);
        }
    }

    private static void LogDebugNoExiste(
        ContextoProcesamiento contexto,
        string tipo,
        int numeroFila,
        string valor)
    {
        if (contexto.Logger.IsEnabled(LogLevel.Debug))
        {
            contexto.Logger.LogDebug("Usuario NO existe por {Tipo}. Fila: {Fila}, Valor: {Valor}",
                tipo, numeroFila, valor);
        }
    }

    private static ErrorValidacionDto ManejarUsuarioExistentePorEmail(
        FilaCargaMasivaDto fila,
        string email,
        ContextoProcesamiento contexto)
    {
        var mensaje = $"El usuario con correo '{email}' ya existe en la base de datos";
        contexto.Logger.LogWarning("*** USUARIO EXISTENTE ENCONTRADO POR EMAIL *** Fila: {Fila}, Email: {Email}",
            fila.NumeroFila, email);
        
        return new ErrorValidacionDto(fila.NumeroFila, CampoErrorUsuarioExistente, mensaje);
    }

    private static ErrorValidacionDto ManejarUsuarioExistentePorIdentificacion(
        FilaCargaMasivaDto fila,
        string identificacion,
        ContextoProcesamiento contexto)
    {
        var mensaje = $"El usuario con identificación '{identificacion}' ya existe en la base de datos";
        contexto.Logger.LogWarning("*** USUARIO EXISTENTE ENCONTRADO POR IDENTIFICACIÓN *** Fila: {Fila}, Identificación: {Identificacion}",
            fila.NumeroFila, identificacion);
        
        return new ErrorValidacionDto(fila.NumeroFila, CampoErrorUsuarioExistente, mensaje);
    }

    private static ErrorValidacionDto ManejarErrorValidacion(
        FilaCargaMasivaDto fila,
        string tipoCampo,
        string valorCampo,
        Exception ex,
        ContextoProcesamiento contexto)
    {
        contexto.Logger.LogError(ex, "Error al validar existencia por {TipoCampo}. Fila: {Fila}, Valor: {Valor}",
            tipoCampo, fila.NumeroFila, valorCampo);
        
        var mensajeError = $"Error al validar existencia por {tipoCampo}: {ex.Message}";
        return new ErrorValidacionDto(fila.NumeroFila, "Usuario Existente", mensajeError);
    }

    private static async Task<ResultadoProcesamiento> ManejarUsuariosExistentesEncontradosAsync(
        List<ErrorValidacionDto> usuariosExistentes,
        List<FilaCargaMasivaDto> filas,
        ContextoProcesamiento contexto,
        CancellationToken cancellationToken)
    {
        var mensaje = $"VALIDACIÓN DE USUARIOS EXISTENTES: Se encontraron {usuariosExistentes.Count} usuario(s) existente(s) en la base de datos. " +
            $"EL PROCESO SE HA DETENIDO COMPLETAMENTE. NO SE CREARÁ NINGÚN USUARIO. " +
            $"Revise la lista de usuarios existentes antes de continuar.";

        LogUsuariosExistentes(contexto, usuariosExistentes);
        await ActualizarJobConErroresAsync(usuariosExistentes, filas, mensaje, contexto, cancellationToken);

        var resultado = new ResultadoProcesamiento(false, usuariosExistentes, mensaje);
        contexto.Logger.LogError("=== RETORNANDO RESULTADO FALLIDO - NO SE CREARÁ NINGÚN USUARIO === Total usuarios existentes encontrados: {Count}. Resultado.Exitoso = {Exitoso}, Resultado.Errores.Count = {ErroresCount}", 
            usuariosExistentes.Count, resultado.Exitoso, resultado.Errores.Count);
        
        return resultado;
    }

    private static void LogUsuariosExistentes(
        ContextoProcesamiento contexto,
        List<ErrorValidacionDto> usuariosExistentes)
    {
        contexto.Logger.LogWarning("=== VALIDACIÓN DE USUARIOS EXISTENTES: SE ENCONTRARON {Count} USUARIO(S) EXISTENTE(S) === EL PROCESO SE DETENDRÁ COMPLETAMENTE. NO SE CREARÁ NINGÚN USUARIO.", 
            usuariosExistentes.Count);
        
        foreach (var error in usuariosExistentes)
        {
            contexto.Logger.LogWarning("Usuario existente - Fila: {Fila}, Campo: {Campo}, Mensaje: {Mensaje}", 
                error.Fila, error.Campo, error.Mensaje);
        }
    }

    private static async Task ActualizarJobConErroresAsync(
        List<ErrorValidacionDto> usuariosExistentes,
        List<FilaCargaMasivaDto> filas,
        string mensaje,
        ContextoProcesamiento contexto,
        CancellationToken cancellationToken)
    {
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
    }

    private static ResultadoProcesamiento RetornarResultadoExitoso(ContextoProcesamiento contexto)
    {
        if (contexto.Logger.IsEnabled(LogLevel.Information))
        {
            contexto.Logger.LogInformation("Validación de usuarios existentes completada. No se encontraron usuarios existentes.");
        }

        return new ResultadoProcesamiento(true, new List<ErrorValidacionDto>(), 
            "Validación de usuarios existentes completada exitosamente");
    }

}
