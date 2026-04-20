using Moq;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarResumenIncentivosVentasMensualCasoDeUso"/>.
/// </summary>
public class ConsultarResumenIncentivosVentasMensualCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IObtenerAgregacionResumenIncentivosVentasMensualPort> _mockAgregacion = new();
    private readonly Mock<IServicioUsuarios> _mockUsuarios = new();
    private readonly Mock<IObtenerNombresPerfilesPorIds> _mockNombresPerfiles = new();
    private readonly Mock<IParametrizacionIncentivoRepositorio> _mockParametrizacion = new();
    private readonly Mock<ICalcularIncentivoReglaCliente> _mockMotorReglas = new();

    private ConsultarResumenIncentivosVentasMensualCasoDeUso CrearCasoDeUso() =>
        new(
            _mockAgregacion.Object,
            _mockUsuarios.Object,
            _mockNombresPerfiles.Object,
            _mockParametrizacion.Object,
            _mockMotorReglas.Object);

    private static ConsultarResumenIncentivosVentasMensualSolicitudDto CrearSolicitudMarzo2024() =>
        new()
        {
            IdCompania = Guid.NewGuid().ToString(),
            CodigoPerfil = "PERFIL-1",
            FechaInicio = new DateTime(2024, 3, 1, 0, 0, 0, DateTimeKind.Utc),
            FechaFin = new DateTime(2024, 3, 31, 0, 0, 0, DateTimeKind.Utc),
            Perfiles =
            [
                new PerfilIncentivoExportacionEntrada
                {
                    IdPerfil = Guid.Parse("3fa85f64-5717-4562-b3fc-2c963f66afa6"),
                    CodigoPerfil = "VENDEDOR"
                }
            ]
        };

    /// <summary>
    /// El constructor rechaza puerto de agregación nulo.
    /// </summary>
    [Fact]
    public void Constructor_ConAgregacionPortNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarResumenIncentivosVentasMensualCasoDeUso(
                null!,
                _mockUsuarios.Object,
                _mockNombresPerfiles.Object,
                _mockParametrizacion.Object,
                _mockMotorReglas.Object));
        Assert.Equal("agregacionPort", ex.ParamName);
    }

    /// <summary>
    /// El constructor rechaza servicio de usuarios nulo.
    /// </summary>
    [Fact]
    public void Constructor_ConServicioUsuariosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarResumenIncentivosVentasMensualCasoDeUso(
                _mockAgregacion.Object,
                null!,
                _mockNombresPerfiles.Object,
                _mockParametrizacion.Object,
                _mockMotorReglas.Object));
        Assert.Equal("servicioUsuarios", ex.ParamName);
    }

    /// <summary>
    /// El constructor rechaza obtención batch de nombres de perfil nula.
    /// </summary>
    [Fact]
    public void Constructor_ConObtenerNombresPerfilesPorIdsNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarResumenIncentivosVentasMensualCasoDeUso(
                _mockAgregacion.Object,
                _mockUsuarios.Object,
                null!,
                _mockParametrizacion.Object,
                _mockMotorReglas.Object));
        Assert.Equal("obtenerNombresPerfilesPorIds", ex.ParamName);
    }

    /// <summary>
    /// El constructor rechaza repositorio de parametrización nulo.
    /// </summary>
    [Fact]
    public void Constructor_ConParametrizacionNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarResumenIncentivosVentasMensualCasoDeUso(
                _mockAgregacion.Object,
                _mockUsuarios.Object,
                _mockNombresPerfiles.Object,
                null!,
                _mockMotorReglas.Object));
        Assert.Equal("parametrizacionIncentivoRepositorio", ex.ParamName);
    }

    /// <summary>
    /// El constructor rechaza cliente del motor de reglas nulo.
    /// </summary>
    [Fact]
    public void Constructor_ConCalcularIncentivoReglaClienteNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarResumenIncentivosVentasMensualCasoDeUso(
                _mockAgregacion.Object,
                _mockUsuarios.Object,
                _mockNombresPerfiles.Object,
                _mockParametrizacion.Object,
                null!));
        Assert.Equal("calcularIncentivoReglaCliente", ex.ParamName);
    }

    /// <summary>
    /// La solicitud no puede ser nula.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConSolicitudNull_DeberiaLanzarArgumentNullException()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => CrearCasoDeUso().EjecutarAsync(null!));
    }

    /// <summary>
    /// Si el informe pide GERENTE y no hay perfil gerente en la lista, se rechaza la solicitud.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_CodigoGerenteSinPerfilGerente_DeberiaLanzarValidacionDominioException()
    {
        var solicitud = CrearSolicitudMarzo2024();
        solicitud.CodigoPerfil = "GERENTE";
        solicitud.Perfiles =
        [
            new PerfilIncentivoExportacionEntrada
            {
                IdPerfil = Guid.Parse("3fa85f64-5717-4562-b3fc-2c963f66afa6"),
                CodigoPerfil = "VENDEDOR"
            }
        ];

        await Assert.ThrowsAsync<ValidacionDominioException>(() => CrearCasoDeUso().EjecutarAsync(solicitud));
    }

    /// <summary>
    /// El código de perfil del informe es obligatorio.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinCodigoPerfil_DeberiaLanzarValidacionDominioException()
    {
        var solicitud = CrearSolicitudMarzo2024();
        solicitud.CodigoPerfil = "  ";

        await Assert.ThrowsAsync<ValidacionDominioException>(() => CrearCasoDeUso().EjecutarAsync(solicitud));
    }

    /// <summary>
    /// El identificador de compañía debe ser un GUID válido.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConIdCompaniaInvalido_DeberiaLanzarValidacionDominioException()
    {
        var solicitud = CrearSolicitudMarzo2024();
        solicitud.IdCompania = "no-es-un-guid";

        await Assert.ThrowsAsync<ValidacionDominioException>(() => CrearCasoDeUso().EjecutarAsync(solicitud));
    }

    /// <summary>
    /// Las fechas deben representar un único mes calendario completo.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConRangoMesInvalido_DeberiaLanzarValidacionDominioException()
    {
        var solicitud = CrearSolicitudMarzo2024();
        solicitud.FechaFin = solicitud.FechaInicio.AddDays(5);

        await Assert.ThrowsAsync<ValidacionDominioException>(() => CrearCasoDeUso().EjecutarAsync(solicitud));
    }

    /// <summary>
    /// Sin parametrización vigente no se puede armar el informe.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_SinParametrizacion_DeberiaLanzarValidacionDominioException()
    {
        var solicitud = CrearSolicitudMarzo2024();
        _mockParametrizacion
            .Setup(p => p.ObtenerPorCodigoAsync(
                It.IsAny<string>(),
                It.IsAny<Guid>(),
                It.IsAny<DateOnly>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((ParametrizacionIncentivoDto?)null);

        await Assert.ThrowsAsync<ValidacionDominioException>(() => CrearCasoDeUso().EjecutarAsync(solicitud));
    }

    /// <summary>
    /// Si se filtra por lugares y la expansión no devuelve IDs, la respuesta es vacía sin consultar parametrización completa del flujo principal.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConLugaresSinExpansion_DeberiaRetornarRespuestaVacia()
    {
        var solicitud = CrearSolicitudMarzo2024();
        solicitud.Lugar = new List<Guid> { Guid.NewGuid() };

        _mockUsuarios
            .Setup(u => u.ObtenerIdsLugaresExpandidosConHijosAsync(
                It.IsAny<Guid>(),
                It.IsAny<IReadOnlyList<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Guid>());

        var resultado = await CrearCasoDeUso().EjecutarAsync(solicitud);

        Assert.Empty(resultado.Datos);
        _mockParametrizacion.Verify(
            p => p.ObtenerPorCodigoAsync(
                It.IsAny<string>(),
                It.IsAny<Guid>(),
                It.IsAny<DateOnly>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    /// <summary>
    /// Con parametrización mínima y agregación vacía se obtiene informe sin filas.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConParametrizacionYAgregacionVacias_DeberiaRetornarListaVacia()
    {
        var solicitud = CrearSolicitudMarzo2024();
        _mockParametrizacion
            .Setup(p => p.ObtenerPorCodigoAsync(
                It.IsAny<string>(),
                It.IsAny<Guid>(),
                It.IsAny<DateOnly>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ParametrizacionIncentivoDto
            {
                IdIncentivo = Guid.NewGuid(),
                Parametros = new List<ParametroIncentivoDto>()
            });

        _mockParametrizacion
            .Setup(p => p.ObtenerParametrosPorCompaniaTiposParametroYRangoVigenciaAsync(
                It.IsAny<Guid>(),
                It.IsAny<IReadOnlyCollection<string>>(),
                It.IsAny<DateOnly>(),
                It.IsAny<DateOnly>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ParametroIncentivoDto>());

        _mockAgregacion
            .Setup(a => a.ObtenerFilasAgregadasAsync(
                It.IsAny<ConsultarResumenIncentivosVentasMensualContextoAgregacionDto>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ResumenIncentivosVentasMensualFilaAgregadaDto>());

        var resultado = await CrearCasoDeUso().EjecutarAsync(solicitud);

        Assert.Empty(resultado.Datos);
        Assert.False(resultado.EsPaginada);
    }

    /// <summary>
    /// Con paginación solicitada, la respuesta conserva metadatos de página.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarRespuestaPaginada()
    {
        var solicitud = CrearSolicitudMarzo2024();
        solicitud.Pagina = 1;
        solicitud.TamanoPagina = 5;

        _mockParametrizacion
            .Setup(p => p.ObtenerPorCodigoAsync(
                It.IsAny<string>(),
                It.IsAny<Guid>(),
                It.IsAny<DateOnly>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ParametrizacionIncentivoDto
            {
                IdIncentivo = Guid.NewGuid(),
                Parametros = new List<ParametroIncentivoDto>()
            });

        _mockParametrizacion
            .Setup(p => p.ObtenerParametrosPorCompaniaTiposParametroYRangoVigenciaAsync(
                It.IsAny<Guid>(),
                It.IsAny<IReadOnlyCollection<string>>(),
                It.IsAny<DateOnly>(),
                It.IsAny<DateOnly>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ParametroIncentivoDto>());

        _mockAgregacion
            .Setup(a => a.ObtenerFilasAgregadasAsync(
                It.IsAny<ConsultarResumenIncentivosVentasMensualContextoAgregacionDto>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ResumenIncentivosVentasMensualFilaAgregadaDto>());

        var resultado = await CrearCasoDeUso().EjecutarAsync(solicitud);

        Assert.True(resultado.EsPaginada);
        Assert.Equal(1, resultado.Pagina);
        Assert.Equal(5, resultado.TamanoPagina);
        Assert.Equal(0, resultado.TotalRegistros);
    }
}
