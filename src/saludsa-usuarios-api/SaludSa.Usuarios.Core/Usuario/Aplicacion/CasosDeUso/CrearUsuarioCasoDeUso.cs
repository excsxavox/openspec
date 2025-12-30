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
using TipoUsuario = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.TipoUsuario;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para crear un nuevo usuario según el prompt
/// </summary>
public class CrearUsuarioCasoDeUso
{
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly ICompaniaRepositorio _companiaRepositorio;
    private readonly IJerarquiaZonaRepositorio _jerarquiaZonaRepositorio;
    private readonly ILugarRepositorio _lugarRepositorio;
    private readonly IUsuarioZonaRepositorio _usuarioZonaRepositorio;
    private readonly IUsuarioLugarRepositorio _usuarioLugarRepositorio;
    private readonly IServicioHash _servicioHash;
    private readonly IServicioEncriptacion _servicioEncriptacion;
    private readonly IServicioPerfilUsuario _servicioPerfilUsuario;
    private readonly IServicioExternalEntraId _servicioExternalEntraId;
    private readonly IServicioInternalEntraId _servicioInternalEntraId;
    private readonly ILogger<CrearUsuarioCasoDeUso> _logger;

    public CrearUsuarioCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        ICompaniaRepositorio companiaRepositorio,
        IJerarquiaZonaRepositorio jerarquiaZonaRepositorio,
        ILugarRepositorio lugarRepositorio,
        IUsuarioZonaRepositorio usuarioZonaRepositorio,
        IUsuarioLugarRepositorio usuarioLugarRepositorio,
        IServicioHash servicioHash,
        IServicioEncriptacion servicioEncriptacion,
        IServicioPerfilUsuario servicioPerfilUsuario,
        IServicioExternalEntraId servicioExternalEntraId,
        IServicioInternalEntraId servicioInternalEntraId,
        ILogger<CrearUsuarioCasoDeUso> logger)
    {
        _usuarioRepositorio = usuarioRepositorio;
        _companiaRepositorio = companiaRepositorio;
        _jerarquiaZonaRepositorio = jerarquiaZonaRepositorio;
        _lugarRepositorio = lugarRepositorio;
        _usuarioZonaRepositorio = usuarioZonaRepositorio;
        _usuarioLugarRepositorio = usuarioLugarRepositorio;
        _servicioHash = servicioHash;
        _servicioEncriptacion = servicioEncriptacion;
        _servicioPerfilUsuario = servicioPerfilUsuario;
        _servicioExternalEntraId = servicioExternalEntraId;
        _servicioInternalEntraId = servicioInternalEntraId;
        _logger = logger;
    }

    public async Task<UsuarioRespuesta> EjecutarAsync(
        CrearUsuarioSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creando usuario con correo: {Correo}", solicitud.Correo);

        // Validar formato de correo electrónico
        if (!ValidarFormatoCorreo(solicitud.Correo))
        {
            throw new ValidacionDominioExcepcion("El formato del correo electrónico no es válido");
        }

        // Validar que el correo sea único
        var hashCorreo = _servicioHash.GenerarSha256(solicitud.Correo.ToLowerInvariant().Trim());
        if (await _usuarioRepositorio.ExistePorHashCorreoAsync(hashCorreo, cancellationToken))
        {
            throw new EntidadYaExisteExcepcion("Usuario", $"Ya existe un usuario con el correo {solicitud.Correo}");
        }

        // Validar que la identificación sea única
        if (!string.IsNullOrWhiteSpace(solicitud.Identificacion))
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

        // Validar que la compañía existe (viene del token o del request)
        if (!solicitud.IdCompania.HasValue)
        {
            throw new ValidacionDominioExcepcion("El IdCompania es requerido");
        }

        var idCompania = solicitud.IdCompania.Value;
        var compania = await _companiaRepositorio.ObtenerPorIdAsync(idCompania, cancellationToken);
        if (compania == null)
        {
            throw new EntidadNoEncontradaExcepcion("Compañía", idCompania);
        }

        if (!compania.Activo)
        {
            throw new ValidacionDominioExcepcion("La compañía no está activa");
        }

        // Si la compañía es de tipo INTERNO, validar que el usuario existe en Entra ID
        if (compania.TipoCompania == TipoUsuario.Interno)
        {
            try
            {
                _logger.LogInformation("Validando existencia del usuario '{Correo}' en Entra ID interno", solicitud.Correo);
                var existeEnEntraId = await _servicioInternalEntraId.UsuarioExisteAsync(
                    solicitud.Correo,
                    cancellationToken);

                if (!existeEnEntraId)
                {
                    _logger.LogWarning("El usuario '{Correo}' no se encuentra registrado en Entra ID", solicitud.Correo);
                    throw new ValidacionDominioExcepcion($"El usuario con correo {solicitud.Correo} no se encuentra registrado en Entra ID");
                }

                _logger.LogInformation("Usuario '{Correo}' validado exitosamente en Entra ID interno", solicitud.Correo);
            }
            catch (ValidacionDominioExcepcion)
            {
                // Re-lanzar excepciones de validación
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al validar usuario '{Correo}' en Entra ID interno", solicitud.Correo);
                throw new ValidacionDominioExcepcion($"Error al validar el usuario en Entra ID: {ex.Message}");
            }
        }

        // Validar que el perfil pertenece a la misma compañía (opcional pero recomendado)
        var perfilDto = await _servicioPerfilUsuario.ObtenerPerfilPorIdAsync(solicitud.IdPerfil, cancellationToken);
        if (perfilDto != null)
        {
            if (perfilDto.IdCompania != idCompania)
            {
                throw new ValidacionDominioExcepcion("El perfil no pertenece a la compañía especificada");
            }
        }

        // Crear entidad de usuario
        // El tipo del usuario se toma del TipoCompania de la compañía
        var estado = solicitud.Estado ?? true; // Por defecto ACTIVO si no se envía
        var usuario = new UsuarioEntidad(
            correo: solicitud.Correo,
            hashCorreo: hashCorreo,
            nombre: solicitud.Nombres,
            apellido: solicitud.Apellidos,
            tipo: compania.TipoCompania, // Tomar el TipoCompania de la compañía
            idCompania: idCompania,
            documento: solicitud.Identificacion ?? string.Empty,
            nombreUsuario: solicitud.Correo,
            usuarioAuditoria: "sistema"
        );

        // Establecer estado
        if (!estado)
        {
            usuario.Desactivar("sistema");
        }

        // Validar zona jerárquica si se proporciona
        if (solicitud.IdZonaJerarquia.HasValue)
        {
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
            
            if (zona != null && zona.IdCompania != idCompania)
            {
                throw new ValidacionDominioExcepcion("La zona jerárquica no pertenece a la compañía especificada");
            }
        }

        // Validar lugares si se proporcionan
        if (solicitud.Lugares != null && solicitud.Lugares.Any())
        {
            var idLugares = solicitud.Lugares.Select(l => l.IdLugar).ToList();
            var lugaresExisten = await _lugarRepositorio.ExistenYEstanActivosAsync(idLugares, cancellationToken);
            
            if (!lugaresExisten)
            {
                throw new EntidadNoEncontradaExcepcion("Lugar", "Uno o más lugares no existen o no están activos");
            }

            // Validar que todos los lugares pertenecen a la misma compañía
            foreach (var idLugar in idLugares)
            {
                var lugar = await _lugarRepositorio.ObtenerPorIdAsync(idLugar, cancellationToken);
                if (lugar != null && lugar.IdCompania != idCompania)
                {
                    throw new ValidacionDominioExcepcion($"El lugar {idLugar} no pertenece a la compañía especificada");
                }
            }
        }

        // Persistir usuario
        await _usuarioRepositorio.AgregarAsync(usuario, cancellationToken);
        await _usuarioRepositorio.GuardarCambiosAsync(cancellationToken);

        _logger.LogInformation("Usuario creado exitosamente con ID: {IdUsuario}", usuario.IdUsuario);

        // Crear relación UsuarioZona si se proporciona
        if (solicitud.IdZonaJerarquia.HasValue)
        {
            var usuarioZona = new UsuarioZona(
                idUsuario: usuario.IdUsuario,
                idZona: solicitud.IdZonaJerarquia.Value,
                usuarioAuditoria: "sistema"
            );
            await _usuarioZonaRepositorio.AgregarAsync(usuarioZona, cancellationToken);
            await _usuarioZonaRepositorio.GuardarCambiosAsync(cancellationToken);
            _logger.LogInformation("Relación UsuarioZona creada para usuario {IdUsuario} y zona {IdZona}", 
                usuario.IdUsuario, solicitud.IdZonaJerarquia.Value);
        }

        // Crear relaciones UsuarioLugar si se proporcionan
        if (solicitud.Lugares != null && solicitud.Lugares.Any())
        {
            var usuarioLugares = solicitud.Lugares.Select(l => new UsuarioLugar(
                idUsuario: usuario.IdUsuario,
                idLugar: l.IdLugar,
                usuarioAuditoria: "sistema"
            )).ToList();

            await _usuarioLugarRepositorio.AgregarRangoAsync(usuarioLugares, cancellationToken);
            await _usuarioLugarRepositorio.GuardarCambiosAsync(cancellationToken);
            _logger.LogInformation("Relaciones UsuarioLugar creadas para usuario {IdUsuario} con {CantidadLugares} lugares", 
                usuario.IdUsuario, usuarioLugares.Count);
        }

        // Si la compañía es de tipo EXTERNO, crear invitación en Entra External ID
        if (compania.TipoCompania == TipoUsuario.Externo)
        {
            try
            {
                // Verificar si el usuario ya existe en Entra External ID
                var existeEnEntraId = await _servicioExternalEntraId.UsuarioExisteAsync(
                    solicitud.Correo,
                    cancellationToken);

                if (!existeEnEntraId)
                {
                    var nombreCompleto = $"{solicitud.Nombres} {solicitud.Apellidos}";
                    var entraIdUserId = await _servicioExternalEntraId.CrearInvitacionAsync(
                        solicitud.Correo,
                        nombreCompleto,
                        cancellationToken);

                    if (!string.IsNullOrEmpty(entraIdUserId))
                    {
                        _logger.LogInformation(
                            "Invitación creada en Entra External ID para usuario '{Correo}'. Usuario ID: {EntraIdUserId}",
                            solicitud.Correo,
                            entraIdUserId);
                    }
                    else
                    {
                        _logger.LogWarning(
                            "No se pudo crear la invitación en Entra External ID para '{Correo}', pero el usuario local fue creado exitosamente",
                            solicitud.Correo);
                    }
                }
                else
                {
                    _logger.LogInformation(
                        "El usuario '{Correo}' ya existe en Entra External ID. No se creó invitación duplicada",
                        solicitud.Correo);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error al crear invitación en Entra External ID para usuario '{Correo}', pero el usuario local fue creado exitosamente",
                    solicitud.Correo);
                // No lanzar excepción para no afectar la creación local del usuario
            }
        }

        // Construir jerarquías de zona y lugares si fueron asignados
        ZonaJerarquiaDto? zonaJerarquia = null;
        if (solicitud.IdZonaJerarquia.HasValue)
        {
            zonaJerarquia = await ConstruirJerarquiaZonaHaciaArribaAsync(solicitud.IdZonaJerarquia.Value, cancellationToken);
        }

        var lugaresJerarquia = new List<LugarJerarquiaDto>();
        if (solicitud.Lugares != null && solicitud.Lugares.Any())
        {
            foreach (var lugarSolicitud in solicitud.Lugares)
            {
                var lugarJerarquia = await ConstruirJerarquiaLugarHaciaArribaAsync(lugarSolicitud.IdLugar, cancellationToken);
                if (lugarJerarquia != null)
                {
                    lugaresJerarquia.Add(lugarJerarquia);
                }
            }
        }

        // Mapear a respuesta
        return new UsuarioRespuesta(
            usuario.IdUsuario,
            solicitud.Correo,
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
