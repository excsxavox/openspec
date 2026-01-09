using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para obtener usuarios por jerarquía
/// Solo retorna usuarios si el usuario autenticado tiene jerarquía superior
/// </summary>
public class ObtenerUsuariosPorJerarquiaCasoDeUso
{
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly IUsuarioZonaRepositorio _usuarioZonaRepositorio;
    private readonly IJerarquiaZonaRepositorio _jerarquiaZonaRepositorio;

    public ObtenerUsuariosPorJerarquiaCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        IUsuarioZonaRepositorio usuarioZonaRepositorio,
        IJerarquiaZonaRepositorio jerarquiaZonaRepositorio)
    {
        _usuarioRepositorio = usuarioRepositorio;
        _usuarioZonaRepositorio = usuarioZonaRepositorio;
        _jerarquiaZonaRepositorio = jerarquiaZonaRepositorio;
    }

    public async Task<List<UsuarioJerarquiaRespuesta>> EjecutarAsync(
        Guid idUsuarioAutenticado,
        ObtenerUsuariosPorJerarquiaSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        // Obtener el usuario autenticado
        var usuarioAutenticado = await _usuarioRepositorio.ObtenerPorIdAsync(idUsuarioAutenticado, cancellationToken);
        if (usuarioAutenticado == null)
        {
            throw new InvalidOperationException($"No se encontró el usuario autenticado con ID: {idUsuarioAutenticado}");
        }

        // Obtener la zona del usuario autenticado para determinar su nivel jerárquico
        var usuarioZona = await _usuarioZonaRepositorio.ObtenerPorUsuarioAsync(idUsuarioAutenticado, cancellationToken);
        
        int? nivelUsuarioAutenticado = null;
        if (usuarioZona != null && usuarioZona.Activo)
        {
            var zona = await _jerarquiaZonaRepositorio.ObtenerPorIdAsync(usuarioZona.IdZona, cancellationToken);
            if (zona != null && zona.Activo)
            {
                nivelUsuarioAutenticado = zona.Nivel;
            }
        }

        // Determinar idCompania (parámetro o del usuario autenticado)
        var idCompania = solicitud.IdCompania ?? usuarioAutenticado.IdCompania;

        // Validar jerarquía: solo retornar usuarios si el usuario autenticado tiene jerarquía superior
        // Jerarquía superior = nivel menor (ej: nivel 0 > nivel 3)
        if (nivelUsuarioAutenticado.HasValue && nivelUsuarioAutenticado.Value >= solicitud.UltimoNivelJerarquia)
        {
            // El usuario autenticado NO tiene jerarquía superior, solo retornar su propio usuario
            return new List<UsuarioJerarquiaRespuesta>
            {
                new UsuarioJerarquiaRespuesta(
                    IdUsuario: usuarioAutenticado.IdUsuario,
                    IdAffinity: usuarioAutenticado.IdAffinity,
                    Nombres: usuarioAutenticado.Nombre,
                    Apellidos: usuarioAutenticado.Apellido
                )
            };
        }

        // El usuario autenticado tiene jerarquía superior, obtener todos los usuarios con el nivel objetivo
        var usuarios = await _usuarioRepositorio.ObtenerPorCompaniaYNivelJerarquiaAsync(
            idCompania,
            solicitud.UltimoNivelJerarquia,
            cancellationToken);

        // Mapear a DTOs
        return usuarios.Select(u => new UsuarioJerarquiaRespuesta(
            IdUsuario: u.IdUsuario,
            IdAffinity: u.IdAffinity,
            Nombres: u.Nombre,
            Apellidos: u.Apellido
        )).ToList();
    }
}
