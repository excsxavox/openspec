using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using Microsoft.Extensions.Logging;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para exportar usuarios a Excel
/// </summary>
public class ExportarUsuariosCasoDeUso
{
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly IServicioPerfilUsuario _servicioPerfilUsuario;
    private readonly ILogger<ExportarUsuariosCasoDeUso> _logger;

    public ExportarUsuariosCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        IServicioPerfilUsuario servicioPerfilUsuario,
        ILogger<ExportarUsuariosCasoDeUso> logger)
    {
        _usuarioRepositorio = usuarioRepositorio;
        _servicioPerfilUsuario = servicioPerfilUsuario;
        _logger = logger;
    }

    public async Task<List<UsuarioListadoRespuesta>> EjecutarAsync(
        string? perfil = null,
        string? estado = null,
        string? identificacion = null,
        string? correo = null,
        CancellationToken cancellationToken = default)
    {
        // Obtener todos los usuarios con filtros (sin paginación)
        var usuarios = await _usuarioRepositorio.ObtenerTodosConFiltrosAsync(
            estado,
            identificacion,
            correo,
            cancellationToken);

        // Mapear a DTOs
        var usuariosDtos = new List<UsuarioListadoRespuesta>();
        var secuencial = 1;

        foreach (var usuario in usuarios)
        {
            // Obtener perfil del usuario vía gRPC
            var nombrePerfil = await _servicioPerfilUsuario.ObtenerNombrePerfilAsync(
                usuario.IdUsuario,
                cancellationToken);

            // Filtrar por perfil si se especificó
            if (!string.IsNullOrWhiteSpace(perfil))
            {
                if (nombrePerfil == null || !nombrePerfil.Contains(perfil, StringComparison.OrdinalIgnoreCase))
                {
                    continue; // Saltar este usuario si no coincide con el filtro de perfil
                }
            }

            usuariosDtos.Add(new UsuarioListadoRespuesta(
                IdUsuario: usuario.IdUsuario,
                SecuencialUsuario: secuencial++,
                Nombres: usuario.Nombre,
                Apellidos: usuario.Apellido,
                Identificacion: usuario.Documento ?? string.Empty,
                Correo: usuario.Correo,
                Estado: usuario.Activo ? "ACTIVO" : "INACTIVO",
                Perfil: nombrePerfil // null si no hay perfil
            ));
        }

        _logger.LogInformation("Exportando {Count} usuarios", usuariosDtos.Count);
        return usuariosDtos;
    }
}
