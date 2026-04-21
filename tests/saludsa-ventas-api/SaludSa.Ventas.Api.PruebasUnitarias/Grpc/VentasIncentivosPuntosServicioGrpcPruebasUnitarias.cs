using System.Text.Json;
using Grpc.Core;
using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Grpc.Incentivos;
using SaludSa.Compartido.Grpc.VentasIncentivosPuntos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Api.Grpc;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;

namespace SaludSa.Ventas.Api.PruebasUnitarias.Grpc;

/// <summary>
/// Pruebas unitarias para <see cref="VentasIncentivosPuntosServicioGrpc"/> (exportación vía gRPC, equivalente a las consultas HTTP de incentivos por puntos).
/// </summary>
public class VentasIncentivosPuntosServicioGrpcPruebasUnitarias
{
    private static readonly IReadOnlyList<PerfilIncentivoExportacionEntrada> PerfilesPruebaGrpc =
        new List<PerfilIncentivoExportacionEntrada>
        {
            new()
            {
                IdPerfil = Guid.Parse("3fa85f64-5717-4562-b3fc-2c963f66afa6"),
                CodigoPerfil = "VENDEDOR"
            }
        };

    private static readonly DateTime InicioMes = new(2024, 5, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime FinMes = new(2024, 5, 31, 0, 0, 0, DateTimeKind.Utc);

    private static ServerCallContext CrearServerCallContext()
    {
        return new ServerCallContextPruebas(CancellationToken.None);
    }

    private static string SerializarSolicitud(ConsultarIncentivosPuntosSolicitudDto dto)
    {
        return JsonSerializer.Serialize(dto, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });
    }

    private static IncentivosPuntosExportacionSolicitud CrearSolicitudExportacionConPerfiles(string solicitudJson)
    {
        var solicitud = new IncentivosPuntosExportacionSolicitud { SolicitudJson = solicitudJson };
        IncentivosExportacionPerfilesGrpcMapeador.AsignarAPuntos(PerfilesPruebaGrpc, solicitud);
        return solicitud;
    }

