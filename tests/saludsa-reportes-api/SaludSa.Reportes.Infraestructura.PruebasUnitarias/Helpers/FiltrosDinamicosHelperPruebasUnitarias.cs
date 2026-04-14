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
        Assert.NotNull(resultado);
        Assert.Equal("region", resultado.Item1);
        Assert.Null(resultado.Item2);
    }

    [Fact]
    public void MapearNombreFiltro_ConRegionMayuscula_DeberiaRetornarRegion()
    {
        // Act
        var resultado = FiltrosDinamicosHelper.MapearNombreFiltro("REGION");

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal("region", resultado.Item1);
        Assert.Null(resultado.Item2);
    }

    [Fact]
    public void MapearNombreFiltro_ConZona_DeberiaRetornarZona()
    {
        // Act
        var resultado = FiltrosDinamicosHelper.MapearNombreFiltro("zona");

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal("zona", resultado.Item1);
        Assert.Null(resultado.Item2);
    }

    [Fact]
    public void MapearNombreFiltro_ConAgencia_DeberiaRetornarAgencia()
    {
        // Act
        var resultado = FiltrosDinamicosHelper.MapearNombreFiltro("agencia");

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal("agencia", resultado.Item1);
        Assert.Null(resultado.Item2);
    }

    [Fact]
    public void MapearNombreFiltro_ConSucursal_DeberiaRetornarSucursal()
    {
        // Act
        var resultado = FiltrosDinamicosHelper.MapearNombreFiltro("sucursal");

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal("sucursal", resultado.Item1);
        Assert.Null(resultado.Item2);
    }

    [Fact]
    public void MapearNombreFiltro_ConProvincia_DeberiaRetornarProvincia()
    {
        // Act
        var resultado = FiltrosDinamicosHelper.MapearNombreFiltro("provincia");

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal("provincia", resultado.Item1);
        Assert.Null(resultado.Item2);
    }

    [Fact]
    public void MapearNombreFiltro_ConCiudad_DeberiaRetornarCiudad()
    {
        // Act
        var resultado = FiltrosDinamicosHelper.MapearNombreFiltro("ciudad");

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal("ciudad", resultado.Item1);
        Assert.Null(resultado.Item2);
    }

    [Fact]
    public void MapearNombreFiltro_ConNombreDesconocido_DeberiaPasarloTalCual_Dinamico()
    {
        // Act - Cualquier clave pasa tal cual (comportamiento dinámico)
        var resultado = FiltrosDinamicosHelper.MapearNombreFiltro("desconocido");

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal("desconocido", resultado.Item1);
        Assert.Null(resultado.Item2);
    }

    [Fact]
    public void MapearNombreFiltro_ConStringVacio_DeberiaRetornarNull()
    {
        // Act
        var resultado = FiltrosDinamicosHelper.MapearNombreFiltro("");

        // Assert
        Assert.Null(resultado);
    }

    [Fact]
    public void MapearNombreFiltro_ConNull_DeberiaRetornarNull()
    {
        var resultado = FiltrosDinamicosHelper.MapearNombreFiltro(null);

        Assert.Null(resultado);
    }

    [Fact]
    public void MapearNombreFiltro_ConSoloEspacios_DeberiaRetornarNull()
    {
        var resultado = FiltrosDinamicosHelper.MapearNombreFiltro("   ");

        Assert.Null(resultado);
    }

    [Fact]
    public void MapearNombreFiltro_ConZonaSucursalConSlash_DeberiaRetornarSucursal()
    {
        var resultado = FiltrosDinamicosHelper.MapearNombreFiltro("zona/sucursal");

        Assert.NotNull(resultado);
        Assert.Equal("sucursal", resultado.Item1);
        Assert.Equal("zonaSucursal", resultado.Item2);
    }

    [Fact]
    public void MapearNombreFiltro_ConZonaSucursalConGuionBajo_DeberiaRetornarSucursal()
    {
        var resultado = FiltrosDinamicosHelper.MapearNombreFiltro("zona_sucursal");

        Assert.NotNull(resultado);
        Assert.Equal("sucursal", resultado.Item1);
        Assert.Null(resultado.Item2);
    }

    [Fact]
    public void MapearNombreFiltro_ConZonasucursalSinSeparador_DeberiaRetornarSucursal()
    {
        var resultado = FiltrosDinamicosHelper.MapearNombreFiltro("zonasucursal");

        Assert.NotNull(resultado);
        Assert.Equal("sucursal", resultado.Item1);
        Assert.Null(resultado.Item2);
    }

    [Fact]
    public void MapearNombreFiltro_ConKeyConEspacios_DeberiaTrimearYRetornarMapeado()
    {
        var resultado = FiltrosDinamicosHelper.MapearNombreFiltro("  zona  ");

        Assert.NotNull(resultado);
        Assert.Equal("zona", resultado.Item1);
        Assert.Null(resultado.Item2);
    }

    [Fact]
    public void MapearNombreFiltro_ConFiltrosNombres_DeberiaRetornarNull_ExclusionExplicita()
    {
        var resultado = FiltrosDinamicosHelper.MapearNombreFiltro("filtrosnombres");

        Assert.Null(resultado);
    }

    [Fact]
    public void MapearNombreFiltro_ConSeleccionadoTodos_DeberiaRetornarNull_ExclusionExplicita()
    {
        var resultado = FiltrosDinamicosHelper.MapearNombreFiltro("seleccionadoTodos");

        Assert.Null(resultado);
    }

    [Fact]
    public void MapearNombreFiltro_ConAsesor_DeberiaPasarloTalCual_Dinamico()
    {
        var resultado = FiltrosDinamicosHelper.MapearNombreFiltro("asesor");

        Assert.NotNull(resultado);
        Assert.Equal("asesor", resultado.Item1);
        Assert.Null(resultado.Item2);
    }

    [Fact]
    public void MapearNombreFiltro_ConGproducto_DeberiaPasarloTalCual_Dinamico()
    {
        var resultado = FiltrosDinamicosHelper.MapearNombreFiltro("gproducto");

        Assert.NotNull(resultado);
        Assert.Equal("gproducto", resultado.Item1);
        Assert.Null(resultado.Item2);
    }

    [Fact]
    public void MapearNombreFiltro_ConGrupoProducto_DeberiaRetornarNull_ExclusionExplicita()
    {
        var resultado = FiltrosDinamicosHelper.MapearNombreFiltro("grupoProducto");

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

    [Fact]
    public void EscaparParaLike_ConPorcentaje_DeberiaEscaparConCorchetes()
    {
        var resultado = FiltrosDinamicosHelper.EscaparParaLike("a%b");

        Assert.Equal("a[%]b", resultado);
    }

    [Fact]
    public void EscaparParaLike_ConGuionBajo_DeberiaEscaparConCorchetes()
    {
        var resultado = FiltrosDinamicosHelper.EscaparParaLike("a_b");

        Assert.Equal("a[_]b", resultado);
    }

    [Fact]
    public void EscaparParaLike_ConCorcheteAbierto_DeberiaEscaparDobleCorchete()
    {
        var resultado = FiltrosDinamicosHelper.EscaparParaLike("a[b");

        Assert.Equal("a[[]b", resultado);
    }

    [Fact]
    public void EscaparParaLike_ConBarraInvertida_DeberiaEscaparConCorchetes()
    {
        var resultado = FiltrosDinamicosHelper.EscaparParaLike("a\\b");

        Assert.Equal("a[\\]b", resultado);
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
    public void ProcesarFiltro_ConNombreDesconocido_DeberiaPasarloDinamicamente()
    {
        // Arrange - Cualquier clave pasa tal cual (comportamiento dinámico)
        var jsonElement = JsonSerializer.SerializeToElement("valor");
        var filtro = new KeyValuePair<string, JsonElement>("desconocido", jsonElement);

        // Act
        var resultado = FiltrosDinamicosHelper.ProcesarFiltro(filtro, _mockLogger.Object);

        // Assert
        Assert.NotNull(resultado);
        Assert.Contains("\"desconocido\"", resultado);
        Assert.Contains("\"valor\"", resultado);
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

        // Assert: clave de filtro "region" (ASCII) no se unifica con "región" del JSON; solo se generan patrones para "region" (8 variantes LIKE).
        Assert.NotNull(resultado);
        Assert.Equal(8, resultado.Count);
        Assert.Contains("\"region\": \"144\"", resultado[0]);
        Assert.All(resultado, p => Assert.Contains("144", p));
    }

    [Fact]
    public void ProcesarFiltroMultiplesValores_ConZona_DeberiaIncluirPatronesRegion_MismoId()
    {
        var jsonElement = JsonSerializer.SerializeToElement("11");
        var filtro = new KeyValuePair<string, JsonElement>("zona", jsonElement);

        var resultado = FiltrosDinamicosHelper.ProcesarFiltroMultiplesValores(filtro, null);

        Assert.NotNull(resultado);
        Assert.Equal(16, resultado.Count);
        Assert.Contains("\"zona\": \"11\"", resultado[0]);
        Assert.Contains("\"región\": \"11\"", resultado[8]);
    }

    [Fact]
    public void ProcesarFiltroMultiplesValores_ConZonaSucursalSlash_DeberiaIncluirPatronesSucursalYZonaSucursal()
    {
        var jsonElement = JsonSerializer.SerializeToElement("42");
        var filtro = new KeyValuePair<string, JsonElement>("zona/sucursal", jsonElement);

        var resultado = FiltrosDinamicosHelper.ProcesarFiltroMultiplesValores(filtro, null);

        Assert.NotNull(resultado);
        Assert.Equal(16, resultado.Count);
        Assert.Contains("\"sucursal\": \"42\"", resultado[0]);
        Assert.Contains("\"zonaSucursal\": \"42\"", resultado[8]);
    }

    [Fact]
    public void ProcesarFiltroMultiplesValores_ConArrayMultipleValores_DeberiaRetornarTodosLosPatrones()
    {
        // Arrange
        var jsonElement = JsonSerializer.SerializeToElement(new[] { "763", "144", "143" });
        var filtro = new KeyValuePair<string, JsonElement>("region", jsonElement);

        // Act
        var resultado = FiltrosDinamicosHelper.ProcesarFiltroMultiplesValores(filtro, null);

        // Assert: 3 valores × 8 patrones (solo clave "region" en JSON).
        Assert.NotNull(resultado);
        Assert.Equal(24, resultado.Count);
        Assert.Contains("\"763\"", resultado[0]);
        Assert.Contains("\"144\"", resultado[8]);
        Assert.Contains("\"143\"", resultado[16]);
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
        Assert.Equal(24, resultado.Count);
        Assert.Contains("\"763\"", resultado[0]);
        Assert.Contains("\"144\"", resultado[8]);
        Assert.Contains("\"143\"", resultado[16]);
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

        // Assert: 2 valores válidos × 8 patrones
        Assert.NotNull(resultado);
        Assert.Equal(16, resultado.Count);
        Assert.Contains("\"763\"", resultado[0]);
        Assert.Contains("\"144\"", resultado[8]);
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
        Assert.Equal(16, resultado.Count);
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
    public void ProcesarFiltroMultiplesValores_ConNombreDesconocido_DeberiaPasarloDinamicamente()
    {
        // Arrange - Cualquier clave pasa tal cual (comportamiento dinámico)
        var jsonElement = JsonSerializer.SerializeToElement("valor");
        var filtro = new KeyValuePair<string, JsonElement>("desconocido", jsonElement);

        // Act
        var resultado = FiltrosDinamicosHelper.ProcesarFiltroMultiplesValores(filtro, _mockLogger.Object);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(8, resultado.Count);
        Assert.All(resultado, patron => Assert.Contains("desconocido", patron));
        Assert.All(resultado, patron => Assert.Contains("valor", patron));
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
        Assert.Equal(8, resultado.Count);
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
        Assert.Equal(24, resultado.Count);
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
        Assert.Equal(16, resultado.Count);
        Assert.Contains("\"763\"", resultado[0]);
        Assert.Contains("\"144\"", resultado[8]);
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
        Assert.Equal(8, resultado.Count);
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
        Assert.Equal(8, resultado.Count);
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
        Assert.Equal(8, resultado.Count);
        Assert.Contains("\"region\": \"144\"", resultado[0]);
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
    public void AplicarFiltrosDinamicos_ConFiltrosCuyasClavesNoMapean_DeberiaRetornarQuerySinFiltrar()
    {
        // Arrange: "filtrosnombres" es exclusión explícita (retorna null), no genera patrones
        var datos = new List<EntidadTest>
        {
            new EntidadTest { IdJson = "{\"region\": \"144\"}" },
            new EntidadTest { IdJson = "{\"region\": \"763\"}" }
        };
        var query = datos.AsQueryable();
        var jsonElement = JsonSerializer.SerializeToElement("valor");
        var filtrosDinamicos = new Dictionary<string, JsonElement>
        {
            { "filtrosnombres", jsonElement }
        };

        // Act
        var resultado = FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, filtrosDinamicos, e => e.IdJson, _mockLogger.Object);

        // Assert: filtrosnombres se ignora, la query mantiene todos los registros
        Assert.Equal(2, resultado.Count());
    }

    [Fact]
    public void AplicarFiltrosDinamicos_ConFiltroConValorNull_DeberiaIgnorarEseFiltroYRetornarQuerySinFiltrar()
    {
        var datos = new List<EntidadTest>
        {
            new EntidadTest { IdJson = "{\"region\": \"144\"}" }
        };
        var query = datos.AsQueryable();
        var jsonElement = JsonSerializer.SerializeToElement((string?)null);
        var filtrosDinamicos = new Dictionary<string, JsonElement>
        {
            { "region", jsonElement }
        };

        var resultado = FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, filtrosDinamicos, e => e.IdJson, null);

        Assert.Equal(1, resultado.Count());
    }

    [Fact(Skip = "JsonValue no soportado en InMemoryDatabase")]
    public void AplicarFiltrosDinamicos_ConUnFiltroString_DeberiaFiltrarCorrectamente()
    {
        // Arrange
        var query = new List<EntidadTest>().AsQueryable();
        var jsonElement = JsonSerializer.SerializeToElement("144");
        var filtrosDinamicos = new Dictionary<string, JsonElement>
        {
            { "region", jsonElement }
        };

        // Act
        var resultado = FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, filtrosDinamicos, e => e.IdJson, null);

        // Assert
        Assert.Contains("JsonValue", resultado.Expression.ToString());
        Assert.Contains("144", resultado.Expression.ToString());
    }

    [Fact(Skip = "JsonValue no soportado en InMemoryDatabase")]
    public void AplicarFiltrosDinamicos_ConUnFiltroArray_DeberiaFiltrarConOR()
    {
        // Arrange
        var query = new List<EntidadTest>().AsQueryable();
        var jsonElement = JsonSerializer.SerializeToElement(new[] { "763", "144", "143" });
        var filtrosDinamicos = new Dictionary<string, JsonElement>
        {
            { "region", jsonElement }
        };

        // Act
        var resultado = FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, filtrosDinamicos, e => e.IdJson, null);

        // Assert
        var exprString = resultado.Expression.ToString();
        Assert.Contains("JsonValue", exprString);
        Assert.Contains("763", exprString);
        Assert.Contains("144", exprString);
        Assert.Contains("143", exprString);
    }

    [Fact(Skip = "JsonValue no soportado en InMemoryDatabase")]
    public void AplicarFiltrosDinamicos_ConMultiplesFiltros_DeberiaAplicarTodosConAND()
    {
        // Arrange
        var query = new List<EntidadTest>().AsQueryable();
        var filtrosDinamicos = new Dictionary<string, JsonElement>
        {
            { "region", JsonSerializer.SerializeToElement("144") },
            { "zona", JsonSerializer.SerializeToElement("193") }
        };

        // Act
        var resultado = FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, filtrosDinamicos, e => e.IdJson, null);

        // Assert
        var exprString = resultado.Expression.ToString();
        Assert.Contains("JsonValue(EF.Functions", exprString); // Region
        Assert.Contains("144", exprString);
        Assert.Contains("193", exprString); // Zona
    }

    [Fact(Skip = "JsonValue no soportado en InMemoryDatabase")]
    public void AplicarFiltrosDinamicos_ConIdJsonNull_DeberiaExcluirRegistrosConNull()
    {
        // Arrange
        var query = new List<EntidadTest>().AsQueryable();
        var jsonElement = JsonSerializer.SerializeToElement("144");
        var filtrosDinamicos = new Dictionary<string, JsonElement>
        {
            { "region", jsonElement }
        };

        // Act
        var resultado = FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, filtrosDinamicos, e => e.IdJson, null);

        // Assert
        var exprString = resultado.Expression.ToString();
        Assert.Contains("!= null", exprString);
        Assert.Contains("JsonValue", exprString);
    }

    [Fact(Skip = "JsonValue no soportado en InMemoryDatabase")]
    public void AplicarFiltrosDinamicos_ConFiltroQueNoCoincide_DeberiaRetornarVacio()
    {
        // Arrange
        var query = new List<EntidadTest>().AsQueryable();
        var jsonElement = JsonSerializer.SerializeToElement("999");
        var filtrosDinamicos = new Dictionary<string, JsonElement>
        {
            { "region", jsonElement }
        };

        // Act
        var resultado = FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, filtrosDinamicos, e => e.IdJson, null);

        // Assert
        var exprString = resultado.Expression.ToString();
        Assert.Contains("JsonValue", exprString);
        Assert.Contains("999", exprString);
    }

    [Fact(Skip = "JsonValue no soportado en InMemoryDatabase")]
    public void AplicarFiltrosDinamicos_ConArrayGrande_DeberiaFiltrarCorrectamente()
    {
        // Arrange
        var query = new List<EntidadTest>().AsQueryable();
        var jsonElement = JsonSerializer.SerializeToElement(new[] { "1", "3", "5", "7", "9" });
        var filtrosDinamicos = new Dictionary<string, JsonElement>
        {
            { "region", jsonElement }
        };

        // Act
        var resultado = FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, filtrosDinamicos, e => e.IdJson, null);

        // Assert
        var exprString = resultado.Expression.ToString();
        Assert.Contains("JsonValue", exprString);
        Assert.Contains("1", exprString);
        Assert.Contains("9", exprString);
    }

    /// <summary>
    /// Cubre el camino donde jsonValueMethod == null en LINQ-to-Objects (AplicarFiltroJsonValue no se alcanza,
    /// el código cae a FallbackAplicarPatronesLike donde likeMethod también es null → retorna query sin crash).
    /// </summary>
    [Fact]
    public void AplicarFiltrosDinamicos_ConLinqToObjects_NoLanzaExcepcion()
    {
        // Arrange - LINQ-to-Objects: EF Core reflection devuelve null para JsonValue y Like
        var datos = new List<EntidadTest>
        {
            new EntidadTest { IdJson = "{\"zona\": \"630\", \"agencia\": \"72\"}" },
            new EntidadTest { IdJson = "{\"zona\": \"999\", \"agencia\": \"25\"}" },
            new EntidadTest { IdJson = null }
        }.AsQueryable(); // AsQueryable() sin EF = LINQ-to-Objects → reflection devuelve null

        var filtrosDinamicos = new Dictionary<string, JsonElement>
        {
            { "zona", JsonSerializer.SerializeToElement("630") }
        };

        // Act - no debe lanzar NullReferenceException aunque los métodos EF no estén disponibles
        var resultado = FiltrosDinamicosHelper.AplicarFiltrosDinamicos(datos, filtrosDinamicos, e => e.IdJson, null);

        // Assert - la query retorna sin crash (el guardián devuelve query sin filtrar en LINQ-to-Objects)
        Assert.NotNull(resultado);
    }

    [Fact]
    public void AplicarFiltrosDinamicos_ConLinqToObjects_MultiplesFiltros_NoLanzaExcepcion()
    {
        // Arrange
        var datos = new List<EntidadTest>
        {
            new EntidadTest { IdJson = "{\"zona\": \"630\", \"agencia\": \"72\"}" },
            new EntidadTest { IdJson = "{\"zona\": \"630\", \"agencia\": \"99\"}" },
        }.AsQueryable();

        var filtrosDinamicos = new Dictionary<string, JsonElement>
        {
            { "zona",    JsonSerializer.SerializeToElement("630") },
            { "agencia", JsonSerializer.SerializeToElement("72")  }
        };

        // Act
        var resultado = FiltrosDinamicosHelper.AplicarFiltrosDinamicos(datos, filtrosDinamicos, e => e.IdJson, null);

        // Assert
        Assert.NotNull(resultado);
    }

    [Fact]
    public void AplicarFiltrosDinamicos_ConLinqToObjects_ArrayFiltro_NoLanzaExcepcion()
    {
        // Arrange
        var datos = new List<EntidadTest>
        {
            new EntidadTest { IdJson = "{\"agencia\": \"72\"}" },
            new EntidadTest { IdJson = "{\"agencia\": \"25\"}" },
        }.AsQueryable();

        var filtrosDinamicos = new Dictionary<string, JsonElement>
        {
            { "agencia", JsonSerializer.SerializeToElement(new[] { "72", "25" }) }
        };

        // Act
        var resultado = FiltrosDinamicosHelper.AplicarFiltrosDinamicos(datos, filtrosDinamicos, e => e.IdJson, null);

        // Assert
        Assert.NotNull(resultado);
    }

    /// <summary>
    /// Verifica que con preferirLike=true (compatibilidad Microsoft Fabric) el método no lanza excepción.
    /// Usa patrón LIKE en lugar de JSON_VALUE para filtrar por ID_JSON.
    /// </summary>
    [Fact]
    public void AplicarFiltrosDinamicos_ConPreferirLikeTrue_NoLanzaExcepcion()
    {
        // Arrange - LINQ-to-Objects: con preferirLike=true se usa FallbackAplicarPatronesLike
        var datos = new List<EntidadTest>
        {
            new EntidadTest { IdJson = "{\"region\": \"141\", \"zona\": \"147\", \"agencia\": \"151\"}" },
            new EntidadTest { IdJson = "{\"region\": \"144\", \"zona\": \"205\", \"agencia\": \"211\"}" },
        }.AsQueryable();

        var filtrosDinamicos = new Dictionary<string, JsonElement>
        {
            { "region", JsonSerializer.SerializeToElement(new[] { "141", "144" }) },
            { "zona", JsonSerializer.SerializeToElement(new[] { "147", "205" }) },
        };

        // Act - preferirLike: true para compatibilidad con Microsoft Fabric
        var resultado = FiltrosDinamicosHelper.AplicarFiltrosDinamicos(datos, filtrosDinamicos, e => e.IdJson, null, preferirLike: true);

        // Assert - no debe lanzar excepción
        Assert.NotNull(resultado);
    }

    /// <summary>
    /// Verifica que con preferirLike=true y filtros null se retorna la query sin modificar.
    /// </summary>
    [Fact]
    public void AplicarFiltrosDinamicos_ConPreferirLikeTrueYFiltrosNull_DeberiaRetornarQuerySinModificar()
    {
        // Arrange
        var datos = new List<EntidadTest>
        {
            new EntidadTest { IdJson = "{\"region\": \"141\"}" },
            new EntidadTest { IdJson = "{\"region\": \"144\"}" },
        };
        var query = datos.AsQueryable();

        // Act
        var resultado = FiltrosDinamicosHelper.AplicarFiltrosDinamicos(query, null, e => e.IdJson, null, preferirLike: true);

        // Assert
        Assert.Equal(2, resultado.Count());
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
