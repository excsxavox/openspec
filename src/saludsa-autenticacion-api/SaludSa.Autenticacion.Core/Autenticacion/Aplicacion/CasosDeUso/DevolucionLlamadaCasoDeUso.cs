using Microsoft.Extensions.Logging;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Contratos;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para procesar la devolución de llamada OAuth después de que el usuario se autentique con Microsoft.
/// Implementa el patrón Chain of Responsibility para procesar el callback en pasos ordenados.
/// </summary>
public class DevolucionLlamadaCasoDeUso : ICasoDeUso<DevolucionLlamadaSolicitud, Resultado<TokenRespuesta>>
{
    private const string ProveedorEntraId = "EntraID";

    private readonly CallbackHandler _cadenaCallback;
    private readonly ILogger<DevolucionLlamadaCasoDeUso> _logger;
    private readonly IAuditoriaPort _auditoria;

    public DevolucionLlamadaCasoDeUso(
        IFabricaCadenaCallback fabricaCadenaCallback,
        ILogger<DevolucionLlamadaCasoDeUso> logger,
        IAuditoriaPort auditoria)
    {
        _cadenaCallback = fabricaCadenaCallback.CrearCadena();
        _logger = logger;
        _auditoria = auditoria;
    }

    /// <summary>
    /// Ejecuta el callback OAuth con datos HTTP capturados
    /// </summary>
    public async Task<Resultado<TokenRespuesta>> EjecutarAsync(
        DevolucionLlamadaSolicitud solicitud,
        string ipOrigen,
        string userAgent,
        string correlationId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // 1. Crear el contexto compartido con datos HTTP
            var contexto = new CallbackContexto
            {
                Solicitud = solicitud,
                IpOrigen = ipOrigen,
                UserAgent = userAgent,
                CorrelationId = correlationId
            };

            // 2. Ejecutar la cadena
            await _cadenaCallback.ManejarAsync(contexto, cancellationToken);

            // 4. Verificar si hubo errores durante el proceso
            if (contexto.TieneErrores)
            {
                var errores = string.Join(", ", contexto.Errores);
                if (_logger.IsEnabled(LogLevel.Warning))
                {
                    _logger.LogWarning("Callback falló con errores: {Errores}", errores);
                }
                
                // Registrar evento de autenticación fallida
                var eventoFallido = AutenticacionEvento.LoginFallido(
                    contexto.InfoUsuarioMicrosoft?.Correo,
                    ProveedorEntraId,
                    string.Join(", ", contexto.Errores));
                await _auditoria.RegistrarEventoAsync(eventoFallido);
                
                return Resultado<TokenRespuesta>.Fallo(contexto.Errores);
            }

            // 5. Validar que se completó todo el flujo
            if (string.IsNullOrEmpty(contexto.AccessToken) || 
                string.IsNullOrEmpty(contexto.RefreshToken) || 
                contexto.Usuario == null ||
                contexto.InfoUsuarioMicrosoft == null)
            {
                if (_logger.IsEnabled(LogLevel.Error))
                {
                    _logger.LogError("Flujo incompleto: faltan datos necesarios en el contexto");
                }
                
                // Registrar evento de autenticación fallida
                var eventoFallido = AutenticacionEvento.LoginFallido(
                    null,
                    ProveedorEntraId,
                    "Flujo incompleto: faltan datos necesarios");
                await _auditoria.RegistrarEventoAsync(eventoFallido);
                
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
                    contexto.Usuario.IdCompania
                )
            );


            // Registrar evento de autenticación exitosa
            var eventoExitoso = AutenticacionEvento.LoginExitoso(
                contexto.Usuario.Correo,
                ProveedorEntraId);
            await _auditoria.RegistrarEventoAsync(eventoExitoso);

            return Resultado<TokenRespuesta>.Exito(respuesta);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Excepción no controlada al procesar callback OAuth");
            }
            
            // Registrar evento de autenticación fallida por excepción
            var eventoFallido = AutenticacionEvento.LoginFallido(
                null,
                ProveedorEntraId,
                $"Excepción: {ex.Message}");
            await _auditoria.RegistrarEventoAsync(eventoFallido);
            
            return Resultado<TokenRespuesta>.Fallo(new List<string> 
            { 
                "Error al procesar autenticación. Intente nuevamente." 
            });
        }
    }

    /// <summary>
    /// Método de la interfaz ICasoDeUso - llama a la sobrecarga con datos HTTP por defecto
    /// </summary>
    public Task<Resultado<TokenRespuesta>> EjecutarAsync(
        DevolucionLlamadaSolicitud solicitud, 
        CancellationToken cancellationToken = default)
    {
        return EjecutarAsync(solicitud, "unknown", "unknown", "unknown", cancellationToken);
    }
}
