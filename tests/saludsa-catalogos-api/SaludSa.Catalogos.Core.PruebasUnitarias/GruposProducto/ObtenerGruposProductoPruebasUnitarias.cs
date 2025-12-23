using Moq;
using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using System.Text.Json;

namespace SaludSa.Catalogos.Core.PruebasUnitarias.GruposProducto;

/// <summary>
/// Pruebas unitarias para el caso de uso ObtenerGruposProductoCasoDeUso
/// Usa la estructura real de datos de Affinity API
/// </summary>
public class ObtenerGruposProductoPruebasUnitarias
{
    private readonly Mock<IServicioCache> _mockCache;
    private readonly Mock<ILogger<ObtenerGruposProductoCasoDeUso>> _mockLogger;
    private readonly ObtenerGruposProductoCasoDeUso _casoDeUso;

    public ObtenerGruposProductoPruebasUnitarias()
    {
        _mockCache = new Mock<IServicioCache>();
        _mockLogger = new Mock<ILogger<ObtenerGruposProductoCasoDeUso>>();
        _casoDeUso = new ObtenerGruposProductoCasoDeUso(_mockCache.Object, _mockLogger.Object);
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
        var request = new ObtenerGruposProductoRequest
        {
            SponsorId = 99999,
            TipoDocumentoId = 1
        };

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
        var request = new ObtenerGruposProductoRequest
        {
            SponsorId = 9,
            TipoDocumentoId = 1
        };

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(request);

        // Assert
        Assert.False(resultado.Exitoso);
        Assert.Contains("temporalmente no disponible", resultado.MensajeError, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarAsync_ConPlanesNoEncontrados_DeberiaRetornarError()
    {
        // Arrange
        var request = new ObtenerGruposProductoRequest
        {
            SponsorId = 9,
            TipoDocumentoId = 1
        };

        var empresasJson = @"[
            {
                ""id"": 9,
                ""name"": ""Empresa Test"",
                ""status"": ""ACTIVO"",
                ""classification_id"": 4
            }
        ]";

        var tiposIdJson = @"[{""id"": 1, ""code"": ""CED"", ""name"": ""CEDULA""}]";

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(empresasJson);

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:tiposIdentificacion", It.IsAny<CancellationToken>()))
            .ReturnsAsync(tiposIdJson);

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
        var request = new ObtenerGruposProductoRequest
        {
            SponsorId = 9,
            TipoDocumentoId = 1
        };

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

        var tiposIdJson = @"[{""id"": 1, ""code"": ""CED"", ""name"": ""CEDULA""}]";

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(empresasJson);

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:tiposIdentificacion", It.IsAny<CancellationToken>()))
            .ReturnsAsync(tiposIdJson);

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:planes:sponsor_id=9", It.IsAny<CancellationToken>()))
            .ReturnsAsync(planesJson);

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(request);

        // Assert
        Assert.True(resultado.Exitoso);
        Assert.NotNull(resultado.Data);
        Assert.Equal(9, resultado.Data.SponsorId);
        Assert.Equal("NATURAL", resultado.Data.TipoCliente);
        Assert.Single(resultado.Data.Grupos);
        Assert.Equal("Familia Protegida", resultado.Data.Grupos[0].Nombre);
        Assert.Equal(3, resultado.Data.Grupos[0].Id);
    }

    [Theory]
    [InlineData(1, "NATURAL")]     // Cédula
    [InlineData(2, "NATURAL")]     // Pasaporte
    [InlineData(3, "JURIDICO")]    // RUC
    public async Task EjecutarAsync_DeberiaDeterminarTipoClienteCorrectamente(
        int tipoDocumentoId,
        string tipoClienteEsperado)
    {
        // Arrange
        var request = new ObtenerGruposProductoRequest
        {
            SponsorId = 9,
            TipoDocumentoId = tipoDocumentoId
        };

        var empresasJson = @"[
            {
                ""id"": 9,
                ""name"": ""Empresa Test"",
                ""status"": ""ACTIVO"",
                ""classification_id"": 4
            }
        ]";

        var planCode = tipoClienteEsperado == "NATURAL" ? "P" : "B";
        var planType = tipoClienteEsperado == "NATURAL" ? "PERSONA" : "BIENES";
        
        var planesJson = $@"[
            {{
                ""product_id"": 1,
                ""product_name"": ""Producto Test"",
                ""product_code"": ""TEST001"",
                ""plan_id"": 1,
                ""plan_name"": ""Plan Test"",
                ""is_available_for_form"": true,
                ""plan_product_type_code"": ""{planCode}"",
                ""plan_product_type_name"": ""{planType}"",
                ""product_group_id"": 1,
                ""product_group_name"": ""Grupo Test""
            }}
        ]";

