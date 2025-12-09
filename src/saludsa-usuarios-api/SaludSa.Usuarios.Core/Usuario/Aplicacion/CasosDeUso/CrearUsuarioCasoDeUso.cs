using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Infraestructura.Conexiones.Servicios;
using Microsoft.Extensions.Logging;
using UsuarioEntidad = SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Usuario;

namespace SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para crear un nuevo usuario
/// </summary>
public class CrearUsuarioCasoDeUso
{
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly IEmpresaRepositorio _empresaRepositorio;
    private readonly IServicioHash _servicioHash;
    private readonly IServicioEncriptacion _servicioEncriptacion;
    private readonly ILogger<CrearUsuarioCasoDeUso> _logger;

    public CrearUsuarioCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        IEmpresaRepositorio empresaRepositorio,
        IServicioHash servicioHash,
        IServicioEncriptacion servicioEncriptacion,
        ILogger<CrearUsuarioCasoDeUso> logger)
    {
        _usuarioRepositorio = usuarioRepositorio;
        _empresaRepositorio = empresaRepositorio;
        _servicioHash = servicioHash;
        _servicioEncriptacion = servicioEncriptacion;
        _logger = logger;
    }

    public async Task<UsuarioRespuesta> EjecutarAsync(
        CrearUsuarioSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creando usuario con correo: {Correo}", solicitud.Correo);

        // Validar que la empresa existe
        var empresa = await _empresaRepositorio.ObtenerPorIdAsync(solicitud.IdEmpresa, cancellationToken);
        if (empresa == null)
        {
            throw new EntidadNoEncontradaExcepcion("Empresa", solicitud.IdEmpresa);
        }

        if (!empresa.EsActiva)
        {
            throw new ValidacionDominioExcepcion("La empresa no está activa");
        }

        // Generar hash del correo
        var hashCorreo = _servicioHash.GenerarSha256(solicitud.Correo.ToLowerInvariant().Trim());

        // Validar que no exista un usuario con el mismo hash de correo
        if (await _usuarioRepositorio.ExistePorHashCorreoAsync(hashCorreo, cancellationToken))
        {
            throw new EntidadYaExisteExcepcion("Usuario", solicitud.Correo);
        }

        // Encriptar correo para almacenamiento
        var correoEncriptado = _servicioEncriptacion.Encriptar(solicitud.Correo);

        // Crear entidad de usuario
        var usuario = new UsuarioEntidad(
            correoEncriptado,
            hashCorreo,
            solicitud.Nombre,
            solicitud.Apellido,
            solicitud.Tipo,
            solicitud.IdEmpresa
        );

        // Persistir
        await _usuarioRepositorio.AgregarAsync(usuario, cancellationToken);
        await _usuarioRepositorio.GuardarCambiosAsync(cancellationToken);

        _logger.LogInformation("Usuario creado exitosamente con ID: {IdUsuario}", usuario.IdUsuario);

        // Mapear a respuesta
        return new UsuarioRespuesta(
            usuario.IdUsuario,
            solicitud.Correo, // Retornar correo sin encriptar
            usuario.HashCorreo,
            usuario.Nombre,
            usuario.Apellido,
            usuario.NombreCompleto,
            usuario.Tipo,
            usuario.Tipo.ToString(),
            usuario.IdEmpresa,
            usuario.EsActivo,
            usuario.FechaCreacion,
            usuario.FechaModificacion
        );
    }
}
