using Moq;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Repositorios;
using SaludSa.Autenticacion.Infraestructura.Servicios;

namespace SaludSa.Autenticacion.Core.PruebasUnitarias.Infraestructura.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioValidacionSesion"/>.
/// </summary>
public class ServicioValidacionSesionPruebasUnitarias
{
    /// <summary>
    /// Sin sesión activa en repositorio debe retornar false.
    /// </summary>
    [Fact]
    public async Task TieneSesionActivaAsync_SinSesion_DebeRetornarFalse()
    {
        var id = Guid.NewGuid();
        var repositorio = new Mock<ISesionRepositorio>();
        repositorio.Setup(r => r.ObtenerSesionActivaPorUsuarioAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Sesion?)null);
        var servicio = new ServicioValidacionSesion(repositorio.Object);

        var resultado = await servicio.TieneSesionActivaAsync(id);

        Assert.False(resultado);
    }

    /// <summary>
    /// Con sesión activa debe retornar true.
    /// </summary>
    [Fact]
    public async Task TieneSesionActivaAsync_ConSesion_DebeRetornarTrue()
    {
        var id = Guid.NewGuid();
        var sesion = new Sesion { IdUsuario = id, EstaActiva = true };
        var repositorio = new Mock<ISesionRepositorio>();
        repositorio.Setup(r => r.ObtenerSesionActivaPorUsuarioAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sesion);
        var servicio = new ServicioValidacionSesion(repositorio.Object);

        Assert.True(await servicio.TieneSesionActivaAsync(id));
    }

    /// <summary>
    /// Con IdSesion: sesión inexistente debe ser false.
    /// </summary>
    [Fact]
    public async Task TieneSesionActivaAsync_ConIdSesionInexistente_DebeRetornarFalse()
    {
        var idUsuario = Guid.NewGuid();
        var idSesion = Guid.NewGuid();
        var repositorio = new Mock<ISesionRepositorio>();
        repositorio.Setup(r => r.ObtenerSesionPorIdAsync(idSesion, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Sesion?)null);
        var servicio = new ServicioValidacionSesion(repositorio.Object);

        Assert.False(await servicio.TieneSesionActivaAsync(idUsuario, idSesion));
    }

    /// <summary>
    /// Con IdSesion: misma sesión activa del usuario debe ser true.
    /// </summary>
    [Fact]
    public async Task TieneSesionActivaAsync_ConIdSesionValida_DebeRetornarTrue()
    {
        var idUsuario = Guid.NewGuid();
        var idSesion = Guid.NewGuid();
        var sesion = new Sesion { IdSesion = idSesion, IdUsuario = idUsuario, EstaActiva = true };
        var repositorio = new Mock<ISesionRepositorio>();
        repositorio.Setup(r => r.ObtenerSesionPorIdAsync(idSesion, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sesion);
        var servicio = new ServicioValidacionSesion(repositorio.Object);

        Assert.True(await servicio.TieneSesionActivaAsync(idUsuario, idSesion));
    }

    /// <summary>
    /// Con IdSesion de otro usuario debe ser false.
    /// </summary>
    [Fact]
    public async Task TieneSesionActivaAsync_ConIdSesionDeOtroUsuario_DebeRetornarFalse()
    {
        var idUsuario = Guid.NewGuid();
        var idSesion = Guid.NewGuid();
        var sesion = new Sesion { IdSesion = idSesion, IdUsuario = Guid.NewGuid(), EstaActiva = true };
        var repositorio = new Mock<ISesionRepositorio>();
        repositorio.Setup(r => r.ObtenerSesionPorIdAsync(idSesion, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sesion);
        var servicio = new ServicioValidacionSesion(repositorio.Object);

        Assert.False(await servicio.TieneSesionActivaAsync(idUsuario, idSesion));
    }

    /// <summary>
    /// Sin IdSesion debe exigir sesión activa explícita.
    /// </summary>
    [Fact]
    public async Task TieneSesionActivaAsync_SinIdSesionPeroSesionInactiva_DebeRetornarFalse()
    {
        var idUsuario = Guid.NewGuid();
        var sesion = new Sesion { IdUsuario = idUsuario, EstaActiva = false };
        var repositorio = new Mock<ISesionRepositorio>();
        repositorio.Setup(r => r.ObtenerSesionActivaPorUsuarioAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(sesion);
        var servicio = new ServicioValidacionSesion(repositorio.Object);

        Assert.False(await servicio.TieneSesionActivaAsync(idUsuario, null));
    }
}
