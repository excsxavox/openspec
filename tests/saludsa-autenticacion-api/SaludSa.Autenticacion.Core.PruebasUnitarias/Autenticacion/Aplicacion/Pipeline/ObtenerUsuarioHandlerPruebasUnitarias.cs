using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline;
using SaludSa.Autenticacion.Core.Autenticacion.Aplicacion.Pipeline.Handlers;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Servicios;

namespace SaludSa.Autenticacion.Core.PruebasUnitarias.Autenticacion.Aplicacion.Pipeline;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerUsuarioHandler"/>.
/// </summary>
public class ObtenerUsuarioHandlerPruebasUnitarias
{
    /// <summary>
    /// Sin datos de Microsoft debe omitir la búsqueda.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinInfoMicrosoft_NoDebeConsultarGrpc()
    {
        var contexto = CallbackPipelinePruebaAyudante.CrearContexto();
        contexto.SesionOAuth = CallbackPipelinePruebaAyudante.CrearSesionOAuth("u@test.com");
        var clientes = new Mock<IServicioClienteUsuarios>();
        var handler = new ObtenerUsuarioHandler(clientes.Object, NullLogger<ObtenerUsuarioHandler>.Instance);

        await handler.ManejarAsync(contexto);

        clientes.Verify(c => c.ObtenerPorCorreoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Usuario inexistente en gRPC debe agregar error.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_UsuarioNull_DebeAgregarError()
    {
        var contexto = CallbackPipelinePruebaAyudante.CrearContexto();
        contexto.SesionOAuth = CallbackPipelinePruebaAyudante.CrearSesionOAuth("buscar@test.com");
        contexto.InfoUsuarioMicrosoft = new InfoUsuarioMicrosoftRespuesta("buscar@test.com", "N", null);
        var clientes = new Mock<IServicioClienteUsuarios>();
        clientes.Setup(c => c.ObtenerPorCorreoAsync("buscar@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync((UsuarioDto?)null);
        var handler = new ObtenerUsuarioHandler(clientes.Object, NullLogger<ObtenerUsuarioHandler>.Instance);

        await handler.ManejarAsync(contexto);

        Assert.Contains("no encontrado", contexto.Errores.Single(), StringComparison.OrdinalIgnoreCase);
        Assert.Null(contexto.Usuario);
    }

    /// <summary>
    /// Usuario inactivo debe rechazar el flujo.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_UsuarioInactivo_DebeAgregarError()
    {
        var id = Guid.NewGuid();
        var usuarioInactivo = new UsuarioDto(id, "in@test.com", "A", "B", "A B", "INTERNO", null, false, null);
        var contexto = CallbackPipelinePruebaAyudante.CrearContexto();
        contexto.SesionOAuth = CallbackPipelinePruebaAyudante.CrearSesionOAuth("in@test.com");
        contexto.InfoUsuarioMicrosoft = new InfoUsuarioMicrosoftRespuesta("in@test.com", null, null);
        var clientes = new Mock<IServicioClienteUsuarios>();
        clientes.Setup(c => c.ObtenerPorCorreoAsync("in@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuarioInactivo);
        var handler = new ObtenerUsuarioHandler(clientes.Object, NullLogger<ObtenerUsuarioHandler>.Instance);

        await handler.ManejarAsync(contexto);

        Assert.Equal("Usuario inactivo.", contexto.Errores.Single());
    }

    /// <summary>
    /// Usuario activo debe quedar en el contexto.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_UsuarioActivo_DebeAsignarContexto()
    {
        var id = Guid.NewGuid();
        var usuario = new UsuarioDto(id, "ok@test.com", "A", "B", "A B", "INTERNO", null, true, null);
        var contexto = CallbackPipelinePruebaAyudante.CrearContexto();
        contexto.SesionOAuth = CallbackPipelinePruebaAyudante.CrearSesionOAuth("ok@test.com");
        contexto.InfoUsuarioMicrosoft = new InfoUsuarioMicrosoftRespuesta("ok@test.com", "Nombre Ms", null);
        var clientes = new Mock<IServicioClienteUsuarios>();
        clientes.Setup(c => c.ObtenerPorCorreoAsync("ok@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuario);
        var handler = new ObtenerUsuarioHandler(clientes.Object, NullLogger<ObtenerUsuarioHandler>.Instance);

        await handler.ManejarAsync(contexto);

        Assert.Empty(contexto.Errores);
        Assert.Same(usuario, contexto.Usuario);
    }
}
