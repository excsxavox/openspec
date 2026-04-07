using AutoMapper;
using Moq;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Aplicacion.DTOs;
using SaludSa.Compartido.Logging.Abstractions;
using System.Collections.Generic;

namespace SaludSa.Catalogos.Core.PruebasUnitarias.RegistrarPersona;

/// <summary>
/// Pruebas unitarias para RegistrarPersonaCasoDeUso.
/// </summary>
public class RegistrarPersonaCasoDeUsoPruebasUnitarias
{
    private static RegistrarPersonaRequest RequestMinimo() => new(
        CodigoIdentificacion: "C",
        Identificacion: "1234567890",
        Nombre: "Juan",
        Apellido: "Pérez",
        GeneroId: 1,
        FechaNacimiento: "1990-01-01",
        ProvinciaId: 1,
        VendedorId: 1,
        ZonificacionId: null,
        CiudadId: 1,
        Direccion: "Calle 1",
        Telefono: "0999999999",
        TipoTelefonoAcronimo: "CEL",
        Email: "a@b.com",
        DetallePlanId: 1,
        TipoCuentaId: 1,
        NumeroCuenta: "123",
        AceptacionDigital: true,
        Titular: null);

    [Fact]
    public void Constructor_DeberiaInstanciarseCorrectamente()
    {
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockLogger = new Mock<ILoggerPort>();
        var mockMapper = new Mock<IMapper>();
        var casoDeUso = new RegistrarPersonaCasoDeUso(mockAffinity.Object, mockLogger.Object, mockMapper.Object);
        Assert.NotNull(casoDeUso);
    }

    [Fact]
    public async Task EjecutarAsync_ConAffinityExitoso_DeberiaRetornarExitoYData()
    {
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockLogger = new Mock<ILoggerPort>();
        var mockMapper = new Mock<IMapper>();
        var request = RequestMinimo();
        var affinityRequest = new AffinityPersonaRequest { Identification = request.Identificacion };
        mockMapper.Setup(m => m.Map<AffinityPersonaRequest>(request)).Returns(affinityRequest);
        const string jsonRespuesta = "{\"contract_id\":100,\"certificate_number\":\"CERT-001\"}";
        mockAffinity.Setup(a => a.EnviarPostAsync("/sales/person", It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, jsonRespuesta, (string?)null));

        var casoDeUso = new RegistrarPersonaCasoDeUso(mockAffinity.Object, mockLogger.Object, mockMapper.Object);
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.Exitoso);
        Assert.NotNull(resultado.Data);
        Assert.Equal(100L, resultado.Data.ContractId);
        Assert.Equal("CERT-001", resultado.Data.NumeroCertificado);
        Assert.Null(resultado.Data.ContractStatusId);
        mockLogger.Verify(
            l => l.Info(
                It.Is<string>(m => m.Contains("Persona registrada exitosamente", StringComparison.OrdinalIgnoreCase)),
                It.Is<Dictionary<string, string>>(d =>
                    d["ContractId"] == "100" && d["Certificado"] == "CERT-001")),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConRespuestaConWrapperDataYContractStatusId_DeberiaRetornarExitoYDataConContractStatusId()
    {
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockLogger = new Mock<ILoggerPort>();
        var mockMapper = new Mock<IMapper>();
        var request = RequestMinimo();
        mockMapper.Setup(m => m.Map<AffinityPersonaRequest>(request)).Returns(new AffinityPersonaRequest());
        const string jsonRespuesta = "{\"status\":true,\"data\":{\"contract_id\":2245762,\"certificate_number\":\"9294\",\"contract_status_id\":1},\"error\":null,\"message\":null}";
        mockAffinity.Setup(a => a.EnviarPostAsync("/sales/person", It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, jsonRespuesta, (string?)null));

        var casoDeUso = new RegistrarPersonaCasoDeUso(mockAffinity.Object, mockLogger.Object, mockMapper.Object);
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.Exitoso);
        Assert.NotNull(resultado.Data);
        Assert.Equal(2245762L, resultado.Data.ContractId);
        Assert.Equal("9294", resultado.Data.NumeroCertificado);
        Assert.Equal(1, resultado.Data.ContractStatusId);
    }

    [Fact]
    public async Task EjecutarAsync_ConAffinityNoExitoso_DeberiaRetornarError()
    {
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockLogger = new Mock<ILoggerPort>();
        var mockMapper = new Mock<IMapper>();
        var request = RequestMinimo();
        mockMapper.Setup(m => m.Map<AffinityPersonaRequest>(request)).Returns(new AffinityPersonaRequest());
        mockAffinity.Setup(a => a.EnviarPostAsync("/sales/person", It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((false, "{\"error\":\"bad request\"}", "Error de validación"));

        var casoDeUso = new RegistrarPersonaCasoDeUso(mockAffinity.Object, mockLogger.Object, mockMapper.Object);
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.Contains("Error", resultado.MensajeError ?? "");
        mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("registrar persona", StringComparison.OrdinalIgnoreCase)),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Error") && d.ContainsKey("Respuesta"))),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRetornarErrorInterno()
    {
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockLogger = new Mock<ILoggerPort>();
        var mockMapper = new Mock<IMapper>();
        var request = RequestMinimo();
        mockMapper.Setup(m => m.Map<AffinityPersonaRequest>(request)).Throws(new InvalidOperationException("Mapper error"));
        var casoDeUso = new RegistrarPersonaCasoDeUso(mockAffinity.Object, mockLogger.Object, mockMapper.Object);

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.Contains("Error interno", resultado.MensajeError ?? "");
        mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("registrar persona", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<InvalidOperationException>(),
                It.Is<Dictionary<string, string>>(d => d["Identificacion"] == request.Identificacion)),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConAutoMapperMappingException_DeberiaRetornarErrorMapeo()
    {
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockLogger = new Mock<ILoggerPort>();
        var mockMapper = new Mock<IMapper>();
        var request = RequestMinimo();
        var inner = new Exception("Inner map error");
        mockMapper.Setup(m => m.Map<AffinityPersonaRequest>(request))
            .Throws(new AutoMapper.AutoMapperMappingException("Map error", inner));
        var casoDeUso = new RegistrarPersonaCasoDeUso(mockAffinity.Object, mockLogger.Object, mockMapper.Object);

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.Contains("mapear datos", resultado.MensajeError ?? "");
        mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("AutoMapper", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<AutoMapper.AutoMapperMappingException>(),
                It.Is<Dictionary<string, string>>(d => d["Identificacion"] == request.Identificacion)),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConRespuestaVaciaYExitoso_DeberiaDeserializarNullYRetornarExito()
    {
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockLogger = new Mock<ILoggerPort>();
        var mockMapper = new Mock<IMapper>();
        var request = RequestMinimo();
        mockMapper.Setup(m => m.Map<AffinityPersonaRequest>(request)).Returns(new AffinityPersonaRequest());
        mockAffinity.Setup(a => a.EnviarPostAsync("/sales/person", It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, (string?)null, (string?)null));

        var casoDeUso = new RegistrarPersonaCasoDeUso(mockAffinity.Object, mockLogger.Object, mockMapper.Object);
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.Exitoso);
        Assert.Null(resultado.Data);
    }
}
