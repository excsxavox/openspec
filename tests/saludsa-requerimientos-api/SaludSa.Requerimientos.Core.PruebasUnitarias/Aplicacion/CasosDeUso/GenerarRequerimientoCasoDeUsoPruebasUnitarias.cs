using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.ConexionExterna;
using SaludSa.Requerimientos.Core.Aplicacion.Contratos;
using SaludSa.Requerimientos.Core.Aplicacion.CasosDeUso;
using SaludSa.Requerimientos.Core.Puertos;

namespace SaludSa.Requerimientos.Core.PruebasUnitarias.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="GenerarRequerimientoCasoDeUso"/>.
/// </summary>
public class GenerarRequerimientoCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IObtencionDatosEmpresaServicio> _mockObtencionDatosEmpresaServicio;
    private readonly Mock<IConexionExternaGrpcClient> _mockConexionExternaGrpcClient;
    private readonly GenerarRequerimientoCasoDeUso _casoDeUso;

    public GenerarRequerimientoCasoDeUsoPruebasUnitarias()
    {
        _mockObtencionDatosEmpresaServicio = new Mock<IObtencionDatosEmpresaServicio>();
        _mockConexionExternaGrpcClient = new Mock<IConexionExternaGrpcClient>();
        _casoDeUso = new GenerarRequerimientoCasoDeUso(
            _mockObtencionDatosEmpresaServicio.Object,
            _mockConexionExternaGrpcClient.Object);
    }

    #region Constructor

    [Fact]
    public void Constructor_ConObtencionDatosEmpresaServicioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new GenerarRequerimientoCasoDeUso(null!, _mockConexionExternaGrpcClient.Object));
        Assert.Equal("obtencionDatosEmpresaServicio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConexionExternaGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new GenerarRequerimientoCasoDeUso(_mockObtencionDatosEmpresaServicio.Object, null!));
        Assert.Equal("conexionExternaGrpcClient", ex.ParamName);
    }

    #endregion

    #region EjecutarAsync

    [Fact]
    public async Task EjecutarAsync_ConSolicitudValida_DeberiaRetornarRequerimientoGenerado()
    {
        var idTenant = Guid.NewGuid();
        var idAffinity = 9;
        var solicitud = CrearSolicitudValida();

        _mockObtencionDatosEmpresaServicio
            .Setup(s => s.ObtenerIdAffinityAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync(idAffinity);

        var response = new GenerarRequerimientoResponse
        {
            Exito = true,
            Mensaje = "OK",
            Requerimiento = new GenerarRequerimientoDto { RequirementFlowEventId = 1 }
        };
        _mockConexionExternaGrpcClient
            .Setup(c => c.GenerarRequerimientoAsync(It.IsAny<GenerarRequerimientoRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        var resultado = await _casoDeUso.EjecutarAsync(solicitud, idTenant);

        Assert.NotNull(resultado);
        Assert.Equal(1, resultado.RequirementFlowEventId);
        _mockConexionExternaGrpcClient.Verify(
            c => c.GenerarRequerimientoAsync(
                It.Is<GenerarRequerimientoRequest>(r =>
                    r.CompanyId == idAffinity.ToString() &&
                    r.Identificacion == solicitud.Identificacion &&
                    r.RequesterName == solicitud.NombreSolicitante &&
                    r.ContactPhone == "593999999999"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdTenantVacio_DeberiaLanzarValidacionDominioException()
    {
        var solicitud = CrearSolicitudValida();

        var ex = await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(solicitud, Guid.Empty));

        Assert.Contains("IdTenant no puede ser vacío", ex.Message);
        _mockConexionExternaGrpcClient.Verify(
            c => c.GenerarRequerimientoAsync(It.IsAny<GenerarRequerimientoRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdentificacionVacia_DeberiaLanzarValidacionDominioException()
    {
        var idTenant = Guid.NewGuid();
        var solicitud = CrearSolicitudValida() with { Identificacion = "" };

        var ex = await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(solicitud, idTenant));

        Assert.Contains("identificación es requerida", ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_ConClientIdNulo_DeberiaLanzarValidacionDominioException()
    {
        var idTenant = Guid.NewGuid();
        var solicitud = CrearSolicitudValida() with { ClientId = null };

        var ex = await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(solicitud, idTenant));

        Assert.Contains("ClientId", ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_ConTelefonosContactoVacios_DeberiaLanzarValidacionDominioException()
    {
        var idTenant = Guid.NewGuid();
        var solicitud = CrearSolicitudValida() with { TelefonosContacto = new List<TelefonoContactoDto>() };

        var ex = await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(solicitud, idTenant));

        Assert.Contains("teléfono de contacto", ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoRespuestaExitoFalse_DeberiaLanzarValidacionDominioException()
    {
        var idTenant = Guid.NewGuid();
        var solicitud = CrearSolicitudValida();
        _mockObtencionDatosEmpresaServicio
            .Setup(s => s.ObtenerIdAffinityAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync(9);
        _mockConexionExternaGrpcClient
            .Setup(c => c.GenerarRequerimientoAsync(It.IsAny<GenerarRequerimientoRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GenerarRequerimientoResponse { Exito = false, Mensaje = "Error Affinity" });

        var ex = await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(solicitud, idTenant));

        Assert.Contains("Error al generar requerimiento", ex.Message);
        Assert.Contains("Error Affinity", ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_CuandoRequerimientoEsNull_DeberiaLanzarValidacionDominioException()
    {
        var idTenant = Guid.NewGuid();
        var solicitud = CrearSolicitudValida();
        _mockObtencionDatosEmpresaServicio
            .Setup(s => s.ObtenerIdAffinityAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync(9);
        _mockConexionExternaGrpcClient
            .Setup(c => c.GenerarRequerimientoAsync(It.IsAny<GenerarRequerimientoRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GenerarRequerimientoResponse { Exito = true, Mensaje = "OK", Requerimiento = null });

        var ex = await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(solicitud, idTenant));

        Assert.Contains("no contiene datos del requerimiento", ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_ConTelefonoPrincipal_DeberiaUsarTelefonoMarcadoComoPrincipal()
    {
        var idTenant = Guid.NewGuid();
        var solicitud = CrearSolicitudValidaConPrincipalYSecundario();
        _mockObtencionDatosEmpresaServicio
            .Setup(s => s.ObtenerIdAffinityAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync(9);
        _mockConexionExternaGrpcClient
            .Setup(c => c.GenerarRequerimientoAsync(It.IsAny<GenerarRequerimientoRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GenerarRequerimientoResponse
            {
                Exito = true,
                Requerimiento = new GenerarRequerimientoDto { RequirementFlowEventId = 1 }
            });

        await _casoDeUso.EjecutarAsync(solicitud, idTenant);

        _mockConexionExternaGrpcClient.Verify(
            c => c.GenerarRequerimientoAsync(
                It.Is<GenerarRequerimientoRequest>(r => r.ContactPhone == "593111111111"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConContractIdNulo_DeberiaLanzarValidacionDominioException()
    {
        var idTenant = Guid.NewGuid();
        var solicitud = CrearSolicitudValida() with { ContractId = null };

        var ex = await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(solicitud, idTenant));

        Assert.Contains("ContractId", ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_ConContractIdCero_DeberiaLanzarValidacionDominioException()
    {
        var idTenant = Guid.NewGuid();
        var solicitud = CrearSolicitudValida() with { ContractId = 0 };

        var ex = await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(solicitud, idTenant));

        Assert.Contains("ContractId", ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_ConClientIdCero_DeberiaLanzarValidacionDominioException()
    {
        var idTenant = Guid.NewGuid();
        var solicitud = CrearSolicitudValida() with { ClientId = 0 };

        var ex = await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(solicitud, idTenant));

        Assert.Contains("ClientId", ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdCatTipoSolicitudVacio_DeberiaLanzarValidacionDominioException()
    {
        var idTenant = Guid.NewGuid();
        var solicitud = CrearSolicitudValida() with { IdCatTipoSolicitud = "" };

        var ex = await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(solicitud, idTenant));

        Assert.Contains("IdCatTipoSolicitud", ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdCatTipoSolicitudNoNumerico_DeberiaLanzarValidacionDominioException()
    {
        var idTenant = Guid.NewGuid();
        var solicitud = CrearSolicitudValida() with { IdCatTipoSolicitud = "abc" };

        var ex = await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(solicitud, idTenant));

        Assert.Contains("IdCatTipoSolicitud", ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdCatTipoSolicitudCero_DeberiaLanzarValidacionDominioException()
    {
        var idTenant = Guid.NewGuid();
        var solicitud = CrearSolicitudValida() with { IdCatTipoSolicitud = "0" };

        var ex = await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(solicitud, idTenant));

        Assert.Contains("IdCatTipoSolicitud", ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdCatTipoSolicitanteVacio_DeberiaLanzarValidacionDominioException()
    {
        var idTenant = Guid.NewGuid();
        var solicitud = CrearSolicitudValida() with { IdCatTipoSolicitante = "" };

        var ex = await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(solicitud, idTenant));

        Assert.Contains("IdCatTipoSolicitante", ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdCatTipoSolicitanteNoNumerico_DeberiaLanzarValidacionDominioException()
    {
        var idTenant = Guid.NewGuid();
        var solicitud = CrearSolicitudValida() with { IdCatTipoSolicitante = "xyz" };

        var ex = await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(solicitud, idTenant));

        Assert.Contains("IdCatTipoSolicitante", ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_ConNombreSolicitanteVacio_DeberiaLanzarValidacionDominioException()
    {
        var idTenant = Guid.NewGuid();
        var solicitud = CrearSolicitudValida() with { NombreSolicitante = "" };

        var ex = await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(solicitud, idTenant));

        Assert.Contains("NombreSolicitante", ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_ConRelacionConTitularVacia_DeberiaLanzarValidacionDominioException()
    {
        var idTenant = Guid.NewGuid();
        var solicitud = CrearSolicitudValida() with { RelacionConTitular = "" };

        var ex = await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(solicitud, idTenant));

        Assert.Contains("RelacionConTitular", ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_ConTelefonosContactoNull_DeberiaLanzarValidacionDominioException()
    {
        var idTenant = Guid.NewGuid();
        var solicitud = CrearSolicitudValida() with { TelefonosContacto = null! };

        var ex = await Assert.ThrowsAsync<ValidacionDominioException>(() =>
            _casoDeUso.EjecutarAsync(solicitud, idTenant));

        Assert.Contains("teléfono de contacto", ex.Message);
    }

    [Fact]
    public async Task EjecutarAsync_SinTelefonoPrincipal_DeberiaUsarPrimerTelefono()
    {
        var idTenant = Guid.NewGuid();
        var solicitud = CrearSolicitudValidaSinPrincipal();
        _mockObtencionDatosEmpresaServicio
            .Setup(s => s.ObtenerIdAffinityAsync(idTenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync(9);
        _mockConexionExternaGrpcClient
            .Setup(c => c.GenerarRequerimientoAsync(It.IsAny<GenerarRequerimientoRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GenerarRequerimientoResponse
            {
                Exito = true,
                Requerimiento = new GenerarRequerimientoDto { RequirementFlowEventId = 1 }
            });

        await _casoDeUso.EjecutarAsync(solicitud, idTenant);

        _mockConexionExternaGrpcClient.Verify(
            c => c.GenerarRequerimientoAsync(
                It.Is<GenerarRequerimientoRequest>(r => r.ContactPhone == "593777777777"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static CrearSolicitudSolicitud CrearSolicitudValida()
    {
        return new CrearSolicitudSolicitud(
            IdClientes: Guid.NewGuid(),
            IdCatTipoSolicitud: "1",
            IdCatTipoSolicitante: "1",
            NombreSolicitante: "Juan Perez",
            RelacionConTitular: "Titular",
            Observacion: "Obs",
            IdCatEstadoSolicitud: null,
            IdUsuarioAsignado: null,
            IdVenta: null,
            IdEjecutivoCallCenter: null,
            IdEjecutivoCallCenterAffinity: null,
            IdAffinity: null,
            TelefonosContacto: new List<TelefonoContactoDto>
            {
                new("CEL", "593", "999999999", true)
            },
            Identificacion: "1306753698",
            ClientId: 1,
            ContractId: 100);
    }

    private static CrearSolicitudSolicitud CrearSolicitudValidaConPrincipalYSecundario()
    {
        return new CrearSolicitudSolicitud(
            IdClientes: Guid.NewGuid(),
            IdCatTipoSolicitud: "1",
            IdCatTipoSolicitante: "1",
            NombreSolicitante: "Juan",
            RelacionConTitular: "Titular",
            Observacion: null,
            IdCatEstadoSolicitud: null,
            IdUsuarioAsignado: null,
            IdVenta: null,
            IdEjecutivoCallCenter: null,
            IdEjecutivoCallCenterAffinity: null,
            IdAffinity: null,
            TelefonosContacto: new List<TelefonoContactoDto>
            {
                new("CEL", "593", "222222222", false),
                new("CEL", "593", "111111111", true)
            },
            Identificacion: "1306753698",
            ClientId: 1,
            ContractId: 100);
    }

    private static CrearSolicitudSolicitud CrearSolicitudValidaSinPrincipal()
    {
        return new CrearSolicitudSolicitud(
            IdClientes: Guid.NewGuid(),
            IdCatTipoSolicitud: "1",
            IdCatTipoSolicitante: "1",
            NombreSolicitante: "Juan",
            RelacionConTitular: "Titular",
            Observacion: null,
            IdCatEstadoSolicitud: null,
            IdUsuarioAsignado: null,
            IdVenta: null,
            IdEjecutivoCallCenter: null,
            IdEjecutivoCallCenterAffinity: null,
            IdAffinity: null,
            TelefonosContacto: new List<TelefonoContactoDto>
            {
                new("CEL", "593", "777777777", false),
                new("CEL", "593", "888888888", false)
            },
            Identificacion: "1306753698",
            ClientId: 1,
            ContractId: 100);
    }

    #endregion
}
