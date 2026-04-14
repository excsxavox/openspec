using Moq;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Constantes;
using SaludSa.Ventas.Core.Incentivo.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarIncentivosMisVentasCobrosAgrupacionDetalleCasoDeUso"/>.
/// </summary>
public class ConsultarIncentivosMisVentasCobrosAgrupacionDetalleCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IParametrizacionIncentivoRepositorio> _mockParametrizacion = new();
    private readonly Mock<IVentaRepositorio> _mockVenta = new();
    private readonly Mock<IClienteRepositorio> _mockCliente = new();
    private readonly Mock<IServicioUsuarios> _mockUsuarios = new();
    private readonly Mock<IServicioCatalogos> _mockCatalogos = new();

    private ConsultarIncentivosMisVentasCobrosAgrupacionDetalleCasoDeUso CrearCasoDeUso() =>
        new(
            _mockParametrizacion.Object,
            _mockVenta.Object,
            _mockCliente.Object,
            _mockUsuarios.Object,
            _mockCatalogos.Object);

    private static string CrearCodigoLineaValido(Guid idParametro) =>
        $"COBROS_AGRUP_{idParametro:N}_MES_ACTUAL";

    private static string CrearCodigoLineaMesesAnteriores(Guid idParametro) =>
        $"COBROS_AGRUP_{idParametro:N}_MESES_ANTERIORES";

    private void ConfigurarParametrizacionAgrupacion(Guid idCompaniaVentas, Guid idParametroAgrupacion)
    {
        var filaAgrupacion = new ParametroIncentivoDto
        {
            Id = idParametroAgrupacion,
            Tipo = IncentivosPorAgenciaParametrizacionConstantes.TipoParametroIncentivoAgrupacion,
            TipoParametro = IncentivosPorAgenciaParametrizacionConstantes.TipoParametroAgrupacionPorProducto,
            Parametro = "100",
            Descripcion = "Agrupación prueba",
            Valor = "ProductoTest"
        };

        _mockParametrizacion
            .Setup(p => p.ObtenerParametrosPorCodigoIncentivoAsync(
                IncentivosPorAgenciaParametrizacionConstantes.CodigoIncentivo,
                idCompaniaVentas,
                It.IsAny<DateOnly>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ParametroIncentivoDto> { filaAgrupacion });

        _mockParametrizacion
            .Setup(p => p.ObtenerParametrosPorCompaniaTiposParametroYRangoVigenciaAsync(
                idCompaniaVentas,
                It.IsAny<IReadOnlyCollection<string>>(),
                It.IsAny<DateOnly>(),
                It.IsAny<DateOnly>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ParametroIncentivoDto>());
    }

    /// <summary>
    /// El constructor rechaza parametrización nula.
    /// </summary>
    [Fact]
    public void Constructor_ConParametrizacionNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIncentivosMisVentasCobrosAgrupacionDetalleCasoDeUso(
                null!,
                _mockVenta.Object,
                _mockCliente.Object,
                _mockUsuarios.Object,
                _mockCatalogos.Object));
        Assert.Equal("parametrizacionIncentivoRepositorio", ex.ParamName);
    }

    /// <summary>
    /// El constructor rechaza repositorio de ventas nulo.
    /// </summary>
    [Fact]
    public void Constructor_ConVentaRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIncentivosMisVentasCobrosAgrupacionDetalleCasoDeUso(
                _mockParametrizacion.Object,
                null!,
                _mockCliente.Object,
                _mockUsuarios.Object,
                _mockCatalogos.Object));
        Assert.Equal("ventaRepositorio", ex.ParamName);
    }

    /// <summary>
    /// El constructor rechaza repositorio de clientes nulo.
    /// </summary>
    [Fact]
    public void Constructor_ConClienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIncentivosMisVentasCobrosAgrupacionDetalleCasoDeUso(
                _mockParametrizacion.Object,
                _mockVenta.Object,
                null!,
                _mockUsuarios.Object,
                _mockCatalogos.Object));
        Assert.Equal("clienteRepositorio", ex.ParamName);
    }

    /// <summary>
    /// El constructor rechaza servicio de usuarios nulo.
    /// </summary>
    [Fact]
    public void Constructor_ConServicioUsuariosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIncentivosMisVentasCobrosAgrupacionDetalleCasoDeUso(
                _mockParametrizacion.Object,
                _mockVenta.Object,
                _mockCliente.Object,
                null!,
                _mockCatalogos.Object));
        Assert.Equal("servicioUsuarios", ex.ParamName);
    }

    /// <summary>
    /// El constructor rechaza servicio de catálogos nulo.
    /// </summary>
    [Fact]
    public void Constructor_ConServicioCatalogosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarIncentivosMisVentasCobrosAgrupacionDetalleCasoDeUso(
                _mockParametrizacion.Object,
                _mockVenta.Object,
                _mockCliente.Object,
                _mockUsuarios.Object,
                null!));
        Assert.Equal("servicioCatalogos", ex.ParamName);
    }

    /// <summary>
    /// La salida de incentivos por agencia es obligatoria.
    /// </summary>
    [Fact]
    public async Task EjecutarConSalidaIncentivosPorAgenciaAsync_ConSalidaNull_DeberiaLanzarArgumentNullException()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            CrearCasoDeUso().EjecutarConSalidaIncentivosPorAgenciaAsync(
                null!,
                new ConsultarIncentivosPorAgenciaSolicitudDto(),
                CrearCodigoLineaValido(Guid.NewGuid()),
                "2024-06",
                1,
                10,
                CancellationToken.None));
    }

    /// <summary>
    /// La solicitud de incentivos por agencia es obligatoria.
    /// </summary>
    [Fact]
    public async Task EjecutarConSalidaIncentivosPorAgenciaAsync_ConSolicitudNull_DeberiaLanzarArgumentNullException()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            CrearCasoDeUso().EjecutarConSalidaIncentivosPorAgenciaAsync(
                new ConsultarIncentivosPorAgenciaConsultaSalidaDto(),
                null!,
                CrearCodigoLineaValido(Guid.NewGuid()),
                "2024-06",
                1,
                10,
                CancellationToken.None));
    }

    /// <summary>
    /// La página debe ser al menos 1.
    /// </summary>
    [Fact]
    public async Task EjecutarConSalidaIncentivosPorAgenciaAsync_ConPaginaInvalida_DeberiaLanzarArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            CrearCasoDeUso().EjecutarConSalidaIncentivosPorAgenciaAsync(
                new ConsultarIncentivosPorAgenciaConsultaSalidaDto(),
                new ConsultarIncentivosPorAgenciaSolicitudDto(),
                CrearCodigoLineaValido(Guid.NewGuid()),
                "2024-06",
                0,
                10,
                CancellationToken.None));
    }

    /// <summary>
    /// El código de línea debe seguir el prefijo y sufijos esperados.
    /// </summary>
    [Fact]
    public async Task EjecutarConSalidaIncentivosPorAgenciaAsync_ConCodigoLineaInvalido_DeberiaLanzarArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            CrearCasoDeUso().EjecutarConSalidaIncentivosPorAgenciaAsync(
                new ConsultarIncentivosPorAgenciaConsultaSalidaDto(),
                new ConsultarIncentivosPorAgenciaSolicitudDto(),
                "LINEA_INVALIDA",
                "2024-06",
                1,
                10,
                CancellationToken.None));
    }

    /// <summary>
    /// La clave de mes debe ser <c>yyyy-MM</c>.
    /// </summary>
    [Fact]
    public async Task EjecutarConSalidaIncentivosPorAgenciaAsync_ConClaveMesInvalida_DeberiaLanzarArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            CrearCasoDeUso().EjecutarConSalidaIncentivosPorAgenciaAsync(
                new ConsultarIncentivosPorAgenciaConsultaSalidaDto(),
                new ConsultarIncentivosPorAgenciaSolicitudDto(),
                CrearCodigoLineaValido(Guid.NewGuid()),
                "06-2024",
                1,
                10,
                CancellationToken.None));
    }

    /// <summary>
    /// Sin fecha fin en la solicitud se devuelve detalle vacío.
    /// </summary>
    [Fact]
    public async Task EjecutarConSalidaIncentivosPorAgenciaAsync_SinFechaFin_DeberiaRetornarVacio()
    {
        var resultado = await CrearCasoDeUso().EjecutarConSalidaIncentivosPorAgenciaAsync(
            new ConsultarIncentivosPorAgenciaConsultaSalidaDto(),
            new ConsultarIncentivosPorAgenciaSolicitudDto { FechaFin = null },
            CrearCodigoLineaValido(Guid.NewGuid()),
            "2024-06",
            1,
            10,
            CancellationToken.None);

        Assert.Empty(resultado.Datos);
        Assert.Equal(0, resultado.Paginado.TotalRegistros);
    }

    /// <summary>
    /// Sin compañía de ventas resuelta se devuelve detalle vacío.
    /// </summary>
    [Fact]
    public async Task EjecutarConSalidaIncentivosPorAgenciaAsync_SinIdCompaniaVentas_DeberiaRetornarVacio()
    {
        var resultado = await CrearCasoDeUso().EjecutarConSalidaIncentivosPorAgenciaAsync(
            new ConsultarIncentivosPorAgenciaConsultaSalidaDto(),
            new ConsultarIncentivosPorAgenciaSolicitudDto
            {
                FechaFin = new DateTime(2024, 6, 15, 0, 0, 0, DateTimeKind.Utc)
            },
            CrearCodigoLineaValido(Guid.NewGuid()),
            "2024-06",
            1,
            10,
            CancellationToken.None);

        Assert.Empty(resultado.Datos);
    }

    /// <summary>
    /// El tamaño de página debe ser al menos 1.
    /// </summary>
    [Fact]
    public async Task EjecutarConSalidaIncentivosPorAgenciaAsync_ConTamanoPaginaInvalido_DeberiaLanzarArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            CrearCasoDeUso().EjecutarConSalidaIncentivosPorAgenciaAsync(
                new ConsultarIncentivosPorAgenciaConsultaSalidaDto(),
                new ConsultarIncentivosPorAgenciaSolicitudDto(),
                CrearCodigoLineaValido(Guid.NewGuid()),
                "2024-06",
                1,
                0,
                CancellationToken.None));
    }

    /// <summary>
    /// Si la parametrización no incluye el identificador de agrupación del código de línea, se lanza error de operación.
    /// </summary>
    [Fact]
    public async Task EjecutarConSalidaIncentivosPorAgenciaAsync_SinParametroAgrupacionVigente_DeberiaLanzarInvalidOperationException()
    {
        var idCompania = Guid.NewGuid();
        var idEnCodigo = Guid.NewGuid();
        _mockParametrizacion
            .Setup(p => p.ObtenerParametrosPorCodigoIncentivoAsync(
                It.IsAny<string>(),
                It.IsAny<Guid?>(),
                It.IsAny<DateOnly>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ParametroIncentivoDto>());
        _mockParametrizacion
            .Setup(p => p.ObtenerParametrosPorCompaniaTiposParametroYRangoVigenciaAsync(
                It.IsAny<Guid>(),
                It.IsAny<IReadOnlyCollection<string>>(),
                It.IsAny<DateOnly>(),
                It.IsAny<DateOnly>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ParametroIncentivoDto>());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            CrearCasoDeUso().EjecutarConSalidaIncentivosPorAgenciaAsync(
                new ConsultarIncentivosPorAgenciaConsultaSalidaDto(),
                new ConsultarIncentivosPorAgenciaSolicitudDto
                {
                    IdCompania = idCompania.ToString(),
                    FechaInicio = new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc),
                    FechaFin = new DateTime(2024, 6, 30, 0, 0, 0, DateTimeKind.Utc)
                },
                CrearCodigoLineaValido(idEnCodigo),
                "2024-06",
                1,
                10,
                CancellationToken.None));
    }

    /// <summary>
    /// Con parametrización válida y precarga CUB vacía, el detalle paginado queda sin filas.
    /// </summary>
    [Fact]
    public async Task EjecutarConSalidaIncentivosPorAgenciaAsync_ConPrecargaCubVacia_DeberiaRetornarDetalleVacio()
    {
        var idCompania = Guid.NewGuid();
        var idParam = Guid.NewGuid();
        ConfigurarParametrizacionAgrupacion(idCompania, idParam);

        var salida = new ConsultarIncentivosPorAgenciaConsultaSalidaDto
        {
            VentasPrimeraCuotaCubPorPeriodo = new List<VentasPrimeraCuotaCubMesRespuestaDto>()
        };

        var resultado = await CrearCasoDeUso().EjecutarConSalidaIncentivosPorAgenciaAsync(
            salida,
            new ConsultarIncentivosPorAgenciaSolicitudDto
            {
                IdCompania = idCompania.ToString(),
                FechaInicio = new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc),
                FechaFin = new DateTime(2024, 6, 30, 0, 0, 0, DateTimeKind.Utc)
            },
            CrearCodigoLineaValido(idParam),
            "2024-06",
            1,
            10,
            CancellationToken.None);

        Assert.Empty(resultado.Datos);
        Assert.Equal(0, resultado.Paginado.TotalRegistros);
    }

    /// <summary>
    /// El sufijo <c>_MESES_ANTERIORES</c> es un código de línea válido cuando existe parametrización.
    /// </summary>
    [Fact]
    public async Task EjecutarConSalidaIncentivosPorAgenciaAsync_ConSufijoMesesAnterioresYPrecargaVacia_DeberiaRetornarVacio()
    {
        var idCompania = Guid.NewGuid();
        var idParam = Guid.NewGuid();
        ConfigurarParametrizacionAgrupacion(idCompania, idParam);

        var resultado = await CrearCasoDeUso().EjecutarConSalidaIncentivosPorAgenciaAsync(
            new ConsultarIncentivosPorAgenciaConsultaSalidaDto(),
            new ConsultarIncentivosPorAgenciaSolicitudDto
            {
                IdCompania = idCompania.ToString(),
                FechaInicio = new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc),
                FechaFin = new DateTime(2024, 6, 30, 0, 0, 0, DateTimeKind.Utc)
            },
            CrearCodigoLineaMesesAnteriores(idParam),
            "2024-06",
            1,
            10,
            CancellationToken.None);

        Assert.Empty(resultado.Datos);
    }
}
