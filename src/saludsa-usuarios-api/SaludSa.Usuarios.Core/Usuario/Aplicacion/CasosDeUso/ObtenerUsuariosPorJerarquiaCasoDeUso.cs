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
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("=== INICIO ObtenerUsuariosPorJerarquia ===");
            _logger.LogInformation("IdUsuarioAutenticado: {IdUsuarioAutenticado}", idUsuarioAutenticado);
            _logger.LogInformation("IdCompania solicitado: {IdCompania}", solicitud.IdCompania?.ToString() ?? "NULL (se usará del usuario)");
            _logger.LogInformation("IdAffinity solicitado: {IdAffinity}", solicitud.IdAffinity?.ToString() ?? "NULL");
        }

        // Obtener el usuario autenticado
        var usuarioAutenticado = await _usuarioRepositorio.ObtenerPorIdAsync(idUsuarioAutenticado, cancellationToken);
        if (usuarioAutenticado == null)
        {
            _logger.LogError("No se encontró el usuario autenticado con ID: {IdUsuarioAutenticado}", idUsuarioAutenticado);
            throw new InvalidOperationException($"No se encontró el usuario autenticado con ID: {idUsuarioAutenticado}");
        }

        _logger.LogInformation("Usuario autenticado encontrado - IdUsuario: {IdUsuario}, IdCompania: {IdCompania}, Nombre: {Nombre} {Apellido}",
            usuarioAutenticado.IdUsuario, usuarioAutenticado.IdCompania, usuarioAutenticado.Nombre, usuarioAutenticado.Apellido);

        // Obtener la zona del usuario autenticado para determinar su nivel jerárquico
        var usuarioZona = await _usuarioZonaRepositorio.ObtenerPorUsuarioAsync(idUsuarioAutenticado, cancellationToken);
        
        int? nivelUsuarioAutenticado = null;
        if (usuarioZona != null && usuarioZona.Activo)
        {
            _logger.LogInformation("UsuarioZona encontrada - IdUsuarioZona: {IdUsuarioZona}, IdZona: {IdZona}, Activo: {Activo}",
                usuarioZona.IdUsuarioZona, usuarioZona.IdZona, usuarioZona.Activo);

            var zona = await _jerarquiaZonaRepositorio.ObtenerPorIdAsync(usuarioZona.IdZona, cancellationToken);
            if (zona != null && zona.Activo)
            {
                nivelUsuarioAutenticado = zona.Nivel;
                _logger.LogInformation("Zona del usuario autenticado encontrada - IdZona: {IdZona}, Nivel: {Nivel}, NombreZona: {NombreZona}, Activo: {Activo}",
                    zona.IdZona, zona.Nivel, zona.NombreZona, zona.Activo);
            }
            else
            {
                _logger.LogWarning("Zona no encontrada o inactiva - IdZona: {IdZona}, Zona es null: {EsNull}, Activo: {Activo}",
                    usuarioZona.IdZona, zona == null, zona?.Activo ?? false);
            }
        }
        else
        {
            _logger.LogWarning("UsuarioZona no encontrada o inactiva - UsuarioZona es null: {EsNull}, Activo: {Activo}",
                usuarioZona == null, usuarioZona?.Activo ?? false);
        }

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Nivel del usuario autenticado: {NivelUsuarioAutenticado}", nivelUsuarioAutenticado?.ToString() ?? "NULL");
        }

        // Determinar idCompania (parámetro o del usuario autenticado)
        var idCompania = solicitud.IdCompania ?? usuarioAutenticado.IdCompania;
        _logger.LogInformation("IdCompania final a usar: {IdCompania}", idCompania);

        // Obtener el nivel jerárquico desde el IdAffinity del lugar
        int? nivelObjetivo = null;
        if (solicitud.IdAffinity.HasValue)
        {
            _logger.LogInformation("Buscando lugar con IdAffinity: {IdAffinity}", solicitud.IdAffinity.Value);
            var lugar = await _lugarRepositorio.ObtenerPorIdAffinityAsync(solicitud.IdAffinity.Value, cancellationToken);
            if (lugar == null)
            {
                _logger.LogError("No se encontró un lugar activo con IdAffinity: {IdAffinity}", solicitud.IdAffinity.Value);
                throw new InvalidOperationException($"No se encontró un lugar activo con IdAffinity: {solicitud.IdAffinity.Value}");
            }

            _logger.LogInformation("Lugar encontrado - IdLugar: {IdLugar}, IdAffinity: {IdAffinity}, IdZona: {IdZona}, NombreLugar: {NombreLugar}, Activo: {Activo}",
                lugar.IdLugar, lugar.IdAffinity, lugar.IdZona, lugar.NombreLugar, lugar.Activo);

            // Obtener la zona del lugar para obtener su nivel
            var zonaLugar = await _jerarquiaZonaRepositorio.ObtenerPorIdAsync(lugar.IdZona, cancellationToken);
            if (zonaLugar == null || !zonaLugar.Activo)
            {
                _logger.LogError("No se encontró una zona activa para el lugar - IdZona: {IdZona}, Zona es null: {EsNull}, Activo: {Activo}",
                    lugar.IdZona, zonaLugar == null, zonaLugar?.Activo ?? false);
                throw new InvalidOperationException($"No se encontró una zona activa para el lugar con IdAffinity: {solicitud.IdAffinity.Value}");
            }

            nivelObjetivo = zonaLugar.Nivel;
            _logger.LogInformation("Zona del lugar encontrada - IdZona: {IdZona}, Nivel: {Nivel}, NombreZona: {NombreZona}, Activo: {Activo}",
                zonaLugar.IdZona, zonaLugar.Nivel, zonaLugar.NombreZona, zonaLugar.Activo);
        }
        else
        {
            _logger.LogInformation("No se proporcionó IdAffinity, se retornará solo el usuario autenticado");
        }

        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Nivel objetivo obtenido desde IdAffinity: {NivelObjetivo}", nivelObjetivo?.ToString() ?? "NULL");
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
        _logger.LogInformation("=== COMPARACIÓN DE JERARQUÍA ===");
        if (_logger.IsEnabled(LogLevel.Information))
        {
            _logger.LogInformation("Nivel usuario autenticado: {NivelUsuarioAutenticado}", nivelUsuarioAutenticado?.ToString() ?? "NULL");
        }
        _logger.LogInformation("Nivel objetivo: {NivelObjetivo}", nivelObjetivo.Value);
        _logger.LogInformation("Comparación: nivelUsuarioAutenticado > nivelObjetivo ? {Comparacion}",
            nivelUsuarioAutenticado.HasValue ? (nivelUsuarioAutenticado.Value > nivelObjetivo.Value).ToString() : "NULL (no se puede comparar)");

        if (nivelUsuarioAutenticado.HasValue && nivelUsuarioAutenticado.Value > nivelObjetivo.Value)
        {
            _logger.LogWarning("El usuario autenticado NO tiene jerarquía suficiente. Nivel usuario ({NivelUsuario}) > Nivel objetivo ({NivelObjetivo}). Retornando solo usuario autenticado.",
                nivelUsuarioAutenticado.Value, nivelObjetivo.Value);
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

        _logger.LogInformation("El usuario autenticado puede ver usuarios del nivel objetivo. Nivel usuario ({NivelUsuario}) <= Nivel objetivo ({NivelObjetivo}). Obteniendo usuarios...",
            nivelUsuarioAutenticado?.ToString() ?? "NULL", nivelObjetivo.Value);

        // El usuario autenticado tiene jerarquía superior, obtener todos los usuarios con el nivel objetivo
        _logger.LogInformation("Consultando usuarios - IdCompania: {IdCompania}, NivelJerarquia: {NivelJerarquia}",
            idCompania, nivelObjetivo.Value);
        
        var usuarios = await _usuarioRepositorio.ObtenerPorCompaniaYNivelJerarquiaAsync(
            idCompania,
            nivelObjetivo.Value,
            cancellationToken);

        _logger.LogInformation("Usuarios encontrados: {CantidadUsuarios}", usuarios.Count);
        foreach (var usuario in usuarios)
        {
            _logger.LogInformation("  - Usuario: {IdUsuario}, Nombre: {Nombre} {Apellido}, IdAffinity: {IdAffinity}",
                usuario.IdUsuario, usuario.Nombre, usuario.Apellido, usuario.IdAffinity?.ToString() ?? "NULL");
        }

        // Mapear a DTOs
        var resultado = usuarios.Select(u => new UsuarioJerarquiaRespuesta(
            IdUsuario: u.IdUsuario,
            IdAffinity: u.IdAffinity,
            Nombres: u.Nombre,
            Apellidos: u.Apellido
        )).ToList();

        _logger.LogInformation("=== FIN ObtenerUsuariosPorJerarquia - Retornando {Cantidad} usuarios ===", resultado.Count);
        return resultado;
    }
}
