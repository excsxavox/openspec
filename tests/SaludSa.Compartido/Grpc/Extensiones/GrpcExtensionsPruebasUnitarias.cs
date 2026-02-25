using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Infraestructura;

namespace SaludSa.Compartido.PruebasUnitarias.Grpc.Extensiones;

/// <summary>
/// Pruebas unitarias para <see cref="GrpcExtensions"/>.
/// </summary>
public class GrpcExtensionsPruebasUnitarias
{
    #region AgregarClienteGrpcConexionExterna con URL

    [Fact]
    public void AgregarClienteGrpcConexionExterna_ConUrlValida_DeberiaRegistrarServicios()
    {
        var servicios = new ServiceCollection();
        const string url = "http://localhost:7012";

        var resultado = servicios.AgregarClienteGrpcConexionExterna(url);

        Assert.Same(servicios, resultado);
        var descriptor = servicios.FirstOrDefault(d => d.ServiceType == typeof(IConexionExternaGrpcClient));
        Assert.NotNull(descriptor);
        Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
    }

    [Fact]
    public void AgregarClienteGrpcConexionExterna_ConUrlNull_DeberiaLanzarArgumentNullException()
    {
        var servicios = new ServiceCollection();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            GrpcExtensions.AgregarClienteGrpcConexionExterna(servicios, null!));

        Assert.Equal("grpcUrl", ex.ParamName);
    }

    [Fact]
    public void AgregarClienteGrpcConexionExterna_ConUrlVacia_DeberiaLanzarArgumentNullException()
    {
        var servicios = new ServiceCollection();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            servicios.AgregarClienteGrpcConexionExterna(string.Empty));

        Assert.Equal("grpcUrl", ex.ParamName);
    }

    [Fact]
    public void AgregarClienteGrpcConexionExterna_ConUrlSoloEspacios_DeberiaLanzarArgumentNullException()
    {
        var servicios = new ServiceCollection();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            servicios.AgregarClienteGrpcConexionExterna("   "));

        Assert.Equal("grpcUrl", ex.ParamName);
    }

    #endregion

    #region AgregarClienteGrpcConexionExterna con IConfiguration

    [Fact]
    public void AgregarClienteGrpcConexionExterna_ConConfiguracionValida_DeberiaRegistrarServicios()
    {
        var servicios = new ServiceCollection();
        const string url = "http://localhost:7012";
        const string configKey = "gRPC:ConexionExternaUrl";
        var mockConfig = new Mock<IConfiguration>();
        mockConfig.Setup(c => c[configKey]).Returns(url);

        var resultado = servicios.AgregarClienteGrpcConexionExterna(mockConfig.Object, configKey);

        Assert.Same(servicios, resultado);
        var descriptor = servicios.FirstOrDefault(d => d.ServiceType == typeof(IConexionExternaGrpcClient));
        Assert.NotNull(descriptor);
    }

    [Fact]
    public void AgregarClienteGrpcConexionExterna_ConConfiguracionSinClave_DeberiaLanzarInvalidOperationException()
    {
        var servicios = new ServiceCollection();
        const string configKey = "gRPC:ConexionExternaUrl";
        var mockConfig = new Mock<IConfiguration>();
        mockConfig.Setup(c => c[configKey]).Returns((string?)null);

        var ex = Assert.Throws<InvalidOperationException>(() =>
            servicios.AgregarClienteGrpcConexionExterna(mockConfig.Object, configKey));

        Assert.Contains(configKey, ex.Message);
    }

    [Fact]
    public void AgregarClienteGrpcConexionExterna_ConConfiguracionClaveVacia_DeberiaLanzarInvalidOperationException()
    {
        var servicios = new ServiceCollection();
        const string configKey = "gRPC:ConexionExternaUrl";
        var mockConfig = new Mock<IConfiguration>();
        mockConfig.Setup(c => c[configKey]).Returns("");

        var ex = Assert.Throws<InvalidOperationException>(() =>
            servicios.AgregarClienteGrpcConexionExterna(mockConfig.Object, configKey));

        Assert.Contains(configKey, ex.Message);
    }

    #endregion

    #region AgregarClienteGrpcCatalogos con URL

    [Fact]
    public void AgregarClienteGrpcCatalogos_ConUrlValida_DeberiaRegistrarServicios()
    {
        var servicios = new ServiceCollection();
        const string url = "http://localhost:5006";

        var resultado = servicios.AgregarClienteGrpcCatalogos(url);

        Assert.Same(servicios, resultado);
        var descriptor = servicios.FirstOrDefault(d => d.ServiceType == typeof(ICatalogosGrpcClient));
        Assert.NotNull(descriptor);
        Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
    }

    [Fact]
    public void AgregarClienteGrpcCatalogos_ConUrlNull_DeberiaLanzarArgumentNullException()
    {
        var servicios = new ServiceCollection();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            servicios.AgregarClienteGrpcCatalogos(null!));

        Assert.Equal("grpcUrl", ex.ParamName);
    }

    #endregion

    #region AgregarClienteGrpcCatalogos con IConfiguration

    [Fact]
    public void AgregarClienteGrpcCatalogos_ConConfiguracionValida_DeberiaRegistrarServicios()
    {
        var servicios = new ServiceCollection();
        const string url = "http://localhost:5006";
        const string configKey = "gRPC:CatalogosUrl";
        var mockConfig = new Mock<IConfiguration>();
        mockConfig.Setup(c => c[configKey]).Returns(url);

        var resultado = servicios.AgregarClienteGrpcCatalogos(mockConfig.Object, configKey);

        Assert.Same(servicios, resultado);
        var descriptor = servicios.FirstOrDefault(d => d.ServiceType == typeof(ICatalogosGrpcClient));
        Assert.NotNull(descriptor);
    }

    [Fact]
    public void AgregarClienteGrpcCatalogos_ConConfiguracionSinClave_DeberiaLanzarInvalidOperationException()
    {
        var servicios = new ServiceCollection();
        const string configKey = "gRPC:CatalogosUrl";
        var mockConfig = new Mock<IConfiguration>();
        mockConfig.Setup(c => c[configKey]).Returns((string?)null);

        var ex = Assert.Throws<InvalidOperationException>(() =>
            servicios.AgregarClienteGrpcCatalogos(mockConfig.Object, configKey));

        Assert.Contains(configKey, ex.Message);
    }

    #endregion

    #region AgregarClienteGrpcSeguridad con URL

    [Fact]
    public void AgregarClienteGrpcSeguridad_ConUrlValida_DeberiaRegistrarServicios()
    {
        var servicios = new ServiceCollection();
        const string url = "http://localhost:5009";

        var resultado = servicios.AgregarClienteGrpcSeguridad(url);

        Assert.Same(servicios, resultado);
        var descriptor = servicios.FirstOrDefault(d => d.ServiceType == typeof(ISeguridadGrpcClient));
        Assert.NotNull(descriptor);
        Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
    }

    [Fact]
    public void AgregarClienteGrpcSeguridad_ConUrlNull_DeberiaLanzarArgumentNullException()
    {
        var servicios = new ServiceCollection();

        var ex = Assert.Throws<ArgumentNullException>(() =>
            servicios.AgregarClienteGrpcSeguridad(null!));

        Assert.Equal("grpcUrl", ex.ParamName);
    }

    #endregion
}
