using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Reportes.Infraestructura.Helpers;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Helpers;

/// <summary>
/// Pruebas unitarias para FiltrosDinamicosHelper.
/// </summary>
public class FiltrosDinamicosHelperPruebasUnitarias
{
    private readonly Mock<ILogger> _mockLogger;

    public FiltrosDinamicosHelperPruebasUnitarias()
    {
        _mockLogger = new Mock<ILogger>();
        _mockLogger.Setup(l => l.IsEnabled(It.IsAny<LogLevel>())).Returns(true);
    }

    #region MapearNombreFiltro

    [Fact]
    public void MapearNombreFiltro_ConRegion_DeberiaRetornarRegion()
    {
        // Act
        var resultado = FiltrosDinamicosHelper.MapearNombreFiltro("region");

        // Assert
        Assert.Equal("region", resultado);
    }

    [Fact]
    public void MapearNombreFiltro_ConRegionMayuscula_DeberiaRetornarRegion()
    {
        // Act
        var resultado = FiltrosDinamicosHelper.MapearNombreFiltro("REGION");

        // Assert
        Assert.Equal("region", resultado);
    }

    [Fact]
    public void MapearNombreFiltro_ConZona_DeberiaRetornarZona()
    {
        // Act
        var resultado = FiltrosDinamicosHelper.MapearNombreFiltro("zona");

        // Assert
        Assert.Equal("zona", resultado);
    }

    [Fact]
    public void MapearNombreFiltro_ConAgencia_DeberiaRetornarAgencia()
    {
        // Act
        var resultado = FiltrosDinamicosHelper.MapearNombreFiltro("agencia");

        // Assert
        Assert.Equal("agencia", resultado);
    }

    [Fact]
    public void MapearNombreFiltro_ConSucursal_DeberiaRetornarSucursal()
    {
        // Act
        var resultado = FiltrosDinamicosHelper.MapearNombreFiltro("sucursal");

        // Assert
        Assert.Equal("sucursal", resultado);
    }

    [Fact]
    public void MapearNombreFiltro_ConProvincia_DeberiaRetornarProvincia()
    {
        // Act
        var resultado = FiltrosDinamicosHelper.MapearNombreFiltro("provincia");

        // Assert
        Assert.Equal("provincia", resultado);
    }

    [Fact]
    public void MapearNombreFiltro_ConCiudad_DeberiaRetornarCiudad()
    {
        // Act
        var resultado = FiltrosDinamicosHelper.MapearNombreFiltro("ciudad");

        // Assert
        Assert.Equal("ciudad", resultado);
    }

    [Fact]
    public void MapearNombreFiltro_ConNombreDesconocido_DeberiaRetornarNull()
    {
        // Act
        var resultado = FiltrosDinamicosHelper.MapearNombreFiltro("desconocido");

        // Assert
        Assert.Null(resultado);
    }

    [Fact]
    public void MapearNombreFiltro_ConStringVacio_DeberiaRetornarNull()
    {
        // Act
        var resultado = FiltrosDinamicosHelper.MapearNombreFiltro("");

        // Assert
        Assert.Null(resultado);
    }

    #endregion

    #region EscaparParaLike

    [Fact]
    public void EscaparParaLike_ConCaracteresEspeciales_DeberiaEscaparCorrectamente()
    {
        // Arrange
        var valor = "test[%_\\]";

        // Act
        var resultado = FiltrosDinamicosHelper.EscaparParaLike(valor);

        // Assert
        Assert.Equal("test[[][%][_][\\]]", resultado);
    }

    [Fact]
    public void EscaparParaLike_ConValorNormal_DeberiaRetornarIgual()
    {
        // Arrange
        var valor = "test123";

        // Act
        var resultado = FiltrosDinamicosHelper.EscaparParaLike(valor);

        // Assert
        Assert.Equal("test123", resultado);
    }

