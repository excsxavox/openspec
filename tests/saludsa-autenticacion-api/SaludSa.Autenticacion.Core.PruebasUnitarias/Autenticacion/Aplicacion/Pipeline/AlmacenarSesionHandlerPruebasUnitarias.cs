using Moq;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline.Handlers;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Repositorios;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Autenticacion.Core.PruebasUnitarias.Autenticacion.Aplicacion.Pipeline;

/// <summary>
/// Pruebas unitarias para <see cref="AlmacenarSesionHandler"/>.
/// </summary>
public class AlmacenarSesionHandlerPruebasUnitarias
{
    /// <summary>
    /// Sin <see cref="CallbackContexto.IdRefreshToken"/> no debe crear sesión.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinIdRefreshToken_NoDebePersistir()
    {
        var usuario = new UsuarioDto(Guid.NewGuid(), "a@test.com", "A", "B", null, "INTERNO", null, true, null);
        var contexto = CallbackPipelinePruebaAyudante.CrearContexto();
        contexto.Usuario = usuario;
        var sesionRepo = new Mock<ISesionRepositorio>();
        var handler = CrearHandler(sesionRepo);

        await handler.ManejarAsync(contexto);

        sesionRepo.Verify(r => r.CrearSesionAsync(It.IsAny<Sesion>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Debe crear sesión, vincular refresh token y regenerar access con id de sesión.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_DatosCompletos_DebeVincularYRegenerarAccess()
    {
        var idUsuario = Guid.NewGuid();
        var idRefresh = Guid.NewGuid();
        var usuario = new UsuarioDto(idUsuario, "s@test.com", "A", "B", "Full", "INTERNO", Guid.NewGuid(), true, 3);
        var contexto = CallbackPipelinePruebaAyudante.CrearContexto();
        contexto.Usuario = usuario;
        contexto.IdRefreshToken = idRefresh;
        contexto.InfoUsuarioMicrosoft = new InfoUsuarioMicrosoftRespuesta("s@test.com", "Ms Name", null);
        contexto.IpOrigen = "10.0.0.5";
        contexto.UserAgent = "MozillaTest";

        Sesion? sesionCreada = null;
        var sesionRepo = new Mock<ISesionRepositorio>();
        sesionRepo.Setup(r => r.CrearSesionAsync(It.IsAny<Sesion>(), It.IsAny<CancellationToken>()))
            .Callback<Sesion, CancellationToken>((s, _) => sesionCreada = s)
            .ReturnsAsync((Sesion s, CancellationToken _) => s);

        var refreshRepo = new Mock<IRefreshTokenRepositorio>();
        refreshRepo.Setup(r => r.VincularConSesionAsync(idRefresh, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var generador = new Mock<IServicioGeneradorToken>();
        generador.Setup(g => g.GenerarAccessToken(
                idUsuario,
                "s@test.com",
                "INTERNO",
                usuario.IdCompania,
                "Ms Name",
                It.IsAny<Guid?>(),
                3))
            .Returns("access-final");

        var proveedor = new Mock<IProveedorConfiguracionJwt>();
        proveedor.Setup(p => p.ObtenerSessionExpirationMinutesAsync()).ReturnsAsync(45);
        var logger = new Mock<ILoggerPort>();

        var handler = new AlmacenarSesionHandler(
            sesionRepo.Object,
            refreshRepo.Object,
            generador.Object,
            proveedor.Object,
            logger.Object);

        await handler.ManejarAsync(contexto);

        Assert.Empty(contexto.Errores);
        Assert.NotNull(sesionCreada);
        Assert.Equal(idUsuario, sesionCreada!.IdUsuario);
        Assert.NotNull(contexto.IdSesion);
        Assert.Equal(sesionCreada.IdSesion, contexto.IdSesion);
        refreshRepo.Verify(r => r.VincularConSesionAsync(idRefresh, sesionCreada.IdSesion, It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal("access-final", contexto.AccessToken);
        generador.Verify(g => g.GenerarAccessToken(
            idUsuario,
            "s@test.com",
            "INTERNO",
            usuario.IdCompania,
            "Ms Name",
            sesionCreada.IdSesion,
            3), Times.Once);
    }

    private static AlmacenarSesionHandler CrearHandler(Mock<ISesionRepositorio> sesionRepo)
    {
        return new AlmacenarSesionHandler(
            sesionRepo.Object,
            new Mock<IRefreshTokenRepositorio>().Object,
            new Mock<IServicioGeneradorToken>().Object,
            new Mock<IProveedorConfiguracionJwt>().Object,
            new Mock<ILoggerPort>().Object);
    }
}
