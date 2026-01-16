using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Servicios;
using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using UsuarioEntidad = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Usuario;
using UsuarioZona = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.UsuarioZona;
using UsuarioLugar = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.UsuarioLugar;
using TipoUsuario = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.TipoUsuario;
using Lugar = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Lugar;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para crear un nuevo usuario según el prompt
/// </summary>
public partial class CrearUsuarioCasoDeUso
{
    private const string UsuarioSistema = "sistema";
    
    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.IgnoreCase)]
    private static partial Regex EmailRegex();
    
    [GeneratedRegex(@"^\d+$")]
    private static partial Regex SoloDigitosRegex();
    
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly ICompaniaRepositorio _companiaRepositorio;
    private readonly ICompaniaNegocioRepositorio _companiaNegocioRepositorio;
    private readonly IJerarquiaZonaRepositorio _jerarquiaZonaRepositorio;
    private readonly ILugarRepositorio _lugarRepositorio;
    private readonly IUsuarioZonaRepositorio _usuarioZonaRepositorio;
    private readonly IUsuarioLugarRepositorio _usuarioLugarRepositorio;
    private readonly IServicioHash _servicioHash;
    private readonly IServicioPerfilUsuario _servicioPerfilUsuario;
    private readonly IServicioExternalEntraId _servicioExternalEntraId;
    private readonly IServicioInternalEntraId _servicioInternalEntraId;
    private readonly ILogger<CrearUsuarioCasoDeUso> _logger;

    public CrearUsuarioCasoDeUso(DatosCrearUsuarioCasoDeUso datos)
    {
        ArgumentNullException.ThrowIfNull(datos);

        _usuarioRepositorio = datos.UsuarioRepositorio;
        _companiaRepositorio = datos.CompaniaRepositorio;
        _companiaNegocioRepositorio = datos.CompaniaNegocioRepositorio;
        _jerarquiaZonaRepositorio = datos.JerarquiaZonaRepositorio;
        _lugarRepositorio = datos.LugarRepositorio;
        _usuarioZonaRepositorio = datos.UsuarioZonaRepositorio;
        _usuarioLugarRepositorio = datos.UsuarioLugarRepositorio;
        _servicioHash = datos.ServicioHash;
        _servicioPerfilUsuario = datos.ServicioPerfilUsuario;
        _servicioExternalEntraId = datos.ServicioExternalEntraId;
        _servicioInternalEntraId = datos.ServicioInternalEntraId;
        _logger = datos.Logger;
    }

    public Task<UsuarioRespuesta> EjecutarAsync(
        CrearUsuarioComando comando,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(comando);
        return EjecutarAsync(comando.Solicitud, cancellationToken);
    }

    public async Task<UsuarioRespuesta> EjecutarAsync(
        CrearUsuarioSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        // Validar formato de correo electrónico
        if (!ValidarFormatoCorreo(solicitud.Correo))
        {
            throw new ValidacionDominioExcepcion("El formato del correo electrónico no es válido");
        }

        // Validar que TipoIdentificacion y CodigoIdentificacion sean proporcionados
        if (solicitud.TipoIdentificacion == Guid.Empty)
        {
            throw new ValidacionDominioExcepcion("El TipoIdentificacion es requerido");
        }

        if (string.IsNullOrWhiteSpace(solicitud.CodigoIdentificacion))
        {
            throw new ValidacionDominioExcepcion("El CodigoIdentificacion es requerido");
        }

        // Validar identificación según el código de identificación
        ValidarIdentificacion(solicitud.Identificacion, solicitud.CodigoIdentificacion);

        // Validar que el correo sea único
        var correoNormalizado = solicitud.Correo.Trim().ToLowerInvariant();
        if (await _usuarioRepositorio.ExistePorCorreoAsync(correoNormalizado, cancellationToken))
        {
            var correoDuplicado = solicitud.Correo;
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("Intento de crear usuario con correo duplicado: {Correo}", correoDuplicado);
            }
            throw new EntidadYaExisteExcepcion("Usuario", $"Ya existe un usuario con el correo {solicitud.Correo}");
        }

        // Validar que el perfil exista y esté activo (vía gRPC)
        var perfilActivo = await _servicioPerfilUsuario.VerificarPerfilActivoAsync(solicitud.IdPerfil, cancellationToken);
        if (!perfilActivo)
        {
            throw new EntidadNoEncontradaExcepcion("Perfil", solicitud.IdPerfil);
        }

        // Validar que el IdTenant (IdCompania en el request ahora representa IdTenant) existe
        if (!solicitud.IdCompania.HasValue)
        {
            throw new ValidacionDominioExcepcion("El IdCompania (IdTenant) es requerido");
        }

        var idTenant = solicitud.IdCompania.Value; // Ahora representa IdTenant de CompaniaNegocio
        
        // Obtener la relación de negocio (tenant)
        var companiaNegocio = await _companiaNegocioRepositorio.ObtenerPorIdAsync(idTenant, cancellationToken);
        if (companiaNegocio == null)
        {
            throw new EntidadNoEncontradaExcepcion("Relación de Negocio (Tenant)", idTenant);
        }

        if (!companiaNegocio.Activo)
        {
            throw new ValidacionDominioExcepcion("La relación de negocio (tenant) no está activa");
        }

        // Obtener la compañía real desde la relación de negocio
        var compania = await _companiaRepositorio.ObtenerPorIdAsync(companiaNegocio.IdCompania, cancellationToken);
        if (compania == null)
        {
            throw new EntidadNoEncontradaExcepcion("Compañía", companiaNegocio.IdCompania);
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
                var existeEnEntraId = await _servicioInternalEntraId.UsuarioExisteAsync(
                    solicitud.Correo,
                    cancellationToken);

                if (!existeEnEntraId)
                {
                    throw new ValidacionDominioExcepcion($"El usuario con correo {solicitud.Correo} no se encuentra registrado en Entra ID");
                }
            }
            catch (ValidacionDominioExcepcion)
            {
                // Re-lanzar excepciones de validación
                throw;
            }
            catch (Exception ex)
            {
                var correoError = solicitud.Correo;
                if (_logger.IsEnabled(LogLevel.Error))
                {
                    _logger.LogError(ex, "Error al validar usuario '{Correo}' en Entra ID interno", correoError);
                }
                throw new ValidacionDominioExcepcion($"Error al validar el usuario en Entra ID: {ex.Message}");
            }
        }

        // Validar que el perfil pertenece al mismo tenant (opcional pero recomendado)
        var perfilDto = await _servicioPerfilUsuario.ObtenerPerfilPorIdAsync(solicitud.IdPerfil, cancellationToken);
        if (perfilDto != null && perfilDto.IdCompania != idTenant)
        {
            // El perfil también debe usar IdTenant ahora, pero por compatibilidad temporal comparamos con IdTenant
            throw new ValidacionDominioExcepcion("El perfil no pertenece al tenant especificado");
        }

        // Crear entidad de usuario
        // El tipo del usuario se toma del TipoCompania de la compañía
        // NOTA: idCompania ahora almacena IdTenant de CompaniaNegocio
        var estado = solicitud.Estado ?? true; // Por defecto ACTIVO si no se envía
        var usuario = new UsuarioEntidad(new DatosUsuario(
            solicitud.Correo,
            solicitud.Nombres,
            solicitud.Apellidos,
            compania.TipoCompania, // Tomar el TipoCompania de la compañía
            idTenant, // Ahora almacena IdTenant de CompaniaNegocio
            Documento: solicitud.Identificacion ?? string.Empty,
            NombreUsuario: solicitud.Correo,
            UsuarioAuditoria: UsuarioSistema));

        // Establecer tipo y código de identificación (requeridos)
        usuario.EstablecerIdentificacion(
            solicitud.TipoIdentificacion,
            solicitud.CodigoIdentificacion,
            UsuarioSistema);

        // Establecer estado
        if (!estado)
        {
            usuario.Desactivar(UsuarioSistema);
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

            // Validar que la zona pertenece al mismo tenant
            var zona = await _jerarquiaZonaRepositorio.ObtenerPorIdAsync(
                solicitud.IdZonaJerarquia.Value, 
                cancellationToken);
            
            if (zona != null && zona.IdCompania != idTenant)
            {
                throw new ValidacionDominioExcepcion("La zona jerárquica no pertenece al tenant especificado");
            }
        }

        // Validar lugares si se proporcionan
        if (solicitud.Lugares != null && solicitud.Lugares.Count > 0)
        {
            var idLugares = solicitud.Lugares.Select(l => l.IdLugar).ToList();
            var lugaresExisten = await _lugarRepositorio.ExistenYEstanActivosAsync(idLugares, cancellationToken);
            
            if (!lugaresExisten)
            {
                throw new EntidadNoEncontradaExcepcion("Lugar", "Uno o más lugares no existen o no están activos");
            }

            // Validar que todos los lugares pertenecen al mismo tenant
            foreach (var idLugar in idLugares)
            {
                var lugar = await _lugarRepositorio.ObtenerPorIdAsync(idLugar, cancellationToken);
                if (lugar != null && lugar.IdCompania != idTenant)
                {
                    throw new ValidacionDominioExcepcion($"El lugar {idLugar} no pertenece al tenant especificado");
                }
            }
        }

        // Persistir usuario
        await _usuarioRepositorio.AgregarAsync(usuario, cancellationToken);
        await _usuarioRepositorio.GuardarCambiosAsync(cancellationToken);

        // Asignar perfil al usuario vía gRPC
        try
        {
            await _servicioPerfilUsuario.AsignarPerfilAUsuarioAsync(
                usuario.IdUsuario,
                solicitud.IdPerfil,
                idTenant, // Ahora enviamos IdTenant
                cancellationToken);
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
                usuarioAuditoria: UsuarioSistema
            );
            await _usuarioZonaRepositorio.AgregarAsync(usuarioZona, cancellationToken);
            await _usuarioZonaRepositorio.GuardarCambiosAsync(cancellationToken);
        }

        // Crear relaciones UsuarioLugar si se proporcionan
        if (solicitud.Lugares != null && solicitud.Lugares.Count > 0)
        {
            var usuarioLugares = solicitud.Lugares.Select(l => new UsuarioLugar(
                idUsuario: usuario.IdUsuario,
                idLugar: l.IdLugar,
                usuarioAuditoria: UsuarioSistema
            )).ToList();

            await _usuarioLugarRepositorio.AgregarRangoAsync(usuarioLugares, cancellationToken);
            await _usuarioLugarRepositorio.GuardarCambiosAsync(cancellationToken);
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

                    if (string.IsNullOrEmpty(entraIdUserId))
                    {
                        var correo = solicitud.Correo;
                        if (_logger.IsEnabled(LogLevel.Warning))
                        {
                            _logger.LogWarning(
                                "No se pudo crear la invitación en Entra External ID para '{Correo}', pero el usuario local fue creado exitosamente",
                                correo);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                var correoError = solicitud.Correo;
                if (_logger.IsEnabled(LogLevel.Error))
                {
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
        if (solicitud.Lugares != null && solicitud.Lugares.Count > 0)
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
            usuario.Nombre,
            usuario.Apellido,
            usuario.NombreCompleto,
            usuario.Documento,
            usuario.Tipo,
            usuario.Tipo.ToString(),
            usuario.IdCompania,
            solicitud.IdPerfil, // ID del perfil asignado al crear el usuario
            usuario.Activo,
            usuario.FechaCreacion,
            usuario.FechaModificacion,
            zonaJerarquia,
            lugaresJerarquia,
            usuario.TipoIdentificacion,
            usuario.CodigoIdentificacion
        );
    }

    private static bool ValidarFormatoCorreo(string correo)
    {
        if (string.IsNullOrWhiteSpace(correo))
            return false;

        try
        {
            return EmailRegex().IsMatch(correo);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Valida la identificación según el código de identificación
    /// </summary>
    private static void ValidarIdentificacion(string identificacion, string codigoIdentificacion)
    {
        if (string.IsNullOrWhiteSpace(identificacion))
        {
            throw new ValidacionDominioExcepcion("La identificación es requerida cuando se especifica el código de identificación");
        }

        var codigoNormalizado = codigoIdentificacion.Trim().ToUpperInvariant();

        switch (codigoNormalizado)
        {
            case "CED":
                // Validar que sean solo números y longitud 10
                if (!SoloDigitosRegex().IsMatch(identificacion))
                {
                    throw new ValidacionDominioExcepcion("La cédula debe contener solo números");
                }
                if (identificacion.Length != 10)
                {
                    throw new ValidacionDominioExcepcion("La cédula debe tener exactamente 10 dígitos");
                }
                break;

            case "PAS":
                // Validar que tenga longitud 13 exactamente
                if (identificacion.Length != 13)
                {
                    throw new ValidacionDominioExcepcion("El pasaporte debe tener exactamente 13 caracteres");
                }
                break;

            case "RUC":
                // Validar que sean solo números y longitud 13
                if (!SoloDigitosRegex().IsMatch(identificacion))
                {
                    throw new ValidacionDominioExcepcion("El RUC debe contener solo números");
                }
                if (identificacion.Length != 13)
                {
                    throw new ValidacionDominioExcepcion("El RUC debe tener exactamente 13 dígitos");
                }
                break;

            default:
                // Si el código no es reconocido, no validamos formato específico
                // pero permitimos que continúe
                break;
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

public sealed record DatosCrearUsuarioCasoDeUso(
    IUsuarioRepositorio UsuarioRepositorio,
    ICompaniaRepositorio CompaniaRepositorio,
    ICompaniaNegocioRepositorio CompaniaNegocioRepositorio,
    IJerarquiaZonaRepositorio JerarquiaZonaRepositorio,
    ILugarRepositorio LugarRepositorio,
    IUsuarioZonaRepositorio UsuarioZonaRepositorio,
    IUsuarioLugarRepositorio UsuarioLugarRepositorio,
    IServicioHash ServicioHash,
    IServicioPerfilUsuario ServicioPerfilUsuario,
    IServicioExternalEntraId ServicioExternalEntraId,
    IServicioInternalEntraId ServicioInternalEntraId,
    ILogger<CrearUsuarioCasoDeUso> Logger);

public sealed record CrearUsuarioComando(CrearUsuarioSolicitud Solicitud);

public static class FabricaCrearUsuarioCasoDeUso
{
    public static CrearUsuarioCasoDeUso Crear(DatosCrearUsuarioCasoDeUso datos)
    {
        ArgumentNullException.ThrowIfNull(datos);
        return new CrearUsuarioCasoDeUso(datos);
    }
}
