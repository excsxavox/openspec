using Grpc.Core;
using Moq;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Digitalizacion.Dominio.Constantes;
using SaludSa.Ventas.Infraestructura.Servicios;
using Xunit;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="AprovisionarEstructuraBlobDigitalizacionCertificadoServicio"/>.
/// </summary>
public class AprovisionarEstructuraBlobDigitalizacionCertificadoServicioPruebasUnitarias
{
    private static AprovisionarEstructuraBlobDigitalizacionCertificadoServicio CrearServicio(
        out Mock<IVentaRepositorio> mockVenta,
        out Mock<IUsuariosGrpcClient> mockUsuarios,
        out Mock<IBlobStorageGrpcClient> mockBlob,
        out Mock<ILoggerPort> mockLogger)
    {
        mockVenta = new Mock<IVentaRepositorio>();
        mockUsuarios = new Mock<IUsuariosGrpcClient>();
        mockBlob = new Mock<IBlobStorageGrpcClient>();
        mockLogger = new Mock<ILoggerPort>();
        return new AprovisionarEstructuraBlobDigitalizacionCertificadoServicio(
            mockVenta.Object,
            mockUsuarios.Object,
            mockBlob.Object,
            mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConVentaRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new AprovisionarEstructuraBlobDigitalizacionCertificadoServicio(
                null!,
                new Mock<IUsuariosGrpcClient>().Object,
                new Mock<IBlobStorageGrpcClient>().Object,
                new Mock<ILoggerPort>().Object));

        Assert.Equal("ventaRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConUsuariosGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new AprovisionarEstructuraBlobDigitalizacionCertificadoServicio(
                new Mock<IVentaRepositorio>().Object,
                null!,
                new Mock<IBlobStorageGrpcClient>().Object,
                new Mock<ILoggerPort>().Object));

