using Grpc.Core;
using Moq;
using SaludSa.Compartido.Grpc.ConexionExterna;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.ConexionExterna.Api.Grpc;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.MotorReglas.Puertos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Api.PruebasUnitarias.Grpc;

/// <summary>
/// Pruebas unitarias para <see cref="ConexionExternaServicioGrpc"/>.
/// </summary>
public class ConexionExternaServicioGrpcPruebasUnitarias
{
    private readonly Mock<IObtenerDependientesAffinityCasoDeUso> _mockObtenerDependientesCasoDeUso;
    private readonly Mock<IObtenerPagosInstalmentosAffinityCasoDeUso> _mockObtenerPagosInstalmentosCasoDeUso;
    private readonly Mock<IObtenerProductosRequerimientoAffinityCasoDeUso> _mockObtenerProductosRequerimientoCasoDeUso;
    private readonly Mock<IGenerarRequerimientoAffinityCasoDeUso> _mockGenerarRequerimientoCasoDeUso;
    private readonly Mock<IObtenerCancelacionesCustomerSupportCasoDeUso> _mockObtenerCancelacionesCustomerSupportCasoDeUso;
    private readonly Mock<IObtenerIncidentesCustomerSupportCasoDeUso> _mockObtenerIncidentesCustomerSupportCasoDeUso;
    private readonly Mock<IObtenerControlCalidadCustomerSupportCasoDeUso> _mockObtenerControlCalidadCustomerSupportCasoDeUso;
    private readonly Mock<IObtenerCitasCustomerSupportCasoDeUso> _mockObtenerCitasCustomerSupportCasoDeUso;
    private readonly Mock<IObtenerCustomerServiceCustomerSupportCasoDeUso> _mockObtenerCustomerServiceCustomerSupportCasoDeUso;
    private readonly Mock<IObtenerWelcomeCampaignCustomerSupportCasoDeUso> _mockObtenerWelcomeCampaignCustomerSupportCasoDeUso;
    private readonly Mock<IObtenerNombreArchivoDigitalizacionCasoDeUso> _mockObtenerNombreArchivoDigitalizacionCasoDeUso;
    private readonly Mock<IObtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso> _mockObtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso;
    private readonly Mock<ICrearSolicitudAsistenciaCustomerSupportCasoDeUso> _mockCrearSolicitudAsistenciaCustomerSupportCasoDeUso;
    private readonly Mock<IObtenerComplaintCustomerSupportCasoDeUso> _mockObtenerComplaintCustomerSupportCasoDeUso;
    private readonly Mock<ICalcularIncentivoPorReglaCasoDeUso> _mockCalcularIncentivoPorReglaCasoDeUso;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConexionExternaServicioGrpc _servicioGrpc;

    public ConexionExternaServicioGrpcPruebasUnitarias()
    {
        _mockObtenerDependientesCasoDeUso = new Mock<IObtenerDependientesAffinityCasoDeUso>();
        _mockObtenerPagosInstalmentosCasoDeUso = new Mock<IObtenerPagosInstalmentosAffinityCasoDeUso>();
        _mockObtenerProductosRequerimientoCasoDeUso = new Mock<IObtenerProductosRequerimientoAffinityCasoDeUso>();
        _mockGenerarRequerimientoCasoDeUso = new Mock<IGenerarRequerimientoAffinityCasoDeUso>();
        _mockObtenerCancelacionesCustomerSupportCasoDeUso = new Mock<IObtenerCancelacionesCustomerSupportCasoDeUso>();
        _mockObtenerIncidentesCustomerSupportCasoDeUso = new Mock<IObtenerIncidentesCustomerSupportCasoDeUso>();
        _mockObtenerControlCalidadCustomerSupportCasoDeUso = new Mock<IObtenerControlCalidadCustomerSupportCasoDeUso>();
        _mockObtenerCitasCustomerSupportCasoDeUso = new Mock<IObtenerCitasCustomerSupportCasoDeUso>();
        _mockObtenerCustomerServiceCustomerSupportCasoDeUso = new Mock<IObtenerCustomerServiceCustomerSupportCasoDeUso>();
        _mockObtenerWelcomeCampaignCustomerSupportCasoDeUso = new Mock<IObtenerWelcomeCampaignCustomerSupportCasoDeUso>();
        _mockObtenerNombreArchivoDigitalizacionCasoDeUso = new Mock<IObtenerNombreArchivoDigitalizacionCasoDeUso>();
        _mockObtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso = new Mock<IObtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso>();
        _mockCrearSolicitudAsistenciaCustomerSupportCasoDeUso = new Mock<ICrearSolicitudAsistenciaCustomerSupportCasoDeUso>();
        _mockObtenerComplaintCustomerSupportCasoDeUso = new Mock<IObtenerComplaintCustomerSupportCasoDeUso>();
        _mockCalcularIncentivoPorReglaCasoDeUso = new Mock<ICalcularIncentivoPorReglaCasoDeUso>();
        _mockLogger = new Mock<ILoggerPort>();

        _servicioGrpc = new ConexionExternaServicioGrpc(
            _mockObtenerDependientesCasoDeUso.Object,
            _mockObtenerPagosInstalmentosCasoDeUso.Object,
            _mockObtenerProductosRequerimientoCasoDeUso.Object,
            _mockGenerarRequerimientoCasoDeUso.Object,
            _mockObtenerCancelacionesCustomerSupportCasoDeUso.Object,
            _mockObtenerIncidentesCustomerSupportCasoDeUso.Object,
            _mockObtenerControlCalidadCustomerSupportCasoDeUso.Object,
            _mockObtenerCitasCustomerSupportCasoDeUso.Object,
            _mockObtenerCustomerServiceCustomerSupportCasoDeUso.Object,
            _mockObtenerWelcomeCampaignCustomerSupportCasoDeUso.Object,
            _mockObtenerNombreArchivoDigitalizacionCasoDeUso.Object,
            _mockObtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso.Object,
            _mockCrearSolicitudAsistenciaCustomerSupportCasoDeUso.Object,
            _mockObtenerComplaintCustomerSupportCasoDeUso.Object,
            _mockCalcularIncentivoPorReglaCasoDeUso.Object,
            _mockLogger.Object);
    }

    private static ServerCallContext CrearServerCallContext()
    {
        return new ServerCallContextPruebas(CancellationToken.None);
    }

