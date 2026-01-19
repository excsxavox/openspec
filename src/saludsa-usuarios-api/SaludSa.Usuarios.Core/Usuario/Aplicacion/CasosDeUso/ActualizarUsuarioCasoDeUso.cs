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

    public ActualizarUsuarioCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        IJerarquiaZonaRepositorio jerarquiaZonaRepositorio,
        ILugarRepositorio lugarRepositorio,
        IUsuarioZonaRepositorio usuarioZonaRepositorio,
        IUsuarioLugarRepositorio usuarioLugarRepositorio,
        IServicioPerfilUsuario servicioPerfilUsuario,
        ILogger<ActualizarUsuarioCasoDeUso> logger)
    {
        _usuarioRepositorio = usuarioRepositorio;
        _jerarquiaZonaRepositorio = jerarquiaZonaRepositorio;
        _lugarRepositorio = lugarRepositorio;
        _usuarioZonaRepositorio = usuarioZonaRepositorio;
        _usuarioLugarRepositorio = usuarioLugarRepositorio;
        _servicioPerfilUsuario = servicioPerfilUsuario;
        _logger = logger;
    }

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

        // Actualizar estado
        if (solicitud.Estado != usuario.Activo)
        {
            if (solicitud.Estado)
            {
                usuario.Activar(UsuarioSistema);
            }
            else
            {
                usuario.Desactivar(UsuarioSistema);
            }
        }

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

            // Validar que la zona pertenece al mismo tenant
            var zona = await _jerarquiaZonaRepositorio.ObtenerPorIdAsync(
                solicitud.IdZonaJerarquia.Value,
                cancellationToken);

            if (zona != null && zona.IdCompania != usuario.IdCompania)
            {
                throw new ValidacionDominioExcepcion("La zona jerárquica no pertenece al tenant del usuario");
            }

            // Primero verificar si ya existe una relación con el par exacto (IdUsuario, IdZona) solicitado
            var usuarioZonaSolicitada = await _usuarioZonaRepositorio.ObtenerPorUsuarioYZonaAsync(
                usuario.IdUsuario,
                solicitud.IdZonaJerarquia.Value,
                cancellationToken);

            if (usuarioZonaSolicitada != null)
            {
                // Si existe la relación con el par solicitado pero está inactiva, reactivarla
                if (!usuarioZonaSolicitada.Activo)
                {
                    usuarioZonaSolicitada.Activar(UsuarioSistema);
                    await _usuarioZonaRepositorio.ActualizarAsync(usuarioZonaSolicitada, cancellationToken);
                }
                // Si ya está activa, no hacer nada (ya está correcta)
            }
            else
            {
                // No existe relación con el par solicitado, buscar si hay otra relación activa para este usuario
                var usuarioZonaExistente = await _usuarioZonaRepositorio.ObtenerPorUsuarioAsync(
                    usuario.IdUsuario,
                    cancellationToken);

                // Si existe otra relación activa diferente, desactivarla
                if (usuarioZonaExistente != null && usuarioZonaExistente.Activo)
                {
                    usuarioZonaExistente.Desactivar(UsuarioSistema);
                    await _usuarioZonaRepositorio.ActualizarAsync(usuarioZonaExistente, cancellationToken);
                }

                // Crear nueva relación con el par (IdUsuario, IdZona) solicitado
                // Solo se crea si no existe ninguna relación con ese par (verificado arriba)
                var nuevaUsuarioZona = new UsuarioZona(
                    idUsuario: usuario.IdUsuario,
                    idZona: solicitud.IdZonaJerarquia.Value,
                    usuarioAuditoria: UsuarioSistema
                );
                await _usuarioZonaRepositorio.AgregarAsync(nuevaUsuarioZona, cancellationToken);
            }

            await _usuarioZonaRepositorio.GuardarCambiosAsync(cancellationToken);
        }

        // Manejar actualización de lugares
        if (solicitud.Lugares != null && solicitud.Lugares.Count > 0)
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

                    // Validar que el lugar pertenece al mismo tenant
                    var lugar = await _lugarRepositorio.ObtenerPorIdAsync(
                        lugarSolicitud.IdLugar,
                        cancellationToken);

                    if (lugar != null && lugar.IdCompania != usuario.IdCompania)
                    {
                        throw new ValidacionDominioExcepcion($"El lugar {lugarSolicitud.IdLugar} no pertenece al tenant del usuario");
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
                        break;

                    case "ELIMINAR":
                        if (usuarioLugarExistente != null && usuarioLugarExistente.Activo)
                        {
                            usuarioLugarExistente.Desactivar(UsuarioSistema);
                            await _usuarioLugarRepositorio.ActualizarAsync(usuarioLugarExistente, cancellationToken);
                        }
                        break;

                    default:
                        throw new ValidacionDominioExcepcion($"Estado de operación inválido: {lugarSolicitud.Estado}. Debe ser CREAR o ELIMINAR");
                }
            }

            await _usuarioLugarRepositorio.GuardarCambiosAsync(cancellationToken);
        }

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
            var lugarJerarquia = await ConstruirJerarquiaLugarDesdeRaizAsync(usuarioLugar.IdLugar, cancellationToken);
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
}
