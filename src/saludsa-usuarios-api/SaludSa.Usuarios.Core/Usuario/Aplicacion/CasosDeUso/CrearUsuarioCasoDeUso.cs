using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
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
    private readonly IServicioPerfilUsuario _servicioPerfilUsuario;
    private readonly IServicioExternalEntraId _servicioExternalEntraId;
    private readonly IServicioInternalEntraId _servicioInternalEntraId;
    private readonly ILoggerPort _loggerEventGrid;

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
        _servicioPerfilUsuario = datos.ServicioPerfilUsuario;
        _servicioExternalEntraId = datos.ServicioExternalEntraId;
        _servicioInternalEntraId = datos.ServicioInternalEntraId;
        _loggerEventGrid = datos.Logger;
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
        ArgumentNullException.ThrowIfNull(solicitud);

        ValidarSolicitudBasica(solicitud);

        await ValidarCorreoUnicoAsync(solicitud, cancellationToken);

        await ValidarPerfilActivoAsync(solicitud.IdPerfil, cancellationToken);

        var contextoTenant = await ObtenerContextoTenantAsync(solicitud, cancellationToken);
        var idTenant = contextoTenant.IdTenant;
        var compania = contextoTenant.Compania;

        await ValidarUsuarioEntraInternoSiAplicaAsync(compania, solicitud, cancellationToken);

        await ValidarPerfilPerteneceTenantAsync(solicitud.IdPerfil, idTenant, cancellationToken);

        var usuario = CrearUsuarioEntidad(solicitud, compania.TipoCompania, idTenant);

        // Establecer tipo y código de identificación (requeridos)
        usuario.EstablecerIdentificacion(
            solicitud.TipoIdentificacion,
            solicitud.CodigoIdentificacion,
            UsuarioSistema);

        AplicarEstadoUsuario(usuario, solicitud.Estado);

        await ValidarZonaJerarquicaAsync(solicitud.IdZonaJerarquia, idTenant, cancellationToken);

        await ValidarLugaresAsync(solicitud.Lugares, idTenant, cancellationToken);

        await GuardarUsuarioAsync(usuario, cancellationToken);

        await AsignarPerfilUsuarioAsync(usuario.IdUsuario, solicitud.IdPerfil, idTenant, cancellationToken);

        await CrearRelacionUsuarioZonaAsync(usuario.IdUsuario, solicitud.IdZonaJerarquia, cancellationToken);

        await CrearRelacionesUsuarioLugaresAsync(usuario.IdUsuario, solicitud.Lugares, cancellationToken);

        await InvitarEntraExternoSiAplicaAsync(compania.TipoCompania, solicitud, cancellationToken);

        var zonaJerarquia = await ObtenerJerarquiaZonaAsync(solicitud.IdZonaJerarquia, cancellationToken);
        var lugaresJerarquia = await ObtenerJerarquiasLugarAsync(usuario.IdUsuario, solicitud.Lugares, cancellationToken);

        return CrearRespuesta(usuario, solicitud, zonaJerarquia, lugaresJerarquia);
    }

    private static void ValidarSolicitudBasica(CrearUsuarioSolicitud solicitud)
    {
        if (!ValidarFormatoCorreo(solicitud.Correo))
        {
            throw new ValidacionDominioExcepcion("El formato del correo electrónico no es válido");
        }

        if (solicitud.TipoIdentificacion == Guid.Empty)
        {
            throw new ValidacionDominioExcepcion("El TipoIdentificacion es requerido");
        }

        if (string.IsNullOrWhiteSpace(solicitud.CodigoIdentificacion))
        {
            throw new ValidacionDominioExcepcion("El CodigoIdentificacion es requerido");
        }

        ValidarIdentificacion(solicitud.Identificacion, solicitud.CodigoIdentificacion);
    }

    private async Task ValidarCorreoUnicoAsync(
        CrearUsuarioSolicitud solicitud,
        CancellationToken cancellationToken)
    {
        var correoNormalizado = solicitud.Correo.Trim().ToLowerInvariant();
        if (await _usuarioRepositorio.ExistePorCorreoAsync(correoNormalizado, cancellationToken))
        {
            throw new EntidadYaExisteExcepcion("Usuario", $"Ya existe un usuario con el correo {solicitud.Correo}");
        }
    }

    private async Task ValidarPerfilActivoAsync(Guid idPerfil, CancellationToken cancellationToken)
    {
        var perfilActivo = await _servicioPerfilUsuario.VerificarPerfilActivoAsync(idPerfil, cancellationToken);
        if (!perfilActivo)
        {
            throw new EntidadNoEncontradaExcepcion("Perfil", idPerfil);
        }
    }

    private static Guid ObtenerIdTenant(CrearUsuarioSolicitud solicitud)
    {
        if (!solicitud.IdCompania.HasValue)
        {
            throw new ValidacionDominioExcepcion("El IdCompania (IdTenant) es requerido");
        }

        return solicitud.IdCompania.Value;
    }

    private async Task<(Guid IdTenant, Compania Compania)> ObtenerContextoTenantAsync(
        CrearUsuarioSolicitud solicitud,
        CancellationToken cancellationToken)
    {
        var idTenant = ObtenerIdTenant(solicitud);
        var companiaNegocio = await ObtenerCompaniaNegocioActivaAsync(idTenant, cancellationToken);
        var compania = await ObtenerCompaniaActivaAsync(companiaNegocio.IdCompania, cancellationToken);

        return (idTenant, compania);
    }

    private async Task<CompaniaNegocio> ObtenerCompaniaNegocioActivaAsync(
        Guid idTenant,
        CancellationToken cancellationToken)
    {
        var companiaNegocio = await _companiaNegocioRepositorio.ObtenerPorIdAsync(idTenant, cancellationToken);
        if (companiaNegocio == null)
        {
            throw new EntidadNoEncontradaExcepcion("Relación de Negocio (Tenant)", idTenant);
        }

        if (!companiaNegocio.Activo)
        {
            throw new ValidacionDominioExcepcion("La relación de negocio (tenant) no está activa");
        }

        return companiaNegocio;
    }

    private async Task<Compania> ObtenerCompaniaActivaAsync(Guid idCompania, CancellationToken cancellationToken)
    {
        var compania = await _companiaRepositorio.ObtenerPorIdAsync(idCompania, cancellationToken);
        if (compania == null)
        {
            throw new EntidadNoEncontradaExcepcion("Compañía", idCompania);
        }

        if (!compania.Activo)
        {
            throw new ValidacionDominioExcepcion("La compañía no está activa");
        }

        return compania;
    }

    private async Task ValidarUsuarioEntraInternoSiAplicaAsync(
        Compania compania,
        CrearUsuarioSolicitud solicitud,
        CancellationToken cancellationToken)
    {
        if (compania.TipoCompania != TipoUsuario.Interno)
        {
            return;
        }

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
            throw;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error($"Error al validar usuario '{solicitud.Correo}' en Entra ID interno", ex);
            throw new ValidacionDominioExcepcion($"Error al validar el usuario en Entra ID: {ex.Message}");
        }
    }

    private async Task ValidarPerfilPerteneceTenantAsync(
        Guid idPerfil,
        Guid idTenant,
        CancellationToken cancellationToken)
    {
        var perfilDto = await _servicioPerfilUsuario.ObtenerPerfilPorIdAsync(idPerfil, cancellationToken);
        if (perfilDto != null && perfilDto.IdCompania != idTenant)
        {
            throw new ValidacionDominioExcepcion("El perfil no pertenece al tenant especificado");
        }
    }

    private static UsuarioEntidad CrearUsuarioEntidad(
        CrearUsuarioSolicitud solicitud,
        TipoUsuario tipoCompania,
        Guid idTenant)
    {
        return new UsuarioEntidad(new DatosUsuario(
            solicitud.Correo,
            solicitud.Nombres,
            solicitud.Apellidos,
            tipoCompania,
            idTenant,
            Documento: solicitud.Identificacion ?? string.Empty,
            NombreUsuario: solicitud.Correo,
            UsuarioAuditoria: UsuarioSistema));
    }

    private static void AplicarEstadoUsuario(UsuarioEntidad usuario, bool? estado)
    {
        if (estado.HasValue && !estado.Value)
        {
            usuario.Desactivar(UsuarioSistema);
        }
    }

    private async Task ValidarZonaJerarquicaAsync(
        Guid? idZonaJerarquia,
        Guid idTenant,
        CancellationToken cancellationToken)
    {
        if (!idZonaJerarquia.HasValue)
        {
            return;
        }

        var zonaExiste = await _jerarquiaZonaRepositorio.ExisteYEstaActivaAsync(
            idZonaJerarquia.Value,
            cancellationToken);

        if (!zonaExiste)
        {
            throw new EntidadNoEncontradaExcepcion("Zona Jerárquica", idZonaJerarquia.Value);
        }

        var zona = await _jerarquiaZonaRepositorio.ObtenerPorIdAsync(
            idZonaJerarquia.Value,
            cancellationToken);

        if (zona != null && zona.IdCompania != idTenant)
        {
            throw new ValidacionDominioExcepcion("La zona jerárquica no pertenece al tenant especificado");
        }
    }

    private async Task ValidarLugaresAsync(
        List<LugarSolicitud>? lugares,
        Guid idTenant,
        CancellationToken cancellationToken)
    {
        if (lugares == null || lugares.Count == 0)
        {
            return;
        }

        var idLugares = lugares.Select(l => l.IdLugar).ToList();
        var lugaresExisten = await _lugarRepositorio.ExistenYEstanActivosAsync(idLugares, cancellationToken);

        if (!lugaresExisten)
        {
            throw new EntidadNoEncontradaExcepcion("Lugar", "Uno o más lugares no existen o no están activos");
        }

        foreach (var idLugar in idLugares)
        {
            var lugar = await _lugarRepositorio.ObtenerPorIdAsync(idLugar, cancellationToken);
            if (lugar != null && lugar.IdCompania != idTenant)
            {
                throw new ValidacionDominioExcepcion($"El lugar {idLugar} no pertenece al tenant especificado");
            }
        }
    }

    private async Task GuardarUsuarioAsync(UsuarioEntidad usuario, CancellationToken cancellationToken)
    {
        await _usuarioRepositorio.AgregarAsync(usuario, cancellationToken);
        await _usuarioRepositorio.GuardarCambiosAsync(cancellationToken);
    }

    private async Task AsignarPerfilUsuarioAsync(
        Guid idUsuario,
        Guid idPerfil,
        Guid idTenant,
        CancellationToken cancellationToken)
    {
        try
        {
            await _servicioPerfilUsuario.AsignarPerfilAUsuarioAsync(
                idUsuario,
                idPerfil,
                idTenant,
                cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                $"Error al asignar perfil {idPerfil} al usuario {idUsuario}. El usuario fue creado pero sin perfil asignado.",
                ex);
        }
    }

    private async Task CrearRelacionUsuarioZonaAsync(
        Guid idUsuario,
        Guid? idZonaJerarquia,
        CancellationToken cancellationToken)
    {
        if (!idZonaJerarquia.HasValue)
        {
            return;
        }

        var usuarioZona = new UsuarioZona(
            idUsuario: idUsuario,
            idZona: idZonaJerarquia.Value,
            usuarioAuditoria: UsuarioSistema);

        await _usuarioZonaRepositorio.AgregarAsync(usuarioZona, cancellationToken);
        await _usuarioZonaRepositorio.GuardarCambiosAsync(cancellationToken);
    }

    private async Task CrearRelacionesUsuarioLugaresAsync(
        Guid idUsuario,
        List<LugarSolicitud>? lugares,
        CancellationToken cancellationToken)
    {
        if (lugares == null || lugares.Count == 0)
        {
            return;
        }

        var usuarioLugares = lugares.Select(l => new UsuarioLugar(
            idUsuario: idUsuario,
            idLugar: l.IdLugar,
            usuarioAuditoria: UsuarioSistema)).ToList();

        await _usuarioLugarRepositorio.AgregarRangoAsync(usuarioLugares, cancellationToken);
        await _usuarioLugarRepositorio.GuardarCambiosAsync(cancellationToken);
    }

    private async Task InvitarEntraExternoSiAplicaAsync(
        TipoUsuario tipoCompania,
        CrearUsuarioSolicitud solicitud,
        CancellationToken cancellationToken)
    {
        if (tipoCompania != TipoUsuario.Externo)
        {
            return;
        }

        try
        {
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

                _ = entraIdUserId;
            }
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                $"Error al crear invitación en Entra External ID para usuario '{solicitud.Correo}', pero el usuario local fue creado exitosamente",
                ex);
        }
    }

    private async Task<ZonaJerarquiaDto?> ObtenerJerarquiaZonaAsync(
        Guid? idZonaJerarquia,
        CancellationToken cancellationToken)
    {
        if (!idZonaJerarquia.HasValue)
        {
            return null;
        }

        return await ConstruirJerarquiaZonaHaciaArribaAsync(idZonaJerarquia.Value, cancellationToken);
    }

    private async Task<List<LugarJerarquiaDto>> ObtenerJerarquiasLugarAsync(
        Guid idUsuario,
        List<LugarSolicitud>? lugares,
        CancellationToken cancellationToken)
    {
        var lugaresJerarquia = new List<LugarJerarquiaDto>();
        if (lugares == null || lugares.Count == 0)
        {
            return lugaresJerarquia;
        }

        // Obtener UsuarioLugares desde la base de datos para obtener FechaCreacion
        var usuarioLugares = await _usuarioLugarRepositorio.ObtenerPorUsuarioAsync(idUsuario, cancellationToken);
        var usuarioLugaresDict = usuarioLugares.ToDictionary(ul => ul.IdLugar, ul => ul.FechaCreacion);

        foreach (var lugarSolicitud in lugares)
        {
            // Obtener FechaCreacion desde la base de datos
            var fechaCreacion = usuarioLugaresDict.TryGetValue(lugarSolicitud.IdLugar, out var fecha) ? fecha : (DateTime?)null;
            
            var lugarJerarquia = await ConstruirJerarquiaLugarDesdeRaizAsync(
                lugarSolicitud.IdLugar,
                fechaCreacion,
                cancellationToken);
            if (lugarJerarquia != null)
            {
                lugaresJerarquia.Add(lugarJerarquia);
            }
        }

        return lugaresJerarquia;
    }

    private static UsuarioRespuesta CrearRespuesta(
        UsuarioEntidad usuario,
        CrearUsuarioSolicitud solicitud,
        ZonaJerarquiaDto? zonaJerarquia,
        List<LugarJerarquiaDto> lugaresJerarquia)
    {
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
            solicitud.IdPerfil,
            usuario.Activo,
            usuario.FechaCreacion,
            usuario.FechaModificacion,
            zonaJerarquia,
            lugaresJerarquia,
            usuario.TipoIdentificacion,
            usuario.CodigoIdentificacion,
            usuario.IdAffinity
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
        DateTime? fechaCreacion,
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
                LugarPadre: null,
                FechaCreacion: fechaCreacion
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
                LugarPadre: hoja, // El elemento anterior es el padre
                FechaCreacion: null // Los niveles anidados no tienen FechaCreacion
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
            // Solo el nivel raíz (último elemento) tiene FechaCreacion, los demás tienen null
            var esRaiz = i == elementos.Count - 1;
            raiz = new LugarJerarquiaDto(
                IdLugar: elemento.IdLugar,
                IdZona: elemento.IdZona,
                CodigoLugar: elemento.CodigoLugar,
                NombreLugar: elemento.NombreLugar,
                LugarPadre: raiz, // El elemento anterior será el "padre" (aunque sea hijo conceptualmente)
                FechaCreacion: esRaiz ? fechaCreacion : null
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
    ILoggerPort Logger);

public sealed record CrearUsuarioComando(CrearUsuarioSolicitud Solicitud);

public static class FabricaCrearUsuarioCasoDeUso
{
    public static CrearUsuarioCasoDeUso Crear(DatosCrearUsuarioCasoDeUso datos)
    {
        ArgumentNullException.ThrowIfNull(datos);
        return new CrearUsuarioCasoDeUso(datos);
    }
}
