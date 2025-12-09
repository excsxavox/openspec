using Microsoft.AspNetCore.Mvc;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Usuarios.Api.PuntosFinales.Usuario.v1;

/// <summary>
/// Controlador para gestión de usuarios
/// </summary>
[ApiController]
[Route("api/usuarios/v1")]
[Produces("application/json")]
public class UsuarioControlador : ControllerBase
{
    private readonly CrearUsuarioCasoDeUso _crearUsuarioCasoUso;
    private readonly ILogger<UsuarioControlador> _logger;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IAuditoriaPort _auditoria;

    public UsuarioControlador(
        CrearUsuarioCasoDeUso crearUsuarioCasoUso,
        ILogger<UsuarioControlador> logger,
        ILoggerPort loggerEventGrid,
        IAuditoriaPort auditoria)
    {
        _crearUsuarioCasoUso = crearUsuarioCasoUso;
        _logger = logger;
        _loggerEventGrid = loggerEventGrid;
        _auditoria = auditoria;
    }

    /// <summary>
    /// Crear un nuevo usuario
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] CrearUsuarioSolicitud dto, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Creando nuevo usuario");
        
        _loggerEventGrid.Info("Solicitud de creación de usuario", new Dictionary<string, string>
        {
            { "Accion", "CrearUsuario" }
        });

        var resultado = await _crearUsuarioCasoUso.EjecutarAsync(dto, cancellationToken);
        
        _loggerEventGrid.Info("Usuario creado exitosamente", new Dictionary<string, string>
        {
            { "UsuarioId", resultado.IdUsuario.ToString() }
        });

        return CreatedAtAction(nameof(Crear), new { id = resultado.IdUsuario }, resultado);
    }
}