    [Fact]
    public void Constructor_ConCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new VentasIncentivosPuntosServicioGrpc(null!, Mock.Of<ILoggerPort>()));

        Assert.Equal("consultarIncentivosPuntosCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new VentasIncentivosPuntosServicioGrpc(Mock.Of<IConsultarIncentivosPuntosCasoDeUso>(), null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task ConsultarResumenPorMesParaExportacion_SolicitudJsonVacio_DeberiaLanzarRpcInvalidArgument()
    {
        var servicio = new VentasIncentivosPuntosServicioGrpc(
            Mock.Of<IConsultarIncentivosPuntosCasoDeUso>(),
            Mock.Of<ILoggerPort>());
        var request = new IncentivosPuntosExportacionSolicitud { SolicitudJson = "   " };

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            servicio.ConsultarResumenPorMesParaExportacion(request, CrearServerCallContext()));

        Assert.Equal(StatusCode.InvalidArgument, ex.StatusCode);
        Assert.Contains("solicitud_json", ex.Status.Detail, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ConsultarResumenPorMesParaExportacion_SolicitudJsonInvalido_DeberiaLanzarRpcInvalidArgumentYLoguear()
    {
        var mockLogger = new Mock<ILoggerPort>();
        var servicio = new VentasIncentivosPuntosServicioGrpc(
            Mock.Of<IConsultarIncentivosPuntosCasoDeUso>(),
            mockLogger.Object);
        var request = new IncentivosPuntosExportacionSolicitud { SolicitudJson = "{ no es json" };

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            servicio.ConsultarResumenPorMesParaExportacion(request, CrearServerCallContext()));

        Assert.Equal(StatusCode.InvalidArgument, ex.StatusCode);
        mockLogger.Verify(
            l => l.Error(It.IsAny<string>(), It.IsAny<JsonException>()),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarResumenPorMesParaExportacion_Exitoso_DeberiaQuitarPaginacionYRetornarJson()
    {
        var filas = new List<IncentivosPuntosResumenMesFilaDto>
        {
            new() { Anio = 2024, Mes = 5, EtiquetaMes = "MAY - 2024" }
        };
        var mockCaso = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        mockCaso
            .Setup(x => x.ConsultarResumenPorMesAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(RespuestaConsultaRepositorio<IncentivosPuntosResumenMesFilaDto>.SinPaginacion(filas));
        var mockLogger = new Mock<ILoggerPort>();
        var servicio = new VentasIncentivosPuntosServicioGrpc(mockCaso.Object, mockLogger.Object);
        var compania = Guid.NewGuid().ToString();
        var dto = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = compania,
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Pagina = 3,
            TamanoPagina = 20
        };
        var request = CrearSolicitudExportacionConPerfiles(SerializarSolicitud(dto));

        var respuesta = await servicio.ConsultarResumenPorMesParaExportacion(request, CrearServerCallContext());

        Assert.NotNull(respuesta.DatosJson);
        Assert.Contains("MAY - 2024", respuesta.DatosJson, StringComparison.Ordinal);
        mockCaso.Verify(x => x.ConsultarResumenPorMesAsync(
            It.Is<ConsultarIncentivosPuntosSolicitudDto>(s =>
                s.Pagina == null
                && s.TamanoPagina == null
                && s.CompaniaId == compania),
            It.IsAny<CancellationToken>()),
            Times.Once);
        mockLogger.Verify(
            l => l.Info(It.IsAny<string>(), It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarResumenPorMesParaExportacion_ConCompaniaIdVacioEIdCompania_DeberiaNormalizarAntesDeConsultar()
    {
        var mockCaso = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        mockCaso
            .Setup(x => x.ConsultarResumenPorMesAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(RespuestaConsultaRepositorio<IncentivosPuntosResumenMesFilaDto>.SinPaginacion(new List<IncentivosPuntosResumenMesFilaDto>()));
        var servicio = new VentasIncentivosPuntosServicioGrpc(mockCaso.Object, Mock.Of<ILoggerPort>());
        var id = Guid.NewGuid().ToString();
        var dto = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = string.Empty,
            IdCompania = id,
            FechaInicio = InicioMes,
            FechaFin = FinMes
        };
        var request = CrearSolicitudExportacionConPerfiles(SerializarSolicitud(dto));

        await servicio.ConsultarResumenPorMesParaExportacion(request, CrearServerCallContext());

        mockCaso.Verify(x => x.ConsultarResumenPorMesAsync(
            It.Is<ConsultarIncentivosPuntosSolicitudDto>(s => s.CompaniaId == id && s.IdCompania == id),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarDetalleListadoParaExportacion_Exitoso_DeberiaInvocarCasoDeUso()
    {
        var mockCaso = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        mockCaso
            .Setup(x => x.ConsultarDetalleListadoAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(RespuestaConsultaRepositorio<IncentivosPuntosDetalleListadoFilaDto>.SinPaginacion(new List<IncentivosPuntosDetalleListadoFilaDto>()));
        var servicio = new VentasIncentivosPuntosServicioGrpc(mockCaso.Object, Mock.Of<ILoggerPort>());
        var dto = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes
        };
        var request = CrearSolicitudExportacionConPerfiles(SerializarSolicitud(dto));

        await servicio.ConsultarDetalleListadoParaExportacion(request, CrearServerCallContext());

        mockCaso.Verify(x => x.ConsultarDetalleListadoAsync(
            It.Is<ConsultarIncentivosPuntosSolicitudDto>(s =>
                s.Pagina == null
                && s.TamanoPagina == null
                && s.AgruparDetalleListadoPorVendedor),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarDetallePorPersonaParaExportacion_Exitoso_DeberiaInvocarCasoDeUso()
    {
        var mockCaso = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        mockCaso
            .Setup(x => x.ConsultarDetallePorPersonaAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(RespuestaConsultaRepositorio<IncentivosPuntosDetallePorPersonaDto>.SinPaginacion(new List<IncentivosPuntosDetallePorPersonaDto>()));
        var servicio = new VentasIncentivosPuntosServicioGrpc(mockCaso.Object, Mock.Of<ILoggerPort>());
        var dto = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes,
            Vendedores = new List<string> { Guid.NewGuid().ToString() }
        };
        var request = CrearSolicitudExportacionConPerfiles(SerializarSolicitud(dto));

        await servicio.ConsultarDetallePorPersonaParaExportacion(request, CrearServerCallContext());

        mockCaso.Verify(x => x.ConsultarDetallePorPersonaAsync(
            It.Is<ConsultarIncentivosPuntosSolicitudDto>(s => s.Pagina == null && s.TamanoPagina == null),
            It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ConsultarResumenPorMesParaExportacion_ValidacionDominio_DeberiaLanzarRpcInvalidArgument()
    {
        var mockCaso = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        mockCaso
            .Setup(x => x.ConsultarResumenPorMesAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ValidacionDominioException("fechas"));
        var mockLogger = new Mock<ILoggerPort>();
        var servicio = new VentasIncentivosPuntosServicioGrpc(mockCaso.Object, mockLogger.Object);
        var dto = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes
        };
        var request = CrearSolicitudExportacionConPerfiles(SerializarSolicitud(dto));

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            servicio.ConsultarResumenPorMesParaExportacion(request, CrearServerCallContext()));

        Assert.Equal(StatusCode.InvalidArgument, ex.StatusCode);
        Assert.Equal("fechas", ex.Status.Detail);
        mockLogger.Verify(l => l.Error(It.IsAny<string>(), It.IsAny<ValidacionDominioException>()), Times.Once);
    }

    [Fact]
    public async Task ConsultarDetalleListadoParaExportacion_InvalidOperation_DeberiaLanzarRpcInvalidArgument()
    {
        var mockCaso = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        mockCaso
            .Setup(x => x.ConsultarDetalleListadoAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("regla"));
        var servicio = new VentasIncentivosPuntosServicioGrpc(mockCaso.Object, Mock.Of<ILoggerPort>());
        var dto = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes
        };
        var request = CrearSolicitudExportacionConPerfiles(SerializarSolicitud(dto));

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            servicio.ConsultarDetalleListadoParaExportacion(request, CrearServerCallContext()));

        Assert.Equal(StatusCode.InvalidArgument, ex.StatusCode);
        Assert.Equal("regla", ex.Status.Detail);
    }

    [Fact]
    public async Task ConsultarDetallePorPersonaParaExportacion_Unauthorized_DeberiaLanzarPermissionDenied()
    {
        var mockCaso = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        mockCaso
            .Setup(x => x.ConsultarDetallePorPersonaAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new UnauthorizedAccessException("denegado"));
        var servicio = new VentasIncentivosPuntosServicioGrpc(mockCaso.Object, Mock.Of<ILoggerPort>());
        var dto = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes
        };
        var request = CrearSolicitudExportacionConPerfiles(SerializarSolicitud(dto));

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            servicio.ConsultarDetallePorPersonaParaExportacion(request, CrearServerCallContext()));

        Assert.Equal(StatusCode.PermissionDenied, ex.StatusCode);
        Assert.Equal("denegado", ex.Status.Detail);
    }

    [Fact]
    public async Task ConsultarResumenPorMesParaExportacion_ExcepcionGenerica_DeberiaLanzarRpcInternal()
    {
        var mockCaso = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        mockCaso
            .Setup(x => x.ConsultarResumenPorMesAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("bd"));
        var servicio = new VentasIncentivosPuntosServicioGrpc(mockCaso.Object, Mock.Of<ILoggerPort>());
        var dto = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes
        };
        var request = CrearSolicitudExportacionConPerfiles(SerializarSolicitud(dto));

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            servicio.ConsultarResumenPorMesParaExportacion(request, CrearServerCallContext()));

        Assert.Equal(StatusCode.Internal, ex.StatusCode);
        Assert.Contains("incentivos por puntos", ex.Status.Detail, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ConsultarResumenPorMesParaExportacion_RpcExceptionInterna_DeberiaPreservarStatus()
    {
        var mockCaso = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        mockCaso
            .Setup(x => x.ConsultarResumenPorMesAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RpcException(new Status(StatusCode.AlreadyExists, "duplicado")));
        var servicio = new VentasIncentivosPuntosServicioGrpc(mockCaso.Object, Mock.Of<ILoggerPort>());
        var dto = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes
        };
        var request = CrearSolicitudExportacionConPerfiles(SerializarSolicitud(dto));

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            servicio.ConsultarResumenPorMesParaExportacion(request, CrearServerCallContext()));

        Assert.Equal(StatusCode.AlreadyExists, ex.StatusCode);
        Assert.Equal("duplicado", ex.Status.Detail);
    }

    [Fact]
    public async Task ConsultarResumenPorMesParaExportacion_JsonMuyLargo_DeberiaRegistrarDebugConTruncado()
    {
        var largo = new string('Z', 4500);
        var filas = new List<IncentivosPuntosResumenMesFilaDto>
        {
            new() { Anio = 2024, Mes = 5, EtiquetaMes = largo }
        };
        var mockCaso = new Mock<IConsultarIncentivosPuntosCasoDeUso>();
        mockCaso
            .Setup(x => x.ConsultarResumenPorMesAsync(It.IsAny<ConsultarIncentivosPuntosSolicitudDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(RespuestaConsultaRepositorio<IncentivosPuntosResumenMesFilaDto>.SinPaginacion(filas));
        var mockLogger = new Mock<ILoggerPort>();
        var servicio = new VentasIncentivosPuntosServicioGrpc(mockCaso.Object, mockLogger.Object);
        var dto = new ConsultarIncentivosPuntosSolicitudDto
        {
            CompaniaId = Guid.NewGuid().ToString(),
            FechaInicio = InicioMes,
            FechaFin = FinMes
        };
        var request = CrearSolicitudExportacionConPerfiles(SerializarSolicitud(dto));

        await servicio.ConsultarResumenPorMesParaExportacion(request, CrearServerCallContext());

        mockLogger.Verify(
            l => l.Debug(It.Is<string>(m => m.Contains("truncada", StringComparison.OrdinalIgnoreCase))),
            Times.Once);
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

        protected override AuthContext AuthContextCore =>
            new("test", new Dictionary<string, List<AuthProperty>>());

        protected override ContextPropagationToken CreatePropagationTokenCore(ContextPropagationOptions? options)
        {
            throw new NotSupportedException();
        }

        protected override Task WriteResponseHeadersAsyncCore(Metadata responseHeaders)
        {
            return Task.CompletedTask;
        }
    }
}
