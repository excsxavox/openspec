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
using Lugar = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Lugar;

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
        _servicioPerfilUsuario = servicioPerfilUsuario;
        _servicioExternalEntraId = servicioExternalEntraId;
        _servicioInternalEntraId = servicioInternalEntraId;
        _logger = logger;
    }

    public async Task<UsuarioRespuesta> EjecutarAsync(
        CrearUsuarioSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        if (_logger.IsEnabled(LogLevel.Information))
        {
            var correoCrear = solicitud.Correo;
            _logger.LogInformation("Creando usuario con correo: {Correo}", correoCrear);
        }

        // Validar formato de correo electrónico
        if (!ValidarFormatoCorreo(solicitud.Correo))
        {
            throw new ValidacionDominioExcepcion("El formato del correo electrónico no es válido");
        }

        // Validar que el correo sea único (validación por correo directo)
        var correoNormalizado = solicitud.Correo.Trim().ToLowerInvariant();
        if (await _usuarioRepositorio.ExistePorCorreoAsync(correoNormalizado, cancellationToken))
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                var correoDuplicado = solicitud.Correo;
                _logger.LogWarning("Intento de crear usuario con correo duplicado: {Correo}", correoDuplicado);
            }
            throw new EntidadYaExisteExcepcion("Usuario", $"Ya existe un usuario con el correo {solicitud.Correo}");
        }

        // Validar que el correo sea único (validación por hash para mayor seguridad)
        var hashCorreo = _servicioHash.GenerarSha256(correoNormalizado);
        if (await _usuarioRepositorio.ExistePorHashCorreoAsync(hashCorreo, cancellationToken))
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                var correoHashDuplicado = solicitud.Correo;
                _logger.LogWarning("Intento de crear usuario con hash de correo duplicado: {Correo}", correoHashDuplicado);
            }
            throw new EntidadYaExisteExcepcion("Usuario", $"Ya existe un usuario con el correo {solicitud.Correo}");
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
                if (_logger.IsEnabled(LogLevel.Information))
                {
                    var correoValidar = solicitud.Correo;
                    _logger.LogInformation("Validando existencia del usuario '{Correo}' en Entra ID interno", correoValidar);
                }
                var existeEnEntraId = await _servicioInternalEntraId.UsuarioExisteAsync(
                    solicitud.Correo,
                    cancellationToken);

                if (!existeEnEntraId)
                {
                    if (_logger.IsEnabled(LogLevel.Warning))
                    {
                        _logger.LogWarning("El usuario '{Correo}' no se encuentra registrado en Entra ID", solicitud.Correo);
                    }
                    throw new ValidacionDominioExcepcion($"El usuario con correo {solicitud.Correo} no se encuentra registrado en Entra ID");
                }

                if (_logger.IsEnabled(LogLevel.Information))
                {
                    var correoValidado = solicitud.Correo;
                    _logger.LogInformation("Usuario '{Correo}' validado exitosamente en Entra ID interno", correoValidado);
                }
            }
            catch (ValidacionDominioExcepcion)
            {
                // Re-lanzar excepciones de validación
                throw;
            }
            catch (Exception ex)
            {
                if (_logger.IsEnabled(LogLevel.Error))
                {
                    var correoError = solicitud.Correo;
                    _logger.LogError(ex, "Error al validar usuario '{Correo}' en Entra ID interno", correoError);
                }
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

            if (_logger.IsEnabled(LogLevel.Information))
            {
                var idUsuario = usuario.IdUsuario;
                _logger.LogInformation("Usuario creado exitosamente con ID: {IdUsuario}", idUsuario);
            }

        // Asignar perfil al usuario vía gRPC
        try
        {
            await _servicioPerfilUsuario.AsignarPerfilAUsuarioAsync(
                usuario.IdUsuario,
                solicitud.IdPerfil,
                idCompania,
                cancellationToken);
            if (_logger.IsEnabled(LogLevel.Information))
            {
                var idUsuario = usuario.IdUsuario;
                var idPerfil = solicitud.IdPerfil;
                _logger.LogInformation("Perfil {IdPerfil} asignado exitosamente al usuario {IdUsuario}", 
                    idPerfil, idUsuario);
            }
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                var idPerfilError = solicitud.IdPerfil;
                var idUsuarioError = usuario.IdUsuario;
                _logger.LogError(ex, 
                    "Error al asignar perfil {IdPerfil} al usuario {IdUsuario}. El usuario fue creado pero sin perfil asignado.", 
                    idPerfilError, idUsuarioError);
            }
            // No lanzar excepción para no afectar la creación del usuario, pero registrar el error
        }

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
            if (_logger.IsEnabled(LogLevel.Information))
            {
                var idUsuario = usuario.IdUsuario;
                var idZona = solicitud.IdZonaJerarquia.Value;
                _logger.LogInformation("Relación UsuarioZona creada para usuario {IdUsuario} y zona {IdZona}", 
                    idUsuario, idZona);
            }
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
            if (_logger.IsEnabled(LogLevel.Information))
            {
                var idUsuario = usuario.IdUsuario;
                var cantidadLugares = usuarioLugares.Count;
                _logger.LogInformation("Relaciones UsuarioLugar creadas para usuario {IdUsuario} con {CantidadLugares} lugares", 
                    idUsuario, cantidadLugares);
            }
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
                        if (_logger.IsEnabled(LogLevel.Information))
                        {
                            var correo = solicitud.Correo;
                            _logger.LogInformation(
                                "Invitación creada en Entra External ID para usuario '{Correo}'. Usuario ID: {EntraIdUserId}",
                                correo,
                                entraIdUserId);
                        }
                    }
                    else
                    {
                        if (_logger.IsEnabled(LogLevel.Warning))
                        {
                            var correo = solicitud.Correo;
                            _logger.LogWarning(
                                "No se pudo crear la invitación en Entra External ID para '{Correo}', pero el usuario local fue creado exitosamente",
                                correo);
                        }
                    }
                }
                else
                {
                    if (_logger.IsEnabled(LogLevel.Information))
                    {
                        var correo = solicitud.Correo;
                        _logger.LogInformation(
                            "El usuario '{Correo}' ya existe en Entra External ID. No se creó invitación duplicada",
                            correo);
                    }
                }
            }
            catch (Exception ex)
            {
                if (_logger.IsEnabled(LogLevel.Error))
                {
                    var correoError = solicitud.Correo;
                    _logger.LogError(ex,
                        "Error al crear invitación en Entra External ID para usuario '{Correo}', pero el usuario local fue creado exitosamente",
                        correoError);
                }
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
                var lugarJerarquia = await ConstruirJerarquiaLugarDesdeRaizAsync(lugarSolicitud.IdLugar, cancellationToken);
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
            solicitud.IdPerfil, // ID del perfil asignado al crear el usuario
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
    /// Construye la jerarquía de lugar desde la raíz hacia la hoja
    /// Primero encuentra la raíz subiendo por los padres, luego construye hacia abajo hasta la hoja original
    /// </summary>
    private async Task<LugarJerarquiaDto?> ConstruirJerarquiaLugarDesdeRaizAsync(
        Guid idLugarHoja,
        CancellationToken cancellationToken)
    {
        // Paso 1: Encontrar la raíz subiendo por todos los padres
        var lugarActual = await _lugarRepositorio.ObtenerPorIdAsync(idLugarHoja, cancellationToken);
        if (lugarActual == null || !lugarActual.Activo)
        {
            return null;
        }

        // Construir lista de lugares desde la hoja hasta la raíz
        var lugaresHaciaRaiz = new List<Lugar>();
        var lugar = lugarActual;
        
        while (lugar != null)
        {
            lugaresHaciaRaiz.Add(lugar);
            if (lugar.IdLugarPadre.HasValue)
            {
                lugar = await _lugarRepositorio.ObtenerPorIdAsync(lugar.IdLugarPadre.Value, cancellationToken);
                if (lugar == null || !lugar.Activo)
                {
                    break;
                }
            }
            else
            {
                break; // Llegamos a la raíz
            }
        }

        // Si solo hay un lugar, retornar sin padre
        if (lugaresHaciaRaiz.Count == 1)
        {
            var lugarUnico = lugaresHaciaRaiz[0];
            return new LugarJerarquiaDto(
                IdLugar: lugarUnico.IdLugar,
                IdZona: lugarUnico.IdZona,
                CodigoLugar: lugarUnico.CodigoLugar,
                NombreLugar: lugarUnico.NombreLugar,
                LugarPadre: null
            );
        }

        // Paso 2: Construir desde la hoja hacia la raíz, luego invertir para retornar la raíz
        // La lista tiene: [Hoja (índice 0), Padre (índice 1), ..., Raíz (último índice)]
        // Primero construimos: Hoja -> Padre -> ... -> Raíz
        // Luego invertimos para que la raíz tenga a sus hijos como "padres" y retornamos la raíz
        
        // Construir desde la hoja hacia la raíz
        LugarJerarquiaDto? hoja = null;
        for (int i = 0; i < lugaresHaciaRaiz.Count; i++)
        {
            var lugarDto = lugaresHaciaRaiz[i];
            hoja = new LugarJerarquiaDto(
                IdLugar: lugarDto.IdLugar,
                IdZona: lugarDto.IdZona,
                CodigoLugar: lugarDto.CodigoLugar,
                NombreLugar: lugarDto.NombreLugar,
                LugarPadre: hoja // El elemento anterior es el padre
            );
        }
        
        // Recopilar todos los elementos desde la hoja hasta la raíz
        var elementos = new List<LugarJerarquiaDto>();
        var temp = hoja;
        while (temp != null)
        {
            elementos.Add(temp);
            temp = temp.LugarPadre;
        }
        
        // Construir desde la raíz (último elemento) hacia la hoja (primer elemento)
        // Cada elemento apunta al siguiente como "padre" para que la raíz se muestre primero
        LugarJerarquiaDto? raiz = null;
        for (int i = elementos.Count - 1; i >= 0; i--)
        {
            var elemento = elementos[i];
            raiz = new LugarJerarquiaDto(
                IdLugar: elemento.IdLugar,
                IdZona: elemento.IdZona,
                CodigoLugar: elemento.CodigoLugar,
                NombreLugar: elemento.NombreLugar,
                LugarPadre: raiz // El elemento anterior será el "padre" (aunque sea hijo conceptualmente)
            );
        }

        return raiz;
    }
}
