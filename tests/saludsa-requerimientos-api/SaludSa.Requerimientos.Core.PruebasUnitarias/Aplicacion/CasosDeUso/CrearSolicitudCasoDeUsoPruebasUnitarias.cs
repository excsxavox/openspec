using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Requerimientos.Core.Aplicacion.Contratos;
using SaludSa.Requerimientos.Core.Aplicacion.CasosDeUso;
using SaludSa.Requerimientos.Core.Dominio;
using SaludSa.Requerimientos.Core.Dominio.Entidades;
using SaludSa.Requerimientos.Core.Puertos;

namespace SaludSa.Requerimientos.Core.PruebasUnitarias.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="CrearSolicitudCasoDeUso"/>.
/// </summary>
public class CrearSolicitudCasoDeUsoPruebasUnitarias
{
    private const string UsuarioAuditoria = "auditoria-test";

    private readonly Mock<IRepositorioSolicitud> _repositorioMock;
    private readonly Mock<ILoggerPort> _loggerMock;
    private readonly CrearSolicitudCasoDeUso _casoDeUso;

    public CrearSolicitudCasoDeUsoPruebasUnitarias()
    {
        _repositorioMock = new Mock<IRepositorioSolicitud>();
        _loggerMock = new Mock<ILoggerPort>();
        _casoDeUso = new CrearSolicitudCasoDeUso(_repositorioMock.Object, _loggerMock.Object);
    }

    [Fact]
    public void Constructor_ConRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearSolicitudCasoDeUso(null!, _loggerMock.Object));
        Assert.Equal("repositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CrearSolicitudCasoDeUso(_repositorioMock.Object, null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdClientesVacio_DeberiaLanzarValidacionDominioException()
    {
        var solicitud = CrearSolicitudBase() with { IdClientes = Guid.Empty };

        var ex = await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(solicitud, UsuarioAuditoria));

        Assert.Contains("IdClientes", ex.Message, StringComparison.Ordinal);
        _repositorioMock.Verify(
            r => r.CrearAsync(It.IsAny<Solicitud>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdCatTipoSolicitudInvalido_DeberiaLanzarValidacionDominioException()
    {
        var solicitud = CrearSolicitudBase() with { IdCatTipoSolicitud = 0 };

        await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(solicitud, UsuarioAuditoria));
    }

    [Fact]
    public async Task EjecutarAsync_ConTipoSolicitanteOtroSinNombre_DeberiaLanzarValidacionDominioException()
    {
        var solicitud = CrearSolicitudBase() with
        {
            IdCatTipoSolicitante = (int)IdCatTipoSolicitanteCatalogo.Otro,
            NombreSolicitante = null,
            RelacionConTitular = "Hermano"
        };

        var ex = await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(solicitud, UsuarioAuditoria));

        Assert.Contains("NombreSolicitante", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task EjecutarAsync_SinTelefonos_DeberiaLanzarValidacionDominioException()
    {
        var solicitud = CrearSolicitudBase() with { TelefonosContacto = [] };

        await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(solicitud, UsuarioAuditoria));
    }

    [Fact]
    public async Task EjecutarAsync_ConDosTelefonosPrincipales_DeberiaLanzarValidacionDominioException()
    {
        var solicitud = CrearSolicitudBase() with
        {
            TelefonosContacto =
            [
                new TelefonoContactoDto("CEL", "593", "111", true),
                new TelefonoContactoDto("CEL", "593", "222", true)
            ]
        };

        await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(solicitud, UsuarioAuditoria));
    }

    [Fact]
    public async Task EjecutarAsync_SolicitudValida_DeberiaPersistirRegistrarInfoYRetornarDto()
    {
        var solicitud = CrearSolicitudBase();
        Solicitud? capturada = null;

        _repositorioMock
            .Setup(r => r.CrearAsync(It.IsAny<Solicitud>(), It.IsAny<CancellationToken>()))
            .Callback<Solicitud, CancellationToken>((s, _) => capturada = s)
            .ReturnsAsync((Solicitud s, CancellationToken _) => s);

        var resultado = await _casoDeUso.EjecutarAsync(solicitud, UsuarioAuditoria);

        Assert.NotNull(capturada);
        Assert.Equal(solicitud.IdClientes, capturada.IdClientes);
        Assert.Single(capturada.TelefonosContacto);
        Assert.Equal(resultado.IdSolicitud, capturada.IdSolicitudes);
        Assert.Equal(solicitud.IdClientes, resultado.IdClientes);
        Assert.Equal(solicitud.IdCatTipoSolicitud.ToString(), resultado.IdCatTipoSolicitud);
        Assert.Equal(1, resultado.TotalTelefonosContacto);

        _repositorioMock.Verify(
            r => r.CrearAsync(It.IsAny<Solicitud>(), It.IsAny<CancellationToken>()),
            Times.Once);

        _loggerMock.Verify(
            l => l.Info(
                "Solicitud creada exitosamente",
                It.Is<Dictionary<string, string>>(d =>
                    d["Accion"] == "CrearSolicitud" &&
                    d["IdSolicitud"] == resultado.IdSolicitud.ToString() &&
                    d["IdClientes"] == solicitud.IdClientes.ToString() &&
                    d["TotalTelefonos"] == "1")),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConTipoSolicitanteOtroCompleto_DeberiaCompletar()
    {
        var solicitud = CrearSolicitudBase() with
        {
            IdCatTipoSolicitante = (int)IdCatTipoSolicitanteCatalogo.Otro,
            NombreSolicitante = "María",
            RelacionConTitular = "Vecina"
        };

        _repositorioMock
            .Setup(r => r.CrearAsync(It.IsAny<Solicitud>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Solicitud s, CancellationToken _) => s);

        var resultado = await _casoDeUso.EjecutarAsync(solicitud, UsuarioAuditoria);

        Assert.NotEqual(Guid.Empty, resultado.IdSolicitud);
        _repositorioMock.Verify(
            r => r.CrearAsync(It.IsAny<Solicitud>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static CrearSolicitudSolicitud CrearSolicitudBase()
    {
        return new CrearSolicitudSolicitud(
            IdClientes: Guid.NewGuid(),
            IdCatTipoSolicitud: 10,
            IdCatTipoSolicitante: 1,
            NombreSolicitante: null,
            RelacionConTitular: null,
            Observacion: null,
            IdCatEstadoSolicitud: null,
            IdUsuarioAsignado: null,
            IdVenta: null,
            IdEjecutivoCallCenter: null,
            IdEjecutivoCallCenterAffinity: null,
            IdAffinity: null,
            TelefonosContacto: [new TelefonoContactoDto("CEL", "593", "0991111222", true)],
            Identificacion: null,
            ClientId: null,
            ContractId: null);
    }
}
