using Moq;
using AutoMapper;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Logging.Abstractions;
using System.Collections.Generic;
using System.Text.Json;

namespace SaludSa.Catalogos.Core.PruebasUnitarias.GruposProducto;

/// <summary>
/// Pruebas unitarias para el caso de uso ObtenerGruposProductoCasoDeUso
/// Usa la estructura real de datos de Affinity API
/// </summary>
public class ObtenerGruposProductoPruebasUnitarias
{
    private readonly Mock<IServicioCache> _mockCache;
    private readonly Mock<IMapper> _mockMapper;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ObtenerGruposProductoCasoDeUso _casoDeUso;

    public ObtenerGruposProductoPruebasUnitarias()
    {
        _mockCache = new Mock<IServicioCache>();
        _mockMapper = new Mock<IMapper>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new ObtenerGruposProductoCasoDeUso(_mockCache.Object, _mockMapper.Object, _mockLogger.Object);
    }

    [Fact]
    public void Constructor_DeberiaInstanciarse_Correctamente()
    {
        // Arrange & Act & Assert
        Assert.NotNull(_casoDeUso);
    }

    [Fact]
    public async Task EjecutarAsync_ConSponsorNoEncontrado_DeberiaRetornarError()
    {
        // Arrange
        var request = new ObtenerGruposProductoRequest(idSponsor: 99999);

        var empresasJson = "[]"; // Lista vacía
        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(empresasJson);

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(request);

        // Assert
        Assert.False(resultado.Exitoso);
        Assert.Contains("no existe", resultado.MensajeError, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConEmpresasNoDisponibles_DeberiaRetornarError()
    {
        // Arrange
        var request = new ObtenerGruposProductoRequest(idSponsor: 9);

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(request);

        // Assert
        Assert.False(resultado.Exitoso);
        Assert.Contains("temporalmente no disponible", resultado.MensajeError, StringComparison.OrdinalIgnoreCase);
        _mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("empresas", StringComparison.OrdinalIgnoreCase) && m.Contains("caché", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConPlanesNoEncontrados_DeberiaRetornarError()
    {
        // Arrange
        var request = new ObtenerGruposProductoRequest(idSponsor: 9);

        var empresasJson = @"[
            {
                ""id"": 9,
                ""name"": ""Empresa Test"",
                ""status"": ""ACTIVO"",
                ""classification_id"": 4
            }
        ]";

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(empresasJson);

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:planes:sponsor_id=9", It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(request);

        // Assert
        Assert.False(resultado.Exitoso);
        Assert.Contains("no se encontraron planes", resultado.MensajeError, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConSponsorActivoYPlanesDisponibles_DeberiaRetornarExito()
    {
        // Arrange
        var request = new ObtenerGruposProductoRequest(idSponsor: 9);

        var empresasJson = @"[
            {
                ""id"": 9,
                ""name"": ""Empresa Test"",
                ""status"": ""ACTIVO"",
                ""classification_id"": 4
            }
        ]";

        var planesJson = @"[
            {
                ""product_id"": 16,
                ""product_name"": ""Familia Protegida Plus"",
                ""product_code"": ""INT0002"",
                ""plan_id"": 26,
                ""plan_name"": ""Familia Protegida Plus"",
                ""plan_code"": ""INT0002"",
                ""is_available_for_form"": true,
                ""plan_product_type_id"": 1,
                ""plan_product_type_name"": ""PERSONA"",
                ""plan_product_type_code"": ""P"",
                ""product_group_id"": 3,
                ""product_group_name"": ""Familia Protegida""
            }
        ]";

        var grupoDto = new GrupoProductoDto(
            Id: 3,
            Codigo: "GRP003",
            Nombre: "Familia Protegida",
            Descripcion: null,
            Orden: 1,
            Activo: true,
            TipoCliente: "NATURAL",
            CantidadProductos: 1,
            Metadata: null
        );

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(empresasJson);

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:planes:sponsor_id=9", It.IsAny<CancellationToken>()))
            .ReturnsAsync(planesJson);

        var planElement = JsonSerializer.Deserialize<JsonElement>(planesJson).EnumerateArray().First();
        _mockMapper
            .Setup(m => m.Map<GrupoProductoDto>(It.IsAny<JsonElement>()))
            .Returns(grupoDto);

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(request);

        // Assert
        Assert.True(resultado.Exitoso);
        Assert.NotNull(resultado.Data);
        Assert.Equal(9, resultado.Data.idSponsor);
        Assert.Single(resultado.Data.Grupos);
        Assert.Equal("Familia Protegida", resultado.Data.Grupos[0].Nombre);
        Assert.Equal(3, resultado.Data.Grupos[0].Id);
    }

    [Fact]
    public async Task EjecutarAsync_DeberiaFiltrarPlanesNoDisponibles()
    {
        // Arrange
        var request = new ObtenerGruposProductoRequest(idSponsor: 9);

        var empresasJson = @"[
            {
                ""id"": 9,
                ""name"": ""Empresa Test"",
                ""status"": ""ACTIVO"",
                ""classification_id"": 4
            }
        ]";

        var planesJson = @"[
            {
                ""product_id"": 1,
                ""product_name"": ""Plan Disponible"",
                ""plan_id"": 1,
                ""plan_product_type_code"": ""P"",
                ""is_available_for_form"": true,
                ""product_group_id"": 1,
                ""product_group_name"": ""Grupo Disponible""
            },
            {
                ""product_id"": 2,
                ""product_name"": ""Plan No Disponible"",
                ""plan_id"": 2,
                ""plan_product_type_code"": ""P"",
                ""is_available_for_form"": false,
                ""product_group_id"": 2,
                ""product_group_name"": ""Grupo No Disponible""
            }
        ]";

        var grupoDisponible = new GrupoProductoDto(
            Id: 1,
            Codigo: "GRP001",
            Nombre: "Grupo Disponible",
            Descripcion: null,
            Orden: 1,
            Activo: true,
            TipoCliente: "NATURAL",
            CantidadProductos: 1,
            Metadata: null
        );

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(empresasJson);

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:planes:sponsor_id=9", It.IsAny<CancellationToken>()))
            .ReturnsAsync(planesJson);

        var planesArray = JsonSerializer.Deserialize<JsonElement>(planesJson);
        var planDisponible = planesArray.EnumerateArray().First();
        
        _mockMapper
            .Setup(m => m.Map<GrupoProductoDto>(It.IsAny<JsonElement>()))
            .Returns(grupoDisponible);

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(request);

        // Assert
        Assert.True(resultado.Exitoso);
        Assert.NotNull(resultado.Data);
        Assert.Single(resultado.Data.Grupos);
        Assert.Equal("Grupo Disponible", resultado.Data.Grupos[0].Nombre);
    }

    [Fact]
    public async Task EjecutarAsync_DeberiaAgruparPlanesDelMismoGrupo()
    {
        // Arrange
        var request = new ObtenerGruposProductoRequest(idSponsor: 9);

        var empresasJson = @"[
            {
                ""id"": 9,
                ""name"": ""Empresa Test"",
                ""status"": ""ACTIVO"",
                ""classification_id"": 4
            }
        ]";

        var planesJson = @"[
            {
                ""product_id"": 1,
                ""plan_id"": 1,
                ""plan_product_type_code"": ""P"",
                ""is_available_for_form"": true,
                ""product_group_id"": 3,
                ""product_group_name"": ""Familia Protegida""
            },
            {
                ""product_id"": 2,
                ""plan_id"": 2,
                ""plan_product_type_code"": ""P"",
                ""is_available_for_form"": true,
                ""product_group_id"": 3,
                ""product_group_name"": ""Familia Protegida""
            },
            {
                ""product_id"": 3,
                ""plan_id"": 3,
                ""plan_product_type_code"": ""P"",
                ""is_available_for_form"": true,
                ""product_group_id"": 3,
                ""product_group_name"": ""Familia Protegida""
            }
        ]";

