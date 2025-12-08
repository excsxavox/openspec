using Microsoft.Extensions.Logging;
using SaludSa.Autenticacion.Nucleo.Autenticacion.Aplicacion.Contratos;
using SaludSa.Autenticacion.Nucleo.Autenticacion.Aplicacion.Pipeline;
using SaludSa.Autenticacion.Nucleo.Autenticacion.Aplicacion.Pipeline.Handlers;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Dominio.Resultados;

namespace SaludSa.Autenticacion.Nucleo.Autenticacion.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para procesar la devolución de llamada OAuth después de que el usuario se autentique con Microsoft.
/// Implementa el patrón Chain of Responsibility para procesar el callback en pasos ordenados.
/// </summary>
public class DevolucionLlamadaCasoDeUso : ICasoDeUso<DevolucionLlamadaSolicitud, Resultado<TokenRespuesta>>
{
    private readonly ValidarStateHandler _validarStateHandler;
    private readonly IntercambiarTokenMicrosoftHandler _intercambiarTokenHandler;
    private readonly ValidarCorreoHashHandler _validarCorreoHandler;
    private readonly ObtenerUsuarioHandler _obtenerUsuarioHandler;
    private readonly GenerarTokenHandler _generarTokenHandler;
    private readonly ILogger<DevolucionLlamadaCasoDeUso> _logger;

    public DevolucionLlamadaCasoDeUso(
        ValidarStateHandler validarStateHandler,
        IntercambiarTokenMicrosoftHandler intercambiarTokenHandler,
        ValidarCorreoHashHandler validarCorreoHandler,
        ObtenerUsuarioHandler obtenerUsuarioHandler,
        GenerarTokenHandler generarTokenHandler,
        ILogger<DevolucionLlamadaCasoDeUso> logger)
    {
        _validarStateHandler = validarStateHandler;
        _intercambiarTokenHandler = intercambiarTokenHandler;
        _validarCorreoHandler = validarCorreoHandler;
        _obtenerUsuarioHandler = obtenerUsuarioHandler;
        _generarTokenHandler = generarTokenHandler;
        _logger = logger;
    }

    public async Task<Resultado<TokenRespuesta>> EjecutarAsync(
        DevolucionLlamadaSolicitud solicitud, 
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Iniciando procesamiento de callback OAuth para state: {State}", solicitud.State);

        try
        {
            // 1. Crear el contexto compartido
            var contexto = new CallbackContexto
            {
                Solicitud = solicitud
            };

            // 2. Construir la cadena de responsabilidad
            _validarStateHandler
                .EstablecerSiguiente(_intercambiarTokenHandler)
                .EstablecerSiguiente(_validarCorreoHandler)
                .EstablecerSiguiente(_obtenerUsuarioHandler)
                .EstablecerSiguiente(_generarTokenHandler);

            // 3. Ejecutar la cadena
            await _validarStateHandler.ManejarAsync(contexto, cancellationToken);

            // 4. Verificar si hubo errores durante el proceso
            if (contexto.TieneErrores)
            {
                _logger.LogWarning("Callback falló con errores: {Errores}", string.Join(", ", contexto.Errores));
                return Resultado<TokenRespuesta>.Fallo(contexto.Errores);
            }

            // 5. Validar que se completó todo el flujo
            if (string.IsNullOrEmpty(contexto.AccessToken) || 
                string.IsNullOrEmpty(contexto.RefreshToken) || 
                contexto.Usuario == null ||
                contexto.InfoUsuarioMicrosoft == null)
            {
                _logger.LogError("Flujo incompleto: faltan datos necesarios en el contexto");
                return Resultado<TokenRespuesta>.Fallo(new List<string> 
                { 
                    "Error interno al procesar autenticación. Intente nuevamente." 
                });
            }

            // 6. Construir respuesta exitosa
            var respuesta = new TokenRespuesta(
                AccessToken: contexto.AccessToken,
                RefreshToken: contexto.RefreshToken,
                TokenType: "Bearer",
                ExpiresIn: 3600, // 1 hora
                Usuario: new UsuarioInfoRespuesta(
                    contexto.Usuario.IdUsuario,
                    contexto.Usuario.Correo,
                    contexto.Usuario.Nombre,
                    contexto.Usuario.Apellido,
                    contexto.InfoUsuarioMicrosoft.NombreCompleto ?? contexto.Usuario.NombreCompleto,
                    contexto.Usuario.TipoUsuario,
                    contexto.Usuario.IdEmpresa
                )
            );

            _logger.LogInformation("Callback OAuth procesado exitosamente para usuario: {IdUsuario}", 
                contexto.Usuario.IdUsuario);

            return Resultado<TokenRespuesta>.Exito(respuesta);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Excepción no controlada al procesar callback OAuth");
            return Resultado<TokenRespuesta>.Fallo(new List<string> 
            { 
                "Error al procesar autenticación. Intente nuevamente." 
            });
        }
    }
}
