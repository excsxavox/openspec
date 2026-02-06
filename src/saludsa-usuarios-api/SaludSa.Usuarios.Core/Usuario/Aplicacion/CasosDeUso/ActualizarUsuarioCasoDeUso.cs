using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso.Helpers;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Servicios;
using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;
using UsuarioEntidad = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Usuario;
using UsuarioZona = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.UsuarioZona;
using UsuarioLugar = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.UsuarioLugar;
using Lugar = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Lugar;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para actualizar un usuario existente según el prompt
/// </summary>
public partial class ActualizarUsuarioCasoDeUso
{
    private const string UsuarioSistema = "sistema";
    
    [GeneratedRegex(@"^\d+$")]
    private static partial Regex SoloDigitosRegex();
    
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly IJerarquiaZonaRepositorio _jerarquiaZonaRepositorio;
    private readonly ILugarRepositorio _lugarRepositorio;
    private readonly IUsuarioZonaRepositorio _usuarioZonaRepositorio;
    private readonly IUsuarioLugarRepositorio _usuarioLugarRepositorio;
    private readonly IServicioPerfilUsuario _servicioPerfilUsuario;
    private readonly ILogger<ActualizarUsuarioCasoDeUso> _logger;
    private readonly JerarquiaHelper _jerarquiaHelper;

    /// <summary>
    /// Constructor del caso de uso para actualizar usuarios
    /// </summary>
    /// <param name="datos">Datos de dependencias necesarias para el caso de uso</param>
    public ActualizarUsuarioCasoDeUso(DatosActualizarUsuarioCasoDeUso datos)
    {
        ArgumentNullException.ThrowIfNull(datos);

        _usuarioRepositorio = datos.UsuarioRepositorio;
        _jerarquiaZonaRepositorio = datos.JerarquiaZonaRepositorio;
        _lugarRepositorio = datos.LugarRepositorio;
        _usuarioZonaRepositorio = datos.UsuarioZonaRepositorio;
        _usuarioLugarRepositorio = datos.UsuarioLugarRepositorio;
        _servicioPerfilUsuario = datos.ServicioPerfilUsuario;
        _logger = datos.Logger;
        _jerarquiaHelper = datos.JerarquiaHelper;
    }

    /// <summary>
    /// Ejecuta el caso de uso para actualizar un usuario existente
    /// </summary>
    /// <param name="solicitud">Solicitud con los datos actualizados del usuario</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Respuesta con el usuario actualizado</returns>
    /// <exception cref="UsuarioNoEncontradoExcepcion">Si el usuario no existe</exception>
    public async Task<UsuarioRespuesta> EjecutarAsync(
        ActualizarUsuarioSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        // Obtener usuario existente
        var usuario = await _usuarioRepositorio.ObtenerPorIdAsync(solicitud.IdUsuario, cancellationToken);
        if (usuario == null)
        {
            throw new UsuarioNoEncontradoExcepcion(solicitud.IdUsuario);
        }

        // Validar que el perfil exista y esté activo (vía gRPC)
        var perfilActivo = await _servicioPerfilUsuario.VerificarPerfilActivoAsync(solicitud.IdPerfil, cancellationToken);
        if (!perfilActivo)
        {
            throw new EntidadNoEncontradaExcepcion("Perfil", solicitud.IdPerfil);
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

        // Actualizar usuario
        usuario.Actualizar(solicitud.Nombres, solicitud.Apellidos, usuario.IdCompania, UsuarioSistema);

        // Actualizar documento de identificación
        usuario.ActualizarDocumento(solicitud.Identificacion, UsuarioSistema);

        // Actualizar tipo y código de identificación
        usuario.EstablecerIdentificacion(
            solicitud.TipoIdentificacion,
            solicitud.CodigoIdentificacion,
            UsuarioSistema);

        // Actualizar código de usuario: si CodigoUsuario es null, usar el correo como fallback
        // Si CodigoUsuario viene vacío, guardar string.Empty
        var nombreUsuario = solicitud.CodigoUsuario ?? string.Empty;
        usuario.ActualizarNombreUsuario(nombreUsuario, UsuarioSistema);

        // Actualizar estado si cambió
        ActualizarEstadoSiCambio(usuario, solicitud.Estado);

        // Persistir cambios del usuario
        await _usuarioRepositorio.ActualizarAsync(usuario, cancellationToken);
        await _usuarioRepositorio.GuardarCambiosAsync(cancellationToken);

        // Actualizar perfil del usuario vía gRPC
        try
        {
            await _servicioPerfilUsuario.ActualizarPerfilUsuarioAsync(
                usuario.IdUsuario,
                solicitud.IdPerfil,
                usuario.IdCompania,
                cancellationToken);
        }
        catch (Exception ex)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                var idPerfil = solicitud.IdPerfil;
                var idUsuario = usuario.IdUsuario;
                _logger.LogError(ex, 
                    "Error al actualizar perfil {IdPerfil} del usuario {IdUsuario}. El usuario fue actualizado pero el perfil no se pudo actualizar.", 
                    idPerfil, idUsuario);
            }
            // No lanzar excepción para no afectar la actualización del usuario, pero registrar el error
        }

