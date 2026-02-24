using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Perfil.Api.Grpc;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Usuarios.Infraestructura.Servicios;

namespace SaludSa.Usuarios.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioPerfilUsuario"/>.
/// </summary>
public class ServicioPerfilUsuarioPruebasUnitarias
{
    private readonly Mock<IClientePerfilGrpc> _mockClientePerfilGrpc;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ServicioPerfilUsuarioPruebasUnitarias()
    {
        _mockClientePerfilGrpc = new Mock<IClientePerfilGrpc>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    private ServicioPerfilUsuario CrearServicio()
    {
        return new ServicioPerfilUsuario(_mockClientePerfilGrpc.Object, _mockLogger.Object);
    }

    private static PerfilRespuestaGrpc CrearPerfilGrpc(Guid idPerfil, Guid idCompania, string nombrePerfil = "Perfil Test", bool activo = true)
    {
        return new PerfilRespuestaGrpc
        {
            IdPerfil = idPerfil.ToString(),
            IdCompania = idCompania.ToString(),
            CodigoPerfil = "P001",
            NombrePerfil = nombrePerfil,
            DescripcionPerfil = "",
            Activo = activo
        };
    }

    [Fact]
    public void Constructor_ConClientePerfilGrpcNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ServicioPerfilUsuario(null!, _mockLogger.Object));
        Assert.Equal("clientePerfilGrpc", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ServicioPerfilUsuario(_mockClientePerfilGrpc.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerNombrePerfilAsync_Exito_DeberiaRetornarNombre()
    {
        var idUsuario = Guid.NewGuid();
        _mockClientePerfilGrpc
            .Setup(c => c.ObtenerPerfilActivoPorUsuarioAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearPerfilGrpc(Guid.NewGuid(), Guid.NewGuid(), "Admin"));

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerNombrePerfilAsync(idUsuario, CancellationToken.None);

        Assert.Equal("Admin", resultado);
    }

    [Fact]
    public async Task ObtenerNombrePerfilAsync_PerfilNull_DeberiaRetornarNull()
    {
        _mockClientePerfilGrpc
            .Setup(c => c.ObtenerPerfilActivoPorUsuarioAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((PerfilRespuestaGrpc?)null);

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerNombrePerfilAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerNombrePerfilAsync_Excepcion_DeberiaRetornarNull()
    {
        _mockClientePerfilGrpc
            .Setup(c => c.ObtenerPerfilActivoPorUsuarioAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException());

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerNombrePerfilAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task VerificarPerfilActivoAsync_ExisteYActivo_DeberiaRetornarTrue()
    {
        var idPerfil = Guid.NewGuid();
        _mockClientePerfilGrpc
            .Setup(c => c.VerificarPerfilAsync(idPerfil, It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, true));

        var servicio = CrearServicio();
        var resultado = await servicio.VerificarPerfilActivoAsync(idPerfil, CancellationToken.None);

        Assert.True(resultado);
    }

    [Fact]
    public async Task VerificarPerfilActivoAsync_NoActivo_DeberiaRetornarFalse()
    {
        _mockClientePerfilGrpc
            .Setup(c => c.VerificarPerfilAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, false));

        var servicio = CrearServicio();
        var resultado = await servicio.VerificarPerfilActivoAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.False(resultado);
    }

    [Fact]
    public async Task ObtenerPerfilPorIdAsync_Exito_DeberiaRetornarPerfilDto()
    {
        var idPerfil = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        _mockClientePerfilGrpc
            .Setup(c => c.ObtenerPerfilPorIdAsync(idPerfil, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearPerfilGrpc(idPerfil, idCompania, "Vendedor"));

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerPerfilPorIdAsync(idPerfil, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal(idPerfil, resultado.IdPerfil);
        Assert.Equal("Vendedor", resultado.NombrePerfil);
    }

    [Fact]
    public async Task ObtenerPerfilPorIdAsync_PerfilNull_DeberiaRetornarNull()
    {
        _mockClientePerfilGrpc
            .Setup(c => c.ObtenerPerfilPorIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((PerfilRespuestaGrpc?)null);

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerPerfilPorIdAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerIdPerfilAsync_Exito_DeberiaRetornarGuid()
    {
        var idUsuario = Guid.NewGuid();
        var idPerfil = Guid.NewGuid();
        _mockClientePerfilGrpc
            .Setup(c => c.ObtenerPerfilActivoPorUsuarioAsync(idUsuario, It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearPerfilGrpc(idPerfil, Guid.NewGuid()));

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerIdPerfilAsync(idUsuario, CancellationToken.None);

        Assert.Equal(idPerfil, resultado);
    }

    [Fact]
    public async Task AsignarPerfilAUsuarioAsync_Exito_NoDeberiaLanzar()
    {
        _mockClientePerfilGrpc
            .Setup(c => c.AsignarPerfilAUsuarioAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AsignarPerfilAUsuarioRespuesta { Exito = true });

        var servicio = CrearServicio();
        await servicio.AsignarPerfilAUsuarioAsync(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None);
    }

    [Fact]
    public async Task AsignarPerfilAUsuarioAsync_RespuestaSinExito_DeberiaLanzarErrorOperacionException()
    {
        _mockClientePerfilGrpc
            .Setup(c => c.AsignarPerfilAUsuarioAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AsignarPerfilAUsuarioRespuesta { Exito = false, Mensaje = "Error" });

        var servicio = CrearServicio();

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            servicio.AsignarPerfilAUsuarioAsync(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None));

        Assert.Contains("Error al asignar perfil al usuario", ex.Message);
        Assert.IsType<InvalidOperationException>(ex.InnerException);
    }

    [Fact]
    public async Task AsignarPerfilAUsuarioAsync_Excepcion_DeberiaLanzarErrorOperacionException()
    {
        _mockClientePerfilGrpc
            .Setup(c => c.AsignarPerfilAUsuarioAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("gRPC error"));

        var servicio = CrearServicio();

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            servicio.AsignarPerfilAUsuarioAsync(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None));

        Assert.Contains("Error al asignar perfil al usuario", ex.Message);
    }

    [Fact]
    public async Task ActualizarPerfilUsuarioAsync_Exito_NoDeberiaLanzar()
    {
        _mockClientePerfilGrpc
            .Setup(c => c.ActualizarPerfilUsuarioAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ActualizarPerfilUsuarioRespuesta { Exito = true });

        var servicio = CrearServicio();
        await servicio.ActualizarPerfilUsuarioAsync(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None);
    }

    [Fact]
    public async Task ActualizarPerfilUsuarioAsync_RespuestaSinExito_DeberiaLanzarErrorOperacionException()
    {
        _mockClientePerfilGrpc
            .Setup(c => c.ActualizarPerfilUsuarioAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ActualizarPerfilUsuarioRespuesta { Exito = false, Mensaje = "Error" });

        var servicio = CrearServicio();

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            servicio.ActualizarPerfilUsuarioAsync(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None));

        Assert.Contains("Error al actualizar perfil del usuario", ex.Message);
        Assert.IsType<InvalidOperationException>(ex.InnerException);
    }

    [Fact]
    public async Task ObtenerPerfilesPorCompaniaAsync_Exito_DeberiaRetornarLista()
    {
        var idCompania = Guid.NewGuid();
        var idPerfil = Guid.NewGuid();
        var respuesta = new ListaPerfilesRespuesta { Exito = true };
        respuesta.Perfiles.Add(CrearPerfilGrpc(idPerfil, idCompania, "Admin"));

        _mockClientePerfilGrpc
            .Setup(c => c.ObtenerPerfilesPorCompaniaAsync(It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerPerfilesPorCompaniaAsync(idCompania, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal(idPerfil, resultado[0].IdPerfil);
    }

    [Fact]
    public async Task ObtenerPerfilesPorCompaniaAsync_RespuestaSinExito_DeberiaRetornarListaVacia()
    {
        _mockClientePerfilGrpc
            .Setup(c => c.ObtenerPerfilesPorCompaniaAsync(It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ListaPerfilesRespuesta { Exito = false });

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerPerfilesPorCompaniaAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ObtenerUsuariosPorPerfilesAsync_Exito_DeberiaRetornarListaDelCliente()
    {
        var ids = new List<Guid> { Guid.NewGuid() };
        _mockClientePerfilGrpc
            .Setup(c => c.ObtenerUsuariosPorPerfilesAsync(It.IsAny<List<Guid>>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ids);

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerUsuariosPorPerfilesAsync(ids, Guid.NewGuid(), CancellationToken.None);

        Assert.Same(ids, resultado);
    }

    [Fact]
    public async Task ObtenerPerfilesActivosPorUsuariosAsync_Exito_DeberiaRetornarDiccionario()
    {
        var idUsuario = Guid.NewGuid();
        var idPerfil = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var dict = new Dictionary<Guid, PerfilRespuestaGrpc?>
        {
            [idUsuario] = CrearPerfilGrpc(idPerfil, idCompania)
        };

        _mockClientePerfilGrpc
            .Setup(c => c.ObtenerPerfilesActivosPorUsuariosAsync(It.IsAny<List<Guid>>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(dict);

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerPerfilesActivosPorUsuariosAsync(
            new List<Guid> { idUsuario }, idCompania, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.NotNull(resultado[idUsuario]);
        Assert.Equal(idPerfil, resultado[idUsuario]!.IdPerfil);
    }

    [Fact]
    public async Task ObtenerPerfilesActivosPorUsuariosAsync_Excepcion_DeberiaRetornarDiccionarioVacio()
    {
        _mockClientePerfilGrpc
            .Setup(c => c.ObtenerPerfilesActivosPorUsuariosAsync(It.IsAny<List<Guid>>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException());

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerPerfilesActivosPorUsuariosAsync(
            new List<Guid> { Guid.NewGuid() }, Guid.NewGuid(), CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }
}
