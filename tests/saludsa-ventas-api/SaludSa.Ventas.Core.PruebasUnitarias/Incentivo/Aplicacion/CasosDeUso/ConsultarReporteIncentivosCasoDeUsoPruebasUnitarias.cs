using Moq;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Incentivo.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarReporteIncentivosCasoDeUso"/>.
/// </summary>
public class ConsultarReporteIncentivosCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IObtenerResumenIncentivosOrquestadoCasoDeUso> _mockOrquestador;
    private readonly Mock<IServicioUsuarios> _mockServicioUsuarios;
    private readonly Mock<IObtenerNombrePerfilPorUsuario> _mockObtenerNombrePerfil;
    private readonly ConsultarReporteIncentivosCasoDeUso _casoDeUso;

    public ConsultarReporteIncentivosCasoDeUsoPruebasUnitarias()
    {
        _mockOrquestador = new Mock<IObtenerResumenIncentivosOrquestadoCasoDeUso>();
        _mockServicioUsuarios = new Mock<IServicioUsuarios>();
        _mockObtenerNombrePerfil = new Mock<IObtenerNombrePerfilPorUsuario>();
        _casoDeUso = new ConsultarReporteIncentivosCasoDeUso(
            _mockOrquestador.Object,
            _mockServicioUsuarios.Object,
            _mockObtenerNombrePerfil.Object);
    }

    [Fact]
    public void Constructor_ConOrquestadorNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarReporteIncentivosCasoDeUso(
                null!,
                _mockServicioUsuarios.Object,
                _mockObtenerNombrePerfil.Object));
        Assert.Equal("orquestador", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioUsuariosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarReporteIncentivosCasoDeUso(
                _mockOrquestador.Object,
                null!,
                _mockObtenerNombrePerfil.Object));
        Assert.Equal("servicioUsuarios", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConObtenerNombrePerfilPorUsuarioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarReporteIncentivosCasoDeUso(
                _mockOrquestador.Object,
                _mockServicioUsuarios.Object,
                null!));
        Assert.Equal("obtenerNombrePerfilPorUsuario", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConContextoNull_DeberiaLanzarArgumentNullException()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            _casoDeUso.EjecutarAsync("compania", "codigo", null!, CancellationToken.None));
    }

    [Fact]
    public async Task EjecutarAsync_ConOrquestadorQueRetornaListaVacia_DeberiaRetornarRespuestaSinRegistros()
    {
        _mockOrquestador
            .Setup(o => o.EjecutarAsync(It.IsAny<ResumenIncentivosOrquestadoRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<IReadOnlyDictionary<string, object?>>());

        var contexto = new ContextoReporteIncentivosDto();
        var resultado = await _casoDeUso.EjecutarAsync(
            Guid.NewGuid().ToString(),
            "INC01",
            contexto,
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.Datos);
        Assert.Empty(resultado.Datos);
        Assert.False(resultado.EsPaginada);
    }

    [Fact]
    public async Task EjecutarAsync_ConUnRegistroYEnriquecimiento_DeberiaIncluirNombreVendedorYNombrePerfil()
    {
        var idVendedor = Guid.NewGuid();
        var idLugar = Guid.NewGuid();
        var listaOrquestador = new List<IReadOnlyDictionary<string, object?>>
        {
            new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["idVendedor"] = idVendedor,
                ["idLugaresConcatenados"] = idLugar.ToString()
            }
        };

        _mockOrquestador
            .Setup(o => o.EjecutarAsync(It.IsAny<ResumenIncentivosOrquestadoRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(listaOrquestador);

        _mockServicioUsuarios
            .Setup(s => s.ObtenerInformacionUsuariosAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<Guid?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, (string? NombreCompleto, string? NumeroIdentificacion, string? Usuario)>
            {
                [idVendedor] = ("Juan Pérez", "1234567890", "jperez")
            });

        _mockServicioUsuarios
            .Setup(s => s.ObtenerNombresLugaresAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<Guid?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, string> { [idLugar] = "Sucursal Norte" });

        _mockObtenerNombrePerfil
            .Setup(p => p.ObtenerNombrePerfilAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("Asesor Comercial");

        var contexto = new ContextoReporteIncentivosDto();
        var idCompania = Guid.NewGuid();
        var resultado = await _casoDeUso.EjecutarAsync(
            idCompania.ToString(),
            "INC01",
            contexto,
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Single(resultado.Datos);
        var fila = resultado.Datos![0];
        Assert.True(fila.ContainsKey("nombreVendedor"));
        Assert.Equal("Juan Pérez", fila["nombreVendedor"]);
        Assert.True(fila.ContainsKey("nombrePerfil"));
        Assert.Equal("Asesor Comercial", fila["nombrePerfil"]);
        Assert.True(fila.ContainsKey("nombresLugaresConcatenados"));
        Assert.Equal("Sucursal Norte", fila["nombresLugaresConcatenados"]);
    }

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_DeberiaRetornarRespuestaPaginada()
    {
        var idVendedor = Guid.NewGuid();
        var listaOrquestador = Enumerable.Range(0, 10)
            .Select(_ => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["idVendedor"] = idVendedor,
                ["idLugaresConcatenados"] = (string?)null
            })
            .ToList();

        _mockOrquestador
            .Setup(o => o.EjecutarAsync(It.IsAny<ResumenIncentivosOrquestadoRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(listaOrquestador);

        _mockServicioUsuarios
            .Setup(s => s.ObtenerInformacionUsuariosAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, (string?, string?, string?)>());
        _mockServicioUsuarios
            .Setup(s => s.ObtenerNombresLugaresAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, string>());
        _mockObtenerNombrePerfil
            .Setup(p => p.ObtenerNombrePerfilAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        var contexto = new ContextoReporteIncentivosDto { Pagina = 2, TamanoPagina = 3 };
        var resultado = await _casoDeUso.EjecutarAsync(
            Guid.NewGuid().ToString(),
            "INC01",
            contexto,
            CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.True(resultado.EsPaginada);
        Assert.Equal(3, resultado.Datos!.Count);
        Assert.Equal(10, resultado.TotalRegistros);
        Assert.Equal(2, resultado.Pagina);
        Assert.Equal(3, resultado.TamanoPagina);
    }
}
