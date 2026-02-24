using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using Xunit;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Compartido.Tests.Aplicacion.Extensiones;

/// <summary>
/// Pruebas unitarias para <see cref="ControllerBaseExtensions"/>.
/// </summary>
public class ControllerBaseExtensionsTests
{
    private static ControllerBase CrearControlador()
    {
        var controlador = new ControladorPrueba();
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Path = "/api/test";
        controlador.ControllerContext = new ControllerContext
        {
            HttpContext = httpContext
        };
        return controlador;
    }

    private sealed class ControladorPrueba : ControllerBase { }

    private sealed class DatoPrueba
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
    }

    private sealed class DatoCreadoPrueba
    {
        public Guid Id { get; set; }
    }

    [Fact]
    public void Ok_ConData_RetornaOkObjectResultConRespuestaApi()
    {
        var controller = CrearControlador();
        var data = new DatoPrueba { Id = 1, Nombre = "Test" };

        var result = ControllerBaseExtensions.Ok(controller, data, "Mensaje custom");

        var okResult = Assert.IsType<OkObjectResult>(result);
        var respuesta = Assert.IsType<RespuestaApi<DatoPrueba>>(okResult.Value);
        Assert.Equal(200, respuesta.Resultado.Codigo);
        Assert.Equal("Mensaje custom", respuesta.Resultado.Mensaje);
    }

    [Fact]
    public void Ok_SinData_RetornaOkObjectResultConRespuestaApiSinDatos()
    {
        var controller = CrearControlador();

        var result = ControllerBaseExtensions.Ok(controller, "Operación exitosa");

        var okResult = Assert.IsType<OkObjectResult>(result);
        var respuesta = Assert.IsType<RespuestaApi>(okResult.Value);
        Assert.Equal(200, respuesta.Resultado.Codigo);
    }

    [Fact]
    public void BadRequest_ConMensaje_RetornaBadRequestObjectResult()
    {
        var controller = CrearControlador();

        var result = ControllerBaseExtensions.BadRequest(controller, "Error de validación");

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        var respuesta = Assert.IsType<RespuestaApi>(badRequest.Value);
        Assert.Equal(400, respuesta.Resultado.Codigo);
        Assert.Equal("Error de validación", respuesta.Resultado.Mensaje);
    }

    [Fact]
    public void NotFound_RetornaNotFoundObjectResult()
    {
        var controller = CrearControlador();

        var result = controller.NotFound("Recurso no encontrado", new List<string> { "detalle" });

        var notFound = Assert.IsType<NotFoundObjectResult>(result);
        var respuesta = Assert.IsType<RespuestaApi>(notFound.Value);
        Assert.Equal(404, respuesta.Resultado.Codigo);
        Assert.Single(respuesta.Resultado.Detalle);
    }

    [Fact]
    public void Forbid_RetornaObjectResult403()
    {
        var controller = CrearControlador();

        var result = ControllerBaseExtensions.Forbid(controller, "Sin acceso");

        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(403, objectResult.StatusCode);
    }

    [Fact]
    public void InternalServerError_RetornaObjectResult500()
    {
        var controller = CrearControlador();

        var result = controller.InternalServerError("Error interno", "Detalle técnico");

        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(500, objectResult.StatusCode);
        var respuesta = Assert.IsType<RespuestaApi>(objectResult.Value);
        Assert.Single(respuesta.Resultado.Detalle);
        Assert.Equal("Detalle técnico", respuesta.Resultado.Detalle[0]);
    }

    [Fact]
    public void Respuesta_ConCodigo200_RetornaOkObjectResult()
    {
        var controller = CrearControlador();
        var respuesta = RespuestaApi<string>.Exito("data");

        var result = controller.Respuesta(respuesta);

        Assert.IsType<OkObjectResult>(result);
    }

    [Fact]
    public void Respuesta_ConCodigo400_RetornaBadRequestObjectResult()
    {
        var controller = CrearControlador();
        var respuesta = RespuestaApi.Error(400, "Bad Request", (List<string>?)null);

        var result = controller.Respuesta(respuesta);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public void Respuesta_ConCodigo404_RetornaNotFoundObjectResult()
    {
        var controller = CrearControlador();
        var respuesta = RespuestaApi.Error(404, "Not Found", (List<string>?)null);

        var result = controller.Respuesta(respuesta);

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    public void Respuesta_ConCodigo500_RetornaObjectResult500()
    {
        var controller = CrearControlador();
        var respuesta = RespuestaApi.Error(500, "Error", (List<string>?)null);

        var result = controller.Respuesta(respuesta);

        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(500, objectResult.StatusCode);
    }

    [Fact]
    public void Respuesta_ConCodigo201_RetornaObjectResult201()
    {
        var controller = CrearControlador();
        var respuesta = new RespuestaApi<int>(42, 201, "Creado");

        var result = controller.Respuesta(respuesta);

        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(201, objectResult.StatusCode);
    }

    [Fact]
    public void ErrorDesdeExcepcion_IncluyeMensajeYDetalles()
    {
        var controller = CrearControlador();
        var ex = new InvalidOperationException("Error de operación");

        var result = controller.ErrorDesdeExcepcion(ex, "Error al procesar");

        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(500, objectResult.StatusCode);
        var respuesta = Assert.IsType<RespuestaApi>(objectResult.Value);
        Assert.Contains("Error de operación", respuesta.Resultado.Detalle[0]);
    }

    [Fact]
    public void OkPaginado_ConParametros_RetornaOkObjectResultConDatosPaginados()
    {
        var controller = CrearControlador();
        var datos = new List<int> { 1, 2, 3 };

        var result = controller.OkPaginado(datos, 10, 1, 5, "Consulta exitosa");

        var okResult = Assert.IsType<OkObjectResult>(result);
        var respuesta = Assert.IsType<RespuestaApi<DatosPaginados<int>>>(okResult.Value);
        Assert.NotNull(respuesta.Data);
        Assert.Equal(3, respuesta.Data.Datos.Count);
        Assert.Equal(10, respuesta.Data.Paginado.TotalRegistros);
        Assert.Equal(1, respuesta.Data.Paginado.PaginaActual);
        Assert.Equal(5, respuesta.Data.Paginado.TamanoPagina);
    }

    [Fact]
    public void OkPaginado_ConInformacionPaginacion_RetornaOkObjectResult()
    {
        var controller = CrearControlador();
        var datos = new List<string> { "a", "b" };
        var info = new InformacionPaginacion(100, 2, 10, 10);

        var result = controller.OkPaginado(datos, info);

        var okResult = Assert.IsType<OkObjectResult>(result);
        var respuesta = Assert.IsType<RespuestaApi<DatosPaginados<string>>>(okResult.Value);
        Assert.Equal(2, respuesta.Data!.Datos.Count);
        Assert.Equal(100, respuesta.Data.Paginado.TotalRegistros);
    }

    [Fact]
    public void Created_RetornaObjectResult201()
    {
        var controller = CrearControlador();
        var data = new DatoCreadoPrueba { Id = Guid.NewGuid() };

        var result = ControllerBaseExtensions.Created(controller, data, "Recurso creado");

        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(201, objectResult.StatusCode);
        var respuesta = Assert.IsType<RespuestaApi<DatoCreadoPrueba>>(objectResult.Value);
        Assert.Equal(201, respuesta.Resultado.Codigo);
    }

    [Fact]
    public void HealthCheck_RegistraLogYRetornaOk()
    {
        var controller = CrearControlador();
        var mockLogger = new Mock<ILoggerPort>();

        var result = controller.HealthCheck(mockLogger.Object, "Servicio OK", "2.0.0");

        var okResult = Assert.IsType<OkObjectResult>(result);
        mockLogger.Verify(
            l => l.Info(It.IsAny<string>(), It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public void RespuestaDesdeRepositorio_ConPaginacion_RetornaRespuestaPaginada()
    {
        var controller = CrearControlador();
        var respuestaRepo = RespuestaConsultaRepositorio<int>.ConPaginacion(
            new List<int> { 1, 2, 3 }, 10, 1, 5);

        var result = controller.RespuestaDesdeRepositorio(respuestaRepo, "OK");

        var okResult = Assert.IsType<OkObjectResult>(result);
        var respuesta = Assert.IsType<RespuestaApi<DatosPaginados<int>>>(okResult.Value);
        Assert.NotNull(respuesta.Data);
        Assert.Equal(3, respuesta.Data.Datos.Count);
        Assert.Equal(10, respuesta.Data.Paginado.TotalRegistros);
    }

    [Fact]
    public void RespuestaDesdeRepositorio_SinPaginacion_RetornaRespuestaLista()
    {
        var controller = CrearControlador();
        var respuestaRepo = RespuestaConsultaRepositorio<string>.SinPaginacion(new List<string> { "a", "b" });

        var result = controller.RespuestaDesdeRepositorio(respuestaRepo);

        var okResult = Assert.IsType<OkObjectResult>(result);
        var respuesta = Assert.IsType<RespuestaApi<List<string>>>(okResult.Value);
        Assert.NotNull(respuesta.Data);
        Assert.Equal(2, respuesta.Data.Count);
    }
}
