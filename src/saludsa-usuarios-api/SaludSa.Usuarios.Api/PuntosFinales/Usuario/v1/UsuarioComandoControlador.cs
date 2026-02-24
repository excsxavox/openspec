using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Puertos;

namespace SaludSa.Usuarios.Api.PuntosFinales.Usuario.v1;

/// <summary>
/// Controlador para operaciones de escritura de usuarios
/// </summary>
[ApiController]
[Route("api/usuarios/v1")]
[Produces("application/json")]
[Authorize]
public class UsuarioComandoControlador : UsuarioControladorBase
{
    private readonly CrearUsuarioCasoDeUso _crearUsuarioCasoDeUso;
    private readonly ActualizarUsuarioCasoDeUso _actualizarUsuarioCasoDeUso;
    private readonly ICambiarEstadoUsuarioCasoDeUso _cambiarEstadoUsuarioCasoDeUso;

    /// <summary>
    /// Constructor del controlador de comandos de usuario
    /// </summary>
    /// <param name="crearUsuarioCasoDeUso">Caso de uso para crear usuarios</param>
    /// <param name="actualizarUsuarioCasoDeUso">Caso de uso para actualizar usuarios</param>
    /// <param name="cambiarEstadoUsuarioCasoDeUso">Caso de uso para cambiar estado de usuarios</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    /// <param name="auditoria">Servicio de auditoría</param>
    public UsuarioComandoControlador(
        CrearUsuarioCasoDeUso crearUsuarioCasoDeUso,
        ActualizarUsuarioCasoDeUso actualizarUsuarioCasoDeUso,
        ICambiarEstadoUsuarioCasoDeUso cambiarEstadoUsuarioCasoDeUso,
        ILoggerPort loggerEventGrid,
        IAuditoriaPort auditoria)
        : base(loggerEventGrid, auditoria)
    {
        _crearUsuarioCasoDeUso = crearUsuarioCasoDeUso;
        _actualizarUsuarioCasoDeUso = actualizarUsuarioCasoDeUso;
        _cambiarEstadoUsuarioCasoDeUso = cambiarEstadoUsuarioCasoDeUso;
    }

