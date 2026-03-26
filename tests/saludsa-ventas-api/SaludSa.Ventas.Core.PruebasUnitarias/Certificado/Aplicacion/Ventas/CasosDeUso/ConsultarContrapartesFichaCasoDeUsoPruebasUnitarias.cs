using Moq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using Xunit;
using Venta = SaludSa.Ventas.Core.Certificado.Entidades.Venta;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarContrapartesFichaCasoDeUso"/>.
/// </summary>
public class ConsultarContrapartesFichaCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IVentaRepositorio> _mockVentaRepositorio;
    private readonly Mock<IObtenerFichaVentaClienteCasoDeUso> _mockObtenerFichaVentaCliente;
    private readonly Mock<IServicioCatalogos> _mockServicioCatalogos;

    public ConsultarContrapartesFichaCasoDeUsoPruebasUnitarias()
    {
        _mockVentaRepositorio = new Mock<IVentaRepositorio>();
        _mockObtenerFichaVentaCliente = new Mock<IObtenerFichaVentaClienteCasoDeUso>();
        _mockServicioCatalogos = new Mock<IServicioCatalogos>();
    }

    private static ConsultarContrapartesFichaCasoDeUso CrearCasoDeUso(
        IVentaRepositorio ventaRepositorio,
        IObtenerFichaVentaClienteCasoDeUso obtenerFichaVentaCliente,
        IServicioCatalogos servicioCatalogos) =>
        new ConsultarContrapartesFichaCasoDeUso(
            ventaRepositorio,
            obtenerFichaVentaCliente,
            servicioCatalogos);

    #region Constructor

    [Fact]
    public void Constructor_ConVentaRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearCasoDeUso(
                null!,
                _mockObtenerFichaVentaCliente.Object,
                _mockServicioCatalogos.Object));
        Assert.Equal("ventaRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConObtenerFichaVentaClienteNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearCasoDeUso(
                _mockVentaRepositorio.Object,
                null!,
                _mockServicioCatalogos.Object));
        Assert.Equal("obtenerFichaVentaCliente", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConServicioCatalogosNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            CrearCasoDeUso(
                _mockVentaRepositorio.Object,
                _mockObtenerFichaVentaCliente.Object,
                null!));
        Assert.Equal("servicioCatalogos", ex.ParamName);
    }

    #endregion

    #region EjecutarAsync - Validaciones

    [Fact]
    public async Task EjecutarAsync_ConIdClienteVacio_DeberiaRetornarRespuestaVacia()
    {
        var casoDeUso = CrearCasoDeUso(
            _mockVentaRepositorio.Object,
            _mockObtenerFichaVentaCliente.Object,
            _mockServicioCatalogos.Object);

        var request = new ConsultarContrapartesFichaRequest
        {
            IdCliente = Guid.Empty,
            Rol = "titular",
            IdVenta = null
        };

        var resultado = await casoDeUso.EjecutarAsync(request, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Null(resultado.Contratante);
        Assert.NotNull(resultado.Titulares);
        Assert.Empty(resultado.Titulares);
        _mockVentaRepositorio.Verify(
            r => r.ConsultarTodosAsync(It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_ConRolVacio_DeberiaRetornarRespuestaVacia()
    {
        _mockServicioCatalogos
            .Setup(s => s.ObtenerValoresEstadoParaFiltroAsync(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { "1" });
        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta>());

        var casoDeUso = CrearCasoDeUso(
            _mockVentaRepositorio.Object,
            _mockObtenerFichaVentaCliente.Object,
            _mockServicioCatalogos.Object);

        var request = new ConsultarContrapartesFichaRequest
        {
            IdCliente = Guid.NewGuid(),
            Rol = "",
            IdVenta = null
        };

        var resultado = await casoDeUso.EjecutarAsync(request, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Null(resultado.Contratante);
        Assert.NotNull(resultado.Titulares);
        Assert.Empty(resultado.Titulares);
    }

    [Fact]
    public async Task EjecutarAsync_ConRolInvalido_DeberiaRetornarRespuestaVacia()
    {
        var idCliente = Guid.NewGuid();
        var venta = new Venta
        {
            IdVentas = Guid.NewGuid(),
            IdClienteTipoTitular = idCliente,
            IdClienteTipoContratante = Guid.NewGuid(),
            FechaVenta = DateTime.UtcNow
        };
        _mockServicioCatalogos
            .Setup(s => s.ObtenerValoresEstadoParaFiltroAsync(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { "1" });
        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta> { venta });

        var casoDeUso = CrearCasoDeUso(
            _mockVentaRepositorio.Object,
            _mockObtenerFichaVentaCliente.Object,
            _mockServicioCatalogos.Object);

        var request = new ConsultarContrapartesFichaRequest
        {
            IdCliente = idCliente,
            Rol = "otro",
            IdVenta = null
        };

        var resultado = await casoDeUso.EjecutarAsync(request, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Null(resultado.Contratante);
        Assert.NotNull(resultado.Titulares);
        Assert.Empty(resultado.Titulares);
    }

    [Fact]
    public async Task EjecutarAsync_SinVentasCompletadas_DeberiaRetornarRespuestaVacia()
    {
        _mockServicioCatalogos
            .Setup(s => s.ObtenerValoresEstadoParaFiltroAsync(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { "1" });
        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta>());

        var casoDeUso = CrearCasoDeUso(
            _mockVentaRepositorio.Object,
            _mockObtenerFichaVentaCliente.Object,
            _mockServicioCatalogos.Object);

        var request = new ConsultarContrapartesFichaRequest
        {
            IdCliente = Guid.NewGuid(),
            Rol = "titular",
            IdVenta = null
        };

        var resultado = await casoDeUso.EjecutarAsync(request, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Null(resultado.Contratante);
        Assert.NotNull(resultado.Titulares);
        Assert.Empty(resultado.Titulares);
    }

    #endregion

    #region EjecutarAsync - Rol Titular

    [Fact]
    public async Task EjecutarAsync_RolTitularConIdVenta_DeberiaRetornarContratante()
    {
        var idCliente = Guid.NewGuid();
        var idContratante = Guid.NewGuid();
        var idVenta = Guid.NewGuid();
        var venta = new Venta
        {
            IdVentas = idVenta,
            IdClienteTipoTitular = idCliente,
            IdClienteTipoContratante = idContratante,
            FechaVenta = DateTime.UtcNow
        };
        var infoContratante = new InformacionIntervinienteBaseDto { NombresApellidos = "Contratante Test" };

        _mockServicioCatalogos
            .Setup(s => s.ObtenerValoresEstadoParaFiltroAsync(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { "1" });
        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta> { venta });
        _mockObtenerFichaVentaCliente
            .Setup(s => s.EjecutarAsync(idContratante, idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync((null, infoContratante, null, null));

        var casoDeUso = CrearCasoDeUso(
            _mockVentaRepositorio.Object,
            _mockObtenerFichaVentaCliente.Object,
            _mockServicioCatalogos.Object);

        var request = new ConsultarContrapartesFichaRequest
        {
            IdCliente = idCliente,
            Rol = "titular",
            IdVenta = idVenta
        };

        var resultado = await casoDeUso.EjecutarAsync(request, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.NotNull(resultado.Contratante);
        Assert.Equal(idContratante, resultado.Contratante.IdCliente);
        Assert.Same(infoContratante, resultado.Contratante.Info);
        Assert.NotNull(resultado.Titulares);
        Assert.Empty(resultado.Titulares);
        _mockObtenerFichaVentaCliente.Verify(
            s => s.EjecutarAsync(idContratante, idVenta, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_RolTitularSinIdVenta_DeberiaUsarPrimeraVentaYRetornarContratante()
    {
        var idCliente = Guid.NewGuid();
        var idContratante = Guid.NewGuid();
        var idVenta = Guid.NewGuid();
        var venta = new Venta
        {
            IdVentas = idVenta,
            IdClienteTipoTitular = idCliente,
            IdClienteTipoContratante = idContratante,
            FechaVenta = DateTime.UtcNow.AddDays(-1)
        };
        var infoContratante = new InformacionIntervinienteBaseDto { NombresApellidos = "Contratante" };

        _mockServicioCatalogos
            .Setup(s => s.ObtenerValoresEstadoParaFiltroAsync(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { "1" });
        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta> { venta });
        _mockObtenerFichaVentaCliente
            .Setup(s => s.EjecutarAsync(idContratante, idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync((null, infoContratante, null, null));

        var casoDeUso = CrearCasoDeUso(
            _mockVentaRepositorio.Object,
            _mockObtenerFichaVentaCliente.Object,
            _mockServicioCatalogos.Object);

        var request = new ConsultarContrapartesFichaRequest
        {
            IdCliente = idCliente,
            Rol = "TITULAR",
            IdVenta = null
        };

        var resultado = await casoDeUso.EjecutarAsync(request, CancellationToken.None);

        Assert.NotNull(resultado.Contratante);
        Assert.Equal(idContratante, resultado.Contratante.IdCliente);
        _mockObtenerFichaVentaCliente.Verify(
            s => s.EjecutarAsync(idContratante, idVenta, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    /// <summary>
    /// Sin idVenta: si la venta más reciente tiene titular=contratante (mismo cliente) pero existe otra venta
    /// donde el titular es el consultado y el contratante es otro, el bloque <c>contratante</c> debe usar ese otro.
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_RolTitularSinIdVenta_CuandoLaMasRecienteEsTitularIgualContratante_DeberiaPreferirVentaConOtroContratante()
    {
        var idTitular = Guid.Parse("8e2adc0e-e0a8-40ff-bfb6-69979c81764d");
        var idOtroContratante = Guid.Parse("464e2c61-d4c7-4be1-8076-8ae49ee80490");
        var idVentaRecienteMismaPersona = Guid.NewGuid();
        var idVentaConOtroContratante = Guid.NewGuid();

        var ventas = new List<Venta>
        {
            new()
            {
                IdVentas = idVentaRecienteMismaPersona,
                IdClienteTipoTitular = idTitular,
                IdClienteTipoContratante = idTitular,
                FechaVenta = DateTime.UtcNow
            },
            new()
            {
                IdVentas = idVentaConOtroContratante,
                IdClienteTipoTitular = idTitular,
                IdClienteTipoContratante = idOtroContratante,
                FechaVenta = DateTime.UtcNow.AddYears(-1)
            }
        };

        var infoOtroContratante = new InformacionIntervinienteBaseDto { NombresApellidos = "Contratante distinto" };

        _mockServicioCatalogos
            .Setup(s => s.ObtenerValoresEstadoParaFiltroAsync(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { "1" });
        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ventas);
        _mockObtenerFichaVentaCliente
            .Setup(s => s.EjecutarAsync(idOtroContratante, idVentaConOtroContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync((null, infoOtroContratante, null, null));

        var casoDeUso = CrearCasoDeUso(
            _mockVentaRepositorio.Object,
            _mockObtenerFichaVentaCliente.Object,
            _mockServicioCatalogos.Object);

        var request = new ConsultarContrapartesFichaRequest
        {
            IdCliente = idTitular,
            Rol = "titular",
            IdVenta = null
        };

        var resultado = await casoDeUso.EjecutarAsync(request, CancellationToken.None);

        Assert.NotNull(resultado.Contratante);
        Assert.Equal(idOtroContratante, resultado.Contratante.IdCliente);
        Assert.Same(infoOtroContratante, resultado.Contratante.Info);
        _mockObtenerFichaVentaCliente.Verify(
            s => s.EjecutarAsync(idOtroContratante, idVentaConOtroContratante, It.IsAny<CancellationToken>()),
            Times.Once);
        _mockObtenerFichaVentaCliente.Verify(
            s => s.EjecutarAsync(idTitular, idVentaRecienteMismaPersona, It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_RolTitularConIdVentaNoEncontrada_DeberiaRetornarRespuestaVacia()
    {
        var idCliente = Guid.NewGuid();
        var idVentaSolicitada = Guid.NewGuid();
        var idVentaExistente = Guid.NewGuid();
        var venta = new Venta
        {
            IdVentas = idVentaExistente,
            IdClienteTipoTitular = idCliente,
            IdClienteTipoContratante = Guid.NewGuid(),
            FechaVenta = DateTime.UtcNow
        };

        _mockServicioCatalogos
            .Setup(s => s.ObtenerValoresEstadoParaFiltroAsync(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { "1" });
        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Venta> { venta });

        var casoDeUso = CrearCasoDeUso(
            _mockVentaRepositorio.Object,
            _mockObtenerFichaVentaCliente.Object,
            _mockServicioCatalogos.Object);

        var request = new ConsultarContrapartesFichaRequest
        {
            IdCliente = idCliente,
            Rol = "titular",
            IdVenta = idVentaSolicitada
        };

        var resultado = await casoDeUso.EjecutarAsync(request, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Null(resultado.Contratante);
        Assert.Empty(resultado.Titulares);
        _mockObtenerFichaVentaCliente.Verify(
            s => s.EjecutarAsync(It.IsAny<Guid>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    #endregion

    #region EjecutarAsync - Rol Contratante

    [Fact]
    public async Task EjecutarAsync_RolContratante_DeberiaRetornarListaTitulares()
    {
        var idClienteContratante = Guid.NewGuid();
        var idTitular1 = Guid.NewGuid();
        var idTitular2 = Guid.NewGuid();
        var idVenta1 = Guid.NewGuid();
        var idVenta2 = Guid.NewGuid();
        var ventas = new List<Venta>
        {
            new()
            {
                IdVentas = idVenta1,
                IdClienteTipoTitular = idTitular1,
                IdClienteTipoContratante = idClienteContratante,
                FechaVenta = DateTime.UtcNow
            },
            new()
            {
                IdVentas = idVenta2,
                IdClienteTipoTitular = idTitular2,
                IdClienteTipoContratante = idClienteContratante,
                FechaVenta = DateTime.UtcNow.AddDays(-1)
            }
        };
        var infoTitular1 = new InformacionIntervinienteBaseDto { NombresApellidos = "Titular 1" };
        var infoTitular2 = new InformacionIntervinienteBaseDto { NombresApellidos = "Titular 2" };

        _mockServicioCatalogos
            .Setup(s => s.ObtenerValoresEstadoParaFiltroAsync(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { "1" });
        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ventas);
        _mockObtenerFichaVentaCliente
            .Setup(s => s.EjecutarAsync(idTitular1, idVenta1, It.IsAny<CancellationToken>()))
            .ReturnsAsync((null, null, infoTitular1, null));
        _mockObtenerFichaVentaCliente
            .Setup(s => s.EjecutarAsync(idTitular2, idVenta2, It.IsAny<CancellationToken>()))
            .ReturnsAsync((null, null, infoTitular2, null));

        var casoDeUso = CrearCasoDeUso(
            _mockVentaRepositorio.Object,
            _mockObtenerFichaVentaCliente.Object,
            _mockServicioCatalogos.Object);

        var request = new ConsultarContrapartesFichaRequest
        {
            IdCliente = idClienteContratante,
            Rol = "contratante",
            IdVenta = null
        };

        var resultado = await casoDeUso.EjecutarAsync(request, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Null(resultado.Contratante);
        Assert.NotNull(resultado.Titulares);
        Assert.Equal(2, resultado.Titulares.Count);
        Assert.Contains(resultado.Titulares, t => t.IdCliente == idTitular1 && t.Info.NombresApellidos == "Titular 1");
        Assert.Contains(resultado.Titulares, t => t.IdCliente == idTitular2 && t.Info.NombresApellidos == "Titular 2");
    }

    [Fact]
    public async Task EjecutarAsync_RolContratanteConMismoTitularEnVariasVentas_DeberiaDevolverUnSoloTitular()
    {
        var idClienteContratante = Guid.NewGuid();
        var idTitular = Guid.NewGuid();
        var idVenta1 = Guid.NewGuid();
        var idVenta2 = Guid.NewGuid();
        var ventas = new List<Venta>
        {
            new()
            {
                IdVentas = idVenta1,
                IdClienteTipoTitular = idTitular,
                IdClienteTipoContratante = idClienteContratante,
                FechaVenta = DateTime.UtcNow
            },
            new()
            {
                IdVentas = idVenta2,
                IdClienteTipoTitular = idTitular,
                IdClienteTipoContratante = idClienteContratante,
                FechaVenta = DateTime.UtcNow.AddDays(-1)
            }
        };
        var infoTitular = new InformacionIntervinienteBaseDto { NombresApellidos = "Titular Unico" };

        _mockServicioCatalogos
            .Setup(s => s.ObtenerValoresEstadoParaFiltroAsync(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { "1" });
        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ventas);
        _mockObtenerFichaVentaCliente
            .Setup(s => s.EjecutarAsync(idTitular, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((null, null, infoTitular, null));

        var casoDeUso = CrearCasoDeUso(
            _mockVentaRepositorio.Object,
            _mockObtenerFichaVentaCliente.Object,
            _mockServicioCatalogos.Object);

        var request = new ConsultarContrapartesFichaRequest
        {
            IdCliente = idClienteContratante,
            Rol = "CONTRATANTE",
            IdVenta = null
        };

        var resultado = await casoDeUso.EjecutarAsync(request, CancellationToken.None);

        Assert.NotNull(resultado.Titulares);
        Assert.Single(resultado.Titulares);
        Assert.Equal(idTitular, resultado.Titulares[0].IdCliente);
        Assert.Same(infoTitular, resultado.Titulares[0].Info);
    }

    /// <summary>
    /// Si el titular de la venta es el mismo cliente consultado (titular y contratante en la misma póliza),
    /// no debe aparecer en la lista de titulares (solo "otros" titulares).
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_RolContratante_CuandoTitularEsLaPersonaConsultada_NoDebeIncluirseEnTitulares()
    {
        var idMismaPersona = Guid.NewGuid();
        var idVenta = Guid.NewGuid();
        var ventas = new List<Venta>
        {
            new()
            {
                IdVentas = idVenta,
                IdClienteTipoTitular = idMismaPersona,
                IdClienteTipoContratante = idMismaPersona,
                FechaVenta = DateTime.UtcNow
            }
        };
        var infoTitular = new InformacionIntervinienteBaseDto { NombresApellidos = "Misma persona" };

        _mockServicioCatalogos
            .Setup(s => s.ObtenerValoresEstadoParaFiltroAsync(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { "1" });
        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ventas);
        _mockObtenerFichaVentaCliente
            .Setup(s => s.EjecutarAsync(idMismaPersona, idVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync((null, null, infoTitular, null));

        var casoDeUso = CrearCasoDeUso(
            _mockVentaRepositorio.Object,
            _mockObtenerFichaVentaCliente.Object,
            _mockServicioCatalogos.Object);

        var request = new ConsultarContrapartesFichaRequest
        {
            IdCliente = idMismaPersona,
            Rol = "contratante",
            IdVenta = null
        };

        var resultado = await casoDeUso.EjecutarAsync(request, CancellationToken.None);

        Assert.NotNull(resultado.Titulares);
        Assert.Empty(resultado.Titulares);
    }

    /// <summary>
    /// Mismo sponsor: ventas donde el consultado es contratante (titulares) y ventas donde es titular con otro contratante;
    /// debe incluir la ficha del otro contratante (p. ej. fila diferenciada en la grilla).
    /// </summary>
    [Fact]
    public async Task EjecutarAsync_RolContratante_CuandoEsTitularEnVentaConOtroContratante_DeberiaIncluirEseContratanteEnTitulares()
    {
        var idMio = Guid.Parse("8e2adc0e-e0a8-40ff-bfb6-69979c81764d");
        var idOtroContratante = Guid.Parse("464e2c61-d4c7-4be1-8076-8ae49ee80490");
        var idTitularDeMiVenta = Guid.NewGuid();
        var idVentaSoyContratante = Guid.NewGuid();
        var idVentaSoyTitular = Guid.NewGuid();
        var idCompania = Guid.Parse("9d301d44-352b-444a-827a-cfc8e02ddffc");

        var ventas = new List<Venta>
        {
            new()
            {
                IdVentas = idVentaSoyContratante,
                IdCompania = idCompania,
                IdClienteTipoTitular = idTitularDeMiVenta,
                IdClienteTipoContratante = idMio,
                FechaVenta = DateTime.UtcNow
            },
            new()
            {
                IdVentas = idVentaSoyTitular,
                IdCompania = idCompania,
                IdClienteTipoTitular = idMio,
                IdClienteTipoContratante = idOtroContratante,
                FechaVenta = DateTime.UtcNow.AddDays(-1)
            }
        };

        var infoTitular = new InformacionIntervinienteBaseDto { NombresApellidos = "Titular de mi póliza" };
        var infoOtroContratante = new InformacionIntervinienteBaseDto { NombresApellidos = "Otro contratante sponsor" };

        _mockServicioCatalogos
            .Setup(s => s.ObtenerValoresEstadoParaFiltroAsync(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<string> { "1" });
        _mockVentaRepositorio
            .Setup(r => r.ConsultarTodosAsync(It.IsAny<ConsultarVentasFiltros>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ventas);
        _mockObtenerFichaVentaCliente
            .Setup(s => s.EjecutarAsync(idTitularDeMiVenta, idVentaSoyContratante, It.IsAny<CancellationToken>()))
            .ReturnsAsync((null, null, infoTitular, null));
        _mockObtenerFichaVentaCliente
            .Setup(s => s.EjecutarAsync(idOtroContratante, idVentaSoyTitular, It.IsAny<CancellationToken>()))
            .ReturnsAsync((null, infoOtroContratante, null, null));

        var casoDeUso = CrearCasoDeUso(
            _mockVentaRepositorio.Object,
            _mockObtenerFichaVentaCliente.Object,
            _mockServicioCatalogos.Object);

        var request = new ConsultarContrapartesFichaRequest
        {
            IdCliente = idMio,
            Rol = "contratante",
            IdVenta = null
        };

        var resultado = await casoDeUso.EjecutarAsync(request, CancellationToken.None);

        Assert.NotNull(resultado.Titulares);
        Assert.Equal(2, resultado.Titulares.Count);
        Assert.Contains(resultado.Titulares, t => t.IdCliente == idTitularDeMiVenta && t.Info.NombresApellidos == "Titular de mi póliza");
        Assert.Contains(resultado.Titulares, t => t.IdCliente == idOtroContratante && t.Info.NombresApellidos == "Otro contratante sponsor");
        _mockObtenerFichaVentaCliente.Verify(
            s => s.EjecutarAsync(idOtroContratante, idVentaSoyTitular, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    #endregion
}