        var grupoDto = new GrupoProductoDto(
            Id: 3,
            Codigo: "GRP003",
            Nombre: "Familia Protegida",
            Descripcion: null,
            Orden: 1,
            Activo: true,
            TipoCliente: "NATURAL",
            CantidadProductos: 1,
            Metadata: null
        );

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(empresasJson);

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:planes:sponsor_id=9", It.IsAny<CancellationToken>()))
            .ReturnsAsync(planesJson);

        _mockMapper
            .Setup(m => m.Map<GrupoProductoDto>(It.IsAny<JsonElement>()))
            .Returns(grupoDto);

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(request);

        // Assert
        Assert.True(resultado.Exitoso);
        Assert.NotNull(resultado.Data);
        Assert.Single(resultado.Data.Grupos);
        Assert.Equal(3, resultado.Data.Grupos[0].CantidadProductos);
    }

    [Fact]
    public async Task EjecutarAsync_ConSponsorInactivo_DeberiaRetornarError()
    {
        // Arrange
        var request = new ObtenerGruposProductoRequest(idSponsor: 9);

        var empresasJson = @"[
            {
                ""id"": 9,
                ""name"": ""Empresa Test"",
                ""status"": ""INACTIVO"",
                ""classification_id"": 4
            }
        ]";

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(empresasJson);

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(request);

        // Assert
        Assert.False(resultado.Exitoso);
        Assert.Contains("no está activo", resultado.MensajeError, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConEmpresaNoSponsor_DeberiaRetornarError()
    {
        // Arrange
        var request = new ObtenerGruposProductoRequest(idSponsor: 9);

        var empresasJson = @"[
            {
                ""id"": 9,
                ""name"": ""Empresa Test"",
                ""status"": ""ACTIVO"",
                ""classification_id"": 1
            }
        ]";

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(empresasJson);

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(request);

        // Assert
        Assert.False(resultado.Exitoso);
        Assert.Contains("no es un sponsor válido", resultado.MensajeError, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConFormatoPlanesNoArray_DeberiaRetornarErrorProcesamiento()
    {
        var request = new ObtenerGruposProductoRequest(idSponsor: 9);
        var empresasJson = @"[{ ""id"": 9, ""name"": ""E"", ""status"": ""ACTIVO"", ""classification_id"": 4 }]";
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(empresasJson);
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:planes:sponsor_id=9", It.IsAny<CancellationToken>()))
            .ReturnsAsync("{}");

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.Contains("Error al procesar", resultado.MensajeError, StringComparison.OrdinalIgnoreCase);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Formato inválido", StringComparison.OrdinalIgnoreCase)),
                It.Is<Exception?>(e => e == null),
                It.Is<Dictionary<string, string>>(d => d["IdSponsor"] == "9")),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcionAlLeerPlanesEnCache_DeberiaRegistrarErrorYRetornarErrorInterno()
    {
        var request = new ObtenerGruposProductoRequest(idSponsor: 9);
        var empresasJson = @"[{ ""id"": 9, ""name"": ""E"", ""status"": ""ACTIVO"", ""classification_id"": 4 }]";
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(empresasJson);
        _mockCache.Setup(c => c.ObtenerRawAsync("affinity:catalogos:planes:sponsor_id=9", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("fallo redis planes"));

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.Contains("Error interno", resultado.MensajeError, StringComparison.Ordinal);
        Assert.Contains("fallo redis planes", resultado.Errores![0], StringComparison.Ordinal);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("grupos de productos para Sponsor", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<InvalidOperationException>(),
                It.Is<Dictionary<string, string>>(d => d["IdSponsor"] == "9")),
            Times.Once);
    }
}
