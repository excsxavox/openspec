using AutoMapper;
using Moq;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Servicios;
using SaludSa.Compartido.Aplicacion.DTOs;
using SaludSa.Compartido.Logging.Abstractions;
using System.Collections.Generic;

namespace SaludSa.Catalogos.Core.PruebasUnitarias.RegistrarPropiedad;

/// <summary>
/// Pruebas unitarias para RegistrarPropiedadCasoDeUso.
/// </summary>
public class RegistrarPropiedadCasoDeUsoPruebasUnitarias
{
    private static RegistrarPropiedadRequest RequestMinimo() => new(
        CodigoIdentificacion: "C",
        Identificacion: "1234567890",
        Nombre: "Juan",
        Apellido: "Pérez",
        FechaNacimiento: null,
        VendedorId: 1,
        DetallePlanId: 1,
        ProvinciaId: 1,
        CiudadId: 1,
        TipoCuentaId: 1,
        NumeroCuenta: "123",
        TieneCoberturaContenido: true,
        TieneCoberturaEstructura: false,
        EstructuraId: null,
        NombreNegocio: null,
        Direccion: "Calle 1",
        Email: "a@b.com",
        CuentaOnlineId: null,
        AnoConstruccion: null,
        NumeroPisos: null,
        Telefono: "0999999999",
        TipoTelefonoId: 1,
        CallesPrincipales: null,
        Numeracion: null,
        Facturacion: null,
        Sucursales: null);

    [Fact]
    public void Constructor_DeberiaInstanciarseCorrectamente()
    {
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockLogger = new Mock<ILoggerPort>();
        var mockMapper = new Mock<IMapper>();
        var casoDeUso = new RegistrarPropiedadCasoDeUso(mockAffinity.Object, mockLogger.Object, mockMapper.Object);
        Assert.NotNull(casoDeUso);
    }

    [Fact]
    public async Task EjecutarAsync_ConAffinityExitoso_DeberiaRetornarExitoYData()
    {
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockLogger = new Mock<ILoggerPort>();
        var mockMapper = new Mock<IMapper>();
        var request = RequestMinimo();
        mockMapper.Setup(m => m.Map<AffinityPropiedadRequest>(request)).Returns(new AffinityPropiedadRequest());
        const string jsonRespuesta = "{\"contract_id\":200,\"certificate_number\":\"CERT-PROP-001\"}";
        mockAffinity.Setup(a => a.EnviarPostAsync("/sales/property", It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, jsonRespuesta, (string?)null));

        var casoDeUso = new RegistrarPropiedadCasoDeUso(mockAffinity.Object, mockLogger.Object, mockMapper.Object);
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.Exitoso);
        Assert.NotNull(resultado.Data);
        Assert.Equal(200L, resultado.Data.ContractId);
        Assert.Equal("CERT-PROP-001", resultado.Data.NumeroCertificado);
        mockLogger.Verify(
            l => l.Info(
                It.Is<string>(m => m.Contains("Propiedad registrada exitosamente", StringComparison.OrdinalIgnoreCase)),
                It.Is<Dictionary<string, string>>(d =>
                    d["ContractId"] == "200" && d["Certificado"] == "CERT-PROP-001")),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConRespuestaIncluyendoContractStatusId_DeberiaRetornarExitoYDataConContractStatusId()
    {
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockLogger = new Mock<ILoggerPort>();
        var mockMapper = new Mock<IMapper>();
        var request = RequestMinimo();
        mockMapper.Setup(m => m.Map<AffinityPropiedadRequest>(request)).Returns(new AffinityPropiedadRequest());
        const string jsonRespuesta = "{\"contract_id\":2245850,\"certificate_number\":\"12436\",\"contract_status_id\":1}";
        mockAffinity.Setup(a => a.EnviarPostAsync("/sales/property", It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, jsonRespuesta, (string?)null));

        var casoDeUso = new RegistrarPropiedadCasoDeUso(mockAffinity.Object, mockLogger.Object, mockMapper.Object);
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.Exitoso);
        Assert.NotNull(resultado.Data);
        Assert.Equal(2245850L, resultado.Data.ContractId);
        Assert.Equal("12436", resultado.Data.NumeroCertificado);
        Assert.Equal(1, resultado.Data.ContractStatusId);
    }

    [Fact]
    public async Task EjecutarAsync_ConAffinityNoExitoso_DeberiaRetornarError()
    {
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockLogger = new Mock<ILoggerPort>();
        var mockMapper = new Mock<IMapper>();
        var request = RequestMinimo();
        mockMapper.Setup(m => m.Map<AffinityPropiedadRequest>(request)).Returns(new AffinityPropiedadRequest());
        mockAffinity.Setup(a => a.EnviarPostAsync("/sales/property", It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((false, "{}", "Error de validación"));

        var casoDeUso = new RegistrarPropiedadCasoDeUso(mockAffinity.Object, mockLogger.Object, mockMapper.Object);
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.NotNull(resultado.MensajeError);
        mockLogger.Verify(
            l => l.Warning(
                It.Is<string>(m => m.Contains("registrar propiedad", StringComparison.OrdinalIgnoreCase)),
                It.Is<Dictionary<string, string>>(d => d.ContainsKey("Error"))),
            Times.Once);
    }

    [Fact]
    public async Task EjecutarAsync_ConRespuestaVaciaYExitoso_DeberiaDeserializarNullYRetornarExito()
    {
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockLogger = new Mock<ILoggerPort>();
        var mockMapper = new Mock<IMapper>();
        var request = RequestMinimo();
        mockMapper.Setup(m => m.Map<AffinityPropiedadRequest>(request)).Returns(new AffinityPropiedadRequest());
        mockAffinity.Setup(a => a.EnviarPostAsync("/sales/property", It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, (string?)null, (string?)null));

        var casoDeUso = new RegistrarPropiedadCasoDeUso(mockAffinity.Object, mockLogger.Object, mockMapper.Object);
        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.True(resultado.Exitoso);
        Assert.Null(resultado.Data);
    }

    [Fact]
    public async Task EjecutarAsync_ConExcepcion_DeberiaRetornarErrorInterno()
    {
        var mockAffinity = new Mock<IServicioAffinityCliente>();
        var mockLogger = new Mock<ILoggerPort>();
        var mockMapper = new Mock<IMapper>();
        var request = RequestMinimo();
        mockMapper.Setup(m => m.Map<AffinityPropiedadRequest>(request)).Throws(new InvalidOperationException("Mapper error"));
        var casoDeUso = new RegistrarPropiedadCasoDeUso(mockAffinity.Object, mockLogger.Object, mockMapper.Object);

        var resultado = await casoDeUso.EjecutarAsync(request);

        Assert.False(resultado.Exitoso);
        Assert.Contains("Error interno", resultado.MensajeError ?? "");
        mockLogger.Verify(
            l => l.Error(
                It.Is<string>(m => m.Contains("registrar propiedad", StringComparison.OrdinalIgnoreCase)),
                It.IsAny<InvalidOperationException>(),
                It.Is<Dictionary<string, string>>(d =>
                    d["Identificacion"] == request.Identificacion && d["Mensaje"] == "Mapper error")),
            Times.Once);
    }
}
