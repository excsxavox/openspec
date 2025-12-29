using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Servicios;
using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;
using UsuarioEntidad = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Usuario;
using TipoUsuario = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.TipoUsuario;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para crear un nuevo usuario según el prompt
/// </summary>
public class CrearUsuarioCasoDeUso
{
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly ICompaniaRepositorio _companiaRepositorio;
    private readonly IServicioHash _servicioHash;
    private readonly IServicioEncriptacion _servicioEncriptacion;
    private readonly IServicioPerfilUsuario _servicioPerfilUsuario;
    private readonly IServicioExternalEntraId _servicioExternalEntraId;
    private readonly ILogger<CrearUsuarioCasoDeUso> _logger;

    public CrearUsuarioCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        ICompaniaRepositorio companiaRepositorio,
        IServicioHash servicioHash,
        IServicioEncriptacion servicioEncriptacion,
        IServicioPerfilUsuario servicioPerfilUsuario,
        IServicioExternalEntraId servicioExternalEntraId,
        ILogger<CrearUsuarioCasoDeUso> logger)
    {
        _usuarioRepositorio = usuarioRepositorio;
        _companiaRepositorio = companiaRepositorio;
        _servicioHash = servicioHash;
        _servicioEncriptacion = servicioEncriptacion;
        _servicioPerfilUsuario = servicioPerfilUsuario;
        _servicioExternalEntraId = servicioExternalEntraId;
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

        // Persistir
        await _usuarioRepositorio.AgregarAsync(usuario, cancellationToken);
        await _usuarioRepositorio.GuardarCambiosAsync(cancellationToken);

        _logger.LogInformation("Usuario creado exitosamente con ID: {IdUsuario}", usuario.IdUsuario);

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
            usuario.FechaModificacion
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
}
