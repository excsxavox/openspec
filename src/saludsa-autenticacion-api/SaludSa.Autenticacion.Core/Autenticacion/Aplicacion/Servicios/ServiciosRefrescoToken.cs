using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Repositorios;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;

namespace SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Servicios;

/// <summary>
/// Interfaz que agrupa los servicios necesarios para el refresco de tokens
/// </summary>
public interface IServiciosRefrescoToken
{
    IServicioEstadoOAuth ServicioEstadoOAuth { get; }
    IServicioGeneradorToken ServicioGeneradorToken { get; }
    IServicioClienteUsuarios ServicioClienteUsuarios { get; }
    IRefreshTokenRepositorio RepositorioTokenRefresco { get; }
    ISesionRepositorio RepositorioSesion { get; }
    IUsuarioHistorialAccesoRepositorio RepositorioHistorialAccesoUsuario { get; }
    IProveedorConfiguracionJwt ProveedorJwt { get; }
}

/// <summary>
/// Agrupación de servicios necesarios para el refresco de tokens
/// </summary>
public class ServiciosRefrescoToken : IServiciosRefrescoToken
{
    /// <summary>
    /// Constructor del servicio
    /// </summary>
    /// <param name="servicioEstadoOAuth">Servicio para gestionar estado OAuth en Redis</param>
    /// <param name="servicioGeneradorToken">Servicio para generar tokens JWT</param>
    /// <param name="servicioClienteUsuarios">Servicio cliente gRPC para obtener usuarios</param>
    /// <param name="repositorioTokenRefresco">Repositorio para acceso a refresh tokens</param>
    /// <param name="repositorioSesion">Repositorio para acceso a sesiones</param>
    /// <param name="repositorioHistorialAccesoUsuario">Repositorio para historial de accesos</param>
    /// <param name="proveedorJwt">Proveedor de configuración JWT desde Key Vault</param>
    public ServiciosRefrescoToken(
        IServicioEstadoOAuth servicioEstadoOAuth,
        IServicioGeneradorToken servicioGeneradorToken,
        IServicioClienteUsuarios servicioClienteUsuarios,
        IRefreshTokenRepositorio repositorioTokenRefresco,
        ISesionRepositorio repositorioSesion,
        IUsuarioHistorialAccesoRepositorio repositorioHistorialAccesoUsuario,
        IProveedorConfiguracionJwt proveedorJwt)
    {
        ServicioEstadoOAuth = servicioEstadoOAuth;
        ServicioGeneradorToken = servicioGeneradorToken;
        ServicioClienteUsuarios = servicioClienteUsuarios;
        RepositorioTokenRefresco = repositorioTokenRefresco;
        RepositorioSesion = repositorioSesion;
        RepositorioHistorialAccesoUsuario = repositorioHistorialAccesoUsuario;
        ProveedorJwt = proveedorJwt;
    }

    public IServicioEstadoOAuth ServicioEstadoOAuth { get; }
    public IServicioGeneradorToken ServicioGeneradorToken { get; }
    public IServicioClienteUsuarios ServicioClienteUsuarios { get; }
    public IRefreshTokenRepositorio RepositorioTokenRefresco { get; }
    public ISesionRepositorio RepositorioSesion { get; }
    public IUsuarioHistorialAccesoRepositorio RepositorioHistorialAccesoUsuario { get; }
    public IProveedorConfiguracionJwt ProveedorJwt { get; }
}
