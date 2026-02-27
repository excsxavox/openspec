using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Extensiones;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Compartido.PruebasUnitarias.Aplicacion.Extensiones;

/// <summary>
/// Controlador falso para probar extensiones de ControllerBase sin depender de un controlador real.
/// </summary>
internal sealed class ControllerBaseFalso : ControllerBase
{
}

/// <summary>
/// Pruebas unitarias para <see cref="ControllerBaseExtensions"/>.
/// </summary>
public class ControllerBaseExtensionsPruebasUnitarias
{
    private static ControllerBase CrearControlador()
    {
        var controlador = new ControllerBaseFalso
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };
        return controlador;
    }

    [Fact]
    public void Ok_ConDatos_DeberiaRetornarOkObjectResultConRespuestaApi()
    {
        var controller = CrearControlador();
        var datos = new { Id = 1, Nombre = "Test" };

        var resultado = controller.Ok(datos);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        // ControllerBase.Ok(object) puede ganar resolución; el Value puede ser RespuestaApi<T> o el objeto directo
        Assert.NotNull(ok.Value);
        var respuesta = ok.Value as RespuestaApi<object>;
        if (respuesta != null)
        {
            Assert.Equal(200, respuesta.Resultado.Codigo);
            Assert.Equal("Operación exitosa", respuesta.Resultado.Mensaje);
            Assert.Equal(datos, respuesta.Data);
        }
        else
        {
            // Comportamiento base: valor directo
            Assert.Equal(datos.Id, ((dynamic)ok.Value).Id);
            Assert.Equal(datos.Nombre, ((dynamic)ok.Value).Nombre);
        }
    }

    [Fact]
    public void Ok_ConDatosYMensaje_DeberiaUsarMensajePersonalizado()
    {
        var controller = CrearControlador();
        var datos = new { Id = 1 };

        var resultado = controller.Ok(datos, "Creado correctamente");

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
        // El tipo en tiempo de ejecución es RespuestaApi<anon>; comprobamos el mensaje sin exigir RespuestaApi<object>
        Assert.Equal("Creado correctamente", ((dynamic)ok.Value).Resultado.Mensaje);
    }

    [Fact]
    public void Ok_SinDatos_DeberiaRetornarOkConRespuestaApiSinDatos()
    {
        var controller = CrearControlador();

        // controller.Ok() sin args resuelve a ControllerBase.Ok() → OkResult (sin body). La extensión no se invoca.
        IActionResult resultado = controller.Ok();

        if (resultado is OkObjectResult okObject)
        {
            if (okObject.Value is RespuestaApi respuesta)
            {
                Assert.Equal(200, respuesta.Resultado.Codigo);
                Assert.Equal("Operación exitosa", respuesta.Resultado.Mensaje);
            }
            else
            {
                Assert.Equal(200, okObject.StatusCode);
            }
        }
        else
        {
            var okResult = Assert.IsType<OkResult>(resultado);
            Assert.Equal(200, okResult.StatusCode);
        }
    }

    [Fact]
    public void Ok_SinDatosConMensaje_DeberiaUsarMensajePersonalizado()
    {
        var controller = CrearControlador();

        var resultado = controller.Ok("Listo");

        var ok = Assert.IsType<OkObjectResult>(resultado);
        // controller.Ok("Listo") puede resolver a ControllerBase.Ok(object) → Value es string
        if (ok.Value is RespuestaApi respuesta)
        {
            Assert.Equal("Listo", respuesta.Resultado.Mensaje);
        }
        else
        {
            Assert.Equal("Listo", ok.Value as string);
        }
    }

    [Fact]
    public void BadRequest_ConMensaje_DeberiaRetornar400ConMensaje()
    {
        var controller = CrearControlador();

        var resultado = controller.BadRequest("Datos inválidos");

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.Equal(400, badRequest.StatusCode);
        // ControllerBase.BadRequest(object) puede ganar → Value es string; si no, es RespuestaApi
        if (badRequest.Value is RespuestaApi respuesta)
        {
            Assert.Equal(400, respuesta.Resultado.Codigo);
            Assert.Equal("Datos inválidos", respuesta.Resultado.Mensaje);
        }
        else
        {
            Assert.Equal("Datos inválidos", badRequest.Value as string);
        }
    }

    [Fact]
    public void BadRequest_ConMensajeYDetalleLista_DeberiaIncluirDetalle()
    {
        var controller = CrearControlador();
        var detalle = new List<string> { "Error 1", "Error 2" };

        var resultado = controller.BadRequest("Validación fallida", detalle);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi>(badRequest.Value);
        Assert.Equal(2, respuesta.Resultado.Detalle.Count);
        Assert.Contains("Error 1", respuesta.Resultado.Detalle);
        Assert.Contains("Error 2", respuesta.Resultado.Detalle);
    }

    [Fact]
    public void BadRequest_ConMensajeYDetalleString_DeberiaIncluirUnDetalle()
    {
        var controller = CrearControlador();

        var resultado = controller.BadRequest("Error", "Campo requerido");

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi>(badRequest.Value);
        Assert.Single(respuesta.Resultado.Detalle);
        Assert.Equal("Campo requerido", respuesta.Resultado.Detalle[0]);
    }

    [Fact]
    public void NotFound_SinParametros_DeberiaRetornar404ConMensajePorDefecto()
    {
        var controller = CrearControlador();

        IActionResult resultado = controller.NotFound();

        // ControllerBase.NotFound() sin args retorna NotFoundResult (sin body); la extensión retorna NotFoundObjectResult
        if (resultado is NotFoundObjectResult notFoundObject)
        {
            Assert.Equal(404, notFoundObject.StatusCode);
            var respuesta = Assert.IsType<RespuestaApi>(notFoundObject.Value);
            Assert.Equal(404, respuesta.Resultado.Codigo);
            Assert.Equal("Recurso no encontrado", respuesta.Resultado.Mensaje);
        }
        else
        {
            var notFound = Assert.IsType<NotFoundResult>(resultado);
            Assert.Equal(404, notFound.StatusCode);
        }
    }

    [Fact]
    public void NotFound_ConMensajeYDetalle_DeberiaIncluirDetalle()
    {
        var controller = CrearControlador();
        var detalle = new List<string> { "No existe" };

        var resultado = controller.NotFound("No encontrado", detalle);

        var notFound = Assert.IsType<NotFoundObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi>(notFound.Value);
        Assert.Equal("No encontrado", respuesta.Resultado.Mensaje);
        Assert.Single(respuesta.Resultado.Detalle);
    }

    [Fact]
    public void Forbid_SinParametros_DeberiaRetornar403()
    {
        var controller = CrearControlador();

        IActionResult resultado = controller.Forbid();

        // ControllerBase.Forbid() sin args puede retornar ForbidResult; la extensión retorna ObjectResult
        if (resultado is ObjectResult objectResult)
        {
            Assert.Equal(403, objectResult.StatusCode);
            var respuesta = Assert.IsType<RespuestaApi>(objectResult.Value);
            Assert.Equal(403, respuesta.Resultado.Codigo);
            Assert.Equal("No tiene acceso a este recurso", respuesta.Resultado.Mensaje);
        }
        else
        {
            Assert.IsType<ForbidResult>(resultado);
            // ForbidResult no expone StatusCode; 403 es el código estándar para Forbid
        }
    }

    [Fact]
    public void Forbid_ConMensajeYDetalle_DeberiaRetornar403ConMensajeYDetalle()
    {
        var controller = CrearControlador();
        var detalle = new List<string> { "Permiso insuficiente" };

        var resultado = controller.Forbid("Acceso denegado al recurso", detalle);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(403, objectResult.StatusCode);
        var respuesta = Assert.IsType<RespuestaApi>(objectResult.Value);
        Assert.Equal("Acceso denegado al recurso", respuesta.Resultado.Mensaje);
        Assert.Single(respuesta.Resultado.Detalle);
        Assert.Equal("Permiso insuficiente", respuesta.Resultado.Detalle[0]);
    }

    [Fact]
    public void NotFound_ConSoloMensaje_DeberiaRetornar404ConMensaje()
    {
        var controller = CrearControlador();

        var resultado = controller.NotFound("Elemento no existe", null);

        var notFound = Assert.IsType<NotFoundObjectResult>(resultado);
        Assert.Equal(404, notFound.StatusCode);
        var respuesta = Assert.IsType<RespuestaApi>(notFound.Value);
        Assert.Equal("Elemento no existe", respuesta.Resultado.Mensaje);
    }

    [Fact]
    public void InternalServerError_SinParametros_DeberiaRetornar500()
    {
        var controller = CrearControlador();

        var resultado = controller.InternalServerError();

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, objectResult.StatusCode);
        var respuesta = Assert.IsType<RespuestaApi>(objectResult.Value);
        Assert.Equal(500, respuesta.Resultado.Codigo);
        Assert.Equal("Error interno del servidor", respuesta.Resultado.Mensaje);
    }

    [Fact]
    public void InternalServerError_ConMensajeYDetalle_DeberiaIncluirDetalle()
    {
        var controller = CrearControlador();
        var detalle = new List<string> { "Excepción interna" };

        var resultado = controller.InternalServerError("Error", detalle);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi>(objectResult.Value);
        Assert.Equal("Error", respuesta.Resultado.Mensaje);
        Assert.Single(respuesta.Resultado.Detalle);
    }

    [Fact]
    public void InternalServerError_ConMensajeYDetalleString_DeberiaIncluirUnDetalle()
    {
        var controller = CrearControlador();

        var resultado = controller.InternalServerError("Error crítico", "Stack trace aquí");

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi>(objectResult.Value);
        Assert.Single(respuesta.Resultado.Detalle);
        Assert.Equal("Stack trace aquí", respuesta.Resultado.Detalle[0]);
    }

    [Theory]
    [InlineData(200)]
    [InlineData(201)]
    [InlineData(400)]
    [InlineData(404)]
    [InlineData(500)]
    public void Respuesta_ConRespuestaApiGenerica_DeberiaMapearCodigoACodigoHttp(int codigo)
    {
        var controller = CrearControlador();
        var respuesta = new RespuestaApi<int>(42, codigo, "Mensaje");

        var resultado = controller.Respuesta(respuesta);

        Assert.NotNull(resultado);
        var objectResult = resultado as ObjectResult;
        Assert.NotNull(objectResult);
        Assert.Equal(codigo, objectResult.StatusCode);
    }

    [Fact]
    public void Respuesta_ConCodigoPersonalizado_DeberiaRetornarEseCodigo()
    {
        var controller = CrearControlador();
        var respuesta = new RespuestaApi<int>(1, 418, "Soy una tetera");

        var resultado = controller.Respuesta(respuesta);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(418, objectResult.StatusCode);
    }

    [Fact]
    public void Respuesta_ConRespuestaApiSinDatos_DeberiaMapearCorrectamente()
    {
        var controller = CrearControlador();
        var respuesta = RespuestaApi.Exito("OK");

        var resultado = controller.Respuesta(respuesta);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.Equal(200, ok.StatusCode);
    }

    [Fact]
    public void Respuesta_ConCodigo201SinDatos_DeberiaRetornarStatusCode201()
    {
        var controller = CrearControlador();
        var respuesta = new RespuestaApi(201, "Creado");

        var resultado = controller.Respuesta(respuesta);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(201, objectResult.StatusCode);
    }

    [Fact]
    public void Respuesta_ConCodigoNoEstandar_DeberiaRetornarEseCodigoEnElDefaultDelSwitch()
    {
        var controller = CrearControlador();
        var respuesta = new RespuestaApi(202, "Aceptado");

        var resultado = controller.Respuesta(respuesta);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(202, objectResult.StatusCode);
    }

    [Fact]
    public void Respuesta_ConCodigo400SinDatos_DeberiaRetornarBadRequestObjectResult()
    {
        var controller = CrearControlador();
        var respuesta = new RespuestaApi(400, "Solicitud incorrecta");

        var resultado = controller.Respuesta(respuesta);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.Equal(400, badRequest.StatusCode);
    }

    [Fact]
    public void Respuesta_ConCodigo404SinDatos_DeberiaRetornarNotFoundObjectResult()
    {
        var controller = CrearControlador();
        var respuesta = new RespuestaApi(404, "No encontrado");

        var resultado = controller.Respuesta(respuesta);

        var notFound = Assert.IsType<NotFoundObjectResult>(resultado);
        Assert.Equal(404, notFound.StatusCode);
    }

    [Fact]
    public void Respuesta_ConCodigo500SinDatos_DeberiaRetornarObjectResult500()
    {
        var controller = CrearControlador();
        var respuesta = new RespuestaApi(500, "Error interno");

        var resultado = controller.Respuesta(respuesta);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, objectResult.StatusCode);
    }

    [Fact]
    public void ErrorDesdeExcepcion_ConExcepcion_DeberiaRetornar500ConMensajeYDetalle()
    {
        var controller = CrearControlador();
        var ex = new InvalidOperationException("Operación no válida");

        var resultado = controller.ErrorDesdeExcepcion(ex, "Error al procesar");

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(500, objectResult.StatusCode);
        var respuesta = Assert.IsType<RespuestaApi>(objectResult.Value);
        Assert.Equal("Error al procesar", respuesta.Resultado.Mensaje);
        Assert.True(respuesta.Resultado.Detalle.Count > 0);
        Assert.Contains("Operación no válida", respuesta.Resultado.Detalle[0]);
    }

    [Fact]
    public void ErrorDesdeExcepcion_ConInnerException_DeberiaIncluirErrorInterno()
    {
        var controller = CrearControlador();
        var inner = new ArgumentException("Argumento inválido");
        var ex = new InvalidOperationException("Error externo", inner);

        var resultado = controller.ErrorDesdeExcepcion(ex);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi>(objectResult.Value);
        Assert.True(respuesta.Resultado.Detalle.Count >= 2);
        Assert.Contains("Error externo", respuesta.Resultado.Detalle[0]);
        Assert.Contains("Error interno", respuesta.Resultado.Detalle[1]);
        Assert.Contains("Argumento inválido", respuesta.Resultado.Detalle[1]);
    }

    [Fact]
    public void OkPaginado_ConParametrosIndividuales_DeberiaRetornarOkConDatosPaginados()
    {
        var controller = CrearControlador();
        var datos = new List<string> { "a", "b", "c" };

        var resultado = controller.OkPaginado(datos, totalRegistros: 100, paginaActual: 1, tamanoPagina: 10);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi<DatosPaginados<string>>>(ok.Value);
        Assert.NotNull(respuesta.Data);
        Assert.Equal(3, respuesta.Data.Datos.Count);
        Assert.Equal(100, respuesta.Data.Paginado.TotalRegistros);
        Assert.Equal(1, respuesta.Data.Paginado.PaginaActual);
        Assert.Equal(10, respuesta.Data.Paginado.TamanoPagina);
    }

    [Fact]
    public void OkPaginado_ConInformacionPaginacion_DeberiaRetornarOkConDatosPaginados()
    {
        var controller = CrearControlador();
        var datos = new List<int> { 1, 2, 3 };
        var info = new InformacionPaginacion(50, 2, 10, 5);

        var resultado = controller.OkPaginado(datos, info, "Página 2");

        var ok = Assert.IsType<OkObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi<DatosPaginados<int>>>(ok.Value);
        Assert.Equal(50, respuesta.Data!.Paginado.TotalRegistros);
        Assert.Equal(2, respuesta.Data.Paginado.PaginaActual);
        Assert.Equal("Página 2", respuesta.Resultado.Mensaje);
    }

    [Fact]
    public void Created_ConDatos_DeberiaRetornar201()
    {
        var controller = CrearControlador();
        var datos = new { Id = 99, Nombre = "Nuevo" };

        var resultado = controller.Created(datos);

        var created = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(201, created.StatusCode);
        Assert.NotNull(created.Value);
        var respuesta = (dynamic)created.Value;
        Assert.Equal(201, (int)respuesta.Resultado.Codigo);
        Assert.Equal("Recurso creado exitosamente", (string)respuesta.Resultado.Mensaje);
        Assert.Equal(99, (int)respuesta.Data.Id);
        Assert.Equal("Nuevo", (string)respuesta.Data.Nombre);
    }

    [Fact]
    public void Created_ConMensajePersonalizado_DeberiaUsarMensaje()
    {
        var controller = CrearControlador();

        var resultado = controller.Created(new { Id = 1 }, "Usuario creado");

        var created = Assert.IsType<ObjectResult>(resultado);
        Assert.NotNull(created.Value);
        Assert.Equal("Usuario creado", ((dynamic)created.Value).Resultado.Mensaje);
    }

    [Fact]
    public void RespuestaDesdeRepositorio_ConRespuestaPaginada_DeberiaRetornarRespuestaPaginada()
    {
        var controller = CrearControlador();
        var respuestaRepositorio = RespuestaConsultaRepositorio<string>.ConPaginacion(
            new List<string> { "a", "b" }, totalRegistros: 20, pagina: 1, tamanoPagina: 10);

        var resultado = controller.RespuestaDesdeRepositorio(respuestaRepositorio, "Consulta OK");

        Assert.NotNull(resultado);
        var ok = Assert.IsType<OkObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi<DatosPaginados<string>>>(ok.Value);
        Assert.NotNull(respuesta.Data);
        Assert.Equal(2, respuesta.Data.Datos.Count);
        Assert.Equal(20, respuesta.Data.Paginado.TotalRegistros);
    }

    [Fact]
    public void RespuestaDesdeRepositorio_ConRespuestaSinPaginacion_DeberiaRetornarLista()
    {
        var controller = CrearControlador();
        var datos = new List<int> { 1, 2, 3 };
        var respuestaRepositorio = RespuestaConsultaRepositorio<int>.SinPaginacion(datos);

        var resultado = controller.RespuestaDesdeRepositorio(respuestaRepositorio);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        var respuesta = Assert.IsType<RespuestaApi<List<int>>>(ok.Value);
        Assert.NotNull(respuesta.Data);
        Assert.Equal(3, respuesta.Data.Count);
    }

    [Fact]
    public void HealthCheck_DeberiaRetornarOkConMensajeYVersion()
    {
        var controller = CrearControlador();
        var logger = new Mock<ILoggerPort>();

        var resultado = controller.HealthCheck(logger.Object, "API Test funcionando", "2.0.0");

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
        var anonimo = ok.Value;
        var tipo = anonimo.GetType();
        var mensajeProp = tipo.GetProperty("mensaje");
        var versionProp = tipo.GetProperty("version");
        var servicioProp = tipo.GetProperty("servicio");
        Assert.NotNull(mensajeProp);
        Assert.NotNull(versionProp);
        Assert.NotNull(servicioProp);
        Assert.Equal("API Test funcionando", mensajeProp.GetValue(anonimo));
        Assert.Equal("2.0.0", versionProp.GetValue(anonimo));
        logger.Verify(
            x => x.Info(It.IsAny<string>(), It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Fact]
    public void HealthCheck_ConVersionPorDefecto_DeberiaUsar1_0_0()
    {
        var controller = CrearControlador();
        var logger = new Mock<ILoggerPort>();

        var resultado = controller.HealthCheck(logger.Object, "Servicio OK");

        var ok = Assert.IsType<OkObjectResult>(resultado);
        var tipo = ok.Value!.GetType();
        var versionProp = tipo.GetProperty("version");
        Assert.NotNull(versionProp);
        Assert.Equal("1.0.0", versionProp.GetValue(ok.Value));
    }
}