    /// <summary>
    /// Crea un nuevo usuario
    /// </summary>
    /// <param name="dto">Datos del usuario a crear</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Usuario creado</returns>
    /// <response code="201">Usuario creado exitosamente</response>
    /// <response code="400">Error de validación</response>
    /// <response code="409">El usuario con el correo {correo} ya existe (correo o identificación duplicados)</response>
    [HttpPost]
    [ProducesResponseType(typeof(RespuestaApi<UsuarioRespuesta>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Crear(
        [FromBody] CrearUsuarioSolicitud dto,
        CancellationToken cancellationToken)
    {
        try
        {
            // Obtener IdCompania del token si no viene en el request
            var idCompaniaDelToken = User.ObtenerIdCompania();
            var idCompaniaFinal = dto.IdCompania ?? idCompaniaDelToken;

            if (!idCompaniaFinal.HasValue)
            {
                _loggerEventGrid.Info("No se encontró IdCompania ni en el request ni en el token", new Dictionary<string, string>
                {
                    { ClaveAccion, AccionCrearUsuario },
                    { ClaveError, ErrorIdCompaniaNoEncontrado }
                });
                return this.BadRequest("IdCompania requerido", "No se encontró información de compañía en el token y no se proporcionó en el request");
            }

            // Crear DTO con IdCompania
            var dtoConCompania = dto with { IdCompania = idCompaniaFinal.Value };

            _loggerEventGrid.Info("Solicitud de creación de usuario", new Dictionary<string, string>
            {
                { ClaveAccion, AccionCrearUsuario },
                { "Correo", dto.Correo },
                { ClaveIdCompania, idCompaniaFinal.Value.ToString() }
            });

            var resultado = await _crearUsuarioCasoDeUso.EjecutarAsync(dtoConCompania, cancellationToken);

            _loggerEventGrid.Info("Usuario creado exitosamente", new Dictionary<string, string>
            {
                { "UsuarioId", resultado.IdUsuario.ToString() }
            });

            return this.Created(resultado, "Usuario creado exitosamente");
        }
        catch (UsuarioNoExisteEnTenantException ex)
        {
            _loggerEventGrid.Info("Usuario no existe en tenant", new Dictionary<string, string>
            {
                { ClaveAccion, AccionCrearUsuario },
                { ClaveError, "UsuarioNoExisteEnTenant" },
                { "Correo", ex.Correo },
                { ClaveMensaje, ex.Message }
            });
            return this.BadRequest($"El usuario con el correo {ex.Correo} no existe en el tenant", new List<string> { ex.Message });
        }
        catch (ValidacionDominioException ex)
        {
            _loggerEventGrid.Info("Error de validación al crear usuario", new Dictionary<string, string>
            {
                { ClaveAccion, AccionCrearUsuario },
                { ClaveError, ErrorValidacionDominio },
                { ClaveMensaje, ex.Message }
            });
            return this.BadRequest("Error de validación", new List<string> { ex.Message });
        }
        catch (EntidadYaExisteException ex)
        {
            _loggerEventGrid.Info("Usuario ya existe", new Dictionary<string, string>
            {
                { ClaveAccion, AccionCrearUsuario },
                { ClaveError, ErrorUsuarioYaExiste },
                { ClaveMensaje, ex.Message }
            });
            var respuesta = RespuestaApi.Error(409, $"El usuario con el correo {dto.Correo} ya existe", new List<string> { ex.Message });
            return new ObjectResult(respuesta) { StatusCode = 409 };
        }
        catch (EntidadNoEncontradaException ex)
        {
            _loggerEventGrid.Info("Entidad no encontrada al crear usuario", new Dictionary<string, string>
            {
                { ClaveAccion, AccionCrearUsuario },
                { ClaveError, ErrorEntidadNoEncontrada },
                { ClaveMensaje, ex.Message }
            });
            return this.BadRequest("Entidad no encontrada", new List<string> { ex.Message });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al crear usuario", ex, new Dictionary<string, string>
            {
                { ClaveAccion, AccionCrearUsuario }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al crear el usuario");
        }
    }

    /// <summary>
    /// Actualiza un usuario existente
    /// </summary>
    /// <param name="id">ID del usuario a actualizar</param>
    /// <param name="dto">Datos del usuario a actualizar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Usuario actualizado</returns>
    /// <response code="200">Usuario actualizado exitosamente</response>
    /// <response code="400">Error de validación</response>
    /// <response code="404">Usuario no encontrado</response>
    /// <response code="409">Conflicto (correo o identificación duplicados)</response>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(RespuestaApi<UsuarioRespuesta>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Actualizar(
        [FromRoute] Guid id,
        [FromBody] ActualizarUsuarioSolicitud dto,
        CancellationToken cancellationToken)
    {
        try
        {
            if (id != dto.IdUsuario)
            {
                return this.BadRequest("El ID de la ruta no coincide con el ID del cuerpo", "ID inválido");
            }

            var resultado = await _actualizarUsuarioCasoDeUso.EjecutarAsync(dto, cancellationToken);

            return this.Ok(resultado, "Usuario actualizado exitosamente");
        }
        catch (UsuarioNoEncontradoException ex)
        {
            _loggerEventGrid.Info(MensajeUsuarioNoEncontrado, new Dictionary<string, string>
            {
                { ClaveAccion, AccionActualizarUsuario },
                { ClaveIdUsuario, id.ToString() },
                { ClaveError, ErrorUsuarioNoEncontrado }
            });
            return this.NotFound(MensajeUsuarioNoEncontrado, new List<string> { ex.Message });
        }
        catch (ValidacionDominioException ex)
        {
            _loggerEventGrid.Info("Error de validación al actualizar usuario", new Dictionary<string, string>
            {
                { ClaveAccion, AccionActualizarUsuario },
                { ClaveIdUsuario, id.ToString() },
                { ClaveError, ErrorValidacionDominio },
                { ClaveMensaje, ex.Message }
            });
            return this.BadRequest("Error de validación", new List<string> { ex.Message });
        }
        catch (EntidadYaExisteException ex)
        {
            _loggerEventGrid.Info("Conflicto al actualizar usuario", new Dictionary<string, string>
            {
                { ClaveAccion, AccionActualizarUsuario },
                { ClaveIdUsuario, id.ToString() },
                { ClaveError, ErrorConflicto },
                { ClaveMensaje, ex.Message }
            });
            var respuesta = RespuestaApi.Error(409, "Conflicto de datos", new List<string> { ex.Message });
            return new ObjectResult(respuesta) { StatusCode = 409 };
        }
        catch (EntidadNoEncontradaException ex)
        {
            _loggerEventGrid.Info("Entidad no encontrada al actualizar usuario", new Dictionary<string, string>
            {
                { ClaveAccion, AccionActualizarUsuario },
                { ClaveIdUsuario, id.ToString() },
                { ClaveError, ErrorEntidadNoEncontrada },
                { ClaveMensaje, ex.Message }
            });
            return this.BadRequest("Entidad no encontrada", new List<string> { ex.Message });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al actualizar usuario", ex, new Dictionary<string, string>
            {
                { ClaveAccion, AccionActualizarUsuario },
                { ClaveIdUsuario, id.ToString() }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al actualizar el usuario");
        }
    }

    /// <summary>
    /// Cambia el estado de un usuario (activar/inactivar)
    /// </summary>
    /// <param name="id">ID del usuario</param>
    /// <param name="solicitud">Solicitud con el estado deseado</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Confirmación de cambio de estado</returns>
    /// <response code="200">Estado del usuario cambiado exitosamente</response>
    /// <response code="400">Error de validación</response>
    /// <response code="404">Usuario no encontrado</response>
    [HttpPatch("{id}/estado")]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(RespuestaApi), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CambiarEstado(
        [FromRoute] Guid id,
        [FromBody] CambiarEstadoUsuarioSolicitud solicitud,
        CancellationToken cancellationToken)
    {
        try
        {
            if (id != solicitud.IdUsuario)
            {
                return this.BadRequest("El ID de la ruta no coincide con el ID del cuerpo", "ID inválido");
            }

            await _cambiarEstadoUsuarioCasoDeUso.EjecutarAsync(id, solicitud.Activo, cancellationToken);

            var mensaje = solicitud.Activo ? "Usuario activado exitosamente" : "Usuario inactivado exitosamente";
            var respuesta = RespuestaApi.Exito(mensaje);
            return new OkObjectResult(respuesta);
        }
        catch (UsuarioNoEncontradoException ex)
        {
            _loggerEventGrid.Info(MensajeUsuarioNoEncontrado, new Dictionary<string, string>
            {
                { ClaveAccion, AccionCambiarEstadoUsuario },
                { ClaveIdUsuario, id.ToString() },
                { ClaveError, ErrorUsuarioNoEncontrado }
            });
            return this.NotFound(MensajeUsuarioNoEncontrado, new List<string> { ex.Message });
        }
        catch (ValidacionDominioException ex)
        {
            _loggerEventGrid.Info("Error de validación al cambiar estado del usuario", new Dictionary<string, string>
            {
                { ClaveAccion, AccionCambiarEstadoUsuario },
                { ClaveIdUsuario, id.ToString() },
                { ClaveError, ErrorValidacionDominio },
                { ClaveMensaje, ex.Message }
            });
            return this.BadRequest("Error de validación", new List<string> { ex.Message });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al cambiar estado del usuario", ex, new Dictionary<string, string>
            {
                { ClaveAccion, AccionCambiarEstadoUsuario },
                { ClaveIdUsuario, id.ToString() }
            });
            return this.ErrorDesdeExcepcion(ex, "Error al cambiar el estado del usuario");
        }
    }
}