        Assert.Equal("usuariosGrpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConBlobStorageGrpcClientNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new AprovisionarEstructuraBlobDigitalizacionCertificadoServicio(
                new Mock<IVentaRepositorio>().Object,
                new Mock<IUsuariosGrpcClient>().Object,
                null!,
                new Mock<ILoggerPort>().Object));

        Assert.Equal("blobStorageGrpcClient", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new AprovisionarEstructuraBlobDigitalizacionCertificadoServicio(
                new Mock<IVentaRepositorio>().Object,
                new Mock<IUsuariosGrpcClient>().Object,
                new Mock<IBlobStorageGrpcClient>().Object,
                null!));

        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarSiCorrespondeAsync_SinVenta_RegistraWarningYNoLlamaUsuarios()
    {
        var idVentas = Guid.NewGuid();
        var servicio = CrearServicio(out var mockVenta, out var mockUsuarios, out var mockBlob, out var mockLogger);
        mockVenta.Setup(v => v.ObtenerPorIdAsync(idVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Venta?)null);

        await servicio.EjecutarSiCorrespondeAsync(idVentas, CancellationToken.None);

        mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("venta no encontrada", StringComparison.OrdinalIgnoreCase)),
                It.Is<Dictionary<string, string>>(d => d["IdVentas"] == idVentas.ToString())),
            Times.Once);
        mockUsuarios.Verify(
            u => u.ObtenerIdAffinityPorCompaniaAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
        mockBlob.Verify(
            b => b.CrearEstructuraCarpetasDigitalizacionAsync(
                It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarSiCorrespondeAsync_CompaniaNoEncontrada_RegistraWarning()
    {
        var idVentas = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var servicio = CrearServicio(out var mockVenta, out var mockUsuarios, out var mockBlob, out var mockLogger);
        mockVenta.Setup(v => v.ObtenerPorIdAsync(idVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Venta { IdVentas = idVentas, IdCompania = idCompania });
        mockUsuarios.Setup(u => u.ObtenerIdAffinityPorCompaniaAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync((null, false, null, null, null, null));

        await servicio.EjecutarSiCorrespondeAsync(idVentas, CancellationToken.None);

        mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("CompaniaNegocio no encontrado", StringComparison.OrdinalIgnoreCase)),
                It.Is<Dictionary<string, string>>(d =>
                    d["IdVentas"] == idVentas.ToString() && d["IdCompania"] == idCompania.ToString())),
            Times.Once);
        mockBlob.Verify(
            b => b.CrearEstructuraCarpetasDigitalizacionAsync(
                It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarSiCorrespondeAsync_YaExisteNombreCarpetaBlob_NoCreaEstructura()
    {
        var idVentas = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var servicio = CrearServicio(out var mockVenta, out var mockUsuarios, out var mockBlob, out _);
        mockVenta.Setup(v => v.ObtenerPorIdAsync(idVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Venta { IdVentas = idVentas, IdCompania = idCompania });
        mockUsuarios.Setup(u => u.ObtenerIdAffinityPorCompaniaAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync((1, true, "ACME", null, "carpeta-existente", null));

        await servicio.EjecutarSiCorrespondeAsync(idVentas, CancellationToken.None);

        mockBlob.Verify(
            b => b.CrearEstructuraCarpetasDigitalizacionAsync(
                It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()),
            Times.Never);
        mockUsuarios.Verify(
            u => u.ActualizarNombreCarpetaBlobPorIdTenantAsync(
                It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarSiCorrespondeAsync_RpcExceptionAlCrearEstructura_RegistraErrorGrpc()
    {
        var idVentas = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var servicio = CrearServicio(out var mockVenta, out var mockUsuarios, out var mockBlob, out var mockLogger);
        mockVenta.Setup(v => v.ObtenerPorIdAsync(idVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Venta { IdVentas = idVentas, IdCompania = idCompania });
        mockUsuarios.Setup(u => u.ObtenerIdAffinityPorCompaniaAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync((1, true, "Corp", null, null, null));
        mockBlob.Setup(b => b.CrearEstructuraCarpetasDigitalizacionAsync(
                It.IsAny<string>(), null, null, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RpcException(new Status(StatusCode.DeadlineExceeded, "timeout")));

        await servicio.EjecutarSiCorrespondeAsync(idVentas, CancellationToken.None);

        mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error gRPC", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<RpcException>(),
                It.Is<Dictionary<string, string>>(d =>
                    d["StatusCode"] == "DeadlineExceeded")),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarSiCorrespondeAsync_FlujoExitoso_CreaBlobYPersisteNombre()
    {
        var idVentas = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var servicio = CrearServicio(out var mockVenta, out var mockUsuarios, out var mockBlob, out _);
        mockVenta.Setup(v => v.ObtenerPorIdAsync(idVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Venta { IdVentas = idVentas, IdCompania = idCompania });
        mockUsuarios.Setup(u => u.ObtenerIdAffinityPorCompaniaAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync((1, true, "Mi Empresa SA", null, null, null));
        var nombreEsperadoRaiz = EstructuraBlobDigitalizacionConstantes.PREFIJO_NOMBRE_CARPETA_RAIZ_DIGITALIZACION + "Mi Empresa SA";
        var resultadoGrpc = new CrearEstructuraCarpetasDigitalizacionResultadoGrpc(
            true,
            "ok",
            "RaizSanitizadaServidor",
            [],
            []);
        mockBlob.Setup(b => b.CrearEstructuraCarpetasDigitalizacionAsync(
                nombreEsperadoRaiz,
                null,
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(resultadoGrpc);
        mockUsuarios.Setup(u => u.ActualizarNombreCarpetaBlobPorIdTenantAsync(
                idCompania,
                "RaizSanitizadaServidor",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, (string?)null));

        await servicio.EjecutarSiCorrespondeAsync(idVentas, CancellationToken.None);

        mockBlob.Verify(
            b => b.CrearEstructuraCarpetasDigitalizacionAsync(
                nombreEsperadoRaiz, null, null, It.IsAny<CancellationToken>()),
            Times.Once);
        mockUsuarios.Verify(
            u => u.ActualizarNombreCarpetaBlobPorIdTenantAsync(
                idCompania, "RaizSanitizadaServidor", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarSiCorrespondeAsync_SinNombreSanitizadoEnRespuesta_PersisteNombreCalculado()
    {
        var idVentas = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var servicio = CrearServicio(out var mockVenta, out var mockUsuarios, out var mockBlob, out _);
        mockVenta.Setup(v => v.ObtenerPorIdAsync(idVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Venta { IdVentas = idVentas, IdCompania = idCompania });
        mockUsuarios.Setup(u => u.ObtenerIdAffinityPorCompaniaAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync((1, true, "ACME", null, null, null));
        var nombreCalculado = EstructuraBlobDigitalizacionConstantes.PREFIJO_NOMBRE_CARPETA_RAIZ_DIGITALIZACION + "ACME";
        mockBlob.Setup(b => b.CrearEstructuraCarpetasDigitalizacionAsync(
                It.IsAny<string>(), null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CrearEstructuraCarpetasDigitalizacionResultadoGrpc(
                true, "ok", string.Empty, [], []));
        mockUsuarios.Setup(u => u.ActualizarNombreCarpetaBlobPorIdTenantAsync(
                idCompania,
                nombreCalculado,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, (string?)null));

        await servicio.EjecutarSiCorrespondeAsync(idVentas, CancellationToken.None);

        mockUsuarios.Verify(
            u => u.ActualizarNombreCarpetaBlobPorIdTenantAsync(
                idCompania, nombreCalculado, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarSiCorrespondeAsync_BlobRetornaExitoFalse_RegistraErrorYNoPersiste()
    {
        var idVentas = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var servicio = CrearServicio(out var mockVenta, out var mockUsuarios, out var mockBlob, out var mockLogger);
        mockVenta.Setup(v => v.ObtenerPorIdAsync(idVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Venta { IdVentas = idVentas, IdCompania = idCompania });
        mockUsuarios.Setup(u => u.ObtenerIdAffinityPorCompaniaAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync((1, true, "X", null, null, null));
        mockBlob.Setup(b => b.CrearEstructuraCarpetasDigitalizacionAsync(
                It.IsAny<string>(), null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CrearEstructuraCarpetasDigitalizacionResultadoGrpc(
                false, "fallo remoto", "Xsan", [], []));

        await servicio.EjecutarSiCorrespondeAsync(idVentas, CancellationToken.None);

        mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("No se pudo crear la estructura Blob", StringComparison.OrdinalIgnoreCase)),
                It.Is<InvalidOperationException>(e => e.Message == "fallo remoto"),
                It.Is<Dictionary<string, string>>(d =>
                    d["IdVentas"] == idVentas.ToString() && d["NombreCarpetaRaiz"] == "Xsan")),
            Times.Once);
        mockUsuarios.Verify(
            u => u.ActualizarNombreCarpetaBlobPorIdTenantAsync(
                It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task EjecutarSiCorrespondeAsync_PersistenciaFalla_RegistraWarning()
    {
        var idVentas = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var servicio = CrearServicio(out var mockVenta, out var mockUsuarios, out var mockBlob, out var mockLogger);
        mockVenta.Setup(v => v.ObtenerPorIdAsync(idVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Venta { IdVentas = idVentas, IdCompania = idCompania });
        mockUsuarios.Setup(u => u.ObtenerIdAffinityPorCompaniaAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync((1, true, "Y", null, null, null));
        mockBlob.Setup(b => b.CrearEstructuraCarpetasDigitalizacionAsync(
                It.IsAny<string>(), null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CrearEstructuraCarpetasDigitalizacionResultadoGrpc(true, "ok", "Y2", [], []));
        mockUsuarios.Setup(u => u.ActualizarNombreCarpetaBlobPorIdTenantAsync(
                idCompania, "Y2", It.IsAny<CancellationToken>()))
            .ReturnsAsync((false, "timeout"));

        await servicio.EjecutarSiCorrespondeAsync(idVentas, CancellationToken.None);

        mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("no se pudo persistir", StringComparison.OrdinalIgnoreCase)),
                It.Is<Dictionary<string, string>>(d =>
                    d["Mensaje"] == "timeout" && d["NombreCarpetaRaiz"] == "Y2")),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarSiCorrespondeAsync_RpcException_RegistraErrorGrpc()
    {
        var idVentas = Guid.NewGuid();
        var servicio = CrearServicio(out var mockVenta, out _, out _, out var mockLogger);
        mockVenta.Setup(v => v.ObtenerPorIdAsync(idVentas, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new RpcException(new Status(StatusCode.Unavailable, "red")));

        await servicio.EjecutarSiCorrespondeAsync(idVentas, CancellationToken.None);

        mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error gRPC", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<RpcException>(),
                It.Is<Dictionary<string, string>>(d =>
                    d["IdVentas"] == idVentas.ToString() && d["StatusCode"] == "Unavailable")),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarSiCorrespondeAsync_ExceptionGenerica_RegistraError()
    {
        var idVentas = Guid.NewGuid();
        var servicio = CrearServicio(out var mockVenta, out _, out _, out var mockLogger);
        mockVenta.Setup(v => v.ObtenerPorIdAsync(idVentas, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("db"));

        await servicio.EjecutarSiCorrespondeAsync(idVentas, CancellationToken.None);

        mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("Error al aprovisionar", StringComparison.OrdinalIgnoreCase)),
                It.Is<InvalidOperationException>(e => e.Message == "db"),
                It.Is<Dictionary<string, string>>(d => d["IdVentas"] == idVentas.ToString())),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarSiCorrespondeAsync_NombreRaizLargo_TruncaALongitudMaxima()
    {
        var idVentas = Guid.NewGuid();
        var idCompania = Guid.NewGuid();
        var servicio = CrearServicio(out var mockVenta, out var mockUsuarios, out var mockBlob, out _);
        var nombreLargo = new string('B', EstructuraBlobDigitalizacionConstantes.LONGITUD_MAXIMA_NOMBRE_CARPETA_RAIZ);
        mockVenta.Setup(v => v.ObtenerPorIdAsync(idVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Venta { IdVentas = idVentas, IdCompania = idCompania });
        mockUsuarios.Setup(u => u.ObtenerIdAffinityPorCompaniaAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync((1, true, nombreLargo, null, null, null));
        string? capturado = null;
        mockBlob.Setup(b => b.CrearEstructuraCarpetasDigitalizacionAsync(
                It.IsAny<string>(), null, null, It.IsAny<CancellationToken>()))
            .Callback<string, string?, string?, CancellationToken>((n, _, _, _) => capturado = n)
            .ReturnsAsync(new CrearEstructuraCarpetasDigitalizacionResultadoGrpc(true, "ok", string.Empty, [], []));
        mockUsuarios.Setup(u => u.ActualizarNombreCarpetaBlobPorIdTenantAsync(
                idCompania, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, (string?)null));

        await servicio.EjecutarSiCorrespondeAsync(idVentas, CancellationToken.None);

        Assert.NotNull(capturado);
        Assert.Equal(EstructuraBlobDigitalizacionConstantes.LONGITUD_MAXIMA_NOMBRE_CARPETA_RAIZ, capturado.Length);
        Assert.StartsWith(EstructuraBlobDigitalizacionConstantes.PREFIJO_NOMBRE_CARPETA_RAIZ_DIGITALIZACION, capturado, StringComparison.Ordinal);
    }

    [Fact]
    public async Task EjecutarSiCorrespondeAsync_SinRazonSocial_UsaSponsorYIdCompaniaEnNombre()
    {
        var idVentas = Guid.NewGuid();
        var idCompania = Guid.Parse("a1111111-1111-1111-1111-111111111111");
        var servicio = CrearServicio(out var mockVenta, out var mockUsuarios, out var mockBlob, out _);
        mockVenta.Setup(v => v.ObtenerPorIdAsync(idVentas, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Venta { IdVentas = idVentas, IdCompania = idCompania });
        mockUsuarios.Setup(u => u.ObtenerIdAffinityPorCompaniaAsync(idCompania, It.IsAny<CancellationToken>()))
            .ReturnsAsync((1, true, null, null, null, null));
        var esperado = EstructuraBlobDigitalizacionConstantes.PREFIJO_NOMBRE_CARPETA_RAIZ_DIGITALIZACION
                       + $"Sponsor_{idCompania:N}";
        mockBlob.Setup(b => b.CrearEstructuraCarpetasDigitalizacionAsync(
                esperado, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CrearEstructuraCarpetasDigitalizacionResultadoGrpc(true, "ok", esperado, [], []));
        mockUsuarios.Setup(u => u.ActualizarNombreCarpetaBlobPorIdTenantAsync(
                idCompania, esperado, It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, (string?)null));

        await servicio.EjecutarSiCorrespondeAsync(idVentas, CancellationToken.None);

        mockBlob.Verify(
            b => b.CrearEstructuraCarpetasDigitalizacionAsync(
                esperado, null, null, It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