    private static object CrearSolicitudGrpc(string nombreTipo, string nombrePropiedad, string? valor)
    {
        var nombreCompletoTipo = $"SaludSa.Compartido.Grpc.ConexionExterna.{nombreTipo}";
        var tipoSolicitud = typeof(ConexionExternaServicioGrpc).Assembly.GetType(nombreCompletoTipo);
        Assert.NotNull(tipoSolicitud);

        var solicitud = Activator.CreateInstance(tipoSolicitud);
        Assert.NotNull(solicitud);

        var propiedad = tipoSolicitud.GetProperty(nombrePropiedad);
        Assert.NotNull(propiedad);

        // Los tipos generados por Protobuf no permiten asignar null en propiedades string.
        // Para simular "null" en pruebas de validación, se deja el valor por defecto (cadena vacía).
        if (valor is not null)
        {
            propiedad.SetValue(solicitud, valor);
        }

        return solicitud;
    }

    private static object CrearGenerarRequerimientoRequestValido()
    {
        var request = CrearSolicitudGrpc("GenerarRequerimientoRequest", "CompanyId", "9");
        var tipo = request.GetType();
        tipo.GetProperty("Identificacion")?.SetValue(request, "1306753698");
        tipo.GetProperty("ClientId")?.SetValue(request, "123");
        tipo.GetProperty("TypeRequirementId")?.SetValue(request, "1");
        tipo.GetProperty("RequesterTypeId")?.SetValue(request, "2");
        tipo.GetProperty("ContractId")?.SetValue(request, "456");
        tipo.GetProperty("RelationshipRequester")?.SetValue(request, "Titular");
        tipo.GetProperty("RequesterName")?.SetValue(request, "Juan Pérez");
        tipo.GetProperty("ContactPhone")?.SetValue(request, "0999999999");
        return request;
    }

    /// <summary>
    /// Crea ObtenerNombreArchivoDigitalizacionRequest usando el tipo del ensamblado Api para evitar CS0433 (ambigüedad con Compartido).
    /// </summary>
    private static object CrearObtenerNombreArchivoDigitalizacionRequest(int contractId)
    {
        var nombreCompletoTipo = "SaludSa.Compartido.Grpc.ConexionExterna.ObtenerNombreArchivoDigitalizacionRequest";
        var tipoRequest = typeof(ConexionExternaServicioGrpc).Assembly.GetType(nombreCompletoTipo);
        Assert.NotNull(tipoRequest);

        var request = Activator.CreateInstance(tipoRequest);
        Assert.NotNull(request);

        var propContractId = tipoRequest.GetProperty("ContractId");
        Assert.NotNull(propContractId);
        propContractId.SetValue(request, contractId);

        return request;
    }

    /// <summary>
    /// Contexto mínimo de gRPC para pruebas unitarias.
    /// </summary>
    private sealed class ServerCallContextPruebas : ServerCallContext
    {
        private readonly CancellationToken _cancellationToken;
        private readonly Metadata _responseTrailers = new();
        private Status _status;
        private WriteOptions? _writeOptions;

        public ServerCallContextPruebas(CancellationToken cancellationToken)
        {
            _cancellationToken = cancellationToken;
        }

        protected override string MethodCore => "test_method";
        protected override string HostCore => "localhost";
        protected override string PeerCore => "peer";
        protected override DateTime DeadlineCore => DateTime.UtcNow.AddMinutes(1);
        protected override Metadata RequestHeadersCore => new();
        protected override CancellationToken CancellationTokenCore => _cancellationToken;
        protected override Metadata ResponseTrailersCore => _responseTrailers;
        protected override Status StatusCore
        {
            get => _status;
            set => _status = value;
        }

        protected override WriteOptions? WriteOptionsCore
        {
            get => _writeOptions;
            set => _writeOptions = value;
        }

        protected override AuthContext AuthContextCore => new("test", new Dictionary<string, List<AuthProperty>>());

        protected override ContextPropagationToken CreatePropagationTokenCore(ContextPropagationOptions? options)
        {
            throw new NotSupportedException();
        }

        protected override Task WriteResponseHeadersAsyncCore(Metadata responseHeaders)
        {
            return Task.CompletedTask;
        }
    }

