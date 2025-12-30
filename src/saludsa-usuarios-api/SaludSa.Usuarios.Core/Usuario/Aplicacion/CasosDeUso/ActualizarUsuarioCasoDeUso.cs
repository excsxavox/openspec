using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Servicios;
using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;
using UsuarioEntidad = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Usuario;
using UsuarioZona = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.UsuarioZona;
using UsuarioLugar = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.UsuarioLugar;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para actualizar un usuario existente según el prompt
/// </summary>
public class ActualizarUsuarioCasoDeUso
{
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly IJerarquiaZonaRepositorio _jerarquiaZonaRepositorio;
    private readonly ILugarRepositorio _lugarRepositorio;
    private readonly IUsuarioZonaRepositorio _usuarioZonaRepositorio;
    private readonly IUsuarioLugarRepositorio _usuarioLugarRepositorio;
    private readonly IServicioHash _servicioHash;
    private readonly IServicioPerfilUsuario _servicioPerfilUsuario;
    private readonly ILogger<ActualizarUsuarioCasoDeUso> _logger;

    public ActualizarUsuarioCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        IJerarquiaZonaRepositorio jerarquiaZonaRepositorio,
        ILugarRepositorio lugarRepositorio,
        IUsuarioZonaRepositorio usuarioZonaRepositorio,
        IUsuarioLugarRepositorio usuarioLugarRepositorio,
        IServicioHash servicioHash,
        IServicioPerfilUsuario servicioPerfilUsuario,
        ILogger<ActualizarUsuarioCasoDeUso> logger)
    {
        _usuarioRepositorio = usuarioRepositorio;
        _jerarquiaZonaRepositorio = jerarquiaZonaRepositorio;
        _lugarRepositorio = lugarRepositorio;
        _usuarioZonaRepositorio = usuarioZonaRepositorio;
        _usuarioLugarRepositorio = usuarioLugarRepositorio;
        _servicioHash = servicioHash;
        _servicioPerfilUsuario = servicioPerfilUsuario;
        _logger = logger;
    }

    public async Task<UsuarioRespuesta> EjecutarAsync(
        ActualizarUsuarioSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Actualizando usuario con ID: {IdUsuario}", solicitud.IdUsuario);

        // Obtener usuario existente
        var usuario = await _usuarioRepositorio.ObtenerPorIdAsync(solicitud.IdUsuario, cancellationToken);
        if (usuario == null)
        {
            throw new UsuarioNoEncontradoExcepcion(solicitud.IdUsuario);
        }

        // Validar formato de correo si cambió
        if (!string.IsNullOrWhiteSpace(solicitud.Correo) && solicitud.Correo != usuario.Correo)
        {
            if (!ValidarFormatoCorreo(solicitud.Correo))
            {
                throw new ValidacionDominioExcepcion("El formato del correo electrónico no es válido");
            }

            // Validar unicidad del correo
            var hashCorreo = _servicioHash.GenerarSha256(solicitud.Correo.ToLowerInvariant().Trim());
            if (await _usuarioRepositorio.ExistePorHashCorreoAsync(hashCorreo, cancellationToken))
            {
                throw new EntidadYaExisteExcepcion("Usuario", $"Ya existe un usuario con el correo {solicitud.Correo}");
            }

            usuario.ActualizarCorreo(solicitud.Correo, hashCorreo, "sistema");
        }

        // Validar unicidad de identificación si cambió
        if (!string.IsNullOrWhiteSpace(solicitud.Identificacion) && solicitud.Identificacion != usuario.Documento)
        {
            if (await _usuarioRepositorio.ExistePorIdentificacionAsync(solicitud.Identificacion, cancellationToken))
            {
                throw new EntidadYaExisteExcepcion("Usuario", $"Ya existe un usuario con la identificación {solicitud.Identificacion}");
            }
        }

        // Validar que el perfil exista y esté activo (vía gRPC)
        var perfilActivo = await _servicioPerfilUsuario.VerificarPerfilActivoAsync(solicitud.IdPerfil, cancellationToken);
        if (!perfilActivo)
        {
            throw new EntidadNoEncontradaExcepcion("Perfil", solicitud.IdPerfil);
        }

        // Actualizar usuario
        usuario.Actualizar(solicitud.Nombres, solicitud.Apellidos, usuario.IdCompania, "sistema");

        // Actualizar estado
        if (solicitud.Estado != usuario.Activo)
        {
            if (solicitud.Estado)
            {
                usuario.Activar("sistema");
            }
            else
            {
                usuario.Desactivar("sistema");
            }
        }

        // Persistir cambios del usuario
        await _usuarioRepositorio.ActualizarAsync(usuario, cancellationToken);
        await _usuarioRepositorio.GuardarCambiosAsync(cancellationToken);

        // Manejar actualización de zona jerárquica
        if (solicitud.IdZonaJerarquia.HasValue)
        {
            // Validar que la zona existe y está activa
            var zonaExiste = await _jerarquiaZonaRepositorio.ExisteYEstaActivaAsync(
                solicitud.IdZonaJerarquia.Value,
                cancellationToken);

            if (!zonaExiste)
            {
                throw new EntidadNoEncontradaExcepcion("Zona Jerárquica", solicitud.IdZonaJerarquia.Value);
            }

            // Validar que la zona pertenece a la misma compañía
            var zona = await _jerarquiaZonaRepositorio.ObtenerPorIdAsync(
                solicitud.IdZonaJerarquia.Value,
                cancellationToken);

            if (zona != null && zona.IdCompania != usuario.IdCompania)
            {
                throw new ValidacionDominioExcepcion("La zona jerárquica no pertenece a la compañía del usuario");
            }

            // Obtener relación existente
            var usuarioZonaExistente = await _usuarioZonaRepositorio.ObtenerPorUsuarioAsync(
                usuario.IdUsuario,
                cancellationToken);

            if (usuarioZonaExistente != null)
            {
                // Si ya existe una relación activa diferente, desactivarla
                if (usuarioZonaExistente.IdZona != solicitud.IdZonaJerarquia.Value && usuarioZonaExistente.Activo)
                {
                    usuarioZonaExistente.Desactivar("sistema");
                    await _usuarioZonaRepositorio.ActualizarAsync(usuarioZonaExistente, cancellationToken);
                }

                // Si la relación existe pero está inactiva o es diferente, crear nueva
                if (!usuarioZonaExistente.Activo || usuarioZonaExistente.IdZona != solicitud.IdZonaJerarquia.Value)
                {
                    var nuevaUsuarioZona = new UsuarioZona(
                        idUsuario: usuario.IdUsuario,
                        idZona: solicitud.IdZonaJerarquia.Value,
                        usuarioAuditoria: "sistema"
                    );
                    await _usuarioZonaRepositorio.AgregarAsync(nuevaUsuarioZona, cancellationToken);
                }
            }
            else
            {
                // Crear nueva relación
                var nuevaUsuarioZona = new UsuarioZona(
                    idUsuario: usuario.IdUsuario,
                    idZona: solicitud.IdZonaJerarquia.Value,
                    usuarioAuditoria: "sistema"
                );
                await _usuarioZonaRepositorio.AgregarAsync(nuevaUsuarioZona, cancellationToken);
            }

            await _usuarioZonaRepositorio.GuardarCambiosAsync(cancellationToken);
            _logger.LogInformation("Relación UsuarioZona actualizada para usuario {IdUsuario} y zona {IdZona}",
                usuario.IdUsuario, solicitud.IdZonaJerarquia.Value);
        }

        // Manejar actualización de lugares
        if (solicitud.Lugares != null && solicitud.Lugares.Any())
        {
            foreach (var lugarSolicitud in solicitud.Lugares)
            {
                var estadoOperacion = lugarSolicitud.Estado.ToUpperInvariant().Trim();

                // Validar que el lugar existe y está activo (excepto para ELIMINAR)
                if (estadoOperacion != "ELIMINAR")
                {
                    var lugarExiste = await _lugarRepositorio.ExisteYEstaActivoAsync(
                        lugarSolicitud.IdLugar,
                        cancellationToken);

                    if (!lugarExiste)
                    {
                        throw new EntidadNoEncontradaExcepcion("Lugar", lugarSolicitud.IdLugar);
                    }

                    // Validar que el lugar pertenece a la misma compañía
                    var lugar = await _lugarRepositorio.ObtenerPorIdAsync(
                        lugarSolicitud.IdLugar,
                        cancellationToken);

                    if (lugar != null && lugar.IdCompania != usuario.IdCompania)
                    {
                        throw new ValidacionDominioExcepcion($"El lugar {lugarSolicitud.IdLugar} no pertenece a la compañía del usuario");
                    }
                }

                // Obtener relación existente
                var usuarioLugarExistente = await _usuarioLugarRepositorio.ObtenerPorUsuarioYLugarAsync(
                    usuario.IdUsuario,
                    lugarSolicitud.IdLugar,
                    cancellationToken);

                switch (estadoOperacion)
                {
                    case "CREAR":
                        if (usuarioLugarExistente == null)
                        {
                            var nuevoUsuarioLugar = new UsuarioLugar(
                                idUsuario: usuario.IdUsuario,
                                idLugar: lugarSolicitud.IdLugar,
                                usuarioAuditoria: "sistema"
                            );
                            await _usuarioLugarRepositorio.AgregarAsync(nuevoUsuarioLugar, cancellationToken);
                            _logger.LogInformation("Relación UsuarioLugar creada para usuario {IdUsuario} y lugar {IdLugar}",
                                usuario.IdUsuario, lugarSolicitud.IdLugar);
                        }
                        else if (!usuarioLugarExistente.Activo)
                        {
                            // Si existe pero está inactiva, reactivarla
                            usuarioLugarExistente.Activar("sistema");
                            await _usuarioLugarRepositorio.ActualizarAsync(usuarioLugarExistente, cancellationToken);
                            _logger.LogInformation("Relación UsuarioLugar reactivada para usuario {IdUsuario} y lugar {IdLugar}",
                                usuario.IdUsuario, lugarSolicitud.IdLugar);
                        }
                        break;

                    case "ACTUALIZAR":
                        if (usuarioLugarExistente == null)
                        {
                            // Si no existe, crear nueva relación
                            var nuevoUsuarioLugar = new UsuarioLugar(
                                idUsuario: usuario.IdUsuario,
                                idLugar: lugarSolicitud.IdLugar,
                                usuarioAuditoria: "sistema"
                            );
                            await _usuarioLugarRepositorio.AgregarAsync(nuevoUsuarioLugar, cancellationToken);
                            _logger.LogInformation("Relación UsuarioLugar creada (ACTUALIZAR) para usuario {IdUsuario} y lugar {IdLugar}",
                                usuario.IdUsuario, lugarSolicitud.IdLugar);
                        }
                        else if (!usuarioLugarExistente.Activo)
                        {
                            // Si existe pero está inactiva, reactivarla
                            usuarioLugarExistente.Activar("sistema");
                            await _usuarioLugarRepositorio.ActualizarAsync(usuarioLugarExistente, cancellationToken);
                            _logger.LogInformation("Relación UsuarioLugar reactivada (ACTUALIZAR) para usuario {IdUsuario} y lugar {IdLugar}",
                                usuario.IdUsuario, lugarSolicitud.IdLugar);
                        }
                        // Si ya existe y está activa, no hacer nada
                        break;

                    case "ELIMINAR":
                        if (usuarioLugarExistente != null && usuarioLugarExistente.Activo)
                        {
                            usuarioLugarExistente.Desactivar("sistema");
                            await _usuarioLugarRepositorio.ActualizarAsync(usuarioLugarExistente, cancellationToken);
                            _logger.LogInformation("Relación UsuarioLugar eliminada (desactivada) para usuario {IdUsuario} y lugar {IdLugar}",
                                usuario.IdUsuario, lugarSolicitud.IdLugar);
                        }
                        break;

                    default:
                        throw new ValidacionDominioExcepcion($"Estado de operación inválido: {lugarSolicitud.Estado}. Debe ser CREAR, ACTUALIZAR o ELIMINAR");
                }
            }

            await _usuarioLugarRepositorio.GuardarCambiosAsync(cancellationToken);
        }

        _logger.LogInformation("Usuario actualizado exitosamente: {IdUsuario}", usuario.IdUsuario);

        // Construir jerarquías de zona y lugares actualizadas
        ZonaJerarquiaDto? zonaJerarquia = null;
        var usuarioZonaActualizada = await _usuarioZonaRepositorio.ObtenerPorUsuarioAsync(usuario.IdUsuario, cancellationToken);
        if (usuarioZonaActualizada != null && usuarioZonaActualizada.Activo)
        {
            zonaJerarquia = await ConstruirJerarquiaZonaHaciaArribaAsync(usuarioZonaActualizada.IdZona, cancellationToken);
        }

        var lugaresJerarquia = new List<LugarJerarquiaDto>();
        var usuarioLugaresActualizados = await _usuarioLugarRepositorio.ObtenerPorUsuarioAsync(usuario.IdUsuario, cancellationToken);
        var lugaresActivos = usuarioLugaresActualizados.Where(ul => ul.Activo).ToList();
        
        foreach (var usuarioLugar in lugaresActivos)
        {
            var lugarJerarquia = await ConstruirJerarquiaLugarHaciaArribaAsync(usuarioLugar.IdLugar, cancellationToken);
            if (lugarJerarquia != null)
            {
                lugaresJerarquia.Add(lugarJerarquia);
            }
        }

        return new UsuarioRespuesta(
            usuario.IdUsuario,
            usuario.Correo,
            usuario.HashCorreo,
            usuario.Nombre,
            usuario.Apellido,
            usuario.NombreCompleto,
            usuario.Tipo,
            usuario.Tipo.ToString(),
            usuario.IdCompania,
            usuario.Activo,
            usuario.FechaCreacion,
            usuario.FechaModificacion,
            zonaJerarquia,
            lugaresJerarquia
        );
    }

    private bool ValidarFormatoCorreo(string correo)
    {
        if (string.IsNullOrWhiteSpace(correo))
            return false;

        try
        {
            var regex = new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.IgnoreCase);
            return regex.IsMatch(correo);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Construye la jerarquía de zona hacia arriba desde la hoja hasta la raíz
    /// </summary>
    private async Task<ZonaJerarquiaDto?> ConstruirJerarquiaZonaHaciaArribaAsync(
        Guid idZona,
        CancellationToken cancellationToken)
    {
        var zona = await _jerarquiaZonaRepositorio.ObtenerPorIdAsync(idZona, cancellationToken);
        
        if (zona == null || !zona.Activo)
        {
            return null;
        }

        var dto = new ZonaJerarquiaDto(
            IdZona: zona.IdZona,
            TipoZona: zona.TipoZona,
            NombreZona: zona.NombreZona,
            RutaZona: zona.RutaZona,
            Nivel: zona.Nivel,
            ZonaPadre: null
        );

        // Si tiene padre, construir recursivamente hacia arriba
        if (zona.IdZonaPadre.HasValue)
        {
            dto = dto with { ZonaPadre = await ConstruirJerarquiaZonaHaciaArribaAsync(zona.IdZonaPadre.Value, cancellationToken) };
        }

        return dto;
    }

    /// <summary>
    /// Construye la jerarquía de lugar hacia arriba desde la hoja hasta la raíz
    /// </summary>
    private async Task<LugarJerarquiaDto?> ConstruirJerarquiaLugarHaciaArribaAsync(
        Guid idLugar,
        CancellationToken cancellationToken)
    {
        var lugar = await _lugarRepositorio.ObtenerPorIdAsync(idLugar, cancellationToken);
        
        if (lugar == null || !lugar.Activo)
        {
            return null;
        }

        var dto = new LugarJerarquiaDto(
            IdLugar: lugar.IdLugar,
            IdZona: lugar.IdZona,
            CodigoLugar: lugar.CodigoLugar,
            NombreLugar: lugar.NombreLugar,
            LugarPadre: null
        );

        // Si tiene padre, construir recursivamente hacia arriba
        if (lugar.IdLugarPadre.HasValue)
        {
            dto = dto with { LugarPadre = await ConstruirJerarquiaLugarHaciaArribaAsync(lugar.IdLugarPadre.Value, cancellationToken) };
        }

        return dto;
    }
}
