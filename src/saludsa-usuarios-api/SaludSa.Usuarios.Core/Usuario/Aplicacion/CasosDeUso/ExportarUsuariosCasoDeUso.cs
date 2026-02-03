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

    /// <summary>
    /// Constructor del caso de uso para exportar usuarios
    /// </summary>
    /// <param name="usuarioRepositorio">Repositorio para acceso a usuarios</param>
    /// <param name="servicioPerfilUsuario">Servicio para obtener información de perfiles de usuarios</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public ExportarUsuariosCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        IServicioPerfilUsuario servicioPerfilUsuario,
        ILogger<ExportarUsuariosCasoDeUso> logger)
    {
        _usuarioRepositorio = usuarioRepositorio;
        _servicioPerfilUsuario = servicioPerfilUsuario;
    }

    /// <summary>
    /// Ejecuta el caso de uso para exportar usuarios con filtros opcionales
    /// </summary>
    /// <param name="perfil">Filtro opcional por nombre de perfil (búsqueda parcial)</param>
    /// <param name="estado">Filtro opcional por estado (ACTIVO/INACTIVO)</param>
    /// <param name="identificacion">Filtro opcional por identificación (búsqueda parcial)</param>
    /// <param name="correo">Filtro opcional por correo (búsqueda parcial)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista de usuarios para exportar</returns>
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
            if (!string.IsNullOrWhiteSpace(perfil) && (nombrePerfil == null || !nombrePerfil.Contains(perfil, StringComparison.OrdinalIgnoreCase)))
            {
                continue; // Saltar este usuario si no coincide con el filtro de perfil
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

        return usuariosDtos;
    }
}