        // Manejar actualización de zona jerárquica si se proporcionó
        await ActualizarZonaJerarquicaSiExisteAsync(
            usuario.IdUsuario, usuario.IdCompania, solicitud.IdZonaJerarquia, cancellationToken);

        // Manejar actualización de lugares si se proporcionaron
        await ActualizarLugaresSiExistenAsync(
            usuario.IdUsuario, usuario.IdCompania, solicitud.Lugares, cancellationToken);

        // Construir jerarquías de zona y lugares actualizadas
        ZonaJerarquiaDto? zonaJerarquia = null;
        var usuarioZonaActualizada = await _usuarioZonaRepositorio.ObtenerPorUsuarioAsync(usuario.IdUsuario, cancellationToken);
        if (usuarioZonaActualizada != null && usuarioZonaActualizada.Activo)
        {
            zonaJerarquia = await _jerarquiaHelper.ConstruirJerarquiaZonaHaciaArribaAsync(usuarioZonaActualizada.IdZona, cancellationToken);
        }

        var lugaresJerarquia = new List<LugarJerarquiaDto>();
        var usuarioLugaresActualizados = await _usuarioLugarRepositorio.ObtenerPorUsuarioAsync(usuario.IdUsuario, cancellationToken);
        var lugaresActivos = usuarioLugaresActualizados.Where(ul => ul.Activo).ToList();
        
        foreach (var usuarioLugar in lugaresActivos)
        {
            var lugarJerarquia = await _jerarquiaHelper.ConstruirJerarquiaLugarDesdeRaizAsync(usuarioLugar.IdLugar, usuarioLugar.FechaCreacion, cancellationToken);
            if (lugarJerarquia != null)
            {
                lugaresJerarquia.Add(lugarJerarquia);
            }
        }

