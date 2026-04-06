using System.Security.Claims;
using Moq;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.CasosDeUso;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Enums;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Repositorios;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Autenticacion.Core.PruebasUnitarias.Autenticacion.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="CerrarSesionCasoDeUso"/>.
/// </summary>
public class CerrarSesionCasoDeUsoPruebasUnitarias
{
    private const string MensajeUsuarioNoAutenticado = "Usuario no autenticado.";
    private const string MensajeErrorCerrarSesion = "Error al cerrar sesión.";

    /// <summary>
    /// Sin claim de usuario debe devolver fallo de autenticación.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinIdUsuarioEnClaims_DebeDevolverFalloUsuarioNoAutenticado()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity());
        var casoDeUso = CrearCasoDeUso();

        var resultado = await casoDeUso.EjecutarAsync(principal, "127.0.0.1", "agente", "corr-1");

        Assert.False(resultado.EsExitoso);
        Assert.Contains(MensajeUsuarioNoAutenticado, resultado.Errores);
    }

    /// <summary>
    /// Sin sesión activa debe considerar éxito y registrar historial sin revocar tokens.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinSesionActiva_DebeDevolverExitoSinRevocarNiFinalizarSesion()
    {
        var idUsuario = Guid.NewGuid();
        var principal = CrearPrincipalConSub(idUsuario);
        var sesionRepositorio = new Mock<ISesionRepositorio>();
        sesionRepositorio.Setup(r => r.ObtenerSesionActivaPorUsuarioAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Sesion?)null);
        var refreshRepositorio = new Mock<IRefreshTokenRepositorio>();
        var historial = new Mock<IUsuarioHistorialAccesoRepositorio>();
        historial.Setup(h => h.RegistrarEventoAsync(It.IsAny<UsuarioHistorialAcceso>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var auditoria = new Mock<IAuditoriaPort>();
        var casoDeUso = new CerrarSesionCasoDeUso(
            sesionRepositorio.Object,
            refreshRepositorio.Object,
            historial.Object,
            auditoria.Object);

        var resultado = await casoDeUso.EjecutarAsync(principal, "127.0.0.1", "agente", "corr-2");

        Assert.True(resultado.EsExitoso);
        Assert.True(resultado.Valor);
        refreshRepositorio.Verify(
            r => r.RevocarTokensDeSesionAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
        sesionRepositorio.Verify(
            r => r.FinalizarSesionAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
        auditoria.Verify(
            a => a.RegistrarEventoAsync(It.IsAny<AuditoriaEventoBase>()),
            Times.Never);
        historial.Verify(
            h => h.RegistrarEventoAsync(
                It.Is<UsuarioHistorialAcceso>(e => e.TipoEvento == TipoEventoAuditoria.LogoutWithoutActiveSession.ToStringValue()),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    /// <summary>
    /// Con sesión activa debe revocar tokens, finalizar sesión, auditar y devolver éxito.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConSesionActiva_DebeRevocarFinalizarYRegistrarAuditoria()
    {
        var idUsuario = Guid.NewGuid();
        var idSesion = Guid.NewGuid();
        var principal = CrearPrincipalConSub(idUsuario);
        var sesionActiva = new Sesion
        {
            IdSesion = idSesion,
            IdUsuario = idUsuario,
            FechaInicio = DateTime.UtcNow.AddMinutes(-30)
        };
        var sesionRepositorio = new Mock<ISesionRepositorio>();
        sesionRepositorio.Setup(r => r.ObtenerSesionActivaPorUsuarioAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sesionActiva);
        var refreshRepositorio = new Mock<IRefreshTokenRepositorio>();
        refreshRepositorio.Setup(r => r.RevocarTokensDeSesionAsync(
                idSesion,
                MotivoRevocacionToken.Logout.ToStringValue(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        sesionRepositorio.Setup(r => r.FinalizarSesionAsync(
                idSesion,
                MotivoFinalizacionSesion.Logout.ToStringValue(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var historial = new Mock<IUsuarioHistorialAccesoRepositorio>();
        historial.Setup(h => h.RegistrarEventoAsync(It.IsAny<UsuarioHistorialAcceso>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var auditoria = new Mock<IAuditoriaPort>();
        auditoria.Setup(a => a.RegistrarEventoAsync(It.IsAny<AuditoriaEventoBase>()))
            .Returns(Task.CompletedTask);
        var casoDeUso = new CerrarSesionCasoDeUso(
            sesionRepositorio.Object,
            refreshRepositorio.Object,
            historial.Object,
            auditoria.Object);

        var resultado = await casoDeUso.EjecutarAsync(principal, "10.0.0.1", "Mozilla", "corr-3");

        Assert.True(resultado.EsExitoso);
        refreshRepositorio.Verify(
            r => r.RevocarTokensDeSesionAsync(
                idSesion,
                MotivoRevocacionToken.Logout.ToStringValue(),
                It.IsAny<CancellationToken>()),
            Times.Once);
        sesionRepositorio.Verify(
            r => r.FinalizarSesionAsync(
                idSesion,
                MotivoFinalizacionSesion.Logout.ToStringValue(),
                It.IsAny<CancellationToken>()),
            Times.Once);
        historial.Verify(
            h => h.RegistrarEventoAsync(
                It.Is<UsuarioHistorialAcceso>(e => e.TipoEvento == TipoEventoAuditoria.LogoutSuccess.ToStringValue()),
                It.IsAny<CancellationToken>()),
            Times.Once);
        auditoria.Verify(a => a.RegistrarEventoAsync(It.IsAny<AuditoriaEventoBase>()), Times.Once);
    }

    /// <summary>
    /// Una excepción genérica del repositorio debe mapearse a fallo controlado.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ErrorEnRepositorio_DebeDevolverFalloGenerico()
    {
        var idUsuario = Guid.NewGuid();
        var principal = CrearPrincipalConSub(idUsuario);
        var sesionRepositorio = new Mock<ISesionRepositorio>();
        sesionRepositorio.Setup(r => r.ObtenerSesionActivaPorUsuarioAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("fallo bd"));
        var casoDeUso = new CerrarSesionCasoDeUso(
            sesionRepositorio.Object,
            new Mock<IRefreshTokenRepositorio>().Object,
            new Mock<IUsuarioHistorialAccesoRepositorio>().Object,
            new Mock<IAuditoriaPort>().Object);

        var resultado = await casoDeUso.EjecutarAsync(principal, "127.0.0.1", "a", "corr-4");

        Assert.False(resultado.EsExitoso);
        Assert.Contains(MensajeErrorCerrarSesion, resultado.Errores);
    }

    private static CerrarSesionCasoDeUso CrearCasoDeUso()
    {
        return new CerrarSesionCasoDeUso(
            new Mock<ISesionRepositorio>().Object,
            new Mock<IRefreshTokenRepositorio>().Object,
            new Mock<IUsuarioHistorialAccesoRepositorio>().Object,
            new Mock<IAuditoriaPort>().Object);
    }

    private static ClaimsPrincipal CrearPrincipalConSub(Guid idUsuario)
    {
        return new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim("sub", idUsuario.ToString())
        ]));
    }
}
