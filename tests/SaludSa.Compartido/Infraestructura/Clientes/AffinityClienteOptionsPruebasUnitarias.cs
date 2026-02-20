using Microsoft.Extensions.Options;
using Moq;
using SaludSa.Compartido.Infraestructura.Clientes;

namespace SaludSa.Compartido.PruebasUnitarias.Infraestructura.Clientes;

/// <summary>
/// Pruebas unitarias para <see cref="AffinityClienteOptions"/>.
/// </summary>
public class AffinityClienteOptionsPruebasUnitarias
{
    #region Propiedades

    [Fact]
    public void AffinityClienteOptions_Propiedades_DeberianTenerValoresPorDefecto()
    {
        // Act
        var opciones = new AffinityClienteOptions();

        // Assert
        Assert.Equal(string.Empty, opciones.Username);
        Assert.Equal(string.Empty, opciones.Password);
        Assert.Equal(string.Empty, opciones.BaseUrl);
    }

    [Fact]
    public void AffinityClienteOptions_Propiedades_DeberianPermitirAsignacion()
    {
        // Arrange
        const string username = "test-user";
        const string password = "test-password";
        const string baseUrl = "https://api.affinity.test";

        // Act
        var opciones = new AffinityClienteOptions
        {
            Username = username,
            Password = password,
            BaseUrl = baseUrl
        };

        // Assert
        Assert.Equal(username, opciones.Username);
        Assert.Equal(password, opciones.Password);
        Assert.Equal(baseUrl, opciones.BaseUrl);
    }

    [Fact]
    public void AffinityClienteOptions_ConValoresNull_DeberianPermitirNull()
    {
        // Act
        var opciones = new AffinityClienteOptions
        {
            Username = null!,
            Password = null!,
            BaseUrl = null!
        };

        // Assert
        Assert.Null(opciones.Username);
        Assert.Null(opciones.Password);
        Assert.Null(opciones.BaseUrl);
    }

    [Fact]
    public void AffinityClienteOptions_Propiedades_DeberianPermitirAsignacionIndividual()
    {
        // Arrange
        var opciones = new AffinityClienteOptions();

        // Act
        opciones.Username = "user1";
        opciones.Password = "pass1";
        opciones.BaseUrl = "https://api.test1.com";

        // Assert
        Assert.Equal("user1", opciones.Username);
        Assert.Equal("pass1", opciones.Password);
        Assert.Equal("https://api.test1.com", opciones.BaseUrl);

        // Act - Reasignar valores
        opciones.Username = "user2";
        opciones.Password = "pass2";
        opciones.BaseUrl = "https://api.test2.com";

        // Assert
        Assert.Equal("user2", opciones.Username);
        Assert.Equal("pass2", opciones.Password);
        Assert.Equal("https://api.test2.com", opciones.BaseUrl);
    }

    [Fact]
    public void AffinityClienteOptions_Propiedades_DeberianPermitirAsignacionDeCadenasVacias()
    {
        // Arrange
        var opciones = new AffinityClienteOptions
        {
            Username = "initial-user",
            Password = "initial-pass",
            BaseUrl = "https://initial.test"
        };

        // Act
        opciones.Username = string.Empty;
        opciones.Password = string.Empty;
        opciones.BaseUrl = string.Empty;

        // Assert
        Assert.Equal(string.Empty, opciones.Username);
        Assert.Equal(string.Empty, opciones.Password);
        Assert.Equal(string.Empty, opciones.BaseUrl);
    }

    [Fact]
    public void AffinityClienteOptions_Propiedades_DeberianPermitirAsignacionDeCadenasConEspacios()
    {
        // Arrange
        var opciones = new AffinityClienteOptions();

        // Act
        opciones.Username = "  user  ";
        opciones.Password = "  pass  ";
        opciones.BaseUrl = "  https://api.test  ";

        // Assert
        Assert.Equal("  user  ", opciones.Username);
        Assert.Equal("  pass  ", opciones.Password);
        Assert.Equal("  https://api.test  ", opciones.BaseUrl);
    }

    #endregion

    #region Validaciones en Constructor de AffinityClienteAdapter

    [Fact]
    public void AffinityClienteAdapter_ConOpcionesBaseUrlVacia_DeberiaLanzarInvalidOperationException()
    {
        // Arrange
        var opciones = new AffinityClienteOptions
        {
            BaseUrl = "",
            Username = "user",
            Password = "pass"
        };
        var mockOpciones = new Mock<IOptions<AffinityClienteOptions>>();
        mockOpciones.Setup(o => o.Value).Returns(opciones);
        var httpClient = new HttpClient();

        // Act & Assert
        var ex = Assert.Throws<InvalidOperationException>(() =>
            new AffinityClienteAdapter(httpClient, mockOpciones.Object));
        Assert.Contains("BaseUrl no está configurado", ex.Message);
    }

    [Fact]
    public void AffinityClienteAdapter_ConOpcionesBaseUrlSoloEspacios_DeberiaLanzarInvalidOperationException()
    {
        // Arrange
        var opciones = new AffinityClienteOptions
        {
            BaseUrl = "   ",
            Username = "user",
            Password = "pass"
        };
        var mockOpciones = new Mock<IOptions<AffinityClienteOptions>>();
        mockOpciones.Setup(o => o.Value).Returns(opciones);
        var httpClient = new HttpClient();

        // Act & Assert
        var ex = Assert.Throws<InvalidOperationException>(() =>
            new AffinityClienteAdapter(httpClient, mockOpciones.Object));
        Assert.Contains("BaseUrl no está configurado", ex.Message);
    }

    [Fact]
    public void AffinityClienteAdapter_ConOpcionesValidas_DeberiaInstanciarseCorrectamente()
    {
        // Arrange
        var opciones = new AffinityClienteOptions
        {
            BaseUrl = "https://api.affinity.test",
            Username = "user",
            Password = "pass"
        };
        var mockOpciones = new Mock<IOptions<AffinityClienteOptions>>();
        mockOpciones.Setup(o => o.Value).Returns(opciones);
        var httpClient = new HttpClient();

        // Act
        var adapter = new AffinityClienteAdapter(httpClient, mockOpciones.Object);

        // Assert
        Assert.NotNull(adapter);
    }

    #endregion
}