        return new UsuarioRespuesta(
            usuario.IdUsuario,
            usuario.Correo,
            usuario.Nombre,
            usuario.Apellido,
            usuario.NombreCompleto,
            usuario.NombreUsuario,
            usuario.Documento,
            usuario.Tipo,
            usuario.Tipo.ToString(),
            usuario.IdCompania,
            solicitud.IdPerfil, // ID del perfil actualizado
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

    /// <summary>
    /// Construye la jerarquía de zona hacia arriba desde la hoja hasta la raíz
    /// </summary>

    /// <summary>
    /// Actualiza el estado del usuario si ha cambiado
    /// </summary>
    private static void ActualizarEstadoSiCambio(UsuarioEntidad usuario, bool nuevoEstado)
    {
        if (nuevoEstado == usuario.Activo) return;
        
        if (nuevoEstado)
        {
            usuario.Activar(UsuarioSistema);
        }
        else
        {
            usuario.Desactivar(UsuarioSistema);
        }
    }

    /// <summary>
    /// Actualiza la zona jerárquica si se proporcionó en la solicitud
    /// </summary>
    private async Task ActualizarZonaJerarquicaSiExisteAsync(
        Guid idUsuario,
        Guid idCompania,
        Guid? idZonaJerarquia,
        CancellationToken cancellationToken)
    {
        if (!idZonaJerarquia.HasValue) return;
        
        await ActualizarZonaJerarquicaAsync(idUsuario, idCompania, idZonaJerarquia.Value, cancellationToken);
    }

    /// <summary>
    /// Actualiza los lugares si se proporcionaron en la solicitud
    /// </summary>
    private async Task ActualizarLugaresSiExistenAsync(
        Guid idUsuario,
        Guid idCompania,
        List<LugarActualizacionSolicitud>? lugares,
        CancellationToken cancellationToken)
    {
        if (lugares is not { Count: > 0 }) return;
        
        await ActualizarLugaresAsync(idUsuario, idCompania, lugares, cancellationToken);
    }

    /// <summary>
    /// Actualiza la zona jerárquica del usuario
    /// </summary>
    private async Task ActualizarZonaJerarquicaAsync(
        Guid idUsuario,
        Guid idCompania,
        Guid idZonaJerarquia,
        CancellationToken cancellationToken)
    {
        // Validar que la zona existe y está activa
        var zonaExiste = await _jerarquiaZonaRepositorio.ExisteYEstaActivaAsync(
            idZonaJerarquia,
            cancellationToken);

        if (!zonaExiste)
        {
            throw new EntidadNoEncontradaExcepcion("Zona Jerárquica", idZonaJerarquia);
        }

        // Validar que la zona pertenece al mismo tenant
        var zona = await _jerarquiaZonaRepositorio.ObtenerPorIdAsync(
            idZonaJerarquia,
            cancellationToken);

        if (zona != null && zona.IdCompania != idCompania)
        {
            throw new ValidacionDominioExcepcion("La zona jerárquica no pertenece al tenant del usuario");
        }

        // Primero verificar si ya existe una relación con el par exacto (IdUsuario, IdZona) solicitado
        var usuarioZonaSolicitada = await _usuarioZonaRepositorio.ObtenerPorUsuarioYZonaAsync(
            idUsuario,
            idZonaJerarquia,
            cancellationToken);

        if (usuarioZonaSolicitada != null)
        {
            await ReactivarZonaSiEstaInactivaAsync(usuarioZonaSolicitada, cancellationToken);
        }
        else
        {
            await ReemplazarZonaActivaAsync(idUsuario, idZonaJerarquia, cancellationToken);
        }

        await _usuarioZonaRepositorio.GuardarCambiosAsync(cancellationToken);
    }

    /// <summary>
    /// Reactiva la zona si está inactiva
    /// </summary>
    private async Task ReactivarZonaSiEstaInactivaAsync(
        UsuarioZona usuarioZona,
        CancellationToken cancellationToken)
    {
        if (!usuarioZona.Activo)
        {
            usuarioZona.Activar(UsuarioSistema);
            await _usuarioZonaRepositorio.ActualizarAsync(usuarioZona, cancellationToken);
        }
    }

    /// <summary>
    /// Reemplaza la zona activa por una nueva
    /// </summary>
    private async Task ReemplazarZonaActivaAsync(
        Guid idUsuario,
        Guid idZonaJerarquia,
        CancellationToken cancellationToken)
    {
        // No existe relación con el par solicitado, buscar si hay otra relación activa para este usuario
        var usuarioZonaExistente = await _usuarioZonaRepositorio.ObtenerPorUsuarioAsync(
            idUsuario,
            cancellationToken);

        // Si existe otra relación activa diferente, desactivarla
        if (usuarioZonaExistente != null && usuarioZonaExistente.Activo)
        {
            usuarioZonaExistente.Desactivar(UsuarioSistema);
            await _usuarioZonaRepositorio.ActualizarAsync(usuarioZonaExistente, cancellationToken);
        }

        // Crear nueva relación con el par (IdUsuario, IdZona) solicitado
        var nuevaUsuarioZona = new UsuarioZona(
            idUsuario: idUsuario,
            idZona: idZonaJerarquia,
            usuarioAuditoria: UsuarioSistema
        );
        await _usuarioZonaRepositorio.AgregarAsync(nuevaUsuarioZona, cancellationToken);
    }

    /// <summary>
    /// Actualiza los lugares del usuario
    /// </summary>
    private async Task ActualizarLugaresAsync(
        Guid idUsuario,
        Guid idCompania,
        List<LugarActualizacionSolicitud> lugares,
        CancellationToken cancellationToken)
    {
        foreach (var lugarSolicitud in lugares)
        {
            await ProcesarLugarAsync(idUsuario, idCompania, lugarSolicitud, cancellationToken);
        }

        await _usuarioLugarRepositorio.GuardarCambiosAsync(cancellationToken);
    }

    /// <summary>
    /// Procesa un lugar individual (CREAR o ELIMINAR)
    /// </summary>
    private async Task ProcesarLugarAsync(
        Guid idUsuario,
        Guid idCompania,
        LugarActualizacionSolicitud lugarSolicitud,
        CancellationToken cancellationToken)
    {
        var estadoOperacion = lugarSolicitud.Estado.ToUpperInvariant().Trim();

        // Validar que el lugar existe y está activo (excepto para ELIMINAR)
        if (estadoOperacion != "ELIMINAR")
        {
            await ValidarLugarAsync(idCompania, lugarSolicitud.IdLugar, cancellationToken);
        }

        // Obtener relación existente
        var usuarioLugarExistente = await _usuarioLugarRepositorio.ObtenerPorUsuarioYLugarAsync(
            idUsuario,
            lugarSolicitud.IdLugar,
            cancellationToken);

        await EjecutarOperacionLugarAsync(idUsuario, lugarSolicitud, usuarioLugarExistente, estadoOperacion, cancellationToken);
    }

    /// <summary>
    /// Valida que el lugar existe y pertenece al tenant del usuario
    /// </summary>
    private async Task ValidarLugarAsync(
        Guid idCompania,
        Guid idLugar,
        CancellationToken cancellationToken)
    {
        var lugarExiste = await _lugarRepositorio.ExisteYEstaActivoAsync(
            idLugar,
            cancellationToken);

        if (!lugarExiste)
        {
            throw new EntidadNoEncontradaExcepcion("Lugar", idLugar);
        }

        // Validar que el lugar pertenece al mismo tenant
        var lugar = await _lugarRepositorio.ObtenerPorIdAsync(
            idLugar,
            cancellationToken);

        if (lugar != null && lugar.IdCompania != idCompania)
        {
            throw new ValidacionDominioExcepcion($"El lugar {idLugar} no pertenece al tenant del usuario");
        }
    }

    /// <summary>
    /// Ejecuta la operación de lugar (CREAR o ELIMINAR)
    /// </summary>
    private async Task EjecutarOperacionLugarAsync(
        Guid idUsuario,
        LugarActualizacionSolicitud lugarSolicitud,
        UsuarioLugar? usuarioLugarExistente,
        string estadoOperacion,
        CancellationToken cancellationToken)
    {
        switch (estadoOperacion)
        {
            case "CREAR":
                await CrearOReactivarLugarAsync(idUsuario, lugarSolicitud.IdLugar, usuarioLugarExistente, cancellationToken);
                break;

            case "ELIMINAR":
                await DesactivarLugarAsync(usuarioLugarExistente, cancellationToken);
                break;

            default:
                throw new ValidacionDominioExcepcion($"Estado de operación inválido: {lugarSolicitud.Estado}. Debe ser CREAR o ELIMINAR");
        }
    }

    /// <summary>
    /// Crea un nuevo lugar o reactiva uno existente
    /// </summary>
    private async Task CrearOReactivarLugarAsync(
        Guid idUsuario,
        Guid idLugar,
        UsuarioLugar? usuarioLugarExistente,
        CancellationToken cancellationToken)
    {
        if (usuarioLugarExistente == null)
        {
            var nuevoUsuarioLugar = new UsuarioLugar(
                idUsuario: idUsuario,
                idLugar: idLugar,
                usuarioAuditoria: UsuarioSistema
            );
            await _usuarioLugarRepositorio.AgregarAsync(nuevoUsuarioLugar, cancellationToken);
        }
        else if (!usuarioLugarExistente.Activo)
        {
            // Si existe pero está inactiva, reactivarla
            usuarioLugarExistente.Activar(UsuarioSistema);
            await _usuarioLugarRepositorio.ActualizarAsync(usuarioLugarExistente, cancellationToken);
        }
    }

    /// <summary>
    /// Desactiva un lugar existente
    /// </summary>
    private async Task DesactivarLugarAsync(
        UsuarioLugar? usuarioLugarExistente,
        CancellationToken cancellationToken)
    {
        if (usuarioLugarExistente != null && usuarioLugarExistente.Activo)
        {
            usuarioLugarExistente.Desactivar(UsuarioSistema);
            await _usuarioLugarRepositorio.ActualizarAsync(usuarioLugarExistente, cancellationToken);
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
                ValidarCedula(identificacion);
                break;
            case "PAS":
                ValidarPasaporte(identificacion);
                break;
            case "RUC":
                ValidarRuc(identificacion);
                break;
            // Si el código no es reconocido, no validamos formato específico
        }
    }

    private static void ValidarCedula(string identificacion)
    {
        if (!SoloDigitosRegex().IsMatch(identificacion))
        {
            throw new ValidacionDominioExcepcion("La cédula debe contener solo números");
        }
        if (identificacion.Length != 10)
        {
            throw new ValidacionDominioExcepcion("La cédula debe tener exactamente 10 dígitos");
        }
    }

    private static void ValidarPasaporte(string identificacion)
    {
        if (identificacion.Length != 13)
        {
            throw new ValidacionDominioExcepcion("El pasaporte debe tener exactamente 13 caracteres");
        }
    }

    private static void ValidarRuc(string identificacion)
    {
        if (!SoloDigitosRegex().IsMatch(identificacion))
        {
            throw new ValidacionDominioExcepcion("El RUC debe contener solo números");
        }
        if (identificacion.Length != 13)
        {
            throw new ValidacionDominioExcepcion("El RUC debe tener exactamente 13 dígitos");
        }
    }
}

/// <summary>
/// Datos de dependencias para ActualizarUsuarioCasoDeUso
/// </summary>
public sealed record DatosActualizarUsuarioCasoDeUso(
    IUsuarioRepositorio UsuarioRepositorio,
    IJerarquiaZonaRepositorio JerarquiaZonaRepositorio,
    ILugarRepositorio LugarRepositorio,
    IUsuarioZonaRepositorio UsuarioZonaRepositorio,
    IUsuarioLugarRepositorio UsuarioLugarRepositorio,
    IServicioPerfilUsuario ServicioPerfilUsuario,
    ILogger<ActualizarUsuarioCasoDeUso> Logger,
    JerarquiaHelper JerarquiaHelper);
