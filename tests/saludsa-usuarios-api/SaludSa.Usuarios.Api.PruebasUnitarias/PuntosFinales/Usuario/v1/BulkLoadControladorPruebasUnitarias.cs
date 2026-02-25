using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Usuarios.Api.PuntosFinales.Usuario.v1;
using SaludSa.Usuarios.Infraestructura.Servicios;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Api.PruebasUnitarias.PuntosFinales.Usuario.v1;

/// <summary>
/// Pruebas unitarias para <see cref="BulkLoadControlador"/>.
/// </summary>
public class BulkLoadControladorPruebasUnitarias
{
    private readonly BulkLoadJobService _bulkLoadJobService;
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly BulkLoadControlador _controlador;

    public BulkLoadControladorPruebasUnitarias()
    {
        var mockJobRepositorio = new Mock<IBulkLoadJobRepositorio>();
        var mockServiceBus = new Mock<IBulkLoadServiceBusService>();
        var mockBlobStorage = new Mock<IBlobStorageService>();
        _bulkLoadJobService = new BulkLoadJobService(
            mockJobRepositorio.Object,
            mockServiceBus.Object,
            mockBlobStorage.Object,
            NullLogger<BulkLoadJobService>.Instance);
        _mockLogger = new Mock<ILoggerPort>();
        _controlador = new BulkLoadControlador(_bulkLoadJobService, _mockLogger.Object);
    }

    [Fact]
    public async Task CrearJob_CuandoArchivoEsNull_DeberiaRetornarBadRequest()
    {
        var request = new SaludSa.Usuarios.Api.PuntosFinales.Usuario.v1.CrearBulkLoadJobRequest
        {
            Archivo = null!,
            IdCompania = Guid.NewGuid()
        };

        var resultado = await _controlador.CrearJob(request, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado.Result);
        Assert.NotNull(badRequest.Value);
    }

    [Fact]
    public async Task CrearJob_CuandoArchivoLengthCero_DeberiaRetornarBadRequest()
    {
        var stream = new MemoryStream();
        var formFile = new FormFile(stream, 0, 0, "Archivo", "test.xlsx")
        {
            Headers = new HeaderDictionary()
        };
        var request = new SaludSa.Usuarios.Api.PuntosFinales.Usuario.v1.CrearBulkLoadJobRequest
        {
            Archivo = formFile,
            IdCompania = Guid.NewGuid()
        };

        var resultado = await _controlador.CrearJob(request, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado.Result);
        Assert.NotNull(badRequest.Value);
    }
}