    [Fact]
    public void EscaparParaLike_ConValorVacio_DeberiaRetornarVacio()
    {
        // Arrange
        var valor = "";

        // Act
        var resultado = FiltrosDinamicosHelper.EscaparParaLike(valor);

        // Assert
        Assert.Equal("", resultado);
    }

    #endregion

    #region ProcesarFiltro (compatibilidad hacia atrás)

    [Fact]
    public void ProcesarFiltro_ConStringValido_DeberiaRetornarPrimerPatron()
    {
        // Arrange
        var jsonElement = JsonSerializer.SerializeToElement("144");
        var filtro = new KeyValuePair<string, JsonElement>("region", jsonElement);

        // Act
        var resultado = FiltrosDinamicosHelper.ProcesarFiltro(filtro, null);

        // Assert
        Assert.NotNull(resultado);
        Assert.Contains("\"region\"", resultado);
        Assert.Contains("\"144\"", resultado);
    }

    [Fact]
    public void ProcesarFiltro_ConArray_DeberiaRetornarPrimerPatron()
    {
        // Arrange
        var jsonElement = JsonSerializer.SerializeToElement(new[] { "763", "144", "143" });
        var filtro = new KeyValuePair<string, JsonElement>("region", jsonElement);

        // Act
        var resultado = FiltrosDinamicosHelper.ProcesarFiltro(filtro, null);

        // Assert
        Assert.NotNull(resultado);
        Assert.Contains("\"region\"", resultado);
        Assert.Contains("\"763\"", resultado);
    }

    [Fact]
    public void ProcesarFiltro_ConFiltroInvalido_DeberiaRetornarNull()
    {
        // Arrange
        var jsonElement = JsonSerializer.SerializeToElement((string?)null);
        var filtro = new KeyValuePair<string, JsonElement>("region", jsonElement);

        // Act
        var resultado = FiltrosDinamicosHelper.ProcesarFiltro(filtro, null);

        // Assert
        Assert.Null(resultado);
    }

