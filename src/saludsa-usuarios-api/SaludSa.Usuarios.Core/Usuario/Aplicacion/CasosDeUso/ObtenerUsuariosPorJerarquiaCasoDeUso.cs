using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using Microsoft.Extensions.Logging;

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
    private readonly ILugarRepositorio _lugarRepositorio;
    private readonly ILogger<ObtenerUsuariosPorJerarquiaCasoDeUso> _logger;

    public ObtenerUsuariosPorJerarquiaCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        IUsuarioZonaRepositorio usuarioZonaRepositorio,
        IJerarquiaZonaRepositorio jerarquiaZonaRepositorio,
        ILugarRepositorio lugarRepositorio,
        ILogger<ObtenerUsuariosPorJerarquiaCasoDeUso> logger)
    {
        _usuarioRepositorio = usuarioRepositorio;
        _usuarioZonaRepositorio = usuarioZonaRepositorio;
        _jerarquiaZonaRepositorio = jerarquiaZonaRepositorio;
        _lugarRepositorio = lugarRepositorio;
        _logger = logger;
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
            _logger.LogError("No se encontró el usuario autenticado con ID: {IdUsuarioAutenticado}", idUsuarioAutenticado);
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
        _logger.LogInformation("IdCompania final a usar: {IdCompania}", idCompania);

        // Obtener el nivel jerárquico desde el IdAffinity del lugar
        int? nivelObjetivo = null;
        if (solicitud.IdAffinity.HasValue)
        {
            var lugar = await _lugarRepositorio.ObtenerPorIdAffinityAsync(solicitud.IdAffinity.Value, cancellationToken);
            if (lugar == null)
            {
                throw new InvalidOperationException($"No se encontró un lugar activo con IdAffinity: {solicitud.IdAffinity.Value}");
            }

            // Obtener la zona del lugar para obtener su nivel
            var zonaLugar = await _jerarquiaZonaRepositorio.ObtenerPorIdAsync(lugar.IdZona, cancellationToken);
            if (zonaLugar == null || !zonaLugar.Activo)
            {
                throw new InvalidOperationException($"No se encontró una zona activa para el lugar con IdAffinity: {solicitud.IdAffinity.Value}");
            }

            nivelObjetivo = zonaLugar.Nivel;
        }

        // Si no se proporcionó IdAffinity, retornar solo el usuario autenticado
        if (!nivelObjetivo.HasValue)
        {
            _logger.LogInformation("Retornando solo usuario autenticado (no se proporcionó IdAffinity)");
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

        // Validar jerarquía: solo retornar usuarios si el usuario autenticado tiene jerarquía superior o igual
        // Jerarquía superior = nivel menor o igual (ej: nivel 0 > nivel 3, nivel 3 = nivel 3)
        // Un usuario puede ver usuarios de su mismo nivel o niveles inferiores
        if (nivelUsuarioAutenticado.HasValue && nivelUsuarioAutenticado.Value > nivelObjetivo.Value)
        {
            // El usuario autenticado tiene nivel superior (mayor número), no puede ver usuarios de niveles inferiores
            // Solo retornar su propio usuario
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
            nivelObjetivo.Value,
            cancellationToken);

        // Mapear a DTOs
        var resultado = usuarios.Select(u => new UsuarioJerarquiaRespuesta(
            IdUsuario: u.IdUsuario,
            IdAffinity: u.IdAffinity,
            Nombres: u.Nombre,
            Apellidos: u.Apellido
        )).ToList();

        return resultado;
    }
}
