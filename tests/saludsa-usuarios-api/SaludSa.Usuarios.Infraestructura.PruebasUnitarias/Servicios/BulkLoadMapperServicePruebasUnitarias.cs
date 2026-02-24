using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Servicios;
using SaludSa.Usuarios.Infraestructura.Servicios;
using System.Text.Json;

namespace SaludSa.Usuarios.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="BulkLoadMapperService"/>.
/// </summary>
public class BulkLoadMapperServicePruebasUnitarias
{
    private readonly Mock<IServicioPerfilUsuario> _mockServicioPerfilUsuario;
    private readonly Mock<IJerarquiaZonaRepositorio> _mockJerarquiaZonaRepositorio;
    private readonly Mock<ILugarRepositorio> _mockLugarRepositorio;
    private readonly Mock<ICatalogosGrpcClient> _mockCatalogosGrpcClient;
    private readonly Mock<ILogger<BulkLoadMapperService>> _mockLogger;
    private readonly BulkLoadMapperService _servicio;

    public BulkLoadMapperServicePruebasUnitarias()
    {
        _mockServicioPerfilUsuario = new Mock<IServicioPerfilUsuario>();
        _mockJerarquiaZonaRepositorio = new Mock<IJerarquiaZonaRepositorio>();
        _mockLugarRepositorio = new Mock<ILugarRepositorio>();
        _mockCatalogosGrpcClient = new Mock<ICatalogosGrpcClient>();
        _mockLogger = new Mock<ILogger<BulkLoadMapperService>>();
        _mockLogger.Setup(l => l.IsEnabled(It.IsAny<LogLevel>())).Returns(true);

        _servicio = new BulkLoadMapperService(
            _mockServicioPerfilUsuario.Object,
            _mockJerarquiaZonaRepositorio.Object,
            _mockLugarRepositorio.Object,
            _mockCatalogosGrpcClient.Object,
            _mockLogger.Object);
    }

    private static FilaCargaMasivaDto CrearFilaValida(
        int numeroFila = 1,
        Guid? idPerfil = null,
        Guid? idJerarquia = null,
        List<Guid>? idsLugares = null,
        string tipoIdentificacion = "CED")
    {
        var idPerfilValido = idPerfil ?? Guid.NewGuid();
        return new FilaCargaMasivaDto(
            NumeroFila: numeroFila,
            Nombres: "Juan",
            Apellidos: "Pérez",
            TipoIdentificacion: tipoIdentificacion,
            Identificacion: "1234567890",
            Email: "juan@test.com",
            CodUsuario: "jperez",
            IdPerfil: idPerfilValido,
            IdJerarquia: idJerarquia,
            IdsLugares: idsLugares ?? new List<Guid>());
    }

    #region Constructor

