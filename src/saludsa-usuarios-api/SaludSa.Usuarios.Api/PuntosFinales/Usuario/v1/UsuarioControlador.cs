using Microsoft.AspNetCore.Mvc;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;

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

    public UsuarioControlador(CrearUsuarioCasoDeUso crearUsuarioCasoUso)
    {
        _crearUsuarioCasoUso = crearUsuarioCasoUso;
    }

    /// <summary>
    /// Crear un nuevo usuario
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] CrearUsuarioSolicitud dto, CancellationToken cancellationToken)
    {
        var resultado = await _crearUsuarioCasoUso.EjecutarAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(Crear), new { id = resultado.IdUsuario }, resultado);
    }
}