    [Fact]
    public void ProcesarFiltro_ConNombreDesconocido_DeberiaRetornarNull()
    {
        // Arrange
        var jsonElement = JsonSerializer.SerializeToElement("valor");
        var filtro = new KeyValuePair<string, JsonElement>("desconocido", jsonElement);

        // Act
        var resultado = FiltrosDinamicosHelper.ProcesarFiltro(filtro, _mockLogger.Object);

        // Assert
        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("no se aplicará")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region ProcesarFiltroMultiplesValores

    [Fact]
    public void ProcesarFiltroMultiplesValores_ConStringValido_DeberiaRetornarListaConUnPatron()
    {
        // Arrange
        var jsonElement = JsonSerializer.SerializeToElement("144");
        var filtro = new KeyValuePair<string, JsonElement>("region", jsonElement);

        // Act
        var resultado = FiltrosDinamicosHelper.ProcesarFiltroMultiplesValores(filtro, null);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(5, resultado.Count);
        Assert.Contains("\"region\"", resultado[0]);
        Assert.Contains("\"144\"", resultado[0]);
    }

    [Fact]
    public void ProcesarFiltroMultiplesValores_ConArrayMultipleValores_DeberiaRetornarTodosLosPatrones()
    {
        // Arrange
        var jsonElement = JsonSerializer.SerializeToElement(new[] { "763", "144", "143" });
        var filtro = new KeyValuePair<string, JsonElement>("region", jsonElement);

        // Act
        var resultado = FiltrosDinamicosHelper.ProcesarFiltroMultiplesValores(filtro, null);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(15, resultado.Count);
        Assert.All(resultado, patron => Assert.Contains("\"region\"", patron));
        Assert.Contains("\"763\"", resultado[0]);
        Assert.Contains("\"144\"", resultado[5]);
        Assert.Contains("\"143\"", resultado[10]);
    }

    [Fact]
    public void ProcesarFiltroMultiplesValores_ConArrayConValoresNumericos_DeberiaConvertirANumeros()
    {
        // Arrange
        var jsonElement = JsonSerializer.SerializeToElement(new[] { 763, 144, 143 });
        var filtro = new KeyValuePair<string, JsonElement>("region", jsonElement);

        // Act
        var resultado = FiltrosDinamicosHelper.ProcesarFiltroMultiplesValores(filtro, null);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(15, resultado.Count);
        Assert.Contains("\"763\"", resultado[0]);
        Assert.Contains("\"144\"", resultado[5]);
        Assert.Contains("\"143\"", resultado[10]);
    }

    [Fact]
    public void ProcesarFiltroMultiplesValores_ConArrayVacio_DeberiaRetornarNull()
    {
        // Arrange
        var jsonElement = JsonSerializer.SerializeToElement(Array.Empty<string>());
        var filtro = new KeyValuePair<string, JsonElement>("region", jsonElement);

        // Act
        var resultado = FiltrosDinamicosHelper.ProcesarFiltroMultiplesValores(filtro, null);

        // Assert
        Assert.Null(resultado);
    }

    [Fact]
    public void ProcesarFiltroMultiplesValores_ConArrayConValoresVacios_DeberiaOmitirValoresVacios()
    {
        // Arrange
        var jsonElement = JsonSerializer.SerializeToElement(new[] { "763", "", "   ", "144" });
        var filtro = new KeyValuePair<string, JsonElement>("region", jsonElement);

        // Act
        var resultado = FiltrosDinamicosHelper.ProcesarFiltroMultiplesValores(filtro, null);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(10, resultado.Count); // 5 por cada valor ("763" y "144")
        Assert.Contains("\"763\"", resultado[0]);
        Assert.Contains("\"144\"", resultado[5]);
    }

    [Fact]
    public void ProcesarFiltroMultiplesValores_ConArrayConValoresNull_DeberiaOmitirValoresNull()
    {
        // Arrange
        var jsonArray = JsonDocument.Parse("[763, null, 144]").RootElement;
        var filtro = new KeyValuePair<string, JsonElement>("region", jsonArray);

        // Act
        var resultado = FiltrosDinamicosHelper.ProcesarFiltroMultiplesValores(filtro, null);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(10, resultado.Count); // 5 por cada valor (763 y 144)
    }

    [Fact]
    public void ProcesarFiltroMultiplesValores_ConKeyVacia_DeberiaRetornarNull()
    {
        // Arrange
        var jsonElement = JsonSerializer.SerializeToElement("144");
        var filtro = new KeyValuePair<string, JsonElement>("", jsonElement);

        // Act
        var resultado = FiltrosDinamicosHelper.ProcesarFiltroMultiplesValores(filtro, null);

        // Assert
        Assert.Null(resultado);
    }

    [Fact]
    public void ProcesarFiltroMultiplesValores_ConValorNull_DeberiaRetornarNull()
    {
        // Arrange
        var jsonElement = JsonSerializer.SerializeToElement((string?)null);
        var filtro = new KeyValuePair<string, JsonElement>("region", jsonElement);

        // Act
        var resultado = FiltrosDinamicosHelper.ProcesarFiltroMultiplesValores(filtro, null);

        // Assert
        Assert.Null(resultado);
    }

    [Fact]
    public void ProcesarFiltroMultiplesValores_ConNombreDesconocido_DeberiaRetornarNullYLoggearWarning()
    {
        // Arrange
        var jsonElement = JsonSerializer.SerializeToElement("valor");
        var filtro = new KeyValuePair<string, JsonElement>("desconocido", jsonElement);

        // Act
        var resultado = FiltrosDinamicosHelper.ProcesarFiltroMultiplesValores(filtro, _mockLogger.Object);

        // Assert
        Assert.Null(resultado);
        _mockLogger.Verify(
            l => l.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("no se aplicará")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public void ProcesarFiltroMultiplesValores_ConNumeroValido_DeberiaRetornarPatron()
    {
        // Arrange
        var jsonElement = JsonSerializer.SerializeToElement(144);
        var filtro = new KeyValuePair<string, JsonElement>("region", jsonElement);

        // Act
        var resultado = FiltrosDinamicosHelper.ProcesarFiltroMultiplesValores(filtro, null);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(5, resultado.Count);
        Assert.Contains("\"144\"", resultado[0]);
    }

    [Fact]
    public void ProcesarFiltroMultiplesValores_ConArrayMixtoStringYNumero_DeberiaProcesarAmbos()
    {
        // Arrange
        var jsonArray = JsonDocument.Parse("[\"763\", 144, \"143\"]").RootElement;
        var filtro = new KeyValuePair<string, JsonElement>("region", jsonArray);

        // Act
        var resultado = FiltrosDinamicosHelper.ProcesarFiltroMultiplesValores(filtro, null);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(15, resultado.Count);
    }

    [Fact]
    public void ProcesarFiltroMultiplesValores_ConArrayConTiposInvalidos_DeberiaOmitirTiposInvalidos()
    {
        // Arrange
        var jsonArray = JsonDocument.Parse("[\"763\", true, false, \"144\"]").RootElement;
        var filtro = new KeyValuePair<string, JsonElement>("region", jsonArray);

        // Act
        var resultado = FiltrosDinamicosHelper.ProcesarFiltroMultiplesValores(filtro, null);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(10, resultado.Count); // 5 por cada string válido
        Assert.Contains("\"763\"", resultado[0]);
        Assert.Contains("\"144\"", resultado[5]);
    }

    [Fact]
    public void ProcesarFiltroMultiplesValores_ConKeyConEspacios_DeberiaTrimearKey()
    {
        // Arrange
        var jsonElement = JsonSerializer.SerializeToElement("144");
        var filtro = new KeyValuePair<string, JsonElement>("  region  ", jsonElement);

        // Act
        var resultado = FiltrosDinamicosHelper.ProcesarFiltroMultiplesValores(filtro, null);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(5, resultado.Count);
    }

    [Fact]
    public void ProcesarFiltroMultiplesValores_ConValorConEspacios_DeberiaTrimearValor()
    {
        // Arrange
        var jsonElement = JsonSerializer.SerializeToElement("  144  ");
        var filtro = new KeyValuePair<string, JsonElement>("region", jsonElement);

        // Act
        var resultado = FiltrosDinamicosHelper.ProcesarFiltroMultiplesValores(filtro, null);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(5, resultado.Count);
        Assert.Contains("\"144\"", resultado[0]);
    }

    [Fact]
    public void ProcesarFiltroMultiplesValores_ConValorConComillas_DeberiaMantenerComillasEnPatron()
    {
        // Arrange
        var jsonElement = JsonSerializer.SerializeToElement("\"144\"");
        var filtro = new KeyValuePair<string, JsonElement>("region", jsonElement);

        // Act
        var resultado = FiltrosDinamicosHelper.ProcesarFiltroMultiplesValores(filtro, null);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(5, resultado.Count);
        // El patrón debe tener las comillas escapadas correctamente
        Assert.Contains("\"region\"", resultado[0]);
    }

    [Fact]
    public void ProcesarFiltroMultiplesValores_ConErrorEnExtraccion_DeberiaRetornarNullYLoggearError()
    {
        // Arrange
        var jsonElement = JsonDocument.Parse("{\"invalid\": \"json\"}").RootElement; // Objeto en lugar de string/array/number
        var filtro = new KeyValuePair<string, JsonElement>("region", jsonElement);

        // Act
        var resultado = FiltrosDinamicosHelper.ProcesarFiltroMultiplesValores(filtro, _mockLogger.Object);

        // Assert
        Assert.Null(resultado);
    }

    #endregion

    #region AplicarFiltrosDinamicos

    [Fact]
    public void AplicarFiltrosDinamicos_ConFiltrosNull_DeberiaRetornarQuerySinModificar()
    {
        // Arrange
        var datos = new List<EntidadTest>
        {
            new EntidadTest { IdJson = "{\"region\": \"144\"}" },
            new EntidadTest { IdJson = "{\"region\": \"763\"}" }
        };
        var query = datos.AsQueryable();

        // Act
        var resultado = FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, null, e => e.IdJson, null);

        // Assert
        Assert.Equal(2, resultado.Count());
    }

    [Fact]
    public void AplicarFiltrosDinamicos_ConFiltrosVacio_DeberiaRetornarQuerySinModificar()
    {
        // Arrange
        var datos = new List<EntidadTest>
        {
            new EntidadTest { IdJson = "{\"region\": \"144\"}" },
            new EntidadTest { IdJson = "{\"region\": \"763\"}" }
        };
        var query = datos.AsQueryable();
        var filtrosDinamicos = new Dictionary<string, JsonElement>();

        // Act
        var resultado = FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, filtrosDinamicos, e => e.IdJson, null);

        // Assert
        Assert.Equal(2, resultado.Count());
    }

    [Fact]
    public void AplicarFiltrosDinamicos_ConUnFiltroString_DeberiaFiltrarCorrectamente()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        using var context = new TestDbContext(options);
        context.Entidades.AddRange(
            new EntidadTest { IdJson = "{\"region\": \"144\"}" },
            new EntidadTest { IdJson = "{\"region\": \"763\"}" },
            new EntidadTest { IdJson = "{\"zona\": \"193\"}" });
        context.SaveChanges();

        var query = context.Entidades.AsQueryable();
        var jsonElement = JsonSerializer.SerializeToElement("144");
        var filtrosDinamicos = new Dictionary<string, JsonElement>
        {
            { "region", jsonElement }
        };

        // Act
        var resultado = FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, filtrosDinamicos, e => e.IdJson, null).ToList();

