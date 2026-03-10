using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Api.PuntosFinales.Proveedor.v1;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Contratos;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Proveedores.Aplicacion.Puertos;
using Xunit;
using static SaludSa.Ventas.Core.Proveedores.Domain.Enum;

namespace SaludSa.Ventas.Api.PruebasUnitarias.PuntosFinales.Proveedor.v1;

/// <summary>
/// Pruebas unitarias para <see cref="ConsultarProveedorControlador"/>.
/// </summary>
public class ConsultarProveedorControladorPruebasUnitarias
{
    private readonly Mock<ILoggerPort> _mockLogger;
    private readonly Mock<IServicioServiciosAsistenciaPorClienteCompania> _mockServicioServiciosAsistencia;
    private readonly Mock<ICrearSolicitudAsistenciaCasoDeUso> _mockCrearSolicitudAsistenciaCasoDeUso;
    private readonly Mock<IConsultarDatosClienteProveedorCasoDeUso> _mockConsultarDatosClienteProveedorCasoDeUso;
    private readonly ConsultarProveedorControlador _controlador;

    public ConsultarProveedorControladorPruebasUnitarias()
    {
        _mockLogger = new Mock<ILoggerPort>();
        _mockServicioServiciosAsistencia = new Mock<IServicioServiciosAsistenciaPorClienteCompania>();
        _mockCrearSolicitudAsistenciaCasoDeUso = new Mock<ICrearSolicitudAsistenciaCasoDeUso>();
        _mockConsultarDatosClienteProveedorCasoDeUso = new Mock<IConsultarDatosClienteProveedorCasoDeUso>();
        _controlador = new ConsultarProveedorControlador(
            _mockServicioServiciosAsistencia.Object,
            _mockCrearSolicitudAsistenciaCasoDeUso.Object,
            _mockConsultarDatosClienteProveedorCasoDeUso.Object,
            _mockLogger.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };
    }

    #region Constructor