        // Mock del catálogo de tipos de identificación
        var tiposIdJson = @"[
            {
                ""id"": 1,
                ""code"": ""CED"",
                ""name"": ""CEDULA""
            },
            {
                ""id"": 2,
                ""code"": ""PAS"",
                ""name"": ""PASAPORTE""
            },
            {
                ""id"": 3,
                ""code"": ""RUC"",
                ""name"": ""RUC""
            }
        ]";
        
        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(empresasJson);

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:tiposIdentificacion", It.IsAny<CancellationToken>()))
            .ReturnsAsync(tiposIdJson);

        _mockCache
            .Setup(c => c.ObtenerRawAsync($"affinity:catalogos:planes:sponsor_id=9", It.IsAny<CancellationToken>()))
            .ReturnsAsync(planesJson);

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(request);

        // Assert
        Assert.True(resultado.Exitoso);
        Assert.Equal(tipoClienteEsperado, resultado.Data?.TipoCliente);
        Assert.NotEmpty(resultado.Data!.Grupos);
    }

    [Fact]
    public async Task EjecutarAsync_DeberiaFiltrarPlanesNoDisponibles()
    {
        // Arrange
        var request = new ObtenerGruposProductoRequest
        {
            SponsorId = 9,
            TipoDocumentoId = 1
        };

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

        var tiposIdJson = @"[{""id"": 1, ""code"": ""CED"", ""name"": ""CEDULA""}]";

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(empresasJson);

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:tiposIdentificacion", It.IsAny<CancellationToken>()))
            .ReturnsAsync(tiposIdJson);

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:planes:sponsor_id=9", It.IsAny<CancellationToken>()))
            .ReturnsAsync(planesJson);

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(request);

        // Assert
        Assert.True(resultado.Exitoso);
        Assert.NotNull(resultado.Data);
        Assert.Single(resultado.Data.Grupos);
        Assert.Equal("Grupo Disponible", resultado.Data.Grupos[0].Nombre);
    }

    [Fact]
    public async Task EjecutarAsync_DeberiaFiltrarPorTipoCliente()
    {
        // Arrange
        var request = new ObtenerGruposProductoRequest
        {
            SponsorId = 9,
            TipoDocumentoId = 1 // Cédula = NATURAL
        };

        var empresasJson = @"[
            {
                ""id"": 9,
                ""name"": ""Empresa Test"",
                ""status"": ""ACTIVO"",
                ""classification_id"": 4
            }
        ]";

        var tiposIdJson = @"[{""id"": 1, ""code"": ""CED"", ""name"": ""CEDULA""}]";

        var planesJson = @"[
            {
                ""product_id"": 1,
                ""product_name"": ""Plan Persona"",
                ""plan_id"": 1,
                ""plan_product_type_code"": ""P"",
                ""plan_product_type_name"": ""PERSONA"",
                ""is_available_for_form"": true,
                ""product_group_id"": 1,
                ""product_group_name"": ""Familia Protegida""
            },
            {
                ""product_id"": 2,
                ""product_name"": ""Plan Empresa"",
                ""plan_id"": 2,
                ""plan_product_type_code"": ""B"",
                ""plan_product_type_name"": ""BIENES"",
                ""is_available_for_form"": true,
                ""product_group_id"": 2,
                ""product_group_name"": ""Empresa Protegida""
            }
        ]";

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(empresasJson);

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:tiposIdentificacion", It.IsAny<CancellationToken>()))
            .ReturnsAsync(tiposIdJson);

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:planes:sponsor_id=9", It.IsAny<CancellationToken>()))
            .ReturnsAsync(planesJson);

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(request);

        // Assert
        Assert.True(resultado.Exitoso);
        Assert.NotNull(resultado.Data);
        Assert.Equal("NATURAL", resultado.Data.TipoCliente);
        Assert.Single(resultado.Data.Grupos);
        Assert.Equal("Familia Protegida", resultado.Data.Grupos[0].Nombre);
    }

    [Fact]
    public async Task EjecutarAsync_DeberiaAgruparPlanesDelMismoGrupo()
    {
        // Arrange
        var request = new ObtenerGruposProductoRequest
        {
            SponsorId = 9,
            TipoDocumentoId = 1
        };

        var empresasJson = @"[
            {
                ""id"": 9,
                ""name"": ""Empresa Test"",
                ""status"": ""ACTIVO"",
                ""classification_id"": 4
            }
        ]";

        var tiposIdJson = @"[{""id"": 1, ""code"": ""CED"", ""name"": ""CEDULA""}]";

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

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(empresasJson);

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:tiposIdentificacion", It.IsAny<CancellationToken>()))
            .ReturnsAsync(tiposIdJson);

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:planes:sponsor_id=9", It.IsAny<CancellationToken>()))
            .ReturnsAsync(planesJson);

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(request);

        // Assert
        Assert.True(resultado.Exitoso);
        Assert.NotNull(resultado.Data);
        Assert.Single(resultado.Data.Grupos);
        Assert.Equal(3, resultado.Data.Grupos[0].CantidadProductos);
    }

    [Fact]
    public async Task EjecutarAsync_DeberiaOrdenarGruposPorId()
    {
        // Arrange
        var request = new ObtenerGruposProductoRequest
        {
            SponsorId = 9,
            TipoDocumentoId = 1
        };

        var empresasJson = @"[
            {
                ""id"": 9,
                ""name"": ""Empresa Test"",
                ""status"": ""ACTIVO"",
                ""classification_id"": 4
            }
        ]";

        var tiposIdJson = @"[{""id"": 1, ""code"": ""CED"", ""name"": ""CEDULA""}]";

        var planesJson = @"[
            {
                ""product_id"": 1,
                ""plan_id"": 1,
                ""plan_product_type_code"": ""P"",
                ""is_available_for_form"": true,
                ""product_group_id"": 46,
                ""product_group_name"": ""Hogar Protegido""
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
                ""product_group_id"": 13,
                ""product_group_name"": ""Empresa Protegida""
            }
        ]";

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(empresasJson);

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:tiposIdentificacion", It.IsAny<CancellationToken>()))
            .ReturnsAsync(tiposIdJson);

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:planes:sponsor_id=9", It.IsAny<CancellationToken>()))
            .ReturnsAsync(planesJson);

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(request);

        // Assert
        Assert.True(resultado.Exitoso);
        Assert.NotNull(resultado.Data);
        Assert.Equal(3, resultado.Data.Grupos.Count);
        Assert.Equal("Familia Protegida", resultado.Data.Grupos[0].Nombre);
        Assert.Equal("Empresa Protegida", resultado.Data.Grupos[1].Nombre);
        Assert.Equal("Hogar Protegido", resultado.Data.Grupos[2].Nombre);
    }

    [Fact]
    public async Task EjecutarAsync_ConSponsorInactivo_DeberiaRetornarError()
    {
        // Arrange
        var request = new ObtenerGruposProductoRequest
        {
            SponsorId = 9,
            TipoDocumentoId = 1
        };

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
        var request = new ObtenerGruposProductoRequest
        {
            SponsorId = 9,
            TipoDocumentoId = 1
        };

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
    public async Task EjecutarAsync_ConTipoDocumentoInexistente_DeberiaRetornarError()
    {
        // Arrange
        var request = new ObtenerGruposProductoRequest
        {
            SponsorId = 9,
            TipoDocumentoId = 999 // ID que no existe en el catálogo
        };

        var empresasJson = @"[
            {
                ""id"": 9,
                ""name"": ""Empresa Test"",
                ""status"": ""ACTIVO"",
                ""classification_id"": 4
            }
        ]";

        var tiposIdJson = @"[
            {
                ""id"": 1,
                ""code"": ""CED"",
                ""name"": ""CEDULA""
            },
            {
                ""id"": 2,
                ""code"": ""PAS"",
                ""name"": ""PASAPORTE""
            },
            {
                ""id"": 3,
                ""code"": ""RUC"",
                ""name"": ""RUC""
            }
        ]";

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:empresas", It.IsAny<CancellationToken>()))
            .ReturnsAsync(empresasJson);

        _mockCache
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:tiposIdentificacion", It.IsAny<CancellationToken>()))
            .ReturnsAsync(tiposIdJson);

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(request);

        // Assert
        Assert.False(resultado.Exitoso);
        Assert.Contains("no existe en el catálogo", resultado.MensajeError, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("999", resultado.MensajeError);
    }

    [Fact]
    public async Task EjecutarAsync_ConCatalogoTiposIdNoDisponible_DeberiaRetornarError()
    {
        // Arrange
        var request = new ObtenerGruposProductoRequest
        {
            SponsorId = 9,
            TipoDocumentoId = 1
        };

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
            .Setup(c => c.ObtenerRawAsync("affinity:catalogos:tiposIdentificacion", It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null); // Catálogo no disponible

        // Act
        var resultado = await _casoDeUso.EjecutarAsync(request);

        // Assert
        Assert.False(resultado.Exitoso);
        Assert.Contains("no está disponible", resultado.MensajeError, StringComparison.OrdinalIgnoreCase);
    }
}
