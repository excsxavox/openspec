using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Requerimientos.Core.Aplicacion.Contratos;
using SaludSa.Requerimientos.Core.Aplicacion.CasosDeUso;
using SaludSa.Requerimientos.Core.Dominio.Entidades;
using SaludSa.Requerimientos.Core.Puertos;

namespace SaludSa.Requerimientos.Core.PruebasUnitarias.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarRequerimientosCasoDeUso"/>.
/// </summary>
public class ConsultarRequerimientosCasoDeUsoPruebasUnitarias
{
    private const string UsuarioAuditoriaPrueba = "usuario-prueba";
    private const string EstadoProceso = "PROCESO";

    private readonly Mock<IRepositorioSolicitud> _repositorioMock;
    private readonly Mock<ILoggerPort> _loggerMock;
    private readonly ConsultarRequerimientosCasoDeUso _casoDeUso;

    public ConsultarRequerimientosCasoDeUsoPruebasUnitarias()
    {
        _repositorioMock = new Mock<IRepositorioSolicitud>();
        _loggerMock = new Mock<ILoggerPort>();
        _casoDeUso = new ConsultarRequerimientosCasoDeUso(
            _repositorioMock.Object,
            _loggerMock.Object);
    }

    #region Constructor

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarRequerimientosCasoDeUso(null!, _loggerMock.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarRequerimientosCasoDeUso(_repositorioMock.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    #endregion

    #region EjecutarAsync

    [Fact]
    public async Task EjecutarAsync_ConPaginacion_RetornaItemsMapeadosYMetadata()
    {
        var request = new ConsultarRequerimientosRequest();
        var solicitud = CrearSolicitudBase();
        const int pagina = 2;
        const int tamanoPagina = 10;
        const int totalRegistros = 35;

        _repositorioMock
            .Setup(r => r.ConsultarRequerimientosAsync(request, pagina, tamanoPagina, It.IsAny<CancellationToken>()))
            .ReturnsAsync(([solicitud], totalRegistros));

        var resultado = await _casoDeUso.EjecutarAsync(request, pagina, tamanoPagina);

        Assert.True(resultado.EsPaginada);
        Assert.Equal(pagina, resultado.Pagina);
        Assert.Equal(tamanoPagina, resultado.TamanoPagina);
        Assert.Equal(totalRegistros, resultado.TotalRegistros);
        Assert.Single(resultado.Datos);
        Assert.Equal(solicitud.IdSolicitudes, resultado.Datos[0].IdSolicitudes);
        Assert.Equal(solicitud.IdClientes, resultado.Datos[0].IdClientes);
        Assert.Equal(EstadoProceso, resultado.Datos[0].IdCatEstadoSolicitud);

        _repositorioMock.Verify(
            r => r.ConsultarRequerimientosAsync(request, pagina, tamanoPagina, It.IsAny<CancellationToken>()),
            Times.Once);
        _repositorioMock.Verify(
            r => r.ConsultarRequerimientosSinPaginacionAsync(It.IsAny<ConsultarRequerimientosRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_SinPaginacion_RetornaListaCompletaMapeada()
    {
        var request = new ConsultarRequerimientosRequest(IdClientes: Guid.NewGuid());
        var s1 = CrearSolicitudBase();
        var s2 = CrearSolicitudBase();

        _repositorioMock
            .Setup(r => r.ConsultarRequerimientosSinPaginacionAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync([s1, s2]);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.EsPaginada);
        Assert.Null(resultado.Pagina);
        Assert.Null(resultado.TamanoPagina);
        Assert.Equal(2, resultado.Datos.Count);
        Assert.Equal(s1.IdSolicitudes, resultado.Datos[0].IdSolicitudes);
        Assert.Equal(s2.IdSolicitudes, resultado.Datos[1].IdSolicitudes);

        _repositorioMock.Verify(
            r => r.ConsultarRequerimientosSinPaginacionAsync(request, It.IsAny<CancellationToken>()),
            Times.Once);
        _repositorioMock.Verify(
            r => r.ConsultarRequerimientosAsync(
                It.IsAny<ConsultarRequerimientosRequest>(),
                It.IsAny<int>(),
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_RepositorioLanzaExcepcion_RegistraErrorYLanzaInvalidOperationException()
    {
        var request = new ConsultarRequerimientosRequest();
        var excepcionInterna = new InvalidOperationException("fallo-repositorio");

        _repositorioMock
            .Setup(r => r.ConsultarRequerimientosSinPaginacionAsync(request, It.IsAny<CancellationToken>()))
            .ThrowsAsync(excepcionInterna);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _casoDeUso.EjecutarAsync(request));

        Assert.Equal("Error al consultar requerimientos. Ver logs para más detalles.", ex.Message);
        Assert.Same(excepcionInterna, ex.InnerException);

        _loggerMock.Verify(
            l => l.Error(
                "Error al consultar requerimientos",
                excepcionInterna,
                It.Is<Dictionary<string, string>>(d =>
                    d.ContainsKey("Mensaje") && d["Mensaje"] == excepcionInterna.Message)),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_MapeoTelefonos_ExcluyeEliminados()
    {
        var request = new ConsultarRequerimientosRequest();
        var solicitud = CrearSolicitudBase();
        solicitud.AgregarTelefonosContacto(
            new List<(string idCatTipoContacto, string idCatCodigoPais, string numeroTelefono, bool esPrincipal)>
            {
                ("CEL", "593", "1111111111", true),
                ("CEL", "593", "2222222222", false),
                ("CEL", "593", "3333333333", false)
            },
            UsuarioAuditoriaPrueba);

        var telefonos = solicitud.TelefonosContacto.OrderBy(t => t.NumeroTelefono).ToList();
        telefonos[1].Eliminar(UsuarioAuditoriaPrueba);

        _repositorioMock
            .Setup(r => r.ConsultarRequerimientosSinPaginacionAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync([solicitud]);

        var resultado = await _casoDeUso.EjecutarAsync(request);

        Assert.Single(resultado.Datos);
        var telefonosDto = resultado.Datos[0].TelefonosContacto;
        Assert.Equal(2, telefonosDto.Count);
        Assert.Contains(telefonosDto, t => t.NumeroTelefono == "1111111111");
        Assert.Contains(telefonosDto, t => t.NumeroTelefono == "3333333333");
        Assert.DoesNotContain(telefonosDto, t => t.NumeroTelefono == "2222222222");
    }

    #endregion

    private static Solicitud CrearSolicitudBase()
    {
        var datos = new SolicitudDatosCreacion
        {
            IdClientes = Guid.NewGuid(),
            IdCatTipoSolicitud = "1",
            IdCatTipoSolicitante = "2",
            IdCatEstadoSolicitud = EstadoProceso,
            UsuarioAuditoria = UsuarioAuditoriaPrueba
        };
        return Solicitud.Crear(datos);
    }
}