    [Fact]
    public void Constructor_ConObtenerDependientesCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConexionExternaServicioGrpc(
                null!,
                _mockObtenerPagosInstalmentosCasoDeUso.Object,
                _mockObtenerProductosRequerimientoCasoDeUso.Object,
                _mockGenerarRequerimientoCasoDeUso.Object,
                _mockObtenerCancelacionesCustomerSupportCasoDeUso.Object,
                _mockObtenerIncidentesCustomerSupportCasoDeUso.Object,
                _mockObtenerControlCalidadCustomerSupportCasoDeUso.Object,
                _mockObtenerCitasCustomerSupportCasoDeUso.Object,
                _mockObtenerCustomerServiceCustomerSupportCasoDeUso.Object,
                _mockObtenerWelcomeCampaignCustomerSupportCasoDeUso.Object,
                _mockObtenerNombreArchivoDigitalizacionCasoDeUso.Object,
                _mockObtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso.Object,
                _mockCrearSolicitudAsistenciaCustomerSupportCasoDeUso.Object,
                _mockObtenerComplaintCustomerSupportCasoDeUso.Object,
                _mockCalcularIncentivoPorReglaCasoDeUso.Object,
                _mockLogger.Object));

        Assert.Equal("obtenerDependientesCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConObtenerPagosInstalmentosCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConexionExternaServicioGrpc(
                _mockObtenerDependientesCasoDeUso.Object,
                null!,
                _mockObtenerProductosRequerimientoCasoDeUso.Object,
                _mockGenerarRequerimientoCasoDeUso.Object,
                _mockObtenerCancelacionesCustomerSupportCasoDeUso.Object,
                _mockObtenerIncidentesCustomerSupportCasoDeUso.Object,
                _mockObtenerControlCalidadCustomerSupportCasoDeUso.Object,
                _mockObtenerCitasCustomerSupportCasoDeUso.Object,
                _mockObtenerCustomerServiceCustomerSupportCasoDeUso.Object,
                _mockObtenerWelcomeCampaignCustomerSupportCasoDeUso.Object,
                _mockObtenerNombreArchivoDigitalizacionCasoDeUso.Object,
                _mockObtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso.Object,
                _mockCrearSolicitudAsistenciaCustomerSupportCasoDeUso.Object,
                _mockObtenerComplaintCustomerSupportCasoDeUso.Object,
                _mockCalcularIncentivoPorReglaCasoDeUso.Object,
                _mockLogger.Object));

        Assert.Equal("obtenerPagosInstalmentosCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConObtenerProductosRequerimientoCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConexionExternaServicioGrpc(
                _mockObtenerDependientesCasoDeUso.Object,
                _mockObtenerPagosInstalmentosCasoDeUso.Object,
                null!,
                _mockGenerarRequerimientoCasoDeUso.Object,
                _mockObtenerCancelacionesCustomerSupportCasoDeUso.Object,
                _mockObtenerIncidentesCustomerSupportCasoDeUso.Object,
                _mockObtenerControlCalidadCustomerSupportCasoDeUso.Object,
                _mockObtenerCitasCustomerSupportCasoDeUso.Object,
                _mockObtenerCustomerServiceCustomerSupportCasoDeUso.Object,
                _mockObtenerWelcomeCampaignCustomerSupportCasoDeUso.Object,
                _mockObtenerNombreArchivoDigitalizacionCasoDeUso.Object,
                _mockObtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso.Object,
                _mockCrearSolicitudAsistenciaCustomerSupportCasoDeUso.Object,
                _mockObtenerComplaintCustomerSupportCasoDeUso.Object,
                _mockCalcularIncentivoPorReglaCasoDeUso.Object,
                _mockLogger.Object));

        Assert.Equal("obtenerProductosRequerimientoCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConGenerarRequerimientoCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConexionExternaServicioGrpc(
                _mockObtenerDependientesCasoDeUso.Object,
                _mockObtenerPagosInstalmentosCasoDeUso.Object,
                _mockObtenerProductosRequerimientoCasoDeUso.Object,
                null!,
                _mockObtenerCancelacionesCustomerSupportCasoDeUso.Object,
                _mockObtenerIncidentesCustomerSupportCasoDeUso.Object,
                _mockObtenerControlCalidadCustomerSupportCasoDeUso.Object,
                _mockObtenerCitasCustomerSupportCasoDeUso.Object,
                _mockObtenerCustomerServiceCustomerSupportCasoDeUso.Object,
                _mockObtenerWelcomeCampaignCustomerSupportCasoDeUso.Object,
                _mockObtenerNombreArchivoDigitalizacionCasoDeUso.Object,
                _mockObtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso.Object,
                _mockCrearSolicitudAsistenciaCustomerSupportCasoDeUso.Object,
                _mockObtenerComplaintCustomerSupportCasoDeUso.Object,
                _mockCalcularIncentivoPorReglaCasoDeUso.Object,
                _mockLogger.Object));

        Assert.Equal("generarRequerimientoCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConObtenerCancelacionesCustomerSupportCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConexionExternaServicioGrpc(
                _mockObtenerDependientesCasoDeUso.Object,
                _mockObtenerPagosInstalmentosCasoDeUso.Object,
                _mockObtenerProductosRequerimientoCasoDeUso.Object,
                _mockGenerarRequerimientoCasoDeUso.Object,
                null!,
                _mockObtenerIncidentesCustomerSupportCasoDeUso.Object,
                _mockObtenerControlCalidadCustomerSupportCasoDeUso.Object,
                _mockObtenerCitasCustomerSupportCasoDeUso.Object,
                _mockObtenerCustomerServiceCustomerSupportCasoDeUso.Object,
                _mockObtenerWelcomeCampaignCustomerSupportCasoDeUso.Object,
                _mockObtenerNombreArchivoDigitalizacionCasoDeUso.Object,
                _mockObtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso.Object,
                _mockCrearSolicitudAsistenciaCustomerSupportCasoDeUso.Object,
                _mockObtenerComplaintCustomerSupportCasoDeUso.Object,
                _mockCalcularIncentivoPorReglaCasoDeUso.Object,
                _mockLogger.Object));

        Assert.Equal("obtenerCancelacionesCustomerSupportCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConObtenerNombreArchivoDigitalizacionCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConexionExternaServicioGrpc(
                _mockObtenerDependientesCasoDeUso.Object,
                _mockObtenerPagosInstalmentosCasoDeUso.Object,
                _mockObtenerProductosRequerimientoCasoDeUso.Object,
                _mockGenerarRequerimientoCasoDeUso.Object,
                _mockObtenerCancelacionesCustomerSupportCasoDeUso.Object,
                _mockObtenerIncidentesCustomerSupportCasoDeUso.Object,
                _mockObtenerControlCalidadCustomerSupportCasoDeUso.Object,
                _mockObtenerCitasCustomerSupportCasoDeUso.Object,
                _mockObtenerCustomerServiceCustomerSupportCasoDeUso.Object,
                _mockObtenerWelcomeCampaignCustomerSupportCasoDeUso.Object,
                null!,
                _mockObtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso.Object,
                _mockCrearSolicitudAsistenciaCustomerSupportCasoDeUso.Object,
                _mockObtenerComplaintCustomerSupportCasoDeUso.Object,
                _mockCalcularIncentivoPorReglaCasoDeUso.Object,
                _mockLogger.Object));

        Assert.Equal("obtenerNombreArchivoDigitalizacionCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConexionExternaServicioGrpc(
                _mockObtenerDependientesCasoDeUso.Object,
                _mockObtenerPagosInstalmentosCasoDeUso.Object,
                _mockObtenerProductosRequerimientoCasoDeUso.Object,
                _mockGenerarRequerimientoCasoDeUso.Object,
                _mockObtenerCancelacionesCustomerSupportCasoDeUso.Object,
                _mockObtenerIncidentesCustomerSupportCasoDeUso.Object,
                _mockObtenerControlCalidadCustomerSupportCasoDeUso.Object,
                _mockObtenerCitasCustomerSupportCasoDeUso.Object,
                _mockObtenerCustomerServiceCustomerSupportCasoDeUso.Object,
                _mockObtenerWelcomeCampaignCustomerSupportCasoDeUso.Object,
                _mockObtenerNombreArchivoDigitalizacionCasoDeUso.Object,
                _mockObtenerServiciosAsistenciaPorClienteCompaniaCasoDeUso.Object,
                _mockCrearSolicitudAsistenciaCustomerSupportCasoDeUso.Object,
                _mockObtenerComplaintCustomerSupportCasoDeUso.Object,
                _mockCalcularIncentivoPorReglaCasoDeUso.Object,
                null!));

        Assert.Equal("logger", ex.ParamName);
    }

    [Fact]
    public async Task ObtenerDependientes_ConNumeroCertificadoVacio_DeberiaRetornarRespuestaConExitoFalse()
    {
        var request = CrearSolicitudGrpc("ObtenerDependientesRequest", "NumeroCertificado", "");
        var context = CrearServerCallContext();

        dynamic resultado = await _servicioGrpc.ObtenerDependientes((dynamic)request, context);

        Assert.False(resultado.Exito);
        Assert.Contains("requiere", resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(resultado.Dependientes);
    }

    [Fact]
    public async Task ObtenerDependientes_ConNumeroCertificadoNull_DeberiaRetornarRespuestaConExitoFalse()
    {
        var request = CrearSolicitudGrpc("ObtenerDependientesRequest", "NumeroCertificado", null);
        var context = CrearServerCallContext();

        dynamic resultado = await _servicioGrpc.ObtenerDependientes((dynamic)request, context);

        Assert.False(resultado.Exito);
        Assert.Contains("requiere", resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ObtenerDependientes_ConNumeroCertificadoValido_DeberiaRetornarDependientes()
    {
        const string numeroCertificado = "CERT-123";
        var dependientesEsperados = new List<DependienteAffinityDto>
        {
            new()
            {
                Dependent_id = 1,
                Identification = "1234567890",
                Identification_type = "C",
                Names = "Juan",
                Surnames = "Pérez",
                Birthdate = "01-01-2000",
                Relationship = "Hijo/a",
                Gender = "M",
                Age = 24
            }
        };

        _mockObtenerDependientesCasoDeUso
            .Setup(c => c.EjecutarAsync(numeroCertificado, It.IsAny<CancellationToken>()))
            .ReturnsAsync(dependientesEsperados);

        var request = CrearSolicitudGrpc("ObtenerDependientesRequest", "NumeroCertificado", numeroCertificado);
        var context = CrearServerCallContext();

        dynamic resultado = await _servicioGrpc.ObtenerDependientes((dynamic)request, context);

        Assert.True(resultado.Exito);
        Assert.Single(resultado.Dependientes);
        Assert.Equal(dependientesEsperados[0].Dependent_id, resultado.Dependientes[0].DependentId);
        Assert.Equal(dependientesEsperados[0].Names, resultado.Dependientes[0].Names);
    }

    [Fact]
    public async Task ObtenerDependientes_ConListaVacia_DeberiaRetornarRespuestaExitosoConListaVacia()
    {
        const string numeroCertificado = "CERT-123";
        _mockObtenerDependientesCasoDeUso
            .Setup(c => c.EjecutarAsync(numeroCertificado, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DependienteAffinityDto>());

        var request = CrearSolicitudGrpc("ObtenerDependientesRequest", "NumeroCertificado", numeroCertificado);
        var context = CrearServerCallContext();

        dynamic resultado = await _servicioGrpc.ObtenerDependientes((dynamic)request, context);

        Assert.True(resultado.Exito);
        Assert.Empty(resultado.Dependientes);
    }

    [Fact]
    public async Task ObtenerDependientes_ConExcepcion_DeberiaLanzarRpcException()
    {
        const string numeroCertificado = "CERT-123";
        _mockObtenerDependientesCasoDeUso
            .Setup(c => c.EjecutarAsync(numeroCertificado, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error interno"));

        var request = CrearSolicitudGrpc("ObtenerDependientesRequest", "NumeroCertificado", numeroCertificado);
        var context = CrearServerCallContext();

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            _servicioGrpc.ObtenerDependientes((dynamic)request, context));

        Assert.Equal(StatusCode.Internal, ex.StatusCode);
        Assert.Contains("Error al obtener dependientes", ex.Status.Detail);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains("Error en gRPC ObtenerDependientes")),
                It.IsAny<Exception>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentos_ConIdContratoVacio_DeberiaRetornarRespuestaConExitoFalse()
    {
        var request = CrearSolicitudGrpc("ObtenerPagosInstalmentosRequest", "IdContrato", "");
        var context = CrearServerCallContext();

        dynamic resultado = await _servicioGrpc.ObtenerPagosInstalmentos((dynamic)request, context);

        Assert.False(resultado.Exito);
        Assert.Contains("requerido", resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
        Assert.Null(resultado.Pagos);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentos_ConIdContratoNull_DeberiaRetornarRespuestaConExitoFalse()
    {
        var request = CrearSolicitudGrpc("ObtenerPagosInstalmentosRequest", "IdContrato", null);
        var context = CrearServerCallContext();

        dynamic resultado = await _servicioGrpc.ObtenerPagosInstalmentos((dynamic)request, context);

        Assert.False(resultado.Exito);
        Assert.Contains("requerido", resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentos_ConIdContratoValido_DeberiaRetornarPagos()
    {
        const string idContrato = "CONTRACT-123";
        var pagosEsperados = new PagosInstalmentosAffinityDto
        {
            Total = 1000.00m,
            TotalPaid = 500.00m,
            TotalCreditNote = 0m,
            Installments = new List<InstalmentoAffinityDto>
            {
                new()
                {
                    PaymentInstallmentId = 1,
                    ContractId = 123,
                    PaymentInstallmentNumber = 1,
                    DateToPay = "2024-01-01",
                    CreatedDate = "2023-12-01",
                    DatePaid = "2024-01-01",
                    InstallmentAmount = 500.00m,
                    InstallmentStatusName = "Pagado"
                }
            }
        };

        _mockObtenerPagosInstalmentosCasoDeUso
            .Setup(c => c.EjecutarAsync(idContrato, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pagosEsperados);

        var request = CrearSolicitudGrpc("ObtenerPagosInstalmentosRequest", "IdContrato", idContrato);
        var context = CrearServerCallContext();

        dynamic resultado = await _servicioGrpc.ObtenerPagosInstalmentos((dynamic)request, context);

        Assert.True(resultado.Exito);
        Assert.NotNull(resultado.Pagos);
        Assert.Equal((double)pagosEsperados.Total, resultado.Pagos.Total);
        Assert.Equal((double)pagosEsperados.TotalPaid, resultado.Pagos.TotalPaid);
        Assert.Single(resultado.Pagos.Installments);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentos_ConNull_DeberiaRetornarRespuestaConExitoFalse()
    {
        const string idContrato = "CONTRACT-123";
        _mockObtenerPagosInstalmentosCasoDeUso
            .Setup(c => c.EjecutarAsync(idContrato, It.IsAny<CancellationToken>()))
            .ReturnsAsync((PagosInstalmentosAffinityDto?)null);

        var request = CrearSolicitudGrpc("ObtenerPagosInstalmentosRequest", "IdContrato", idContrato);
        var context = CrearServerCallContext();

        dynamic resultado = await _servicioGrpc.ObtenerPagosInstalmentos((dynamic)request, context);

        Assert.False(resultado.Exito);
        Assert.Contains("No se encontraron pagos", resultado.Mensaje);
        Assert.Null(resultado.Pagos);
    }

    [Fact]
    public async Task ObtenerPagosInstalmentos_ConExcepcion_DeberiaLanzarRpcException()
    {
        const string idContrato = "CONTRACT-123";
        _mockObtenerPagosInstalmentosCasoDeUso
            .Setup(c => c.EjecutarAsync(idContrato, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error interno"));

        var request = CrearSolicitudGrpc("ObtenerPagosInstalmentosRequest", "IdContrato", idContrato);
        var context = CrearServerCallContext();

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            _servicioGrpc.ObtenerPagosInstalmentos((dynamic)request, context));

        Assert.Equal(StatusCode.Internal, ex.StatusCode);
        Assert.Contains("Error al obtener pagos", ex.Status.Detail);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains("Error en gRPC ObtenerPagosInstalmentos")),
                It.IsAny<Exception>()),
            Times.Once);
    }

    #region ObtenerProductosRequerimiento

    [Fact]
    public async Task ObtenerProductosRequerimiento_ConIdCompaniaVacio_DeberiaRetornarRespuestaConExitoFalse()
    {
        var resultadoUseCase = new ObtenerProductosRequerimientoResultado
        {
            Exito = false,
            Mensaje = "El ID de compañía es requerido"
        };
        _mockObtenerProductosRequerimientoCasoDeUso
            .Setup(c => c.EjecutarAsync(It.Is<(string, string)>(p => string.IsNullOrWhiteSpace(p.Item1)), It.IsAny<CancellationToken>()))
            .ReturnsAsync(resultadoUseCase);

        var request = CrearSolicitudGrpc("ObtenerProductosRequerimientoRequest", "IdCompania", "");
        var context = CrearServerCallContext();

        dynamic resultado = await _servicioGrpc.ObtenerProductosRequerimiento((dynamic)request, context);

        Assert.False(resultado.Exito);
        Assert.Contains("compañía", (string)resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(resultado.Productos);
    }

    [Fact]
    public async Task ObtenerProductosRequerimiento_ConIdCompaniaNull_DeberiaRetornarRespuestaConExitoFalse()
    {
        var resultadoUseCase = new ObtenerProductosRequerimientoResultado
        {
            Exito = false,
            Mensaje = "El ID de compañía es requerido"
        };
        _mockObtenerProductosRequerimientoCasoDeUso
            .Setup(c => c.EjecutarAsync(It.Is<(string, string)>(p => string.IsNullOrWhiteSpace(p.Item1)), It.IsAny<CancellationToken>()))
            .ReturnsAsync(resultadoUseCase);

        var request = CrearSolicitudGrpc("ObtenerProductosRequerimientoRequest", "IdCompania", null);
        var context = CrearServerCallContext();

        dynamic resultado = await _servicioGrpc.ObtenerProductosRequerimiento((dynamic)request, context);

        Assert.False(resultado.Exito);
        Assert.Contains("compañía", (string)resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ObtenerProductosRequerimiento_ConIdentificacionVacia_DeberiaRetornarRespuestaConExitoFalse()
    {
        var resultadoUseCase = new ObtenerProductosRequerimientoResultado
        {
            Exito = false,
            Mensaje = "La identificación es requerida"
        };
        _mockObtenerProductosRequerimientoCasoDeUso
            .Setup(c => c.EjecutarAsync(It.Is<(string, string)>(p => string.IsNullOrWhiteSpace(p.Item2)), It.IsAny<CancellationToken>()))
            .ReturnsAsync(resultadoUseCase);

        var request = CrearSolicitudGrpc("ObtenerProductosRequerimientoRequest", "IdCompania", "9");
        var tipo = request.GetType();
        tipo.GetProperty("Identificacion")?.SetValue(request, "");
        var context = CrearServerCallContext();

        dynamic resultado = await _servicioGrpc.ObtenerProductosRequerimiento((dynamic)request, context);

        Assert.False(resultado.Exito);
        Assert.Contains("identificación", (string)resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ObtenerProductosRequerimiento_ConIdentificacionNull_DeberiaRetornarRespuestaConExitoFalse()
    {
        var resultadoUseCase = new ObtenerProductosRequerimientoResultado
        {
            Exito = false,
            Mensaje = "La identificación es requerida"
        };
        _mockObtenerProductosRequerimientoCasoDeUso
            .Setup(c => c.EjecutarAsync(It.Is<(string, string)>(p => string.IsNullOrWhiteSpace(p.Item2)), It.IsAny<CancellationToken>()))
            .ReturnsAsync(resultadoUseCase);

        var request = CrearSolicitudGrpc("ObtenerProductosRequerimientoRequest", "IdCompania", "9");
        var tipo = request.GetType();
        tipo.GetProperty("Identificacion")?.SetValue(request, "");
        var context = CrearServerCallContext();

        dynamic resultado = await _servicioGrpc.ObtenerProductosRequerimiento((dynamic)request, context);

        Assert.False(resultado.Exito);
        Assert.Contains("identificación", (string)resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ObtenerProductosRequerimiento_ConParametrosValidos_DeberiaRetornarProductos()
    {
        const string idCompania = "9";
        const string identificacion = "1306753698";
        var resultadoUseCase = new ObtenerProductosRequerimientoResultado
        {
            Exito = true,
            Mensaje = "Productos obtenidos exitosamente",
            Productos = new List<ProductoRequerimientoItemDto>
            {
                new()
                {
                    Plan = "Plan Básico",
                    ClientId = 123,
                    StartDate = "2024-01-01",
                    EndDate = "2024-12-31",
                    ContractId = 456,
                    CertificateNumber = "CERT-123"
                },
                new()
                {
                    Plan = "Plan Premium",
                    ClientId = 123,
                    StartDate = "2024-06-01",
                    EndDate = "2025-05-31",
                    ContractId = 789,
                    CertificateNumber = "CERT-456"
                }
            }
        };

        var parametros = (idCompania, identificacion);
        _mockObtenerProductosRequerimientoCasoDeUso
            .Setup(c => c.EjecutarAsync(parametros, It.IsAny<CancellationToken>()))
            .ReturnsAsync(resultadoUseCase);

        var request = CrearSolicitudGrpc("ObtenerProductosRequerimientoRequest", "IdCompania", idCompania);
        var propiedadIdentificacion = request.GetType().GetProperty("Identificacion");
        propiedadIdentificacion?.SetValue(request, identificacion);
        var context = CrearServerCallContext();

        dynamic resultado = await _servicioGrpc.ObtenerProductosRequerimiento((dynamic)request, context);

        Assert.True(resultado.Exito);
        Assert.Equal(2, resultado.Productos.Count);
        Assert.Equal("Plan Básico", (string)resultado.Productos[0].Plan);
        Assert.Equal(123, (int)resultado.Productos[0].ClientId);
        Assert.Equal("Plan Premium", (string)resultado.Productos[1].Plan);
    }

    [Fact]
    public async Task ObtenerProductosRequerimiento_ConListaVacia_DeberiaRetornarRespuestaExitosoConListaVacia()
    {
        const string idCompania = "9";
        const string identificacion = "1306753698";
        var resultadoUseCase = new ObtenerProductosRequerimientoResultado
        {
            Exito = true,
            Mensaje = "Productos obtenidos exitosamente"
        };

        var parametros = (idCompania, identificacion);
        _mockObtenerProductosRequerimientoCasoDeUso
            .Setup(c => c.EjecutarAsync(parametros, It.IsAny<CancellationToken>()))
            .ReturnsAsync(resultadoUseCase);

        var request = CrearSolicitudGrpc("ObtenerProductosRequerimientoRequest", "IdCompania", idCompania);
        var propiedadIdentificacion = request.GetType().GetProperty("Identificacion");
        propiedadIdentificacion?.SetValue(request, identificacion);
        var context = CrearServerCallContext();

        dynamic resultado = await _servicioGrpc.ObtenerProductosRequerimiento((dynamic)request, context);

        Assert.True(resultado.Exito);
        Assert.Empty(resultado.Productos);
    }

    [Fact]
    public async Task ObtenerProductosRequerimiento_ConExcepcion_DeberiaLanzarRpcException()
    {
        const string idCompania = "9";
        const string identificacion = "1306753698";
        var parametros = (idCompania, identificacion);
        _mockObtenerProductosRequerimientoCasoDeUso
            .Setup(c => c.EjecutarAsync(parametros, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error interno"));

        var request = CrearSolicitudGrpc("ObtenerProductosRequerimientoRequest", "IdCompania", idCompania);
        var propiedadIdentificacion = request.GetType().GetProperty("Identificacion");
        propiedadIdentificacion?.SetValue(request, identificacion);
        var context = CrearServerCallContext();

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            _servicioGrpc.ObtenerProductosRequerimiento((dynamic)request, context));

        Assert.Equal(StatusCode.Internal, ex.StatusCode);
        Assert.Contains("Error al obtener productos", ex.Status.Detail);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains("Error en gRPC ObtenerProductosRequerimiento")),
                It.IsAny<Exception>()),
            Times.Once);
    }

    #endregion

    #region GenerarRequerimiento

    [Fact]
    public async Task GenerarRequerimiento_ConCompanyIdVacio_DeberiaRetornarRespuestaConExitoFalse()
    {
        var request = CrearSolicitudGrpc("GenerarRequerimientoRequest", "CompanyId", "");
        var context = CrearServerCallContext();

        dynamic resultado = await _servicioGrpc.GenerarRequerimiento((dynamic)request, context);

        Assert.False(resultado.Exito);
        Assert.Contains("company_id", resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GenerarRequerimiento_ConCompanyIdNull_DeberiaRetornarRespuestaConExitoFalse()
    {
        var request = CrearSolicitudGrpc("GenerarRequerimientoRequest", "CompanyId", null);
        var context = CrearServerCallContext();

        dynamic resultado = await _servicioGrpc.GenerarRequerimiento((dynamic)request, context);

        Assert.False(resultado.Exito);
        Assert.Contains("company_id", resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GenerarRequerimiento_ConIdentificacionVacia_DeberiaRetornarRespuestaConExitoFalse()
    {
        var request = CrearSolicitudGrpc("GenerarRequerimientoRequest", "Identificacion", "");
        var context = CrearServerCallContext();

        dynamic resultado = await _servicioGrpc.GenerarRequerimiento((dynamic)request, context);

        Assert.False(resultado.Exito);
        Assert.Contains("identificacion", resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GenerarRequerimiento_ConClientIdVacio_DeberiaRetornarRespuestaConExitoFalse()
    {
        var request = CrearSolicitudGrpc("GenerarRequerimientoRequest", "ClientId", "");
        var context = CrearServerCallContext();

        dynamic resultado = await _servicioGrpc.GenerarRequerimiento((dynamic)request, context);

        Assert.False(resultado.Exito);
        Assert.Contains("client_id", resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GenerarRequerimiento_ConCompanyIdNoNumerico_DeberiaRetornarRespuestaConExitoFalse()
    {
        var request = CrearGenerarRequerimientoRequestValido();
        var tipo = request.GetType();
        tipo.GetProperty("CompanyId")?.SetValue(request, "abc");
        var context = CrearServerCallContext();

        dynamic resultado = await _servicioGrpc.GenerarRequerimiento((dynamic)request, context);

        Assert.False(resultado.Exito);
        Assert.Contains("company_id", resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GenerarRequerimiento_ConCompanyIdCero_DeberiaRetornarRespuestaConExitoFalse()
    {
        var request = CrearGenerarRequerimientoRequestValido();
        var tipo = request.GetType();
        tipo.GetProperty("CompanyId")?.SetValue(request, "0");
        var context = CrearServerCallContext();

        dynamic resultado = await _servicioGrpc.GenerarRequerimiento((dynamic)request, context);

        Assert.False(resultado.Exito);
        Assert.Contains("company_id", resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GenerarRequerimiento_ConMultiplesErrores_DeberiaRetornarMensajeConTodosLosErrores()
    {
        var request = CrearSolicitudGrpc("GenerarRequerimientoRequest", "CompanyId", "");
        var tipo = request.GetType();
        tipo.GetProperty("Identificacion")?.SetValue(request, "");
        tipo.GetProperty("ClientId")?.SetValue(request, "");
        var context = CrearServerCallContext();

        dynamic resultado = await _servicioGrpc.GenerarRequerimiento((dynamic)request, context);

        Assert.False(resultado.Exito);
        Assert.Contains("Errores de validación", resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("company_id", resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GenerarRequerimiento_ConRequestValido_DeberiaRetornarRequerimientoGenerado()
    {
        var requerimientoEsperado = new GenerarRequerimientoAffinityDto
        {
            RequirementFlowEventId = 789
        };

        _mockGenerarRequerimientoCasoDeUso
            .Setup(c => c.EjecutarAsync(It.IsAny<GenerarRequerimientoAffinityRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(requerimientoEsperado);

        var request = CrearSolicitudGrpc("GenerarRequerimientoRequest", "CompanyId", "9");
        var tipo = request.GetType();
        tipo.GetProperty("Identificacion")?.SetValue(request, "1306753698");
        tipo.GetProperty("ClientId")?.SetValue(request, "123");
        tipo.GetProperty("TypeRequirementId")?.SetValue(request, "1");
        tipo.GetProperty("RequesterTypeId")?.SetValue(request, "2");
        tipo.GetProperty("ContractId")?.SetValue(request, "456");
        tipo.GetProperty("RelationshipRequester")?.SetValue(request, "Titular");
        tipo.GetProperty("RequesterName")?.SetValue(request, "Juan Pérez");
        tipo.GetProperty("ContactPhone")?.SetValue(request, "0999999999");
        var context = CrearServerCallContext();

        dynamic resultado = await _servicioGrpc.GenerarRequerimiento((dynamic)request, context);

        Assert.True(resultado.Exito);
        Assert.NotNull(resultado.Requerimiento);
        Assert.Equal(requerimientoEsperado.RequirementFlowEventId, resultado.Requerimiento.RequirementFlowEventId);
    }

    [Fact]
    public async Task GenerarRequerimiento_ConObservationOpcional_DeberiaGenerarCorrectamente()
    {
        var requerimientoEsperado = new GenerarRequerimientoAffinityDto
        {
            RequirementFlowEventId = 789
        };

        _mockGenerarRequerimientoCasoDeUso
            .Setup(c => c.EjecutarAsync(It.IsAny<GenerarRequerimientoAffinityRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(requerimientoEsperado);

        var request = CrearSolicitudGrpc("GenerarRequerimientoRequest", "CompanyId", "9");
        var tipo = request.GetType();
        tipo.GetProperty("Identificacion")?.SetValue(request, "1306753698");
        tipo.GetProperty("ClientId")?.SetValue(request, "123");
        tipo.GetProperty("TypeRequirementId")?.SetValue(request, "1");
        tipo.GetProperty("RequesterTypeId")?.SetValue(request, "2");
        tipo.GetProperty("ContractId")?.SetValue(request, "456");
        tipo.GetProperty("RelationshipRequester")?.SetValue(request, "Titular");
        tipo.GetProperty("RequesterName")?.SetValue(request, "Juan Pérez");
        tipo.GetProperty("ContactPhone")?.SetValue(request, "0999999999");
        tipo.GetProperty("Observation")?.SetValue(request, "Observación opcional");
        var context = CrearServerCallContext();

        dynamic resultado = await _servicioGrpc.GenerarRequerimiento((dynamic)request, context);

        Assert.True(resultado.Exito);
        Assert.NotNull(resultado.Requerimiento);
    }

    [Fact]
    public async Task GenerarRequerimiento_ConCasoDeUsoRetornandoNull_DeberiaRetornarRespuestaConExitoFalse()
    {
        _mockGenerarRequerimientoCasoDeUso
            .Setup(c => c.EjecutarAsync(It.IsAny<GenerarRequerimientoAffinityRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GenerarRequerimientoAffinityDto?)null);

        var request = CrearSolicitudGrpc("GenerarRequerimientoRequest", "CompanyId", "9");
        var tipo = request.GetType();
        tipo.GetProperty("Identificacion")?.SetValue(request, "1306753698");
        tipo.GetProperty("ClientId")?.SetValue(request, "123");
        tipo.GetProperty("TypeRequirementId")?.SetValue(request, "1");
        tipo.GetProperty("RequesterTypeId")?.SetValue(request, "2");
        tipo.GetProperty("ContractId")?.SetValue(request, "456");
        tipo.GetProperty("RelationshipRequester")?.SetValue(request, "Titular");
        tipo.GetProperty("RequesterName")?.SetValue(request, "Juan Pérez");
        tipo.GetProperty("ContactPhone")?.SetValue(request, "0999999999");
        var context = CrearServerCallContext();

        dynamic resultado = await _servicioGrpc.GenerarRequerimiento((dynamic)request, context);

        Assert.False(resultado.Exito);
        Assert.Contains("No se pudo generar", resultado.Mensaje);
    }

    [Fact]
    public async Task GenerarRequerimiento_ConExcepcion_DeberiaLanzarRpcException()
    {
        _mockGenerarRequerimientoCasoDeUso
            .Setup(c => c.EjecutarAsync(It.IsAny<GenerarRequerimientoAffinityRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error interno"));

        var request = CrearSolicitudGrpc("GenerarRequerimientoRequest", "CompanyId", "9");
        var tipo = request.GetType();
        tipo.GetProperty("Identificacion")?.SetValue(request, "1306753698");
        tipo.GetProperty("ClientId")?.SetValue(request, "123");
        tipo.GetProperty("TypeRequirementId")?.SetValue(request, "1");
        tipo.GetProperty("RequesterTypeId")?.SetValue(request, "2");
        tipo.GetProperty("ContractId")?.SetValue(request, "456");
        tipo.GetProperty("RelationshipRequester")?.SetValue(request, "Titular");
        tipo.GetProperty("RequesterName")?.SetValue(request, "Juan Pérez");
        tipo.GetProperty("ContactPhone")?.SetValue(request, "0999999999");
        var context = CrearServerCallContext();

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            _servicioGrpc.GenerarRequerimiento((dynamic)request, context));

        Assert.Equal(StatusCode.Internal, ex.StatusCode);
        Assert.Contains("Error al generar requerimiento", ex.Status.Detail);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains("Error en gRPC GenerarRequerimiento")),
                It.IsAny<Exception>()),
            Times.Once);
    }

    #endregion

    [Fact]
    public async Task ObtenerNombreArchivoDigitalizacion_ConRespuestaJsonExitoso_DeberiaRetornarNombreArchivo()
    {
        const int contractId = 2245523;
        const string nombreArchivoEsperado = "contrato_2245523.pdf";
        var contenidoJson = System.Text.Json.JsonSerializer.Serialize(new
        {
            status = true,
            data = new { file_name = nombreArchivoEsperado },
            error = new { code = 0, title = "", message = "", debugMessage = "" },
            message = "OK"
        });
        var resultadoCasoDeUso = new ResultadoObtenerNombreArchivoDigitalizacion
        {
            CodigoEstado = 200,
            TipoContenido = "application/json",
            Contenido = System.Text.Encoding.UTF8.GetBytes(contenidoJson)
        };

        _mockObtenerNombreArchivoDigitalizacionCasoDeUso
            .Setup(c => c.EjecutarAsync(contractId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(resultadoCasoDeUso);

        var request = CrearObtenerNombreArchivoDigitalizacionRequest(contractId);
        var context = CrearServerCallContext();

        dynamic resultado = await _servicioGrpc.ObtenerNombreArchivoDigitalizacion((dynamic)request, context);

        Assert.True(resultado.Exito);
        Assert.Equal(nombreArchivoEsperado, resultado.NombreArchivo);
        Assert.Contains("correctamente", (string)resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ObtenerNombreArchivoDigitalizacion_ConRespuestaJsonError_DeberiaRetornarExitoFalse()
    {
        const int contractId = 2245523;
        var contenidoJson = System.Text.Json.JsonSerializer.Serialize(new
        {
            status = false,
            data = (object?)null,
            error = new { code = -1, title = "Error", message = "Object reference not set to an instance of an object.", debugMessage = "" },
            message = "Ha ocurrido un error"
        });
        var resultadoCasoDeUso = new ResultadoObtenerNombreArchivoDigitalizacion
        {
            CodigoEstado = 200,
            TipoContenido = "application/json",
            Contenido = System.Text.Encoding.UTF8.GetBytes(contenidoJson)
        };

        _mockObtenerNombreArchivoDigitalizacionCasoDeUso
            .Setup(c => c.EjecutarAsync(contractId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(resultadoCasoDeUso);

        var request = CrearObtenerNombreArchivoDigitalizacionRequest(contractId);
        var context = CrearServerCallContext();

        dynamic resultado = await _servicioGrpc.ObtenerNombreArchivoDigitalizacion((dynamic)request, context);

        Assert.False(resultado.Exito);
        Assert.Empty(resultado.NombreArchivo);
        Assert.Contains("Object reference", (string)resultado.Mensaje);
    }

    [Fact]
    public async Task ObtenerNombreArchivoDigitalizacion_ConRespuestaTextPlain_DeberiaRetornarNombreArchivo()
    {
        const int contractId = 123;
        const string nombreArchivoEsperado = "documento_123.txt";
        var resultadoCasoDeUso = new ResultadoObtenerNombreArchivoDigitalizacion
        {
            CodigoEstado = 200,
            TipoContenido = "text/plain",
            Contenido = System.Text.Encoding.UTF8.GetBytes(nombreArchivoEsperado)
        };

        _mockObtenerNombreArchivoDigitalizacionCasoDeUso
            .Setup(c => c.EjecutarAsync(contractId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(resultadoCasoDeUso);

        var request = CrearObtenerNombreArchivoDigitalizacionRequest(contractId);
        var context = CrearServerCallContext();

        dynamic resultado = await _servicioGrpc.ObtenerNombreArchivoDigitalizacion((dynamic)request, context);

        Assert.True(resultado.Exito);
        Assert.Equal(nombreArchivoEsperado, resultado.NombreArchivo);
    }

    [Fact]
    public async Task ObtenerNombreArchivoDigitalizacion_ConContenidoVacio_DeberiaRetornarExitoFalse()
    {
        const int contractId = 999;
        var resultadoCasoDeUso = new ResultadoObtenerNombreArchivoDigitalizacion
        {
            CodigoEstado = 200,
            TipoContenido = "application/json",
            Contenido = Array.Empty<byte>()
        };

        _mockObtenerNombreArchivoDigitalizacionCasoDeUso
            .Setup(c => c.EjecutarAsync(contractId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(resultadoCasoDeUso);

        var request = CrearObtenerNombreArchivoDigitalizacionRequest(contractId);
        var context = CrearServerCallContext();

        dynamic resultado = await _servicioGrpc.ObtenerNombreArchivoDigitalizacion((dynamic)request, context);

        Assert.False(resultado.Exito);
        Assert.Empty(resultado.NombreArchivo);
        Assert.Contains("No se recibió respuesta", (string)resultado.Mensaje);
    }

    [Fact]
    public async Task ObtenerNombreArchivoDigitalizacion_ConExcepcion_DeberiaLanzarRpcException()
    {
        const int contractId = 2245523;
        _mockObtenerNombreArchivoDigitalizacionCasoDeUso
            .Setup(c => c.EjecutarAsync(contractId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("BaseUrl no configurado"));

        var request = CrearObtenerNombreArchivoDigitalizacionRequest(contractId);
        var context = CrearServerCallContext();

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            _servicioGrpc.ObtenerNombreArchivoDigitalizacion((dynamic)request, context));

        Assert.Equal(StatusCode.Internal, ex.StatusCode);
        Assert.Contains("Error al obtener nombre de archivo", ex.Status.Detail);
        _mockLogger.Verify(
            l => l.Error(
                It.Is<string>(s => s.Contains("Error en gRPC ObtenerNombreArchivoDigitalizacion")),
                It.IsAny<Exception>()),
            Times.Once);
    }
}
