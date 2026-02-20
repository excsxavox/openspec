using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Digitalizacion.Dominio.Servicios;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Digitalizacion.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para CargarCertificadoFirmadoCasoDeUso.
/// </summary>
public class CargarCertificadoFirmadoCasoDeUsoPruebasUnitarias
{
    private readonly Mock<IServicioValidacionDigitalizacion> _mockValidacionDigitalizacion;
    private readonly Mock<IServicioValidacionArchivo> _mockValidacionArchivo;
    private readonly Mock<IServicioAlmacenamientoArchivo> _mockAlmacenamiento;
    private readonly Mock<IServicioEtapaVenta> _mockEtapaVenta;
    private readonly Mock<IAuditoriaPort> _mockAuditoria;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly CargarCertificadoFirmadoCasoDeUso _casoDeUso;

    public CargarCertificadoFirmadoCasoDeUsoPruebasUnitarias()
    {
        _mockValidacionDigitalizacion = new Mock<IServicioValidacionDigitalizacion>();
        _mockValidacionArchivo = new Mock<IServicioValidacionArchivo>();
        _mockAlmacenamiento = new Mock<IServicioAlmacenamientoArchivo>();
        _mockEtapaVenta = new Mock<IServicioEtapaVenta>();
        _mockAuditoria = new Mock<IAuditoriaPort>();
        _mockLogger = new Mock<ILoggerPort>();
        _casoDeUso = new CargarCertificadoFirmadoCasoDeUso(
            _mockValidacionDigitalizacion.Object,
            _mockValidacionArchivo.Object,
            _mockAlmacenamiento.Object,
            _mockEtapaVenta.Object,
            _mockAuditoria.Object,
            _mockLogger.Object);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new CargarCertificadoFirmadoCasoDeUso(
                _mockValidacionDigitalizacion.Object,
                _mockValidacionArchivo.Object,
                _mockAlmacenamiento.Object,
                _mockEtapaVenta.Object,
                _mockAuditoria.Object,
                null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public async Task EjecutarAsync_ConBase64Invalido_DeberiaRetornarFallo()
    {
        var request = new SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos.CargarCertificadoFirmadoRequest
        {
            IdCertificado = Guid.NewGuid(),
            IdVenta = Guid.NewGuid(),
            IdSponsor = 1,
            NombreArchivo = "cert.pdf",
            ArchivoBase64 = "%%%no-es-base64%%%",
            ContentType = "application/pdf"
        };

        var resultado = await _casoDeUso.EjecutarAsync(request, Guid.NewGuid());

        Assert.True(resultado.EsFallido);
    }

    [Fact]
    public async Task EjecutarAsync_ConModuloNoHabilitado_DeberiaRetornarFallo()
    {
        var pdfBase64 = Convert.ToBase64String(new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x34 });
        var request = new SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos.CargarCertificadoFirmadoRequest
        {
            IdCertificado = Guid.NewGuid(),
            IdVenta = Guid.NewGuid(),
            IdSponsor = 1,
            NombreArchivo = "cert.pdf",
            ArchivoBase64 = pdfBase64,
            ContentType = "application/pdf"
        };

        _mockValidacionDigitalizacion
            .Setup(s => s.ValidarModuloHabilitadoAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((false, "Módulo no habilitado"));

        var resultado = await _casoDeUso.EjecutarAsync(request, Guid.NewGuid());

        Assert.True(resultado.EsFallido);
    }
}
