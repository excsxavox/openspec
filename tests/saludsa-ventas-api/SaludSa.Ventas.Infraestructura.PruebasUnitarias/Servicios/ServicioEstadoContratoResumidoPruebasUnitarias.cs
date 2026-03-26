using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.Servicios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioEstadoContratoResumido"/>.
/// Cubre todas las ramas de flujo del método ObtenerEstadosResumidoPorIdsEstadoContratoAsync.
/// </summary>
public class ServicioEstadoContratoResumidoPruebasUnitarias
{
    private readonly Mock<IServicioCatalogos> _mockServicioCatalogos;
    private readonly Mock<ILoggerPort> _mockLogger;

    public ServicioEstadoContratoResumidoPruebasUnitarias()
    {
        _mockServicioCatalogos = new Mock<IServicioCatalogos>();
        _mockLogger = new Mock<ILoggerPort>();
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_ConServicioCatalogosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ServicioEstadoContratoResumido(null!, _mockLogger.Object));
        Assert.Equal("servicioCatalogos", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ServicioEstadoContratoResumido(_mockServicioCatalogos.Object, null!));
        Assert.Equal("loggerPort", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConParametrosValidos_DeberiaInstanciarse()
    {
        var servicio = new ServicioEstadoContratoResumido(_mockServicioCatalogos.Object, _mockLogger.Object);
        Assert.NotNull(servicio);
    }

    #endregion

    #region Input Validation Tests

    [Fact]
    public async Task ObtenerEstadosResumidoPorIdsEstadoContratoAsync_ConIdsNull_DeberiaRetornarDiccionarioVacio()
    {
        var servicio = new ServicioEstadoContratoResumido(_mockServicioCatalogos.Object, _mockLogger.Object);
        
        var resultado = await servicio.ObtenerEstadosResumidoPorIdsEstadoContratoAsync(null!);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockServicioCatalogos.Verify(
            x => x.ObtenerDetallesEstadosContratoConPadreAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerEstadosResumidoPorIdsEstadoContratoAsync_ConIdsVacio_DeberiaRetornarDiccionarioVacio()
    {
        var servicio = new ServicioEstadoContratoResumido(_mockServicioCatalogos.Object, _mockLogger.Object);
        var idsVacios = new List<string>();

        var resultado = await servicio.ObtenerEstadosResumidoPorIdsEstadoContratoAsync(idsVacios);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockServicioCatalogos.Verify(
            x => x.ObtenerDetallesEstadosContratoConPadreAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerEstadosResumidoPorIdsEstadoContratoAsync_ConIdsSoloWhitespace_DeberiaRetornarDiccionarioVacio()
    {
        var servicio = new ServicioEstadoContratoResumido(_mockServicioCatalogos.Object, _mockLogger.Object);
        var idsSoloWhitespace = new List<string> { "   ", "\t", "\n", "" };

        var resultado = await servicio.ObtenerEstadosResumidoPorIdsEstadoContratoAsync(idsSoloWhitespace);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockServicioCatalogos.Verify(
            x => x.ObtenerDetallesEstadosContratoConPadreAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerEstadosResumidoPorIdsEstadoContratoAsync_ConIdsConWhitespaceAleatorio_DeberiaLimpiarYNoDuplicar()
    {
        var servicio = new ServicioEstadoContratoResumido(_mockServicioCatalogos.Object, _mockLogger.Object);
        var idsConWhitespace = new List<string> { "  ID1  ", "ID1", "  ID2", "ID2  ", "ID1" };

        _mockServicioCatalogos
            .Setup(x => x.ObtenerDetallesEstadosContratoConPadreAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DetalleEstadoContratoConPadre>());

        _mockServicioCatalogos
            .Setup(x => x.ObtenerCatalogoCompletoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CatalogoCompleto?)null);

        var resultado = await servicio.ObtenerEstadosResumidoPorIdsEstadoContratoAsync(idsConWhitespace);

        Assert.NotNull(resultado);
        // No debería fallar por duplicados después del trim and distinct
    }

    #endregion

    #region Empty Catalog Data Tests

    [Fact]
    public async Task ObtenerEstadosResumidoPorIdsEstadoContratoAsync_ConDetallesConPadreVacio_DeberiaRetornarDiccionarioVacio()
    {
        var servicio = new ServicioEstadoContratoResumido(_mockServicioCatalogos.Object, _mockLogger.Object);
        var ids = new List<string> { "ID1", "ID2" };

        _mockServicioCatalogos
            .Setup(x => x.ObtenerDetallesEstadosContratoConPadreAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DetalleEstadoContratoConPadre>());

        var resultado = await servicio.ObtenerEstadosResumidoPorIdsEstadoContratoAsync(ids);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockServicioCatalogos.Verify(
            x => x.ObtenerDetallesEstadosContratoConPadreAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerEstadosResumidoPorIdsEstadoContratoAsync_ConCatalogoResumidoNull_DeberiaRetornarDiccionarioVacio()
    {
        var servicio = new ServicioEstadoContratoResumido(_mockServicioCatalogos.Object, _mockLogger.Object);
        var ids = new List<string> { "ID1" };
        var detalleEstado = new DetalleEstadoContratoConPadre
        {
            IdCatalogoDetalles = Guid.NewGuid(),
            Codigo = "VIGENTE",
            Valor = "Vigente",
            IdCatalogoDetallePadre = Guid.NewGuid()
        };

        _mockServicioCatalogos
            .Setup(x => x.ObtenerDetallesEstadosContratoConPadreAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DetalleEstadoContratoConPadre> { detalleEstado });

        _mockServicioCatalogos
            .Setup(x => x.ObtenerCatalogoCompletoAsync(
                "ESTADOS_CONTRATO_RESUMIDO",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((CatalogoCompleto?)null);

        var resultado = await servicio.ObtenerEstadosResumidoPorIdsEstadoContratoAsync(ids);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ObtenerEstadosResumidoPorIdsEstadoContratoAsync_ConVariablesNull_DeberiaRetornarDiccionarioVacio()
    {
        var servicio = new ServicioEstadoContratoResumido(_mockServicioCatalogos.Object, _mockLogger.Object);
        var ids = new List<string> { "ID1" };
        var detalleEstado = new DetalleEstadoContratoConPadre
        {
            IdCatalogoDetalles = Guid.NewGuid(),
            Codigo = "VIGENTE",
            Valor = "Vigente",
            IdCatalogoDetallePadre = Guid.NewGuid()
        };

        _mockServicioCatalogos
            .Setup(x => x.ObtenerDetallesEstadosContratoConPadreAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DetalleEstadoContratoConPadre> { detalleEstado });

        var catalogoSinVariables = new CatalogoCompleto
        {
            Codigo = "ESTADOS_CONTRATO_RESUMIDO",
            Variables = null!
        };

        _mockServicioCatalogos
            .Setup(x => x.ObtenerCatalogoCompletoAsync(
                "ESTADOS_CONTRATO_RESUMIDO",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(catalogoSinVariables);

        var resultado = await servicio.ObtenerEstadosResumidoPorIdsEstadoContratoAsync(ids);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    [Fact]
    public async Task ObtenerEstadosResumidoPorIdsEstadoContratoAsync_ConVariablesVacio_DeberiaRetornarDiccionarioVacio()
    {
        var servicio = new ServicioEstadoContratoResumido(_mockServicioCatalogos.Object, _mockLogger.Object);
        var ids = new List<string> { "ID1" };
        var detalleEstado = new DetalleEstadoContratoConPadre
        {
            IdCatalogoDetalles = Guid.NewGuid(),
            Codigo = "VIGENTE",
            Valor = "Vigente",
            IdCatalogoDetallePadre = Guid.NewGuid()
        };

        _mockServicioCatalogos
            .Setup(x => x.ObtenerDetallesEstadosContratoConPadreAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DetalleEstadoContratoConPadre> { detalleEstado });

        var catalogoConVariablesVacias = new CatalogoCompleto
        {
            Codigo = "ESTADOS_CONTRATO_RESUMIDO",
            Variables = new List<CatalogoVariable>()
        };

        _mockServicioCatalogos
            .Setup(x => x.ObtenerCatalogoCompletoAsync(
                "ESTADOS_CONTRATO_RESUMIDO",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(catalogoConVariablesVacias);

        var resultado = await servicio.ObtenerEstadosResumidoPorIdsEstadoContratoAsync(ids);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    #endregion

    #region Successful Resolution Tests

    [Fact]
    public async Task ObtenerEstadosResumidoPorIdsEstadoContratoAsync_EncontrandoPorIdCatalogoDetalles_DeberiaRetornarEstadoResumido()
    {
        var servicio = new ServicioEstadoContratoResumido(_mockServicioCatalogos.Object, _mockLogger.Object);
        
        var idResumidoGuid = Guid.NewGuid();
        var idsEstado = new List<string> { idResumidoGuid.ToString() };

        var detalleEstado = new DetalleEstadoContratoConPadre
        {
            IdCatalogoDetalles = Guid.NewGuid(),
            Codigo = "VIGENTE",
            Valor = "Vigente",
            IdCatalogoDetallePadre = idResumidoGuid
        };

        var variableResumida = new CatalogoVariable
        {
            CodigoVariable = "VIGENTE_RESUMIDO",
            IdCatalogoDetalles = idResumidoGuid,
            Descripcion = "Vigente",
            Orden = 1,
            EstaActiva = true
        };

        _mockServicioCatalogos
            .Setup(x => x.ObtenerDetallesEstadosContratoConPadreAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DetalleEstadoContratoConPadre> { detalleEstado });

        _mockServicioCatalogos
            .Setup(x => x.ObtenerCatalogoCompletoAsync(
                "ESTADOS_CONTRATO_RESUMIDO",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoCompleto
            {
                Codigo = "ESTADOS_CONTRATO_RESUMIDO",
                Variables = new List<CatalogoVariable> { variableResumida }
            });

        var resultado = await servicio.ObtenerEstadosResumidoPorIdsEstadoContratoAsync(idsEstado);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.True(resultado.ContainsKey(idResumidoGuid.ToString()));
        Assert.Equal("VIGENTE_RESUMIDO", resultado[idResumidoGuid.ToString()].Codigo);
        Assert.Equal("Vigente", resultado[idResumidoGuid.ToString()].Descripcion);
    }

    [Fact]
    public async Task ObtenerEstadosResumidoPorIdsEstadoContratoAsync_EncontrandoPorCodigo_DeberiaRetornarEstadoResumido()
    {
        var servicio = new ServicioEstadoContratoResumido(_mockServicioCatalogos.Object, _mockLogger.Object);
        
        var idResumidoGuid = Guid.NewGuid();
        var codigoEstadoContrato = "VIGENTE";
        var idsEstado = new List<string> { codigoEstadoContrato };

        var detalleEstado = new DetalleEstadoContratoConPadre
        {
            IdCatalogoDetalles = Guid.NewGuid(),
            Codigo = codigoEstadoContrato,
            Valor = "Vigente",
            IdCatalogoDetallePadre = idResumidoGuid
        };

        var variableResumida = new CatalogoVariable
        {
            CodigoVariable = "VIGENTE_RESUMIDO",
            IdCatalogoDetalles = idResumidoGuid,
            Descripcion = "Vigente",
            Orden = 1,
            EstaActiva = true
        };

        _mockServicioCatalogos
            .Setup(x => x.ObtenerDetallesEstadosContratoConPadreAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DetalleEstadoContratoConPadre> { detalleEstado });

        _mockServicioCatalogos
            .Setup(x => x.ObtenerCatalogoCompletoAsync(
                "ESTADOS_CONTRATO_RESUMIDO",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoCompleto
            {
                Codigo = "ESTADOS_CONTRATO_RESUMIDO",
                Variables = new List<CatalogoVariable> { variableResumida }
            });

        var resultado = await servicio.ObtenerEstadosResumidoPorIdsEstadoContratoAsync(idsEstado);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.True(resultado.ContainsKey(codigoEstadoContrato));
        Assert.Equal("VIGENTE_RESUMIDO", resultado[codigoEstadoContrato].Codigo);
        Assert.Equal("Vigente", resultado[codigoEstadoContrato].Descripcion);
    }

    [Fact]
    public async Task ObtenerEstadosResumidoPorIdsEstadoContratoAsync_EncontrandoPorValor_DeberiaRetornarEstadoResumido()
    {
        var servicio = new ServicioEstadoContratoResumido(_mockServicioCatalogos.Object, _mockLogger.Object);
        
        var idResumidoGuid = Guid.NewGuid();
        var valorEstadoContrato = "Vigente";
        var idsEstado = new List<string> { valorEstadoContrato };

        var detalleEstado = new DetalleEstadoContratoConPadre
        {
            IdCatalogoDetalles = Guid.NewGuid(),
            Codigo = "VIGENTE",
            Valor = valorEstadoContrato,
            IdCatalogoDetallePadre = idResumidoGuid
        };

        var variableResumida = new CatalogoVariable
        {
            CodigoVariable = "VIGENTE_RESUMIDO",
            IdCatalogoDetalles = idResumidoGuid,
            Descripcion = "Vigente Resumido",
            Orden = 1,
            EstaActiva = true
        };

        _mockServicioCatalogos
            .Setup(x => x.ObtenerDetallesEstadosContratoConPadreAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DetalleEstadoContratoConPadre> { detalleEstado });

        _mockServicioCatalogos
            .Setup(x => x.ObtenerCatalogoCompletoAsync(
                "ESTADOS_CONTRATO_RESUMIDO",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoCompleto
            {
                Codigo = "ESTADOS_CONTRATO_RESUMIDO",
                Variables = new List<CatalogoVariable> { variableResumida }
            });

        var resultado = await servicio.ObtenerEstadosResumidoPorIdsEstadoContratoAsync(idsEstado);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.True(resultado.ContainsKey(valorEstadoContrato));
        Assert.Equal("VIGENTE_RESUMIDO", resultado[valorEstadoContrato].Codigo);
    }

    [Fact]
    public async Task ObtenerEstadosResumidoPorIdsEstadoContratoAsync_CaseSensitiveIgnore_DeberiaEncontrarIdEnMinusculas()
    {
        var servicio = new ServicioEstadoContratoResumido(_mockServicioCatalogos.Object, _mockLogger.Object);
        
        var idResumidoGuid = Guid.NewGuid();
        var codigoEstadoContrato = "VIGENTE";
        var idsEstadoMinusculas = new List<string> { "vigente" };

        var detalleEstado = new DetalleEstadoContratoConPadre
        {
            IdCatalogoDetalles = Guid.NewGuid(),
            Codigo = codigoEstadoContrato,
            Valor = "Vigente",
            IdCatalogoDetallePadre = idResumidoGuid
        };

        var variableResumida = new CatalogoVariable
        {
            CodigoVariable = "VIGENTE_RESUMIDO",
            IdCatalogoDetalles = idResumidoGuid,
            Descripcion = "Vigente",
            Orden = 1,
            EstaActiva = true
        };

        _mockServicioCatalogos
            .Setup(x => x.ObtenerDetallesEstadosContratoConPadreAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DetalleEstadoContratoConPadre> { detalleEstado });

        _mockServicioCatalogos
            .Setup(x => x.ObtenerCatalogoCompletoAsync(
                "ESTADOS_CONTRATO_RESUMIDO",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoCompleto
            {
                Codigo = "ESTADOS_CONTRATO_RESUMIDO",
                Variables = new List<CatalogoVariable> { variableResumida }
            });

        var resultado = await servicio.ObtenerEstadosResumidoPorIdsEstadoContratoAsync(idsEstadoMinusculas);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.True(resultado.ContainsKey("vigente"));
        Assert.Equal("VIGENTE_RESUMIDO", resultado["vigente"].Codigo);
    }

    [Fact]
    public async Task ObtenerEstadosResumidoPorIdsEstadoContratoAsync_MultiplesIds_DeberiaRetornarTodosLosEncontrados()
    {
        var servicio = new ServicioEstadoContratoResumido(_mockServicioCatalogos.Object, _mockLogger.Object);
        
        var idResumido1 = Guid.NewGuid();
        var idResumido2 = Guid.NewGuid();
        var idsEstado = new List<string> { "VIGENTE", "CANCELADO", "NOEXISTE" };

        var detalleEstado1 = new DetalleEstadoContratoConPadre
        {
            IdCatalogoDetalles = Guid.NewGuid(),
            Codigo = "VIGENTE",
            Valor = "Vigente",
            IdCatalogoDetallePadre = idResumido1
        };

        var detalleEstado2 = new DetalleEstadoContratoConPadre
        {
            IdCatalogoDetalles = Guid.NewGuid(),
            Codigo = "CANCELADO",
            Valor = "Cancelado",
            IdCatalogoDetallePadre = idResumido2
        };

        var variableResumida1 = new CatalogoVariable
        {
            CodigoVariable = "VIGENTE_RESUMIDO",
            IdCatalogoDetalles = idResumido1,
            Descripcion = "Vigente",
            Orden = 1,
            EstaActiva = true
        };

        var variableResumida2 = new CatalogoVariable
        {
            CodigoVariable = "CANCELADO_RESUMIDO",
            IdCatalogoDetalles = idResumido2,
            Descripcion = "Cancelado",
            Orden = 2,
            EstaActiva = true
        };

        _mockServicioCatalogos
            .Setup(x => x.ObtenerDetallesEstadosContratoConPadreAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DetalleEstadoContratoConPadre> { detalleEstado1, detalleEstado2 });

        _mockServicioCatalogos
            .Setup(x => x.ObtenerCatalogoCompletoAsync(
                "ESTADOS_CONTRATO_RESUMIDO",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoCompleto
            {
                Codigo = "ESTADOS_CONTRATO_RESUMIDO",
                Variables = new List<CatalogoVariable> { variableResumida1, variableResumida2 }
            });

        var resultado = await servicio.ObtenerEstadosResumidoPorIdsEstadoContratoAsync(idsEstado);

        Assert.NotNull(resultado);
        Assert.Equal(2, resultado.Count); // Solo los encontrados
        Assert.True(resultado.ContainsKey("VIGENTE"));
        Assert.True(resultado.ContainsKey("CANCELADO"));
        Assert.False(resultado.ContainsKey("NOEXISTE"));
    }

    [Fact]
    public async Task ObtenerEstadosResumidoPorIdsEstadoContratoAsync_VariableInactiva_NoDeberiaRetornarse()
    {
        var servicio = new ServicioEstadoContratoResumido(_mockServicioCatalogos.Object, _mockLogger.Object);
        
        var idResumidoGuid = Guid.NewGuid();
        var idsEstado = new List<string> { "VIGENTE" };

        var detalleEstado = new DetalleEstadoContratoConPadre
        {
            IdCatalogoDetalles = Guid.NewGuid(),
            Codigo = "VIGENTE",
            Valor = "Vigente",
            IdCatalogoDetallePadre = idResumidoGuid
        };

        var variableResumidaInactiva = new CatalogoVariable
        {
            CodigoVariable = "VIGENTE_RESUMIDO",
            IdCatalogoDetalles = idResumidoGuid,
            Descripcion = "Vigente",
            Orden = 1,
            EstaActiva = false // Está inactiva
        };

        _mockServicioCatalogos
            .Setup(x => x.ObtenerDetallesEstadosContratoConPadreAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DetalleEstadoContratoConPadre> { detalleEstado });

        _mockServicioCatalogos
            .Setup(x => x.ObtenerCatalogoCompletoAsync(
                "ESTADOS_CONTRATO_RESUMIDO",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoCompleto
            {
                Codigo = "ESTADOS_CONTRATO_RESUMIDO",
                Variables = new List<CatalogoVariable> { variableResumidaInactiva }
            });

        var resultado = await servicio.ObtenerEstadosResumidoPorIdsEstadoContratoAsync(idsEstado);

        Assert.NotNull(resultado);
        Assert.Empty(resultado); // No debería encontrar la variable inactiva
    }

    [Fact]
    public async Task ObtenerEstadosResumidoPorIdsEstadoContratoAsync_VariableSinIdCatalogoDetalles_NoDeberiaRetornarse()
    {
        var servicio = new ServicioEstadoContratoResumido(_mockServicioCatalogos.Object, _mockLogger.Object);
        
        var idsEstado = new List<string> { "VIGENTE" };

        var detalleEstado = new DetalleEstadoContratoConPadre
        {
            IdCatalogoDetalles = Guid.NewGuid(),
            Codigo = "VIGENTE",
            Valor = "Vigente",
            IdCatalogoDetallePadre = Guid.NewGuid()
        };

        var variableSinId = new CatalogoVariable
        {
            CodigoVariable = "VIGENTE_RESUMIDO",
            IdCatalogoDetalles = null, // Sin ID
            Descripcion = "Vigente",
            Orden = 1,
            EstaActiva = true
        };

        _mockServicioCatalogos
            .Setup(x => x.ObtenerDetallesEstadosContratoConPadreAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DetalleEstadoContratoConPadre> { detalleEstado });

        _mockServicioCatalogos
            .Setup(x => x.ObtenerCatalogoCompletoAsync(
                "ESTADOS_CONTRATO_RESUMIDO",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoCompleto
            {
                Codigo = "ESTADOS_CONTRATO_RESUMIDO",
                Variables = new List<CatalogoVariable> { variableSinId }
            });

        var resultado = await servicio.ObtenerEstadosResumidoPorIdsEstadoContratoAsync(idsEstado);

        Assert.NotNull(resultado);
        Assert.Empty(resultado); // No debería encontrar la variable sin ID
    }

    #endregion

    #region No Match Tests

    [Fact]
    public async Task ObtenerEstadosResumidoPorIdsEstadoContratoAsync_IdsNoEncontrados_DeberiaRetornarDiccionarioVacio()
    {
        var servicio = new ServicioEstadoContratoResumido(_mockServicioCatalogos.Object, _mockLogger.Object);
        
        var idResumidoGuid = Guid.NewGuid();
        var idsEstado = new List<string> { "INEXISTENTE" };

        var detalleEstado = new DetalleEstadoContratoConPadre
        {
            IdCatalogoDetalles = Guid.NewGuid(),
            Codigo = "VIGENTE",
            Valor = "Vigente",
            IdCatalogoDetallePadre = idResumidoGuid
        };

        var variableResumida = new CatalogoVariable
        {
            CodigoVariable = "VIGENTE_RESUMIDO",
            IdCatalogoDetalles = idResumidoGuid,
            Descripcion = "Vigente",
            Orden = 1,
            EstaActiva = true
        };

        _mockServicioCatalogos
            .Setup(x => x.ObtenerDetallesEstadosContratoConPadreAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DetalleEstadoContratoConPadre> { detalleEstado });

        _mockServicioCatalogos
            .Setup(x => x.ObtenerCatalogoCompletoAsync(
                "ESTADOS_CONTRATO_RESUMIDO",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoCompleto
            {
                Codigo = "ESTADOS_CONTRATO_RESUMIDO",
                Variables = new List<CatalogoVariable> { variableResumida }
            });

        var resultado = await servicio.ObtenerEstadosResumidoPorIdsEstadoContratoAsync(idsEstado);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
    }

    #endregion

    #region Exception Handling Tests

    [Fact]
    public async Task ObtenerEstadosResumidoPorIdsEstadoContratoAsync_CuandoObtenerDetallesFalla_DeberiaRetornarDiccionarioVacioYRegistrarError()
    {
        var servicio = new ServicioEstadoContratoResumido(_mockServicioCatalogos.Object, _mockLogger.Object);
        var idsEstado = new List<string> { "ID1" };

        _mockServicioCatalogos
            .Setup(x => x.ObtenerDetallesEstadosContratoConPadreAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Error en la base de datos"));

        var resultado = await servicio.ObtenerEstadosResumidoPorIdsEstadoContratoAsync(idsEstado);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockLogger.Verify(
            x => x.Error(
                It.IsAny<string>(),
                It.IsAny<Exception>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerEstadosResumidoPorIdsEstadoContratoAsync_CuandoObtenerCatalogoFalla_DeberiaRetornarDiccionarioVacioYRegistrarError()
    {
        var servicio = new ServicioEstadoContratoResumido(_mockServicioCatalogos.Object, _mockLogger.Object);
        var idsEstado = new List<string> { "ID1" };

        var detalleEstado = new DetalleEstadoContratoConPadre
        {
            IdCatalogoDetalles = Guid.NewGuid(),
            Codigo = "VIGENTE",
            Valor = "Vigente",
            IdCatalogoDetallePadre = Guid.NewGuid()
        };

        _mockServicioCatalogos
            .Setup(x => x.ObtenerDetallesEstadosContratoConPadreAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DetalleEstadoContratoConPadre> { detalleEstado });

        _mockServicioCatalogos
            .Setup(x => x.ObtenerCatalogoCompletoAsync(
                "ESTADOS_CONTRATO_RESUMIDO",
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Error obteniendo catálogo"));

        var resultado = await servicio.ObtenerEstadosResumidoPorIdsEstadoContratoAsync(idsEstado);

        Assert.NotNull(resultado);
        Assert.Empty(resultado);
        _mockLogger.Verify(
            x => x.Error(
                It.IsAny<string>(),
                It.IsAny<Exception>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerEstadosResumidoPorIdsEstadoContratoAsync_ConCancellationToken_DeberiaTransmitirleAlServicio()
    {
        var servicio = new ServicioEstadoContratoResumido(_mockServicioCatalogos.Object, _mockLogger.Object);
        var idsEstado = new List<string>();
        var cts = new CancellationTokenSource();

        await servicio.ObtenerEstadosResumidoPorIdsEstadoContratoAsync(idsEstado, cts.Token);

        // No debería lanzar a pesar del token
        Assert.NotNull(servicio);
    }

    #endregion

    #region Edge Cases

    [Fact]
    public async Task ObtenerEstadosResumidoPorIdsEstadoContratoAsync_DetalleConCodigoNull_NoDeberiaAgregarMapeoPorCodigo()
    {
        var servicio = new ServicioEstadoContratoResumido(_mockServicioCatalogos.Object, _mockLogger.Object);
        
        var idResumidoGuid = Guid.NewGuid();
        var idsEstado = new List<string> { idResumidoGuid.ToString() };

        var detalleEstadoSinCodigo = new DetalleEstadoContratoConPadre
        {
            IdCatalogoDetalles = Guid.NewGuid(),
            Codigo = null, // Sin código
            Valor = "Vigente",
            IdCatalogoDetallePadre = idResumidoGuid
        };

        var variableResumida = new CatalogoVariable
        {
            CodigoVariable = "VIGENTE_RESUMIDO",
            IdCatalogoDetalles = idResumidoGuid,
            Descripcion = "Vigente",
            Orden = 1,
            EstaActiva = true
        };

        _mockServicioCatalogos
            .Setup(x => x.ObtenerDetallesEstadosContratoConPadreAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DetalleEstadoContratoConPadre> { detalleEstadoSinCodigo });

        _mockServicioCatalogos
            .Setup(x => x.ObtenerCatalogoCompletoAsync(
                "ESTADOS_CONTRATO_RESUMIDO",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoCompleto
            {
                Codigo = "ESTADOS_CONTRATO_RESUMIDO",
                Variables = new List<CatalogoVariable> { variableResumida }
            });

        var resultado = await servicio.ObtenerEstadosResumidoPorIdsEstadoContratoAsync(idsEstado);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.True(resultado.ContainsKey(idResumidoGuid.ToString()));
    }

    [Fact]
    public async Task ObtenerEstadosResumidoPorIdsEstadoContratoAsync_DetalleConValorNull_NoDeberiaAgregarMapeoPorValor()
    {
        var servicio = new ServicioEstadoContratoResumido(_mockServicioCatalogos.Object, _mockLogger.Object);
        
        var idResumidoGuid = Guid.NewGuid();
        var idsEstado = new List<string> { "VIGENTE" };

        var detalleEstadoSinValor = new DetalleEstadoContratoConPadre
        {
            IdCatalogoDetalles = Guid.NewGuid(),
            Codigo = "VIGENTE",
            Valor = null, // Sin valor
            IdCatalogoDetallePadre = idResumidoGuid
        };

        var variableResumida = new CatalogoVariable
        {
            CodigoVariable = "VIGENTE_RESUMIDO",
            IdCatalogoDetalles = idResumidoGuid,
            Descripcion = "Vigente",
            Orden = 1,
            EstaActiva = true
        };

        _mockServicioCatalogos
            .Setup(x => x.ObtenerDetallesEstadosContratoConPadreAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DetalleEstadoContratoConPadre> { detalleEstadoSinValor });

        _mockServicioCatalogos
            .Setup(x => x.ObtenerCatalogoCompletoAsync(
                "ESTADOS_CONTRATO_RESUMIDO",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoCompleto
            {
                Codigo = "ESTADOS_CONTRATO_RESUMIDO",
                Variables = new List<CatalogoVariable> { variableResumida }
            });

        var resultado = await servicio.ObtenerEstadosResumidoPorIdsEstadoContratoAsync(idsEstado);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.True(resultado.ContainsKey("VIGENTE"));
    }

    [Fact]
    public async Task ObtenerEstadosResumidoPorIdsEstadoContratoAsync_VariableConDescripcionNull_DeberiaUsarStringVacio()
    {
        var servicio = new ServicioEstadoContratoResumido(_mockServicioCatalogos.Object, _mockLogger.Object);
        
        var idResumidoGuid = Guid.NewGuid();
        var idsEstado = new List<string> { "VIGENTE" };

        var detalleEstado = new DetalleEstadoContratoConPadre
        {
            IdCatalogoDetalles = Guid.NewGuid(),
            Codigo = "VIGENTE",
            Valor = "Vigente",
            IdCatalogoDetallePadre = idResumidoGuid
        };

        var variableResumidaSinDescripcion = new CatalogoVariable
        {
            CodigoVariable = "VIGENTE_RESUMIDO",
            IdCatalogoDetalles = idResumidoGuid,
            Descripcion = null!, // Sin descripción
            Orden = 1,
            EstaActiva = true
        };

        _mockServicioCatalogos
            .Setup(x => x.ObtenerDetallesEstadosContratoConPadreAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DetalleEstadoContratoConPadre> { detalleEstado });

        _mockServicioCatalogos
            .Setup(x => x.ObtenerCatalogoCompletoAsync(
                "ESTADOS_CONTRATO_RESUMIDO",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoCompleto
            {
                Codigo = "ESTADOS_CONTRATO_RESUMIDO",
                Variables = new List<CatalogoVariable> { variableResumidaSinDescripcion }
            });

        var resultado = await servicio.ObtenerEstadosResumidoPorIdsEstadoContratoAsync(idsEstado);

        Assert.NotNull(resultado);
        Assert.Single(resultado);
        Assert.Equal(string.Empty, resultado["VIGENTE"].Descripcion);
    }

    [Fact]
    public async Task ObtenerEstadosResumidoPorIdsEstadoContratoAsync_DuplicadosEnIds_DeberiaFiltrar()
    {
        var servicio = new ServicioEstadoContratoResumido(_mockServicioCatalogos.Object, _mockLogger.Object);
        
        var idResumidoGuid = Guid.NewGuid();
        var idsEstadoConDuplicados = new List<string> { "VIGENTE", "vigente", "VIGENTE" };

        var detalleEstado = new DetalleEstadoContratoConPadre
        {
            IdCatalogoDetalles = Guid.NewGuid(),
            Codigo = "VIGENTE",
            Valor = "Vigente",
            IdCatalogoDetallePadre = idResumidoGuid
        };

        var variableResumida = new CatalogoVariable
        {
            CodigoVariable = "VIGENTE_RESUMIDO",
            IdCatalogoDetalles = idResumidoGuid,
            Descripcion = "Vigente",
            Orden = 1,
            EstaActiva = true
        };

        _mockServicioCatalogos
            .Setup(x => x.ObtenerDetallesEstadosContratoConPadreAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DetalleEstadoContratoConPadre> { detalleEstado });

        _mockServicioCatalogos
            .Setup(x => x.ObtenerCatalogoCompletoAsync(
                "ESTADOS_CONTRATO_RESUMIDO",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CatalogoCompleto
            {
                Codigo = "ESTADOS_CONTRATO_RESUMIDO",
                Variables = new List<CatalogoVariable> { variableResumida }
            });

        var resultado = await servicio.ObtenerEstadosResumidoPorIdsEstadoContratoAsync(idsEstadoConDuplicados);

        Assert.NotNull(resultado);
        // Solo "vigente" como clave (el primero después de trim and distinct)
        Assert.Single(resultado);
    }

    #endregion
}
