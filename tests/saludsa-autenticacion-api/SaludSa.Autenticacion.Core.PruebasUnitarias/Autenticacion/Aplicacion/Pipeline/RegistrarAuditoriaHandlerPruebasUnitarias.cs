using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline.Handlers;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Enums;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Repositorios;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;

namespace SaludSa.Autenticacion.Core.PruebasUnitarias.Autenticacion.Aplicacion.Pipeline;

/// <summary>
/// Pruebas unitarias para <see cref="RegistrarAuditoriaHandler"/>.
/// </summary>
public class RegistrarAuditoriaHandlerPruebasUnitarias
{
    /// <summary>
    /// Sin usuario no debe registrar historial.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinUsuario_NoDebeRegistrar()
    {
        var contexto = CallbackPipelinePruebaAyudante.CrearContexto();
        var historial = new Mock<IUsuarioHistorialAccesoRepositorio>();
        var handler = new RegistrarAuditoriaHandler(historial.Object, NullLogger<RegistrarAuditoriaHandler>.Instance);

        await handler.ManejarAsync(contexto);

        historial.Verify(h => h.RegistrarEventoAsync(It.IsAny<UsuarioHistorialAcceso>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Con errores previos no debe registrar (el login no se considera exitoso en cadena).
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConErroresPrevios_NoDebeRegistrar()
    {
        var usuario = new UsuarioDto(Guid.NewGuid(), "r@test.com", "A", "B", null, "INTERNO", null, true, null);
        var contexto = CallbackPipelinePruebaAyudante.CrearContexto();
        contexto.Usuario = usuario;
        contexto.AgregarError("fallo");
        var historial = new Mock<IUsuarioHistorialAccesoRepositorio>();
        var handler = new RegistrarAuditoriaHandler(historial.Object, NullLogger<RegistrarAuditoriaHandler>.Instance);

        await handler.ManejarAsync(contexto);

        historial.Verify(h => h.RegistrarEventoAsync(It.IsAny<UsuarioHistorialAcceso>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Flujo exitoso debe persistir evento <see cref="TipoEventoAuditoria.LoginSuccess"/>.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ContextoValido_DebeRegistrarLoginSuccess()
    {
        var idUsuario = Guid.NewGuid();
        var usuario = new UsuarioDto(idUsuario, "ok@test.com", "A", "B", null, "INTERNO", null, true, null);
        var contexto = CallbackPipelinePruebaAyudante.CrearContexto();
        contexto.Usuario = usuario;
        contexto.SesionOAuth = CallbackPipelinePruebaAyudante.CrearSesionOAuth("ok@test.com", tipo: 1);
        contexto.InfoUsuarioMicrosoft = new InfoUsuarioMicrosoftRespuesta("ok@test.com", null, null);
        contexto.IdSesion = Guid.NewGuid();
        contexto.IpOrigen = "1.1.1.1";
        contexto.UserAgent = "UA";
        contexto.CorrelationId = "corr-99";

        var historial = new Mock<IUsuarioHistorialAccesoRepositorio>();
        historial.Setup(h => h.RegistrarEventoAsync(It.IsAny<UsuarioHistorialAcceso>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        var handler = new RegistrarAuditoriaHandler(historial.Object, NullLogger<RegistrarAuditoriaHandler>.Instance);

        await handler.ManejarAsync(contexto);

        historial.Verify(h => h.RegistrarEventoAsync(
            It.Is<UsuarioHistorialAcceso>(e =>
                e.IdUsuario == idUsuario &&
                e.TipoEvento == TipoEventoAuditoria.LoginSuccess.ToStringValue() &&
                e.CorrelationId == "corr-99"),
            It.IsAny<CancellationToken>()), Times.Once);
        Assert.Empty(contexto.Errores);
    }
}
