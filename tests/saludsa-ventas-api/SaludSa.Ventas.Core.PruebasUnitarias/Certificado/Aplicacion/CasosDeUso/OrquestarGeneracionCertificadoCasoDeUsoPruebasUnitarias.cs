using Microsoft.Extensions.Configuration;
using Moq;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using CambiarEstadoVentaResponse = SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CambiarEstadoVentaResponse;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="OrquestarGeneracionCertificadoCasoDeUso"/>.
/// </summary>
public class OrquestarGeneracionCertificadoCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IGenerarCertificadoCasoDeUso> _mockGenerarCertificadoCasoDeUso;
    private readonly Mock<IObtenerCertificadoExistenteCasoDeUso> _mockObtenerCertificadoExistenteCasoDeUso;
    private readonly Mock<IProcesarSalidaPdfCasoDeUso> _mockProcesarSalidaPdfCasoDeUso;
    private readonly Mock<IEnriquecerCertificadoRequestDesdeVentaServicio> _mockEnriquecerRequestServicio;
    private readonly Mock<IEnriquecerCertificadoRequestDesdeVentaConRegistroServicio> _mockEnriquecerRequestConRegistroServicio;
    private readonly Mock<ICambiarEstadoVentaCasoDeUso> _mockCambiarEstadoVentaCasoDeUso;
    private readonly Mock<IConfiguration> _mockConfiguration;
    private readonly Mock<IAprovisionarEstructuraBlobDigitalizacionCertificadoServicio> _mockAprovisionarEstructuraBlob;
    private readonly Mock<ILoggerPort> _mockLogger;

    public OrquestarGeneracionCertificadoCasoDeUsoPruebasUnitarias()
    {
        _mockGenerarCertificadoCasoDeUso = new Mock<IGenerarCertificadoCasoDeUso>();
        _mockObtenerCertificadoExistenteCasoDeUso = new Mock<IObtenerCertificadoExistenteCasoDeUso>();
        _mockProcesarSalidaPdfCasoDeUso = new Mock<IProcesarSalidaPdfCasoDeUso>();
        _mockEnriquecerRequestServicio = new Mock<IEnriquecerCertificadoRequestDesdeVentaServicio>();
        _mockEnriquecerRequestConRegistroServicio = new Mock<IEnriquecerCertificadoRequestDesdeVentaConRegistroServicio>();
        _mockCambiarEstadoVentaCasoDeUso = new Mock<ICambiarEstadoVentaCasoDeUso>();
        _mockConfiguration = new Mock<IConfiguration>();
        _mockAprovisionarEstructuraBlob = new Mock<IAprovisionarEstructuraBlobDigitalizacionCertificadoServicio>();
        _mockAprovisionarEstructuraBlob
            .Setup(a => a.EjecutarSiCorrespondeAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _mockLogger = new Mock<ILoggerPort>();
    }

    private ServiciosEnriquecimientoCertificado CrearServiciosEnriquecimiento() =>
        new(_mockEnriquecerRequestServicio.Object, _mockEnriquecerRequestConRegistroServicio.Object);

    private DependenciasSoporteOrquestacionCertificado CrearSoporteOrquestacion() =>
        new(_mockConfiguration.Object, _mockAprovisionarEstructuraBlob.Object, _mockLogger.Object);

    private OrquestarGeneracionCertificadoCasoDeUso CrearCasoDeUso()
    {
        return new OrquestarGeneracionCertificadoCasoDeUso(
            _mockGenerarCertificadoCasoDeUso.Object,
            _mockObtenerCertificadoExistenteCasoDeUso.Object,
            _mockProcesarSalidaPdfCasoDeUso.Object,
            CrearServiciosEnriquecimiento(),
            _mockCambiarEstadoVentaCasoDeUso.Object,
            CrearSoporteOrquestacion());
    }

    private static GenerarCertificadoRequest CrearRequestValido()
    {
        return new GenerarCertificadoRequest(
            idEmpresa: 1,
            idTipoCliente: 1,
            idPlan: 1,
            idTipoPago: 1,
            IdGrupoProducto: 1,
            NumeroIdentificacion: "1234567890",
            NumeroCertificado: null);
    }

    private static GenerarCertificadoResponse CrearCertificadoResponseValido()
    {
        return new GenerarCertificadoResponse(
            PlantillasHtml: new List<string> { "<html>Certificado</html>" },
            TotalPlantillas: 1,
            VariablesReemplazadas: 5,
            VariablesEncontradas: new List<string> { "NOMBRE", "IDENTIFICACION" });
    }

    [Fact]
    public void Constructor_ConServiciosEnriquecimientoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new OrquestarGeneracionCertificadoCasoDeUso(
                _mockGenerarCertificadoCasoDeUso.Object,
                _mockObtenerCertificadoExistenteCasoDeUso.Object,
                _mockProcesarSalidaPdfCasoDeUso.Object,
                null!,
                _mockCambiarEstadoVentaCasoDeUso.Object,
                CrearSoporteOrquestacion()));

        Assert.Equal("serviciosEnriquecimiento", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConCambiarEstadoVentaCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new OrquestarGeneracionCertificadoCasoDeUso(
                _mockGenerarCertificadoCasoDeUso.Object,
                _mockObtenerCertificadoExistenteCasoDeUso.Object,
                _mockProcesarSalidaPdfCasoDeUso.Object,
                CrearServiciosEnriquecimiento(),
                null!,
                CrearSoporteOrquestacion()));

        Assert.Equal("cambiarEstadoVentaCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConSoporteOrquestacionNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new OrquestarGeneracionCertificadoCasoDeUso(
                _mockGenerarCertificadoCasoDeUso.Object,
                _mockObtenerCertificadoExistenteCasoDeUso.Object,
                _mockProcesarSalidaPdfCasoDeUso.Object,
                CrearServiciosEnriquecimiento(),
                _mockCambiarEstadoVentaCasoDeUso.Object,
                null!));

        Assert.Equal("soporteOrquestacion", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            new OrquestarGeneracionCertificadoCasoDeUso(
                _mockGenerarCertificadoCasoDeUso.Object,
                _mockObtenerCertificadoExistenteCasoDeUso.Object,
                _mockProcesarSalidaPdfCasoDeUso.Object,
                CrearServiciosEnriquecimiento(),
                _mockCambiarEstadoVentaCasoDeUso.Object,
                new DependenciasSoporteOrquestacionCertificado(
                    _mockConfiguration.Object,
                    _mockAprovisionarEstructuraBlob.Object,
                    null!)));

        Assert.Equal("soporteOrquestacion", ex.ParamName);
        Assert.Contains("LoggerEventGrid", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Constructor_ConAprovisionarEstructuraBlobNull_DeberiaLanzarArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            new OrquestarGeneracionCertificadoCasoDeUso(
                _mockGenerarCertificadoCasoDeUso.Object,
                _mockObtenerCertificadoExistenteCasoDeUso.Object,
                _mockProcesarSalidaPdfCasoDeUso.Object,
                CrearServiciosEnriquecimiento(),
                _mockCambiarEstadoVentaCasoDeUso.Object,
                new DependenciasSoporteOrquestacionCertificado(
                    _mockConfiguration.Object,
                    null!,
                    _mockLogger.Object)));

        Assert.Equal("soporteOrquestacion", ex.ParamName);
        Assert.Contains("AprovisionarEstructuraBlobDigitalizacionCertificado", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task EjecutarAsync_ConCertificadoExistente_DeberiaRetornarCertificadoExistente()
    {
        var request = CrearRequestValido() with { NumeroCertificado = "CERT-001" };
        var certificadoExistente = new byte[] { 1, 2, 3, 4 };

        _mockObtenerCertificadoExistenteCasoDeUso
            .Setup(x => x.ObtenerAsync(
                request.IdVentas,
                request.NumeroCertificado,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(certificadoExistente);

        var casoDeUso = CrearCasoDeUso();
        var resultado = await casoDeUso.EjecutarAsync(request, null);

        Assert.True(resultado.EsExitoso);
        Assert.Equal(certificadoExistente, resultado.PdfBytes);
        Assert.Contains("Certificado obtenido del almacenamiento", resultado.Mensaje);
        _mockGenerarCertificadoCasoDeUso.Verify(x => x.EjecutarAsync(It.IsAny<GenerarCertificadoRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_ConCertificadoNoExistenteYGeneracionExitosaHtml_DeberiaRetornarHtml()
    {
        var request = CrearRequestValido();
        var certificadoResponse = CrearCertificadoResponseValido();

        _mockObtenerCertificadoExistenteCasoDeUso
            .Setup(x => x.ObtenerAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((byte[]?)null);

        _mockGenerarCertificadoCasoDeUso
            .Setup(x => x.EjecutarAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<GenerarCertificadoResponse>.Exito(certificadoResponse));

        _mockConfiguration
            .Setup(x => x["Certificado:FormatoSalidaPorDefecto"])
            .Returns("html");

        var casoDeUso = CrearCasoDeUso();
        var resultado = await casoDeUso.EjecutarAsync(request, null);

        Assert.True(resultado.EsExitoso);
        Assert.Equal("html", resultado.Formato);
        Assert.Equal(certificadoResponse, resultado.CertificadoGenerado);
        Assert.Null(resultado.PdfBytes);
    }

    [Fact]
    public async Task EjecutarAsync_ConCertificadoNoExistenteYGeneracionExitosaPdf_DeberiaRetornarPdf()
    {
        var request = CrearRequestValido();
        var certificadoResponse = CrearCertificadoResponseValido();
        var pdfBytes = new byte[] { 5, 6, 7, 8 };

        _mockObtenerCertificadoExistenteCasoDeUso
            .Setup(x => x.ObtenerAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((byte[]?)null);

        _mockGenerarCertificadoCasoDeUso
            .Setup(x => x.EjecutarAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<GenerarCertificadoResponse>.Exito(certificadoResponse));

        _mockProcesarSalidaPdfCasoDeUso
            .Setup(x => x.EjecutarAsync(request, certificadoResponse, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pdfBytes);

        _mockConfiguration
            .Setup(x => x["Certificado:FormatoSalidaPorDefecto"])
            .Returns("pdf");

        var casoDeUso = CrearCasoDeUso();
        var resultado = await casoDeUso.EjecutarAsync(request, null);

        Assert.True(resultado.EsExitoso);
        Assert.Equal("pdf", resultado.Formato);
        Assert.Equal(pdfBytes, resultado.PdfBytes);
        Assert.Null(resultado.CertificadoGenerado);
        Assert.NotNull(resultado.NombreArchivoPdf);
    }

    [Fact]
    public async Task EjecutarAsync_ConGeneracionFallida_DeberiaRetornarError()
    {
        var request = CrearRequestValido();
        const string mensajeError = "Error al generar certificado";

        _mockObtenerCertificadoExistenteCasoDeUso
            .Setup(x => x.ObtenerAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((byte[]?)null);

        _mockGenerarCertificadoCasoDeUso
            .Setup(x => x.EjecutarAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<GenerarCertificadoResponse>.Fallo(mensajeError));

        var casoDeUso = CrearCasoDeUso();
        var resultado = await casoDeUso.EjecutarAsync(request, null);

        Assert.False(resultado.EsExitoso);
        Assert.Equal(mensajeError, resultado.Mensaje);
    }

    [Fact]
    public async Task EjecutarAsync_ConGeneracionExitosaPeroValorNull_DeberiaRetornarError()
    {
        var request = CrearRequestValido();

        _mockObtenerCertificadoExistenteCasoDeUso
            .Setup(x => x.ObtenerAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((byte[]?)null);

        _mockGenerarCertificadoCasoDeUso
            .Setup(x => x.EjecutarAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<GenerarCertificadoResponse>.Exito(null!));

        var casoDeUso = CrearCasoDeUso();
        var resultado = await casoDeUso.EjecutarAsync(request, null);

        Assert.False(resultado.EsExitoso);
        Assert.Contains("Error al generar el certificado", resultado.Mensaje);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRetornarError()
    {
        var idVentas = Guid.NewGuid();
        var request = CrearRequestValido() with { NumeroCertificado = "CERT-123", IdVentas = idVentas };
        const string mensajeExcepcion = "Error de conexión";

        _mockObtenerCertificadoExistenteCasoDeUso
            .Setup(x => x.ObtenerAsync(
                idVentas,
                "CERT-123",
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException(mensajeExcepcion));

        var casoDeUso = CrearCasoDeUso();
        var resultado = await casoDeUso.EjecutarAsync(request, null);

        Assert.False(resultado.EsExitoso);
        Assert.Contains("Error al generar certificado", resultado.Mensaje);
        Assert.Contains(mensajeExcepcion, resultado.Mensaje);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdEmpresaNullYIdAffinityDelToken_DeberiaEnriquecerRequest()
    {
        var request = CrearRequestValido() with { idEmpresa = null };
        const long idAffinityDelToken = 999;
        var certificadoResponse = CrearCertificadoResponseValido();

        _mockObtenerCertificadoExistenteCasoDeUso
            .Setup(x => x.ObtenerAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((byte[]?)null);

        _mockGenerarCertificadoCasoDeUso
            .Setup(x => x.EjecutarAsync(
                It.Is<GenerarCertificadoRequest>(r => r.idEmpresa == idAffinityDelToken),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<GenerarCertificadoResponse>.Exito(certificadoResponse));

        _mockConfiguration
            .Setup(x => x["Certificado:FormatoSalidaPorDefecto"])
            .Returns("html");

        var casoDeUso = CrearCasoDeUso();
        var resultado = await casoDeUso.EjecutarAsync(request, idAffinityDelToken);

        Assert.True(resultado.EsExitoso);
        _mockGenerarCertificadoCasoDeUso.Verify(
            x => x.EjecutarAsync(
                It.Is<GenerarCertificadoRequest>(r => r.idEmpresa == idAffinityDelToken),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConIdVentas_DeberiaInvocarAprovisionarEstructuraBlob()
    {
        var idVentas = Guid.NewGuid();
        var request = CrearRequestValido() with { IdVentas = idVentas };
        var certificadoResponse = CrearCertificadoResponseValido();

        _mockGenerarCertificadoCasoDeUso
            .Setup(x => x.EjecutarAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<GenerarCertificadoResponse>.Exito(certificadoResponse));

        _mockConfiguration
            .Setup(x => x["Certificado:FormatoSalidaPorDefecto"])
            .Returns("html");

        var casoDeUso = CrearCasoDeUso();
        await casoDeUso.EjecutarAsync(request, null);

        _mockAprovisionarEstructuraBlob.Verify(
            a => a.EjecutarSiCorrespondeAsync(idVentas, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_SinIdVentas_NoDeberiaInvocarAprovisionarEstructuraBlob()
    {
        var request = CrearRequestValido();
        var certificadoResponse = CrearCertificadoResponseValido();

        _mockGenerarCertificadoCasoDeUso
            .Setup(x => x.EjecutarAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<GenerarCertificadoResponse>.Exito(certificadoResponse));

        _mockConfiguration
            .Setup(x => x["Certificado:FormatoSalidaPorDefecto"])
            .Returns("html");

        var casoDeUso = CrearCasoDeUso();
        await casoDeUso.EjecutarAsync(request, null);

        _mockAprovisionarEstructuraBlob.Verify(
            a => a.EjecutarSiCorrespondeAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarAsync_ConNumeroCertificadoVacio_NoDeberiaConsultarCertificadoExistente()
    {
        var request = CrearRequestValido() with { NumeroCertificado = string.Empty };
        var certificadoResponse = CrearCertificadoResponseValido();

        _mockGenerarCertificadoCasoDeUso
            .Setup(x => x.EjecutarAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<GenerarCertificadoResponse>.Exito(certificadoResponse));

        _mockConfiguration
            .Setup(x => x["Certificado:FormatoSalidaPorDefecto"])
            .Returns("html");

        var casoDeUso = CrearCasoDeUso();
        var resultado = await casoDeUso.EjecutarAsync(request, null);

        Assert.True(resultado.EsExitoso);
        _mockObtenerCertificadoExistenteCasoDeUso.Verify(
            x => x.ObtenerAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarDesdeVentaAsync_ConEnriquecimientoExitoso_DeberiaEjecutarFlujoNormal()
    {
        var requestDesdeVenta = new GenerarCertificadoDesdeVentaRequest(IdVentas: Guid.NewGuid());
        var requestEnriquecido = CrearRequestValido();
        var certificadoResponse = CrearCertificadoResponseValido();

        _mockEnriquecerRequestServicio
            .Setup(x => x.EnriquecerDesdeVentaAsync(requestDesdeVenta, It.IsAny<CancellationToken>()))
            .ReturnsAsync(requestEnriquecido);

        _mockObtenerCertificadoExistenteCasoDeUso
            .Setup(x => x.ObtenerAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((byte[]?)null);

        _mockGenerarCertificadoCasoDeUso
            .Setup(x => x.EjecutarAsync(requestEnriquecido, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<GenerarCertificadoResponse>.Exito(certificadoResponse));

        _mockConfiguration
            .Setup(x => x["Certificado:FormatoSalidaPorDefecto"])
            .Returns("html");

        var casoDeUso = CrearCasoDeUso();
        var resultado = await casoDeUso.EjecutarDesdeVentaAsync(requestDesdeVenta);

        Assert.True(resultado.EsExitoso);
        _mockEnriquecerRequestServicio.Verify(
            x => x.EnriquecerDesdeVentaAsync(requestDesdeVenta, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarDesdeVentaAsync_ConExcepcion_DeberiaRetornarError()
    {
        var requestDesdeVenta = new GenerarCertificadoDesdeVentaRequest(IdVentas: Guid.NewGuid());
        const string mensajeExcepcion = "Error al enriquecer";

        _mockEnriquecerRequestServicio
            .Setup(x => x.EnriquecerDesdeVentaAsync(requestDesdeVenta, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException(mensajeExcepcion));

        var casoDeUso = CrearCasoDeUso();
        var resultado = await casoDeUso.EjecutarDesdeVentaAsync(requestDesdeVenta);

        Assert.False(resultado.EsExitoso);
        Assert.Contains("Error al generar certificado desde venta", resultado.Mensaje);
        Assert.Contains(mensajeExcepcion, resultado.Mensaje);
    }

    [Fact]
    public async Task EjecutarDesdeVentaConRegistroAsync_ConGeneracionExitosa_DeberiaMarcarVentaComoCompletado()
    {
        var requestDesdeVenta = new GenerarCertificadoDesdeVentaRequest(IdVentas: Guid.NewGuid());
        var requestEnriquecido = CrearRequestValido();
        var certificadoResponse = CrearCertificadoResponseValido();
        var idUsuario = Guid.NewGuid();
        var idCompaniaDelToken = Guid.NewGuid();
        const long idAffinityUsuario = 123;

        _mockEnriquecerRequestConRegistroServicio
            .Setup(x => x.EnriquecerDesdeVentaConRegistroAsync(
                requestDesdeVenta,
                idUsuario,
                idCompaniaDelToken,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(requestEnriquecido);

        _mockObtenerCertificadoExistenteCasoDeUso
            .Setup(x => x.ObtenerAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((byte[]?)null);

        _mockGenerarCertificadoCasoDeUso
            .Setup(x => x.EjecutarAsync(requestEnriquecido, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<GenerarCertificadoResponse>.Exito(certificadoResponse));

        _mockCambiarEstadoVentaCasoDeUso
            .Setup(x => x.EjecutarAsync(It.IsAny<CambiarEstadoVentaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<CambiarEstadoVentaResponse>.Exito(new CambiarEstadoVentaResponse
            {
                VentaId = requestDesdeVenta.IdVentas,
                EstadoAnterior = "PENDIENTE",
                EstadoActual = "COMPLETADO",
                FechaCambio = DateTime.UtcNow
            }));

        _mockConfiguration
            .Setup(x => x["Certificado:FormatoSalidaPorDefecto"])
            .Returns("html");

        var casoDeUso = CrearCasoDeUso();
        var resultado = await casoDeUso.EjecutarDesdeVentaConRegistroAsync(
            requestDesdeVenta,
            idUsuario,
            idCompaniaDelToken,
            idAffinityUsuario);

        Assert.True(resultado.EsExitoso);
        _mockCambiarEstadoVentaCasoDeUso.Verify(
            x => x.EjecutarAsync(
                It.Is<CambiarEstadoVentaRequest>(r =>
                    r.VentaId == requestDesdeVenta.IdVentas &&
                    r.NuevoEstado == "COMPLETADO" &&
                    r.UsuarioId == idAffinityUsuario &&
                    r.Observacion == "Venta en oficina - certificado generado"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarDesdeVentaConRegistroAsync_ConGeneracionFallida_NoDeberiaMarcarVentaComoCompletado()
    {
        var requestDesdeVenta = new GenerarCertificadoDesdeVentaRequest(IdVentas: Guid.NewGuid());
        var requestEnriquecido = CrearRequestValido();
        var idUsuario = Guid.NewGuid();
        var idCompaniaDelToken = Guid.NewGuid();

        _mockEnriquecerRequestConRegistroServicio
            .Setup(x => x.EnriquecerDesdeVentaConRegistroAsync(
                requestDesdeVenta,
                idUsuario,
                idCompaniaDelToken,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(requestEnriquecido);

        _mockObtenerCertificadoExistenteCasoDeUso
            .Setup(x => x.ObtenerAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((byte[]?)null);

        _mockGenerarCertificadoCasoDeUso
            .Setup(x => x.EjecutarAsync(requestEnriquecido, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<GenerarCertificadoResponse>.Fallo("Error al generar"));

        var casoDeUso = CrearCasoDeUso();
        var resultado = await casoDeUso.EjecutarDesdeVentaConRegistroAsync(
            requestDesdeVenta,
            idUsuario,
            idCompaniaDelToken);

        Assert.False(resultado.EsExitoso);
        _mockCambiarEstadoVentaCasoDeUso.Verify(
            x => x.EjecutarAsync(It.IsAny<CambiarEstadoVentaRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarDesdeVentaConRegistroAsync_ConIdAffinityUsuarioNull_DeberiaUsarCero()
    {
        var requestDesdeVenta = new GenerarCertificadoDesdeVentaRequest(IdVentas: Guid.NewGuid());
        var requestEnriquecido = CrearRequestValido();
        var certificadoResponse = CrearCertificadoResponseValido();
        var idUsuario = Guid.NewGuid();
        var idCompaniaDelToken = Guid.NewGuid();

        _mockEnriquecerRequestConRegistroServicio
            .Setup(x => x.EnriquecerDesdeVentaConRegistroAsync(
                requestDesdeVenta,
                idUsuario,
                idCompaniaDelToken,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(requestEnriquecido);

        _mockObtenerCertificadoExistenteCasoDeUso
            .Setup(x => x.ObtenerAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((byte[]?)null);

        _mockGenerarCertificadoCasoDeUso
            .Setup(x => x.EjecutarAsync(requestEnriquecido, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<GenerarCertificadoResponse>.Exito(certificadoResponse));

        _mockCambiarEstadoVentaCasoDeUso
            .Setup(x => x.EjecutarAsync(It.IsAny<CambiarEstadoVentaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<CambiarEstadoVentaResponse>.Exito(new CambiarEstadoVentaResponse
            {
                VentaId = requestDesdeVenta.IdVentas,
                EstadoAnterior = "PENDIENTE",
                EstadoActual = "COMPLETADO",
                FechaCambio = DateTime.UtcNow
            }));

        _mockConfiguration
            .Setup(x => x["Certificado:FormatoSalidaPorDefecto"])
            .Returns("html");

        var casoDeUso = CrearCasoDeUso();
        var resultado = await casoDeUso.EjecutarDesdeVentaConRegistroAsync(
            requestDesdeVenta,
            idUsuario,
            idCompaniaDelToken,
            idAffinityUsuario: null);

        Assert.True(resultado.EsExitoso);
        _mockCambiarEstadoVentaCasoDeUso.Verify(
            x => x.EjecutarAsync(
                It.Is<CambiarEstadoVentaRequest>(r => r.UsuarioId == 0),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarDesdeVentaConRegistroAsync_ConErrorAffinityJson_DeberiaRetornarErrorDirectamente()
    {
        var requestDesdeVenta = new GenerarCertificadoDesdeVentaRequest(IdVentas: Guid.NewGuid());
        var idUsuario = Guid.NewGuid();
        var idCompaniaDelToken = Guid.NewGuid();
        const string errorJson = "{\"errors\":[{\"field\":\"campo\",\"message\":\"error\"}],\"status\":400}";

        _mockEnriquecerRequestConRegistroServicio
            .Setup(x => x.EnriquecerDesdeVentaConRegistroAsync(
                requestDesdeVenta,
                idUsuario,
                idCompaniaDelToken,
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException(errorJson));

        var casoDeUso = CrearCasoDeUso();
        var resultado = await casoDeUso.EjecutarDesdeVentaConRegistroAsync(
            requestDesdeVenta,
            idUsuario,
            idCompaniaDelToken);

        Assert.False(resultado.EsExitoso);
        Assert.Equal(errorJson, resultado.Mensaje);
    }

    [Fact]
    public async Task EjecutarDesdeVentaConRegistroAsync_ConErrorCambioEstado_NoDeberiaAfectarRespuesta()
    {
        var requestDesdeVenta = new GenerarCertificadoDesdeVentaRequest(IdVentas: Guid.NewGuid());
        var requestEnriquecido = CrearRequestValido();
        var certificadoResponse = CrearCertificadoResponseValido();
        var idUsuario = Guid.NewGuid();
        var idCompaniaDelToken = Guid.NewGuid();

        _mockEnriquecerRequestConRegistroServicio
            .Setup(x => x.EnriquecerDesdeVentaConRegistroAsync(
                requestDesdeVenta,
                idUsuario,
                idCompaniaDelToken,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(requestEnriquecido);

        _mockObtenerCertificadoExistenteCasoDeUso
            .Setup(x => x.ObtenerAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((byte[]?)null);

        _mockGenerarCertificadoCasoDeUso
            .Setup(x => x.EjecutarAsync(requestEnriquecido, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<GenerarCertificadoResponse>.Exito(certificadoResponse));

        _mockCambiarEstadoVentaCasoDeUso
            .Setup(x => x.EjecutarAsync(It.IsAny<CambiarEstadoVentaRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<CambiarEstadoVentaResponse>.Fallo("Error al cambiar estado"));

        _mockConfiguration
            .Setup(x => x["Certificado:FormatoSalidaPorDefecto"])
            .Returns("html");

        var casoDeUso = CrearCasoDeUso();
        var resultado = await casoDeUso.EjecutarDesdeVentaConRegistroAsync(
            requestDesdeVenta,
            idUsuario,
            idCompaniaDelToken);

        Assert.True(resultado.EsExitoso);
    }

    [Fact]
    public async Task EjecutarDesdeVentaConRegistroAsync_ConExcepcionEnCambioEstado_NoDeberiaAfectarRespuesta()
    {
        var requestDesdeVenta = new GenerarCertificadoDesdeVentaRequest(IdVentas: Guid.NewGuid());
        var requestEnriquecido = CrearRequestValido();
        var certificadoResponse = CrearCertificadoResponseValido();
        var idUsuario = Guid.NewGuid();
        var idCompaniaDelToken = Guid.NewGuid();

        _mockEnriquecerRequestConRegistroServicio
            .Setup(x => x.EnriquecerDesdeVentaConRegistroAsync(
                requestDesdeVenta,
                idUsuario,
                idCompaniaDelToken,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(requestEnriquecido);

        _mockObtenerCertificadoExistenteCasoDeUso
            .Setup(x => x.ObtenerAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((byte[]?)null);

        _mockGenerarCertificadoCasoDeUso
            .Setup(x => x.EjecutarAsync(requestEnriquecido, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Resultado<GenerarCertificadoResponse>.Exito(certificadoResponse));

        _mockCambiarEstadoVentaCasoDeUso
            .Setup(x => x.EjecutarAsync(It.IsAny<CambiarEstadoVentaRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de conexión"));

        _mockConfiguration
            .Setup(x => x["Certificado:FormatoSalidaPorDefecto"])
            .Returns("html");

        var casoDeUso = CrearCasoDeUso();
        var resultado = await casoDeUso.EjecutarDesdeVentaConRegistroAsync(
            requestDesdeVenta,
            idUsuario,
            idCompaniaDelToken);

        Assert.True(resultado.EsExitoso);
    }
}