    [Fact]
    public void Constructor_ConServicioServiciosAsistenciaNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarProveedorControlador(
                null!,
                _mockCrearSolicitudAsistenciaCasoDeUso.Object,
                _mockConsultarDatosClienteProveedorCasoDeUso.Object,
                _mockLogger.Object));
        Assert.Equal("servicioServiciosAsistencia", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConCrearSolicitudAsistenciaCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarProveedorControlador(
                _mockServicioServiciosAsistencia.Object,
                null!,
                _mockConsultarDatosClienteProveedorCasoDeUso.Object,
                _mockLogger.Object));
        Assert.Equal("crearSolicitudAsistenciaCasoDeUso", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConLoggerNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarProveedorControlador(
                _mockServicioServiciosAsistencia.Object,
                _mockCrearSolicitudAsistenciaCasoDeUso.Object,
                _mockConsultarDatosClienteProveedorCasoDeUso.Object,
                null!));
        Assert.Equal("loggerEventGrid", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConConsultarDatosClienteProveedorCasoDeUsoNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ConsultarProveedorControlador(
                _mockServicioServiciosAsistencia.Object,
                _mockCrearSolicitudAsistenciaCasoDeUso.Object,
                null!,
                _mockLogger.Object));
        Assert.Equal("consultarDatosClienteProveedorCasoDeUso", ex.ParamName);
    }

    #endregion

    #region ObtenerServiciosAsistencia

    [Fact]
    public async Task ObtenerServiciosAsistencia_ConClientIdentificationVacio_DeberiaRetornarBadRequest()
    {
        var resultado = await _controlador.ObtenerServiciosAsistencia(
            string.Empty,
            "123",
            CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        _mockServicioServiciosAsistencia.Verify(
            x => x.ObtenerServiciosAsistenciaAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerServiciosAsistencia_ConAssistanceCompanyIdVacio_DeberiaRetornarBadRequest()
    {
        var resultado = await _controlador.ObtenerServiciosAsistencia(
            "0912345678",
            string.Empty,
            CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        _mockServicioServiciosAsistencia.Verify(
            x => x.ObtenerServiciosAsistenciaAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerServiciosAsistencia_ConParametrosValidosYServicioRetornaNull_DeberiaRetornar502()
    {
        _mockServicioServiciosAsistencia
            .Setup(x => x.ObtenerServiciosAsistenciaAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ServiciosAsistenciaClienteResponse?)null);

        var resultado = await _controlador.ObtenerServiciosAsistencia(
            "0912345678",
            "456",
            CancellationToken.None);

        var statusCodeResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(StatusCodes.Status502BadGateway, statusCodeResult.StatusCode);
    }

    [Fact]
    public async Task ObtenerServiciosAsistencia_Exitoso_DeberiaRetornarOk()
    {
        var respuesta = new ServiciosAsistenciaClienteResponse
        {
            Status = true,
            Data = new ServiciosAsistenciaData(),
            Message = "Ok"
        };
        _mockServicioServiciosAsistencia
            .Setup(x => x.ObtenerServiciosAsistenciaAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.ObtenerServiciosAsistencia(
            "0912345678",
            "456",
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
        _mockServicioServiciosAsistencia.Verify(
            x => x.ObtenerServiciosAsistenciaAsync("0912345678", "456", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerServiciosAsistencia_ConExcepcion_DeberiaRetornarError500()
    {
        _mockServicioServiciosAsistencia
            .Setup(x => x.ObtenerServiciosAsistenciaAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _controlador.ObtenerServiciosAsistencia(
            "0912345678",
            "456",
            CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
        _mockLogger.Verify(
            x => x.Error(It.Is<string>(s => s.Contains("servicios de asistencia")), It.IsAny<Exception>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerServiciosAsistencia_ConParametrosNull_DeberiaRetornarBadRequest()
    {
        var resultado = await _controlador.ObtenerServiciosAsistencia(
            null,
            null,
            CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
    }

    #endregion

    #region CrearSolicitudAsistencia

    // Helper: configura el User del controlador con el claim id_affinity
    private void ConfigurarUsuarioConIdAffinity(long idAffinity)
    {
        var claims = new List<Claim> { new Claim("id_affinity", idAffinity.ToString()) };
        _controlador.ControllerContext.HttpContext!.User =
            new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
    }

    [Fact]
    public async Task CrearSolicitudAsistencia_ConBodyNull_DeberiaRetornarBadRequest()
    {
        var resultado = await _controlador.CrearSolicitudAsistencia(null, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        _mockCrearSolicitudAsistenciaCasoDeUso.Verify(
            x => x.EjecutarAsync(It.IsAny<int>(), It.IsAny<TipoAsistencia>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CrearSolicitudAsistencia_ConContractIdCero_DeberiaRetornarBadRequest()
    {
        var body = new CrearSolicitudAsistenciaRequest
        {
            ContractId = 0,
            RequestTypeId = TipoAsistencia.ConfirmarConsulta,
            UserId = 1
        };

        var resultado = await _controlador.CrearSolicitudAsistencia(body, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        _mockCrearSolicitudAsistenciaCasoDeUso.Verify(
            x => x.EjecutarAsync(It.IsAny<int>(), It.IsAny<TipoAsistencia>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CrearSolicitudAsistencia_ConRequestTypeIdCero_DeberiaRetornarBadRequest()
    {
        // (TipoAsistencia)0 no está definido en el enum → valor <= 0 → BadRequest en el controlador
        var body = new CrearSolicitudAsistenciaRequest
        {
            ContractId = 1,
            RequestTypeId = (TipoAsistencia)0,
            UserId = 1
        };

        var resultado = await _controlador.CrearSolicitudAsistencia(body, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        _mockCrearSolicitudAsistenciaCasoDeUso.Verify(
            x => x.EjecutarAsync(It.IsAny<int>(), It.IsAny<TipoAsistencia>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CrearSolicitudAsistencia_ContractIdNegativo_DeberiaRetornarBadRequest()
    {
        var body = new CrearSolicitudAsistenciaRequest
        {
            ContractId = -1,
            RequestTypeId = TipoAsistencia.ConfirmarConsulta,
            UserId = 1
        };

        var resultado = await _controlador.CrearSolicitudAsistencia(body, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
    }

    [Fact]
    public async Task CrearSolicitudAsistencia_SinClaimIdAffinity_DeberiaRetornarBadRequest()
    {
        // User autenticado pero sin claim id_affinity → el controlador retorna 400 antes de llamar al caso de uso
        var body = new CrearSolicitudAsistenciaRequest
        {
            ContractId = 1,
            RequestTypeId = TipoAsistencia.ConfirmarConsulta,
            UserId = 1
        };
        _controlador.ControllerContext.HttpContext!.User =
            new ClaimsPrincipal(new ClaimsIdentity(new List<Claim>(), "Test"));

        var resultado = await _controlador.CrearSolicitudAsistencia(body, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        _mockCrearSolicitudAsistenciaCasoDeUso.Verify(
            x => x.EjecutarAsync(It.IsAny<int>(), It.IsAny<TipoAsistencia>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CrearSolicitudAsistencia_ConTipoAsistenciaInvalido_CasoDeUsoLanzaArgumentException_DeberiaRetornarBadRequest()
    {
        // El caso de uso valida Enum.IsDefined y lanza ArgumentException → controlador lo captura como 400
        ConfigurarUsuarioConIdAffinity(42);
        var body = new CrearSolicitudAsistenciaRequest
        {
            ContractId = 1,
            RequestTypeId = (TipoAsistencia)99,
            UserId = 1
        };
        _mockCrearSolicitudAsistenciaCasoDeUso
            .Setup(x => x.EjecutarAsync(It.IsAny<int>(), It.IsAny<TipoAsistencia>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ArgumentException("El tipo de asistencia '99' no es válido."));

        var resultado = await _controlador.CrearSolicitudAsistencia(body, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
    }

    [Fact]
    public async Task CrearSolicitudAsistencia_CasoDeUsoRetornaNull_DeberiaRetornar502()
    {
        ConfigurarUsuarioConIdAffinity(42);
        var body = new CrearSolicitudAsistenciaRequest
        {
            ContractId = 1,
            RequestTypeId = TipoAsistencia.ConfirmarConsulta,
            UserId = 1
        };
        _mockCrearSolicitudAsistenciaCasoDeUso
            .Setup(x => x.EjecutarAsync(It.IsAny<int>(), It.IsAny<TipoAsistencia>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CrearSolicitudAsistenciaResponse?)null);

        var resultado = await _controlador.CrearSolicitudAsistencia(body, CancellationToken.None);

        var statusCodeResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(StatusCodes.Status502BadGateway, statusCodeResult.StatusCode);
    }

    [Fact]
    public async Task CrearSolicitudAsistencia_ConfirmarConsulta_DeberiaRetornarOkConMensajeCorrecto()
    {
        ConfigurarUsuarioConIdAffinity(50);
        var body = new CrearSolicitudAsistenciaRequest
        {
            ContractId = 100,
            RequestTypeId = TipoAsistencia.ConfirmarConsulta,
            UserId = 1
        };
        var respuesta = new CrearSolicitudAsistenciaResponse
        {
            Status = true,
            Data = new CrearSolicitudAsistenciaData { CustomerServiceId = 999 },
            Message = "Ok"
        };
        _mockCrearSolicitudAsistenciaCasoDeUso
            .Setup(x => x.EjecutarAsync(It.IsAny<int>(), It.IsAny<TipoAsistencia>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.CrearSolicitudAsistencia(body, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        var respuestaApi = Assert.IsType<RespuestaApi<CrearSolicitudAsistenciaResponse>>(ok.Value);
        Assert.Equal("Consulta confirmada", respuestaApi.Resultado.Mensaje);
        _mockCrearSolicitudAsistenciaCasoDeUso.Verify(
            x => x.EjecutarAsync(100, TipoAsistencia.ConfirmarConsulta, 50, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CrearSolicitudAsistencia_ConfirmarAsistencia_DeberiaRetornarOkConMensajeCorrecto()
    {
        ConfigurarUsuarioConIdAffinity(50);
        var body = new CrearSolicitudAsistenciaRequest
        {
            ContractId = 100,
            RequestTypeId = TipoAsistencia.ConfirmarAsistencia,
            UserId = 1
        };
        var respuesta = new CrearSolicitudAsistenciaResponse
        {
            Status = true,
            Data = new CrearSolicitudAsistenciaData { CustomerServiceId = 777 },
            Message = "Ok"
        };
        _mockCrearSolicitudAsistenciaCasoDeUso
            .Setup(x => x.EjecutarAsync(It.IsAny<int>(), It.IsAny<TipoAsistencia>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.CrearSolicitudAsistencia(body, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        var respuestaApi = Assert.IsType<RespuestaApi<CrearSolicitudAsistenciaResponse>>(ok.Value);
        Assert.Equal("Asistencia confirmada", respuestaApi.Resultado.Mensaje);
        _mockCrearSolicitudAsistenciaCasoDeUso.Verify(
            x => x.EjecutarAsync(100, TipoAsistencia.ConfirmarAsistencia, 50, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CrearSolicitudAsistencia_UsaIdAffinityDelClaim_NoDelBody()
    {
        // El claim tiene idAffinity = 42, body.UserId = 99 (diferente)
        // El caso de uso debe recibir userId = 42 (del claim), no 99 (del body)
        ConfigurarUsuarioConIdAffinity(42);
        var body = new CrearSolicitudAsistenciaRequest
        {
            ContractId = 1,
            RequestTypeId = TipoAsistencia.ConfirmarConsulta,
            UserId = 99
        };
        _mockCrearSolicitudAsistenciaCasoDeUso
            .Setup(x => x.EjecutarAsync(It.IsAny<int>(), It.IsAny<TipoAsistencia>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CrearSolicitudAsistenciaResponse { Status = true });

        await _controlador.CrearSolicitudAsistencia(body, CancellationToken.None);

        _mockCrearSolicitudAsistenciaCasoDeUso.Verify(
            x => x.EjecutarAsync(1, TipoAsistencia.ConfirmarConsulta, 42, It.IsAny<CancellationToken>()),
            Times.Once);
        _mockCrearSolicitudAsistenciaCasoDeUso.Verify(
            x => x.EjecutarAsync(It.IsAny<int>(), It.IsAny<TipoAsistencia>(), 99, It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CrearSolicitudAsistencia_ConExcepcion_DeberiaRetornarError500()
    {
        ConfigurarUsuarioConIdAffinity(42);
        var body = new CrearSolicitudAsistenciaRequest
        {
            ContractId = 1,
            RequestTypeId = TipoAsistencia.ConfirmarConsulta,
            UserId = 1
        };
        _mockCrearSolicitudAsistenciaCasoDeUso
            .Setup(x => x.EjecutarAsync(It.IsAny<int>(), It.IsAny<TipoAsistencia>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _controlador.CrearSolicitudAsistencia(body, CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
        _mockLogger.Verify(
            x => x.Error(It.Is<string>(s => s.Contains("solicitud de asistencia")), It.IsAny<Exception>()),
            Times.Once);
    }

    #endregion

    #region ObtenerDatosCliente

    [Fact]
    public async Task ObtenerDatosCliente_ConNumeroIdentificacionVacio_DeberiaRetornarBadRequest()
    {
        var resultado = await _controlador.ObtenerDatosCliente(
            numeroIdentificacion: string.Empty,
            CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        _mockConsultarDatosClienteProveedorCasoDeUso.Verify(
            x => x.EjecutarAsync(It.IsAny<ConsultarDatosClienteProveedorRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ObtenerDatosCliente_ConNumeroIdentificacionNull_DeberiaRetornarBadRequest()
    {
        var resultado = await _controlador.ObtenerDatosCliente(
            numeroIdentificacion: null,
            CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
        Assert.NotNull(badRequest.Value);
        _mockConsultarDatosClienteProveedorCasoDeUso.Verify(
            x => x.EjecutarAsync(It.IsAny<ConsultarDatosClienteProveedorRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
public async Task ObtenerDatosCliente_SinResultados_DeberiaRetornarNotFound()
{
    _mockConsultarDatosClienteProveedorCasoDeUso
        .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarDatosClienteProveedorRequest>(), It.IsAny<CancellationToken>()))
        .ReturnsAsync((DatosClienteProveedorResponse?)null);

    var resultado = await _controlador.ObtenerDatosCliente(
        numeroIdentificacion: "1600366593",
        CancellationToken.None);

    var notFound = Assert.IsType<NotFoundObjectResult>(resultado);
    Assert.Equal(StatusCodes.Status404NotFound, notFound.StatusCode);

    _mockConsultarDatosClienteProveedorCasoDeUso.Verify(
        x => x.EjecutarAsync(
            It.Is<ConsultarDatosClienteProveedorRequest>(r => r.NumeroIdentificacion == "1600366593"),
            It.IsAny<CancellationToken>()),
        Times.Once);
}

    [Fact]
    public async Task ObtenerDatosCliente_ConResultado_DeberiaRetornarOk()
    {
        var respuesta = new DatosClienteProveedorResponse(
            "Juan Perez",
            "1600366593",
            "cliente@correo.com",
            "0999999999");
        _mockConsultarDatosClienteProveedorCasoDeUso
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarDatosClienteProveedorRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(respuesta);

        var resultado = await _controlador.ObtenerDatosCliente(
            numeroIdentificacion: "1600366593",
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(resultado);
        Assert.NotNull(ok.Value);
        _mockConsultarDatosClienteProveedorCasoDeUso.Verify(
            x => x.EjecutarAsync(
                It.Is<ConsultarDatosClienteProveedorRequest>(r => r.NumeroIdentificacion == "1600366593"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task ObtenerDatosCliente_ConExcepcion_DeberiaRetornarError500()
    {
        _mockConsultarDatosClienteProveedorCasoDeUso
            .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarDatosClienteProveedorRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Error de prueba"));

        var resultado = await _controlador.ObtenerDatosCliente(
            numeroIdentificacion: "1600366593",
            CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
        _mockLogger.Verify(
            x => x.Error(It.Is<string>(s => s.Contains("datos de cliente para proveedor")), It.IsAny<Exception>()),
            Times.Once);
    }

    [Fact]
public async Task ObtenerDatosCliente_ConNumeroIdentificacionSoloEspacios_DeberiaRetornarBadRequest()
{
    var resultado = await _controlador.ObtenerDatosCliente("   ", CancellationToken.None);

    var badRequest = Assert.IsType<BadRequestObjectResult>(resultado);
    Assert.NotNull(badRequest.Value);

    _mockConsultarDatosClienteProveedorCasoDeUso.Verify(
        x => x.EjecutarAsync(It.IsAny<ConsultarDatosClienteProveedorRequest>(), It.IsAny<CancellationToken>()),
        Times.Never);
}

[Fact]
public async Task ObtenerDatosCliente_ConResultado_DeberiaRetornarOk_ConPropiedades()
{
    var respuesta = new DatosClienteProveedorResponse(
        "Juan Perez",
        "1600366593",
        "cliente@correo.com",
        "0999999999");

    _mockConsultarDatosClienteProveedorCasoDeUso
        .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarDatosClienteProveedorRequest>(), It.IsAny<CancellationToken>()))
        .ReturnsAsync(respuesta);

    var resultado = await _controlador.ObtenerDatosCliente("1600366593", CancellationToken.None);

    var ok = Assert.IsType<OkObjectResult>(resultado);

    var respuestaApi = Assert.IsType<RespuestaApi<DatosClienteProveedorResponse>>(ok.Value);
    Assert.NotNull(respuestaApi.Data);
    var data = respuestaApi.Data;

    Assert.Equal("Juan Perez", data.Nombre);
    Assert.Equal("1600366593", data.NumeroIdentificacion);
    Assert.Equal("cliente@correo.com", data.Correo);
    Assert.Equal("0999999999", data.Telefonos);
}

[Fact]
public async Task ObtenerDatosCliente_ConExcepcionArgumentNull_DeberiaRetornarError500()
{
    _mockConsultarDatosClienteProveedorCasoDeUso
        .Setup(x => x.EjecutarAsync(It.IsAny<ConsultarDatosClienteProveedorRequest>(), It.IsAny<CancellationToken>()))
        .ThrowsAsync(new ArgumentNullException("parametro"));

    var resultado = await _controlador.ObtenerDatosCliente("1600366593", CancellationToken.None);

    var objectResult = Assert.IsType<ObjectResult>(resultado);
    Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);

    _mockLogger.Verify(
        x => x.Error(It.Is<string>(s => s.Contains("datos de cliente para proveedor")), It.IsAny<Exception>()),
        Times.Once);
}

    #endregion
}
