using System.Net;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Contratos;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Enums;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;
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

    private readonly CallbackHandler _cadenaCallback;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IAuditoriaPort _auditoria;
    private readonly IServicioClienteUsuarios _servicioClienteUsuarios;
    private readonly Dominio.Servicios.IProveedorConfiguracionJwt _proveedorJwt;

    /// <summary>
    /// Constructor del caso de uso
    /// </summary>
    /// <param name="fabricaCadenaCallback">Factory para crear la cadena de handlers</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    /// <param name="auditoria">Servicio de auditoría</param>
    /// <param name="servicioClienteUsuarios">Servicio cliente gRPC para obtener usuarios</param>
    /// <param name="proveedorJwt">Proveedor de configuración JWT</param>
    public DevolucionLlamadaCasoDeUso(
        IFabricaCadenaCallback fabricaCadenaCallback,
        ILoggerPort loggerEventGrid,
        IAuditoriaPort auditoria,
        IServicioClienteUsuarios servicioClienteUsuarios,
        Dominio.Servicios.IProveedorConfiguracionJwt proveedorJwt)
    {
        _cadenaCallback = fabricaCadenaCallback.CrearCadena();
        _loggerEventGrid = loggerEventGrid;
        _auditoria = auditoria;
        _servicioClienteUsuarios = servicioClienteUsuarios;
        _proveedorJwt = proveedorJwt;
    }

    /// <summary>
    /// Ejecuta el callback OAuth con datos HTTP capturados usando el patrón Chain of Responsibility
    /// </summary>
    /// <param name="solicitud">Solicitud con código y state de OAuth</param>
    /// <param name="ipOrigen">IP de origen de la petición</param>
    /// <param name="userAgent">User-Agent del cliente</param>
    /// <param name="correlationId">ID de correlación para trazabilidad</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado con tokens JWT (access y refresh) o errores</returns>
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
                _loggerEventGrid.Warning($"Callback falló con errores: {errores}");
                
                // Registrar evento de autenticación fallida
                var eventoFallido = AutenticacionEvento.LoginFallido(
                    contexto.InfoUsuarioMicrosoft?.Correo,
                    ProveedorOAuth.EntraId.ToStringValue(),
                    string.Join(", ", contexto.Errores));
                await _auditoria.RegistrarEventoAsync(eventoFallido);
                
                return Resultado<TokenRespuesta>.Fallo(contexto.Errores);
            }

            // 5. Validar que se completó el flujo
            if (string.IsNullOrEmpty(contexto.AccessToken) || 
                string.IsNullOrEmpty(contexto.RefreshToken) || 
                contexto.Usuario == null ||
                contexto.InfoUsuarioMicrosoft == null)
            {
                _loggerEventGrid.Info("Flujo incompleto: faltan datos necesarios en el contexto");
                
                // Registrar evento de autenticación fallida
                var eventoFallido = AutenticacionEvento.LoginFallido(
                    null,
                    ProveedorOAuth.EntraId.ToStringValue(),
                    "Flujo incompleto: faltan datos necesarios");
                await _auditoria.RegistrarEventoAsync(eventoFallido);
                
                return Resultado<TokenRespuesta>.Fallo(new List<string> 
                { 
                    "Error interno al procesar autenticación. Intente nuevamente." 
                });
            }

            // 6. Obtener IdAffinity, IdCodigoRol, CodigoRol y NombreCompania de CompaniaNegocio
            int? idAffinity = null;
            Guid? idCodigoRol = null;
            string? codigoRol = null;
            string? nombreCompania = null;
            if (contexto.Usuario.IdCompania.HasValue)
            {
                try
                {
                    var (idAffinityObtenido, encontrado, idCodigoRolObtenido, codigoRolObtenido, nombreCompaniaObtenido) = await _servicioClienteUsuarios.ObtenerIdAffinityPorCompaniaAsync(
                        contexto.Usuario.IdCompania.Value,
                        cancellationToken);
                    
                    if (encontrado)
                    {
                        idAffinity = idAffinityObtenido;
                        idCodigoRol = idCodigoRolObtenido;
                        codigoRol = codigoRolObtenido;
                        nombreCompania = nombreCompaniaObtenido;
                    }
                }
                catch (Exception ex)
                {
                    _loggerEventGrid.Error($"No se pudo obtener información de CompaniaNegocio para IdCompania: {contexto.Usuario.IdCompania}", ex);
                    // Continuar sin información adicional si hay error
                }
            }

            // 7. Obtener tiempo de expiración del Access Token desde Key Vault (en segundos)
            var accessTokenExpirationMinutes = await _proveedorJwt.ObtenerAccessTokenExpirationMinutesAsync();
            var expiresInSeconds = accessTokenExpirationMinutes * 60;

            // 8. Construir respuesta exitosa
            var respuesta = new TokenRespuesta(
                AccessToken: contexto.AccessToken,
                RefreshToken: contexto.RefreshToken,
                TokenType: TipoToken.Bearer.ToStringValue(),
                ExpiresIn: expiresInSeconds,
                Usuario: new UsuarioInfoRespuesta(
                    contexto.Usuario.IdUsuario,
                    contexto.Usuario.Correo,
                    contexto.Usuario.Nombre,
                    contexto.Usuario.Apellido,
                    contexto.InfoUsuarioMicrosoft.NombreCompleto ?? contexto.Usuario.NombreCompleto,
                    contexto.Usuario.TipoUsuario,
                    contexto.Usuario.IdCompania,
                    idAffinity,
                    idCodigoRol,
                    codigoRol,
                    nombreCompania
                )
            );


            // Registrar evento de autenticación exitosa
            var eventoExitoso = AutenticacionEvento.LoginExitoso(
                contexto.Usuario.Correo,
                ProveedorOAuth.EntraId.ToStringValue());
            await _auditoria.RegistrarEventoAsync(eventoExitoso);

            return Resultado<TokenRespuesta>.Exito(respuesta);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Excepción no controlada al procesar callback OAuth", ex);
            
            // Registrar evento de autenticación fallida por excepción
            var eventoFallido = AutenticacionEvento.LoginFallido(
                null,
                ProveedorOAuth.EntraId.ToStringValue(),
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
    /// <param name="solicitud">Solicitud con código y state de OAuth</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado del callback OAuth</returns>
    public Task<Resultado<TokenRespuesta>> EjecutarAsync(
        DevolucionLlamadaSolicitud solicitud, 
        CancellationToken cancellationToken = default)
    {
        return EjecutarAsync(solicitud, "unknown", "unknown", "unknown", cancellationToken);
    }
}
