using Grpc.Core;
using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Perfil.Api.Grpc;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Infraestructura.Servicios;

namespace SaludSa.Usuarios.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="PerfilApiService"/>.
/// </summary>
public class PerfilApiServicePruebasUnitarias
{
    private readonly Mock<IClientePerfilGrpc> _mockClientePerfilGrpc;

    public PerfilApiServicePruebasUnitarias()
    {
        _mockClientePerfilGrpc = new Mock<IClientePerfilGrpc>();
    }

    private PerfilApiService CrearServicio()
    {
        return new PerfilApiService(_mockClientePerfilGrpc.Object);
    }

    private static ListaPerfilesRespuesta CrearRespuestaExito(Guid idPerfil, Guid idCompania, string nombrePerfil = "Perfil Test", bool activo = true)
    {
        var respuesta = new ListaPerfilesRespuesta { Exito = true, Mensaje = string.Empty };
        respuesta.Perfiles.Add(new PerfilRespuestaGrpc
        {
            IdPerfil = idPerfil.ToString(),
            IdCompania = idCompania.ToString(),
            CodigoPerfil = "P001",
            NombrePerfil = nombrePerfil,
            DescripcionPerfil = "Desc",
            Activo = activo
        });
        return respuesta;
    }

    [Fact]
    public void Constructor_ConClientePerfilGrpcNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() => new PerfilApiService(null!));
        Assert.Equal("clientePerfilGrpc", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerPerfilesPorCompaniaAsync_Exito_DeberiaRetornarListaMapeada()
    {
        var idCompania = Guid.NewGuid();
        var idPerfil = Guid.NewGuid();
        _mockClientePerfilGrpc
            .Setup(c => c.ObtenerPerfilesPorCompaniaAsync(It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearRespuestaExito(idPerfil, idCompania));

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerPerfilesPorCompaniaAsync(idCompania, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal(idPerfil, resultado[0].IdPerfil);
        Assert.Equal(idCompania, resultado[0].IdCompania);
        Assert.Equal("Perfil Test", resultado[0].NombrePerfil);
        Assert.True(resultado[0].Activo);
    }

    [Fact]
    public async Task ObtenerPerfilesPorCompaniaAsync_RespuestaNull_DeberiaRetornarListaVacia()
    {
#pragma warning disable CS8620 // Mock devuelve null para probar manejo en servicio
        _mockClientePerfilGrpc
            .Setup(c => c.ObtenerPerfilesPorCompaniaAsync(It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ListaPerfilesRespuesta?)null);
#pragma warning restore CS8620

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerPerfilesPorCompaniaAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ObtenerPerfilesPorCompaniaAsync_RespuestaSinExito_DeberiaRetornarListaVacia()
    {
        _mockClientePerfilGrpc
            .Setup(c => c.ObtenerPerfilesPorCompaniaAsync(It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ListaPerfilesRespuesta { Exito = false, Mensaje = "Error" });

        var servicio = CrearServicio();
        var resultado = await servicio.ObtenerPerfilesPorCompaniaAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ObtenerPerfilesPorCompaniaAsync_RpcExceptionUnavailable_DeberiaLanzarInvalidOperationException()
    {
        _mockClientePerfilGrpc
            .Setup(c => c.ObtenerPerfilesPorCompaniaAsync(It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RpcException(new Status(StatusCode.Unavailable, "Servicio no disponible")));

        var servicio = CrearServicio();

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.ObtenerPerfilesPorCompaniaAsync(Guid.NewGuid(), CancellationToken.None));

        Assert.Contains("Perfil API", ex.Message);
    }

    [Fact]
    public async Task ValidarIdsPerfilAsync_SinErrores_DeberiaRetornarListaVacia()
    {
        var idCompania = Guid.NewGuid();
        var idPerfil = Guid.NewGuid();
        _mockClientePerfilGrpc
            .Setup(c => c.ObtenerPerfilesPorCompaniaAsync(It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearRespuestaExito(idPerfil, idCompania));

        var filas = new List<FilaCargaMasivaDto>
        {
            new(1, "A", "B", "CED", "123", "a@b.com", null, idPerfil, null, new List<Guid>())
        };
        var servicio = CrearServicio();

        var resultado = await servicio.ValidarIdsPerfilAsync(filas, idCompania, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ValidarIdsPerfilAsync_PerfilNoValido_DeberiaRetornarErrorEnFila()
    {
        var idCompania = Guid.NewGuid();
        var idPerfilValido = Guid.NewGuid();
        var idPerfilInvalido = Guid.NewGuid();
        _mockClientePerfilGrpc
            .Setup(c => c.ObtenerPerfilesPorCompaniaAsync(It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(CrearRespuestaExito(idPerfilValido, idCompania));

        var filas = new List<FilaCargaMasivaDto>
        {
            new(1, "A", "B", "CED", "123", "a@b.com", null, idPerfilInvalido, null, new List<Guid>())
        };
        var servicio = CrearServicio();

        var resultado = await servicio.ValidarIdsPerfilAsync(filas, idCompania, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal(1, resultado[0].Fila);
        Assert.Equal(idPerfilInvalido, resultado[0].IdPerfil);
    }

    [Fact]
    public async Task ObtenerPerfilesPorCompaniaAsync_ExcepcionNoRpc_DeberiaLanzarErrorOperacionException()
    {
        _mockClientePerfilGrpc
            .Setup(c => c.ObtenerPerfilesPorCompaniaAsync(It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error interno"));

        var servicio = CrearServicio();

        var ex = await Assert.ThrowsAsync<ErrorOperacionException>(() =>
            servicio.ObtenerPerfilesPorCompaniaAsync(Guid.NewGuid(), CancellationToken.None));

        Assert.Contains("Error al obtener perfiles", ex.Message);
    }
}
