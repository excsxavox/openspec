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
        // Act - Crear instancia para ejecutar inicializadores de propiedades
        var opciones = new AffinityClienteOptions();

        // Assert - Acceder a cada propiedad para cubrir getters e inicializadores
        Assert.Equal(string.Empty, opciones.Username);
        Assert.Equal(string.Empty, opciones.Password);
        Assert.Equal(string.Empty, opciones.BaseUrl);
    }

    [Fact]
    public void AffinityClienteOptions_Constructor_DeberiaInicializarPropiedadesConValoresPorDefecto()
    {
        // Act - Crear múltiples instancias para asegurar ejecución de inicializadores
        var opciones1 = new AffinityClienteOptions();
        var opciones2 = new AffinityClienteOptions();
        var opciones3 = new AffinityClienteOptions();

        // Assert - Verificar que cada instancia tiene valores por defecto
        // Esto asegura que los inicializadores = string.Empty se ejecuten
        Assert.Equal(string.Empty, opciones1.Username);
        Assert.Equal(string.Empty, opciones1.Password);
        Assert.Equal(string.Empty, opciones1.BaseUrl);

        Assert.Equal(string.Empty, opciones2.Username);
        Assert.Equal(string.Empty, opciones2.Password);
        Assert.Equal(string.Empty, opciones2.BaseUrl);

        Assert.Equal(string.Empty, opciones3.Username);
        Assert.Equal(string.Empty, opciones3.Password);
        Assert.Equal(string.Empty, opciones3.BaseUrl);
    }

    [Fact]
    public void AffinityClienteOptions_Propiedades_DeberianPermitirAsignacion()
    {
        // Arrange
        const string username = "test-user";
        const string password = "test-password";
        const string baseUrl = "https://api.affinity.test";

        // Act - Usar inicializador de objeto para ejecutar setters
        var opciones = new AffinityClienteOptions
        {
            Username = username,
            Password = password,
            BaseUrl = baseUrl
        };

        // Assert - Acceder a propiedades para cubrir getters
        Assert.Equal(username, opciones.Username);
        Assert.Equal(password, opciones.Password);
        Assert.Equal(baseUrl, opciones.BaseUrl);
    }

    [Fact]
    public void AffinityClienteOptions_Propiedades_DeberianEjecutarInicializadoresAntesDeAsignacion()
    {
        // Arrange & Act
        // Crear instancia primero para ejecutar inicializadores = string.Empty
        var opciones = new AffinityClienteOptions();
        
        // Verificar que los inicializadores se ejecutaron
        var usernameInicial = opciones.Username;
        var passwordInicial = opciones.Password;
        var baseUrlInicial = opciones.BaseUrl;

        // Luego asignar nuevos valores para cubrir setters
        opciones.Username = "new-username";
        opciones.Password = "new-password";
        opciones.BaseUrl = "https://new-api.test";

        // Assert
        Assert.Equal(string.Empty, usernameInicial);
        Assert.Equal(string.Empty, passwordInicial);
        Assert.Equal(string.Empty, baseUrlInicial);
        Assert.Equal("new-username", opciones.Username);
        Assert.Equal("new-password", opciones.Password);
        Assert.Equal("https://new-api.test", opciones.BaseUrl);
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
        // Arrange - Crear instancia para ejecutar inicializadores
        var opciones = new AffinityClienteOptions();

        // Act - Asignar valores individualmente para cubrir setters
        opciones.Username = "user1";
        opciones.Password = "pass1";
        opciones.BaseUrl = "https://api.test1.com";

        // Assert - Acceder a propiedades para cubrir getters
        Assert.Equal("user1", opciones.Username);
        Assert.Equal("pass1", opciones.Password);
        Assert.Equal("https://api.test1.com", opciones.BaseUrl);

        // Act - Reasignar valores para cubrir múltiples ejecuciones de setters
        opciones.Username = "user2";
        opciones.Password = "pass2";
        opciones.BaseUrl = "https://api.test2.com";

        // Assert - Acceder nuevamente para cubrir getters múltiples veces
        Assert.Equal("user2", opciones.Username);
        Assert.Equal("pass2", opciones.Password);
        Assert.Equal("https://api.test2.com", opciones.BaseUrl);
    }

    [Fact]
    public void AffinityClienteOptions_Propiedades_DeberianEjecutarGettersYSetters()
    {
        // Arrange - Crear instancia para ejecutar inicializadores
        var opciones = new AffinityClienteOptions();

        // Act & Assert - Ejecutar getters primero (valores por defecto)
        var usernameGetter1 = opciones.Username;
        var passwordGetter1 = opciones.Password;
        var baseUrlGetter1 = opciones.BaseUrl;

        // Act - Ejecutar setters
        opciones.Username = "setter-test";
        opciones.Password = "setter-pass";
        opciones.BaseUrl = "https://setter.test";

        // Assert - Ejecutar getters después de setters
        var usernameGetter2 = opciones.Username;
        var passwordGetter2 = opciones.Password;
        var baseUrlGetter2 = opciones.BaseUrl;

        // Verificar que los getters funcionan correctamente
        Assert.Equal(string.Empty, usernameGetter1);
        Assert.Equal(string.Empty, passwordGetter1);
        Assert.Equal(string.Empty, baseUrlGetter1);
        Assert.Equal("setter-test", usernameGetter2);
        Assert.Equal("setter-pass", passwordGetter2);
        Assert.Equal("https://setter.test", baseUrlGetter2);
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

    [Fact]
    public void AffinityClienteOptions_TodasLasPropiedades_DeberianSerAccesibles()
    {
        // Arrange & Act - Crear instancia para ejecutar inicializadores de todas las propiedades
        var opciones = new AffinityClienteOptions();

        // Act - Acceder explícitamente a cada propiedad para cubrir getters
        // Esto asegura que las líneas 13, 19, y 26 (declaraciones de propiedades) se ejecuten
        var username = opciones.Username;
        var password = opciones.Password;
        var baseUrl = opciones.BaseUrl;

        // Assert - Verificar valores por defecto
        Assert.Equal(string.Empty, username);
        Assert.Equal(string.Empty, password);
        Assert.Equal(string.Empty, baseUrl);

        // Act - Asignar valores para cubrir setters explícitamente
        // Esto asegura que las líneas de setters se ejecuten
        opciones.Username = "explicit-username";
        opciones.Password = "explicit-password";
        opciones.BaseUrl = "https://explicit.test";

        // Assert - Acceder nuevamente para cubrir getters después de setters
        Assert.Equal("explicit-username", opciones.Username);
        Assert.Equal("explicit-password", opciones.Password);
        Assert.Equal("https://explicit.test", opciones.BaseUrl);
    }

    [Fact]
    public void AffinityClienteOptions_Propiedades_DeberianInicializarseEnCadaInstancia()
    {
        // Act - Crear múltiples instancias para asegurar que los inicializadores
        // = string.Empty se ejecuten en cada una (líneas 13, 19, 26)
        var instancia1 = new AffinityClienteOptions();
        var instancia2 = new AffinityClienteOptions();
        var instancia3 = new AffinityClienteOptions();

        // Assert - Verificar que cada instancia tiene valores inicializados
        // Acceder a cada propiedad para cubrir getters
        Assert.Equal(string.Empty, instancia1.Username);
        Assert.Equal(string.Empty, instancia1.Password);
        Assert.Equal(string.Empty, instancia1.BaseUrl);

        Assert.Equal(string.Empty, instancia2.Username);
        Assert.Equal(string.Empty, instancia2.Password);
        Assert.Equal(string.Empty, instancia2.BaseUrl);

        Assert.Equal(string.Empty, instancia3.Username);
        Assert.Equal(string.Empty, instancia3.Password);
        Assert.Equal(string.Empty, instancia3.BaseUrl);

        // Act - Asignar valores diferentes a cada instancia para cubrir setters
        instancia1.Username = "inst1-user";
        instancia1.Password = "inst1-pass";
        instancia1.BaseUrl = "https://inst1.test";

        instancia2.Username = "inst2-user";
        instancia2.Password = "inst2-pass";
        instancia2.BaseUrl = "https://inst2.test";

        instancia3.Username = "inst3-user";
        instancia3.Password = "inst3-pass";
        instancia3.BaseUrl = "https://inst3.test";

        // Assert - Verificar que cada instancia mantiene sus valores independientes
        Assert.Equal("inst1-user", instancia1.Username);
        Assert.Equal("inst1-pass", instancia1.Password);
        Assert.Equal("https://inst1.test", instancia1.BaseUrl);

        Assert.Equal("inst2-user", instancia2.Username);
        Assert.Equal("inst2-pass", instancia2.Password);
        Assert.Equal("https://inst2.test", instancia2.BaseUrl);

        Assert.Equal("inst3-user", instancia3.Username);
        Assert.Equal("inst3-pass", instancia3.Password);
        Assert.Equal("https://inst3.test", instancia3.BaseUrl);
    }

    [Fact]
    public void AffinityClienteOptions_Username_DeberiaCubrirLineas9A13()
    {
        // Arrange & Act - Crear instancia para ejecutar inicializador de Username (línea 13)
        var opciones = new AffinityClienteOptions();

        // Act - Acceder explícitamente a Username para cubrir getter (línea 13)
        var usernameInicial = opciones.Username;

        // Assert - Verificar valor por defecto
        Assert.Equal(string.Empty, usernameInicial);

        // Act - Asignar valor para cubrir setter (línea 13)
        opciones.Username = "test-username";

        // Assert - Acceder nuevamente para cubrir getter después de setter
        Assert.Equal("test-username", opciones.Username);
    }

    [Fact]
    public void AffinityClienteOptions_Password_DeberiaCubrirLineas15A19()
    {
        // Arrange & Act - Crear instancia para ejecutar inicializador de Password (línea 19)
        var opciones = new AffinityClienteOptions();

        // Act - Acceder explícitamente a Password para cubrir getter (línea 19)
        var passwordInicial = opciones.Password;

        // Assert - Verificar valor por defecto
        Assert.Equal(string.Empty, passwordInicial);

        // Act - Asignar valor para cubrir setter (línea 19)
        opciones.Password = "test-password";

        // Assert - Acceder nuevamente para cubrir getter después de setter
        Assert.Equal("test-password", opciones.Password);
    }

    [Fact]
    public void AffinityClienteOptions_BaseUrl_DeberiaCubrirLineas21A26()
    {
        // Arrange & Act - Crear instancia para ejecutar inicializador de BaseUrl (línea 26)
        var opciones = new AffinityClienteOptions();

        // Act - Acceder explícitamente a BaseUrl para cubrir getter (línea 26)
        var baseUrlInicial = opciones.BaseUrl;

        // Assert - Verificar valor por defecto
        Assert.Equal(string.Empty, baseUrlInicial);

        // Act - Asignar valor para cubrir setter (línea 26)
        opciones.BaseUrl = "https://test-api.com";

        // Assert - Acceder nuevamente para cubrir getter después de setter
        Assert.Equal("https://test-api.com", opciones.BaseUrl);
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
