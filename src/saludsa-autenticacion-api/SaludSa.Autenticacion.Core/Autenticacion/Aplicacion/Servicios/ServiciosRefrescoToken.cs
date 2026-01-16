using Microsoft.Extensions.Configuration;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Repositorios;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;

namespace SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Servicios;

public interface IServiciosRefrescoToken
{
    IServicioEstadoOAuth ServicioEstadoOAuth { get; }
    IServicioGeneradorToken ServicioGeneradorToken { get; }
    IServicioClienteUsuarios ServicioClienteUsuarios { get; }
    IRefreshTokenRepositorio RepositorioTokenRefresco { get; }
    ISesionRepositorio RepositorioSesion { get; }
    IUsuarioHistorialAccesoRepositorio RepositorioHistorialAccesoUsuario { get; }
    IConfiguration Configuracion { get; }
}

public class ServiciosRefrescoToken : IServiciosRefrescoToken
{
    public ServiciosRefrescoToken(
        IServicioEstadoOAuth servicioEstadoOAuth,
        IServicioGeneradorToken servicioGeneradorToken,
        IServicioClienteUsuarios servicioClienteUsuarios,
        IRefreshTokenRepositorio repositorioTokenRefresco,
        ISesionRepositorio repositorioSesion,
        IUsuarioHistorialAccesoRepositorio repositorioHistorialAccesoUsuario,
        IConfiguration configuracion)
    {
        ServicioEstadoOAuth = servicioEstadoOAuth;
        ServicioGeneradorToken = servicioGeneradorToken;
        ServicioClienteUsuarios = servicioClienteUsuarios;
        RepositorioTokenRefresco = repositorioTokenRefresco;
        RepositorioSesion = repositorioSesion;
        RepositorioHistorialAccesoUsuario = repositorioHistorialAccesoUsuario;
        Configuracion = configuracion;
    }

    public IServicioEstadoOAuth ServicioEstadoOAuth { get; }
    public IServicioGeneradorToken ServicioGeneradorToken { get; }
    public IServicioClienteUsuarios ServicioClienteUsuarios { get; }
    public IRefreshTokenRepositorio RepositorioTokenRefresco { get; }
    public ISesionRepositorio RepositorioSesion { get; }
    public IUsuarioHistorialAccesoRepositorio RepositorioHistorialAccesoUsuario { get; }
    public IConfiguration Configuracion { get; }
}