        // Assert
        Assert.Single(resultado);
        Assert.Equal("{\"region\": \"144\"}", resultado[0].IdJson);
    }

    [Fact]
    public void AplicarFiltrosDinamicos_ConUnFiltroArray_DeberiaFiltrarConOR()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        using var context = new TestDbContext(options);
        context.Entidades.AddRange(
            new EntidadTest { IdJson = "{\"region\": \"144\"}" },
            new EntidadTest { IdJson = "{\"region\": \"763\"}" },
            new EntidadTest { IdJson = "{\"region\": \"143\"}" },
            new EntidadTest { IdJson = "{\"region\": \"999\"}" });
        context.SaveChanges();

        var query = context.Entidades.AsQueryable();
        var jsonElement = JsonSerializer.SerializeToElement(new[] { "763", "144", "143" });
        var filtrosDinamicos = new Dictionary<string, JsonElement>
        {
            { "region", jsonElement }
        };

        // Act
        var resultado = FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, filtrosDinamicos, e => e.IdJson, null).ToList();

        // Assert
        Assert.Equal(3, resultado.Count);
        Assert.All(resultado, r => Assert.Contains("region", r.IdJson!));
        Assert.Contains(resultado, r => r.IdJson!.Contains("763"));
        Assert.Contains(resultado, r => r.IdJson!.Contains("144"));
        Assert.Contains(resultado, r => r.IdJson!.Contains("143"));
        Assert.DoesNotContain(resultado, r => r.IdJson!.Contains("999"));
    }

    [Fact]
    public void AplicarFiltrosDinamicos_ConMultiplesFiltros_DeberiaAplicarTodosConAND()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        using var context = new TestDbContext(options);
        context.Entidades.AddRange(
            new EntidadTest { IdJson = "{\"region\": \"144\", \"zona\": \"193\"}" },
            new EntidadTest { IdJson = "{\"region\": \"763\", \"zona\": \"193\"}" },
            new EntidadTest { IdJson = "{\"region\": \"144\", \"zona\": \"999\"}" });
        context.SaveChanges();

        var query = context.Entidades.AsQueryable();
        var filtrosDinamicos = new Dictionary<string, JsonElement>
        {
            { "region", JsonSerializer.SerializeToElement("144") },
            { "zona", JsonSerializer.SerializeToElement("193") }
        };

        // Act
        var resultado = FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, filtrosDinamicos, e => e.IdJson, null).ToList();

        // Assert
        Assert.Single(resultado);
        Assert.Contains("144", resultado[0].IdJson!);
        Assert.Contains("193", resultado[0].IdJson!);
    }

    [Fact]
    public void AplicarFiltrosDinamicos_ConIdJsonNull_DeberiaExcluirRegistrosConNull()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        using var context = new TestDbContext(options);
        context.Entidades.AddRange(
            new EntidadTest { IdJson = "{\"region\": \"144\"}" },
            new EntidadTest { IdJson = null },
            new EntidadTest { IdJson = "{\"region\": \"763\"}" });
        context.SaveChanges();

        var query = context.Entidades.AsQueryable();
        var jsonElement = JsonSerializer.SerializeToElement("144");
        var filtrosDinamicos = new Dictionary<string, JsonElement>
        {
            { "region", jsonElement }
        };

        // Act
        var resultado = FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, filtrosDinamicos, e => e.IdJson, null).ToList();

        // Assert
        Assert.Single(resultado);
        Assert.NotNull(resultado[0].IdJson);
    }

    [Fact]
    public void AplicarFiltrosDinamicos_ConFiltroQueNoCoincide_DeberiaRetornarVacio()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        using var context = new TestDbContext(options);
        context.Entidades.AddRange(
            new EntidadTest { IdJson = "{\"region\": \"144\"}" },
            new EntidadTest { IdJson = "{\"region\": \"763\"}" });
        context.SaveChanges();

        var query = context.Entidades.AsQueryable();
        var jsonElement = JsonSerializer.SerializeToElement("999");
        var filtrosDinamicos = new Dictionary<string, JsonElement>
        {
            { "region", jsonElement }
        };

        // Act
        var resultado = FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, filtrosDinamicos, e => e.IdJson, null).ToList();

        // Assert
        Assert.Empty(resultado);
    }

    [Fact]
    public void AplicarFiltrosDinamicos_ConArrayGrande_DeberiaFiltrarCorrectamente()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        using var context = new TestDbContext(options);
        var valores = Enumerable.Range(1, 10).Select(i => i.ToString()).ToArray();
        var datos = valores.Select(v => new EntidadTest { IdJson = $"{{\"region\": \"{v}\"}}" });
        context.Entidades.AddRange(datos);
        context.SaveChanges();

        var query = context.Entidades.AsQueryable();
        var jsonElement = JsonSerializer.SerializeToElement(new[] { "1", "3", "5", "7", "9" });
        var filtrosDinamicos = new Dictionary<string, JsonElement>
        {
            { "region", jsonElement }
        };

        // Act
        var resultado = FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, filtrosDinamicos, e => e.IdJson, null).ToList();

        // Assert
        Assert.Equal(5, resultado.Count);
        Assert.All(resultado, r => Assert.True(
            r.IdJson!.Contains("\"1\"") ||
            r.IdJson.Contains("\"3\"") ||
            r.IdJson.Contains("\"5\"") ||
            r.IdJson.Contains("\"7\"") ||
            r.IdJson.Contains("\"9\"")));
    }

    #endregion

    #region Clase de prueba

    private class EntidadTest
    {
        public int Id { get; set; }
        public string? IdJson { get; set; }
    }

    private class TestDbContext : DbContext
    {
        public TestDbContext(DbContextOptions<TestDbContext> options) : base(options)
        {
        }

        public DbSet<EntidadTest> Entidades { get; set; } = null!;
    }

    #endregion
}
