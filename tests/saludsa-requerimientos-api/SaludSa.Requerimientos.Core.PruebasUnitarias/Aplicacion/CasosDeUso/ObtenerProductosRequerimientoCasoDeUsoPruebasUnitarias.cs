using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.ConexionExterna;
using SaludSa.Requerimientos.Core.Aplicacion.Contratos;
using SaludSa.Requerimientos.Core.Aplicacion.CasosDeUso;
using SaludSa.Requerimientos.Core.Puertos;

namespace SaludSa.Requerimientos.Core.PruebasUnitarias.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerProductosRequerimientoCasoDeUso"/>.
/// </summary>
public class ObtenerProductosRequerimientoCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IObtencionDatosEmpresaServicio> _mockObtencionDatosEmpresaServicio;
    private readonly Mock<IConexionExternaGrpcClient> _mockConexionExternaGrpcClient;
    private readonly ObtenerProductosRequerimientoCasoDeUso _casoDeUso;

    public ObtenerProductosRequerimientoCasoDeUsoPruebasUnitarias()
    {
        _mockObtencionDatosEmpresaServicio = new Mock<IObtencionDatosEmpresaServicio>();
        _mockConexionExternaGrpcClient = new Mock<IConexionExternaGrpcClient>();
        _casoDeUso = new ObtenerProductosRequerimientoCasoDeUso(
            _mockObtencionDatosEmpresaServicio.Object,
            _mockConexionExternaGrpcClient.Object);
    }

    #region Constructor

    [Fact]
    public void Constructor_ConObtencionDatosEmpresaServicioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerProductosRequerimientoCasoDeUso(null!, _mockConexionExternaGrpcClient.Object));
        Assert.Equal("obtencionDatosEmpresaServicio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConexionExternaGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerProductosRequerimientoCasoDeUso(_mockObtencionDatosEmpresaServicio.Object, null!));
        Assert.Equal("conexionExternaGrpcClient", ex.ParamName);
    }

    #endregion

    #region EjecutarAsync

    [Fact]
    public async Task EjecutarAsync_ConSolicitudValida_DeberiaRetornarListaDeProductos()
    {
        var idTenant = Guid.NewGuid();
        var solicitud = new ObtenerProductosRequerimientoSolicitud("1306753698", idTenant);
        _mockObtencionDatosEmpresaServicio
            .Setup(s => s.ObtenerIdAffinityAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync(9);

        var response = new ObtenerProductosRequerimientoResponse
        {
            Exito = true,
            Mensaje = "OK"
        };
        response.Productos.Add(new ProductoRequerimientoDto
        {
            ProductId = 1,
            ProductName = "Producto A",
            ProductGroupId = 10,
            ProductGroupName = "Grupo A",
            PlanId = 5,
            PlanName = "Plan A",
            ClientId = 1,
            StartDate = "2024-01-01",
            EndDate = "2025-01-01",
            ContractId = 100,
            CertificateNumber = "CERT-001",
            StateContractName = "Activo"
        });

        _mockConexionExternaGrpcClient
            .Setup(c => c.ObtenerProductosRequerimientoAsync("9", solicitud.Identificacion, It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        var resultado = await _casoDeUso.EjecutarAsync(solicitud);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal(1, resultado[0].ProductId);
        Assert.Equal("Producto A", resultado[0].ProductName);
        Assert.Equal(5, resultado[0].PlanId);
        Assert.Equal("Plan A", resultado[0].PlanName);
        Assert.Equal(1, resultado[0].ClientId);
        Assert.Equal(100, resultado[0].ContractId);
        Assert.Equal("CERT-001", resultado[0].CertificateNumber);
        Assert.Equal("Activo", resultado[0].StateContractName);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdentificacionVacia_DeberiaLanzarValidacionDominioException()
    {
        var solicitud = new ObtenerProductosRequerimientoSolicitud("   ", Guid.NewGuid());

        var ex = await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(solicitud));

        Assert.Contains("identificación es requerida", ex.Message);
        _mockConexionExternaGrpcClient.Verify(
            c => c.ObtenerProductosRequerimientoAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdTenantVacio_DeberiaLanzarValidacionDominioException()
    {
        var solicitud = new ObtenerProductosRequerimientoSolicitud("1306753698", Guid.Empty);

        var ex = await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(solicitud));

        Assert.Contains("IdTenant no puede ser vacío", ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoRespuestaExitoFalse_DeberiaLanzarValidacionDominioException()
    {
        var idTenant = Guid.NewGuid();
        var solicitud = new ObtenerProductosRequerimientoSolicitud("1306753698", idTenant);
        _mockObtencionDatosEmpresaServicio
            .Setup(s => s.ObtenerIdAffinityAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync(9);
        _mockConexionExternaGrpcClient
            .Setup(c => c.ObtenerProductosRequerimientoAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ObtenerProductosRequerimientoResponse { Exito = false, Mensaje = "Error Affinity" });

        var ex = await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(solicitud));

        Assert.Contains("Error al obtener productos de requerimiento", ex.Message);
        Assert.Contains("Error Affinity", ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_ConListaVacia_DeberiaRetornarListaVacia()
    {
        var idTenant = Guid.NewGuid();
        var solicitud = new ObtenerProductosRequerimientoSolicitud("1306753698", idTenant);
        _mockObtencionDatosEmpresaServicio
            .Setup(s => s.ObtenerIdAffinityAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync(9);
        _mockConexionExternaGrpcClient
            .Setup(c => c.ObtenerProductosRequerimientoAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ObtenerProductosRequerimientoResponse { Exito = true, Mensaje = "OK" });

        var resultado = await _casoDeUso.EjecutarAsync(solicitud);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    #endregion
}
