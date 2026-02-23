using Grpc.Core;
using Moq;
using SaludSa.Compartido.Grpc.ConexionExterna;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.ConexionExterna.Api.Grpc;
using SaludSa.ConexionExterna.Core.Aplicacion.Contratos;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Api.PruebasUnitarias.Grpc;

/// <summary>
/// Pruebas unitarias para <see cref="ConexionExternaServicioGrpc"/>.
/// </summary>
public class ConexionExternaServicioGrpcPruebasUnitarias
{
    private readonly Mock<IObtenerDependientesAffinityCasoDeUso> _mockObtenerDependientesCasoDeUso;
    private readonly Mock<IObtenerPagosInstalmentosAffinityCasoDeUso> _mockObtenerPagosInstalmentosCasoDeUso;
    private readonly Mock<IObtenerCancelacionesCustomerSupportCasoDeUso> _mockObtenerCancelacionesCustomerSupportCasoDeUso;
    private readonly Mock<IObtenerIncidentesCustomerSupportCasoDeUso> _mockObtenerIncidentesCustomerSupportCasoDeUso;
    private readonly Mock<IObtenerControlCalidadCustomerSupportCasoDeUso> _mockObtenerControlCalidadCustomerSupportCasoDeUso;
    private readonly Mock<IObtenerCitasCustomerSupportCasoDeUso> _mockObtenerCitasCustomerSupportCasoDeUso;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly ConexionExternaServicioGrpc _servicioGrpc;

    public ConexionExternaServicioGrpcPruebasUnitarias()
    {
        _mockObtenerDependientesCasoDeUso = new Mock<IObtenerDependientesAffinityCasoDeUso>();
        _mockObtenerPagosInstalmentosCasoDeUso = new Mock<IObtenerPagosInstalmentosAffinityCasoDeUso>();
        _mockObtenerCancelacionesCustomerSupportCasoDeUso = new Mock<IObtenerCancelacionesCustomerSupportCasoDeUso>();
        _mockObtenerIncidentesCustomerSupportCasoDeUso = new Mock<IObtenerIncidentesCustomerSupportCasoDeUso>();
        _mockObtenerControlCalidadCustomerSupportCasoDeUso = new Mock<IObtenerControlCalidadCustomerSupportCasoDeUso>();
        _mockObtenerCitasCustomerSupportCasoDeUso = new Mock<IObtenerCitasCustomerSupportCasoDeUso>();
        _mockLogger = new Mock<ILoggerPort>();

        _servicioGrpc = new ConexionExternaServicioGrpc(
            _mockObtenerDependientesCasoDeUso.Object,
            _mockObtenerPagosInstalmentosCasoDeUso.Object,
            _mockObtenerCancelacionesCustomerSupportCasoDeUso.Object,
            _mockObtenerIncidentesCustomerSupportCasoDeUso.Object,
            _mockObtenerControlCalidadCustomerSupportCasoDeUso.Object,
            _mockObtenerCitasCustomerSupportCasoDeUso.Object,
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
                _mockObtenerCancelacionesCustomerSupportCasoDeUso.Object,
                _mockObtenerIncidentesCustomerSupportCasoDeUso.Object,
                _mockObtenerControlCalidadCustomerSupportCasoDeUso.Object,
                _mockObtenerCitasCustomerSupportCasoDeUso.Object,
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
                _mockObtenerCancelacionesCustomerSupportCasoDeUso.Object,
                _mockObtenerIncidentesCustomerSupportCasoDeUso.Object,
                _mockObtenerControlCalidadCustomerSupportCasoDeUso.Object,
                _mockObtenerCitasCustomerSupportCasoDeUso.Object,
                _mockLogger.Object));

        Assert.Equal("obtenerPagosInstalmentosCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConObtenerCancelacionesCustomerSupportCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConexionExternaServicioGrpc(
                _mockObtenerDependientesCasoDeUso.Object,
                _mockObtenerPagosInstalmentosCasoDeUso.Object,
                null!,
                _mockObtenerIncidentesCustomerSupportCasoDeUso.Object,
                _mockObtenerControlCalidadCustomerSupportCasoDeUso.Object,
                _mockObtenerCitasCustomerSupportCasoDeUso.Object,
                _mockLogger.Object));

        Assert.Equal("obtenerCancelacionesCustomerSupportCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConexionExternaServicioGrpc(
                _mockObtenerDependientesCasoDeUso.Object,
                _mockObtenerPagosInstalmentosCasoDeUso.Object,
                _mockObtenerCancelacionesCustomerSupportCasoDeUso.Object,
                _mockObtenerIncidentesCustomerSupportCasoDeUso.Object,
                _mockObtenerControlCalidadCustomerSupportCasoDeUso.Object,
                _mockObtenerCitasCustomerSupportCasoDeUso.Object,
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
        Assert.Contains("requerido", resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(resultado.Dependientes);
    }

    [Fact]
    public async Task ObtenerDependientes_ConNumeroCertificadoNull_DeberiaRetornarRespuestaConExitoFalse()
    {
        var request = CrearSolicitudGrpc("ObtenerDependientesRequest", "NumeroCertificado", null);
        var context = CrearServerCallContext();

        dynamic resultado = await _servicioGrpc.ObtenerDependientes((dynamic)request, context);

        Assert.False(resultado.Exito);
        Assert.Contains("requerido", resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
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
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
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
                It.IsAny<Exception>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }
}