    [Fact]
    public void Constructor_ConServicioPerfilUsuarioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new BulkLoadMapperService(
                null!,
                _mockJerarquiaZonaRepositorio.Object,
                _mockLugarRepositorio.Object,
                _mockCatalogosGrpcClient.Object,
                _mockLogger.Object));

        Assert.Equal("servicioPerfilUsuario", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConJerarquiaZonaRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new BulkLoadMapperService(
                _mockServicioPerfilUsuario.Object,
                null!,
                _mockLugarRepositorio.Object,
                _mockCatalogosGrpcClient.Object,
                _mockLogger.Object));

        Assert.Equal("jerarquiaZonaRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLugarRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new BulkLoadMapperService(
                _mockServicioPerfilUsuario.Object,
                _mockJerarquiaZonaRepositorio.Object,
                null!,
                _mockCatalogosGrpcClient.Object,
                _mockLogger.Object));

        Assert.Equal("lugarRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConCatalogosGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new BulkLoadMapperService(
                _mockServicioPerfilUsuario.Object,
                _mockJerarquiaZonaRepositorio.Object,
                _mockLugarRepositorio.Object,
                null!,
                _mockLogger.Object));

        Assert.Equal("catalogosGrpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new BulkLoadMapperService(
                _mockServicioPerfilUsuario.Object,
                _mockJerarquiaZonaRepositorio.Object,
                _mockLugarRepositorio.Object,
                _mockCatalogosGrpcClient.Object,
                null!));

        Assert.Equal("logger", ex.ParamName);
    }

    #endregion

    #region MapearFilaAUsuarioAsync - Éxito

    [Fact]
    public async Task MapearFilaAUsuarioAsync_Exitoso_DeberiaRetornarCrearUsuarioSolicitud()
    {
        var idCompania = Guid.NewGuid();
        var idPerfil = Guid.NewGuid();
        var idZona = Guid.NewGuid();
        var idLugar = Guid.NewGuid();
        var idTipoIdentificacion = Guid.NewGuid();

        var zona = new JerarquiaZona(idCompania, null, "ZONA", "Zona Test", "/ruta", 0, "test");
        var lugar = new Lugar(idCompania, zona.IdZona, null, "L001", "Lugar Test", "test");

        var fila = new FilaCargaMasivaDto(
            NumeroFila: 1,
            Nombres: "Juan",
            Apellidos: "Pérez",
            TipoIdentificacion: "CED",
            Identificacion: "1234567890",
            Email: "juan@test.com",
            CodUsuario: "jperez",
            IdPerfil: idPerfil,
            IdJerarquia: zona.IdZona,
            IdsLugares: new List<Guid> { lugar.IdLugar });

        _mockServicioPerfilUsuario
            .Setup(s => s.VerificarPerfilActivoAsync(idPerfil, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerPorCompaniaAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<JerarquiaZona> { zona });

        _mockLugarRepositorio
            .Setup(r => r.ObtenerPorCompaniaAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Lugar> { lugar });

        var catalogoDetalle = new SaludSa.Compartido.Grpc.Contratos.CatalogoDetalleDto
        {
            IdCatalogoDetalles = idTipoIdentificacion,
            Codigo = "CED",
            Activo = true
        };
        var catalogoCompleto = new SaludSa.Compartido.Grpc.Contratos.CatalogoCompletoDto
        {
            Detalles = new List<SaludSa.Compartido.Grpc.Contratos.CatalogoDetalleDto> { catalogoDetalle }
        };
        var datosJson = JsonSerializer.Serialize(catalogoCompleto);
        _mockCatalogosGrpcClient
            .Setup(c => c.ObtenerCatalogoPorCodigoAsync("TIPOS_IDENTIFICACION", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(true, string.Empty, datosJson, 1));

        var resultado = await _servicio.MapearFilaAUsuarioAsync(fila, idCompania, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal("Juan", resultado.Nombres);
        Assert.Equal("Pérez", resultado.Apellidos);
        Assert.Equal("1234567890", resultado.Identificacion);
        Assert.Equal("juan@test.com", resultado.Correo);
        Assert.Equal(idPerfil, resultado.IdPerfil);
        Assert.Equal(idCompania, resultado.IdCompania);
        Assert.Equal(zona.IdZona, resultado.IdZonaJerarquia);
        Assert.NotNull(resultado.Lugares);
        Assert.Single(resultado.Lugares);
        Assert.Equal(lugar.IdLugar, resultado.Lugares[0].IdLugar);
        Assert.Equal(idTipoIdentificacion, resultado.TipoIdentificacion);
        Assert.Equal("CED", resultado.CodigoIdentificacion);
        Assert.Equal("jperez", resultado.CodigoUsuario);
        Assert.True(resultado.Estado);
    }

    [Fact]
    public async Task MapearFilaAUsuarioAsync_SinIdJerarquiaNiLugares_DeberiaRetornarSolicitudConZonaYLugaresNull()
    {
        var idCompania = Guid.NewGuid();
        var idPerfil = Guid.NewGuid();
        var idTipoIdentificacion = Guid.NewGuid();

        var fila = new FilaCargaMasivaDto(
            NumeroFila: 1,
            Nombres: "Ana",
            Apellidos: "López",
            TipoIdentificacion: "PAS",
            Identificacion: "9876543210",
            Email: "ana@test.com",
            CodUsuario: null,
            IdPerfil: idPerfil,
            IdJerarquia: null,
            IdsLugares: new List<Guid>());

        _mockServicioPerfilUsuario
            .Setup(s => s.VerificarPerfilActivoAsync(idPerfil, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var catalogoDetalle = new SaludSa.Compartido.Grpc.Contratos.CatalogoDetalleDto
        {
            IdCatalogoDetalles = idTipoIdentificacion,
            Codigo = "PAS",
            Activo = true
        };
        var catalogoCompleto = new SaludSa.Compartido.Grpc.Contratos.CatalogoCompletoDto
        {
            Detalles = new List<SaludSa.Compartido.Grpc.Contratos.CatalogoDetalleDto> { catalogoDetalle }
        };
        var datosJson = JsonSerializer.Serialize(catalogoCompleto);
        _mockCatalogosGrpcClient
            .Setup(c => c.ObtenerCatalogoPorCodigoAsync("TIPOS_IDENTIFICACION", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(true, string.Empty, datosJson, 1));

        var resultado = await _servicio.MapearFilaAUsuarioAsync(fila, idCompania, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Null(resultado.IdZonaJerarquia);
        Assert.Null(resultado.Lugares);
        Assert.Equal(string.Empty, resultado.CodigoUsuario);
    }

    #endregion

    #region MapearFilaAUsuarioAsync - Validaciones

    [Fact]
    public async Task MapearFilaAUsuarioAsync_ConIdPerfilNull_DeberiaRetornarNull()
    {
        var idCompania = Guid.NewGuid();
        var fila = new FilaCargaMasivaDto(
            NumeroFila: 1,
            Nombres: "Juan",
            Apellidos: "Pérez",
            TipoIdentificacion: "CED",
            Identificacion: "123",
            Email: "j@t.com",
            CodUsuario: null,
            IdPerfil: null,
            IdJerarquia: null,
            IdsLugares: new List<Guid>());

        var resultado = await _servicio.MapearFilaAUsuarioAsync(fila, idCompania, CancellationToken.None);

        Assert.Null(resultado);
        _mockServicioPerfilUsuario.Verify(
            s => s.VerificarPerfilActivoAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task MapearFilaAUsuarioAsync_ConPerfilInactivo_DeberiaRetornarNull()
    {
        var idCompania = Guid.NewGuid();
        var idPerfil = Guid.NewGuid();
        var fila = CrearFilaValida(idPerfil: idPerfil);

        _mockServicioPerfilUsuario
            .Setup(s => s.VerificarPerfilActivoAsync(idPerfil, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var resultado = await _servicio.MapearFilaAUsuarioAsync(fila, idCompania, CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task MapearFilaAUsuarioAsync_ConZonaNoEncontrada_DeberiaRetornarSolicitudConIdZonaJerarquiaNull()
    {
        var idCompania = Guid.NewGuid();
        var idPerfil = Guid.NewGuid();
        var idZonaInexistente = Guid.NewGuid();
        var fila = CrearFilaValida(idPerfil: idPerfil, idJerarquia: idZonaInexistente);

        _mockServicioPerfilUsuario
            .Setup(s => s.VerificarPerfilActivoAsync(idPerfil, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerPorCompaniaAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<JerarquiaZona>());

        var idTipoIdentificacion = Guid.NewGuid();
        var catalogoCompleto = new SaludSa.Compartido.Grpc.Contratos.CatalogoCompletoDto
        {
            Detalles = new List<SaludSa.Compartido.Grpc.Contratos.CatalogoDetalleDto>
            {
                new() { IdCatalogoDetalles = idTipoIdentificacion, Codigo = "CED", Activo = true }
            }
        };
        _mockCatalogosGrpcClient
            .Setup(c => c.ObtenerCatalogoPorCodigoAsync("TIPOS_IDENTIFICACION", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(true, string.Empty, JsonSerializer.Serialize(catalogoCompleto), 1));

        var resultado = await _servicio.MapearFilaAUsuarioAsync(fila, idCompania, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Null(resultado.IdZonaJerarquia);
    }

    [Fact]
    public async Task MapearFilaAUsuarioAsync_ConTipoIdentificacionNoResuelto_DeberiaRetornarNull()
    {
        var idCompania = Guid.NewGuid();
        var idPerfil = Guid.NewGuid();
        var fila = CrearFilaValida(idPerfil: idPerfil, tipoIdentificacion: "CED");

        _mockServicioPerfilUsuario
            .Setup(s => s.VerificarPerfilActivoAsync(idPerfil, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerPorCompaniaAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<JerarquiaZona>());
        _mockCatalogosGrpcClient
            .Setup(c => c.ObtenerCatalogoPorCodigoAsync("TIPOS_IDENTIFICACION", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(true, string.Empty, "{}", 0));

        var resultado = await _servicio.MapearFilaAUsuarioAsync(fila, idCompania, CancellationToken.None);

        Assert.Null(resultado);
    }

    #endregion

    #region MapearFilaAUsuarioAsync - Catálogo gRPC

    [Fact]
    public async Task MapearFilaAUsuarioAsync_ConCatalogoGrpcSinExito_DeberiaRetornarNull()
    {
        var idCompania = Guid.NewGuid();
        var idPerfil = Guid.NewGuid();
        var fila = CrearFilaValida(idPerfil: idPerfil);

        _mockServicioPerfilUsuario
            .Setup(s => s.VerificarPerfilActivoAsync(idPerfil, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerPorCompaniaAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<JerarquiaZona>());
        _mockCatalogosGrpcClient
            .Setup(c => c.ObtenerCatalogoPorCodigoAsync("TIPOS_IDENTIFICACION", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoRespuestaDto(false, "Error gRPC", string.Empty, 0));

        var resultado = await _servicio.MapearFilaAUsuarioAsync(fila, idCompania, CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task MapearFilaAUsuarioAsync_ConCatalogoGrpcLanzandoExcepcion_DeberiaRetornarNull()
    {
        var idCompania = Guid.NewGuid();
        var idPerfil = Guid.NewGuid();
        var fila = CrearFilaValida(idPerfil: idPerfil);

        _mockServicioPerfilUsuario
            .Setup(s => s.VerificarPerfilActivoAsync(idPerfil, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockJerarquiaZonaRepositorio
            .Setup(r => r.ObtenerPorCompaniaAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<JerarquiaZona>());
        _mockCatalogosGrpcClient
            .Setup(c => c.ObtenerCatalogoPorCodigoAsync("TIPOS_IDENTIFICACION", null, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("gRPC no disponible"));

        var resultado = await _servicio.MapearFilaAUsuarioAsync(fila, idCompania, CancellationToken.None);

        Assert.Null(resultado);
    }

    #endregion

    #region MapearFilaAUsuarioAsync - CancellationToken

    [Fact]
    public async Task MapearFilaAUsuarioAsync_CuandoDependenciaLanzaOperationCanceledException_DeberiaRetornarNull()
    {
        var idCompania = Guid.NewGuid();
        var idPerfil = Guid.NewGuid();
        var fila = CrearFilaValida(idPerfil: idPerfil);
        var cts = new CancellationTokenSource();
        cts.Cancel();

        _mockServicioPerfilUsuario
            .Setup(s => s.VerificarPerfilActivoAsync(idPerfil, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        var resultado = await _servicio.MapearFilaAUsuarioAsync(fila, idCompania, cts.Token);

        Assert.Null(resultado);
    }

    #endregion
}
