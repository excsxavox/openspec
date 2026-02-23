using SaludSa.Compartido.Logging.Abstractions;
using Xunit;

namespace SaludSa.Compartido.PruebasUnitarias.Logging.Abstractions;

/// <summary>
/// Pruebas unitarias para <see cref="AutenticacionEvento"/>.
/// </summary>
public class AutenticacionEventoPruebasUnitarias
{
    [Fact]
    public void Constructor_TipoEvento_EsAuditoriaAutenticacion()
    {
        var evento = new AutenticacionEvento();
        Assert.Equal("auditoria.autenticacion", evento.TipoEvento);
    }

    [Fact]
    public void LoginExitoso_AsignaPropiedadesCorrectas()
    {
        var evento = AutenticacionEvento.LoginExitoso("user@test.com", "AzureAD", "Chrome");
        Assert.Equal("user@test.com", evento.Usuario);
        Assert.Equal("AzureAD", evento.ProveedorIdentidad);
        Assert.Equal("SUCCESS", evento.ResultadoAutenticacion);
        Assert.Equal("LOGIN", evento.Accion);
        Assert.Equal("Chrome", evento.Dispositivo);
    }

    [Fact]
    public void LoginExitoso_SinDispositivo_DispositivoNull()
    {
        var evento = AutenticacionEvento.LoginExitoso("user@test.com", "Local");
        Assert.Null(evento.Dispositivo);
    }

    [Fact]
    public void LoginFallido_AsignaMotivoFalloYResultadoFailed()
    {
        var evento = AutenticacionEvento.LoginFallido("user@test.com", "AzureAD", "Credenciales inválidas", "Mobile");
        Assert.Equal("user@test.com", evento.Usuario);
        Assert.Equal("FAILED", evento.ResultadoAutenticacion);
        Assert.Equal("Credenciales inválidas", evento.MotivoFallo);
        Assert.Equal("Mobile", evento.Dispositivo);
    }

    [Fact]
    public void LoginFallido_UsuarioNull_Permitido()
    {
        var evento = AutenticacionEvento.LoginFallido(null, "AzureAD", "Token expirado");
        Assert.Null(evento.Usuario);
        Assert.Equal("FAILED", evento.ResultadoAutenticacion);
    }

    [Fact]
    public void Logout_AsignaAccionLogoutYSuccess()
    {
        var evento = AutenticacionEvento.Logout("user@test.com", "AzureAD");
        Assert.Equal("user@test.com", evento.Usuario);
        Assert.Equal("LOGOUT", evento.Accion);
        Assert.Equal("SUCCESS", evento.ResultadoAutenticacion);
    }

    [Fact]
    public void TokenRefrescado_AsignaAccionTokenRefresh()
    {
        var evento = AutenticacionEvento.TokenRefrescado("user@test.com", "AzureAD");
        Assert.Equal("TOKEN_REFRESH", evento.Accion);
        Assert.Equal("SUCCESS", evento.ResultadoAutenticacion);
    }
}
