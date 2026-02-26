using Moq;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using ClienteEntity = SaludSa.Ventas.Core.Cliente.Dominio.Entidades.Cliente;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="ProcesadorClienteHelper"/>.
/// </summary>
public class ProcesadorClienteHelperPruebasUnitarias
{
    private readonly Mock<IClienteRepositorio> _mockClienteRepositorio;
    private readonly Mock<IIntervinienteRepositorio> _mockIntervinienteRepositorio;

    public ProcesadorClienteHelperPruebasUnitarias()
    {
        _mockClienteRepositorio = new Mock<IClienteRepositorio>();
        _mockIntervinienteRepositorio = new Mock<IIntervinienteRepositorio>();
    }

    private ProcesadorClienteHelper CrearSut()
    {
        return new ProcesadorClienteHelper(_mockClienteRepositorio.Object, _mockIntervinienteRepositorio.Object);
    }

    private static Interviniente CrearInterviniente(Guid idCompania, Guid? idIntervinientes = null)
    {
        var datos = new DatosInterviniente(
            IdCompania: idCompania,
            IdCatTipoIdentificacion: "CED",
            NumeroIdentificacion: "1234567890",
            Nombres: "Test",
            Apellidos: "Usuario",
            IdCatProvincia: "P",
            IdCatCiudad: "C",
            Direccion: "Calle 1");
        var interviniente = new Interviniente(datos, "test");
        if (idIntervinientes.HasValue && idIntervinientes.Value != Guid.Empty)
        {
            typeof(Interviniente).GetProperty(nameof(Interviniente.IdIntervinientes))!
                .SetValue(interviniente, idIntervinientes.Value);
        }
        return interviniente;
    }

    #region Constructor

    [Fact]
    public void Constructor_ConClienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ProcesadorClienteHelper(null!, _mockIntervinienteRepositorio.Object));
        Assert.Equal("clienteRepositorio", ex.ParamName);
    }

    [Fact]
    public void Constructor_ConIntervinienteRepositorioNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ProcesadorClienteHelper(_mockClienteRepositorio.Object, null!));
        Assert.Equal("intervinienteRepositorio", ex.ParamName);
    }

    #endregion

    #region ProcesarClienteAsync - Validaciones

    [Fact]
    public async Task ProcesarClienteAsync_RequestNull_DeberiaRetornarFallo()
    {
        var sut = CrearSut();
        var resultado = await sut.ProcesarClienteAsync(null, TipoCliente.Contratante, Guid.NewGuid(), default);
        Assert.True(resultado.EsFallido);
        Assert.True(resultado.Errores.Any(e => e.Contains("Contratante", StringComparison.OrdinalIgnoreCase)));
    }

    [Theory]
    [InlineData(TipoCliente.Contratante)]
    [InlineData(TipoCliente.Titular)]
    public async Task ProcesarClienteAsync_IdIntervinientesYIntervinienteCompleto_DeberiaRetornarFallo(TipoCliente tipo)
    {
        var request = new ClienteIntervinienteRequest(
            IdIntervinientes: Guid.NewGuid(),
            IntervinienteCompleto: new GuardarIntervinienteCompletaRequest(
                IdIntervinientes: null,
                Guid.NewGuid(),
                "CED", "123", "A", "B", "P", "C", "Dir"));
        var sut = CrearSut();
        var resultado = await sut.ProcesarClienteAsync(request, tipo, Guid.NewGuid(), default);
        Assert.True(resultado.EsFallido);
        Assert.True(resultado.Errores.Any(e => e.Contains("no puede enviar idIntervinientes y IntervinienteCompleto", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task ProcesarClienteAsync_NiIdIntervinientesNiIntervinienteCompleto_DeberiaRetornarFallo()
    {
        var request = new ClienteIntervinienteRequest(IdIntervinientes: null, IntervinienteCompleto: null);
        var sut = CrearSut();
        var resultado = await sut.ProcesarClienteAsync(request, TipoCliente.Titular, Guid.NewGuid(), default);
        Assert.True(resultado.EsFallido);
        Assert.True(resultado.Errores.Any(e => e.Contains("debe proporcionar idIntervinientes", StringComparison.Ordinal)));
    }

    #endregion

    #region ProcesarClienteAsync - IdIntervinientes existente

    [Fact]
    public async Task ProcesarClienteAsync_ConIdIntervinientes_IntervinienteNoEncontrado_DeberiaRetornarFallo()
    {
        var idInterviniente = Guid.NewGuid();
        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Interviniente?)null);
        var request = new ClienteIntervinienteRequest(IdIntervinientes: idInterviniente);
        var sut = CrearSut();
        var resultado = await sut.ProcesarClienteAsync(request, TipoCliente.Titular, Guid.NewGuid(), default);
        Assert.True(resultado.EsFallido);
        Assert.True(resultado.Errores.Any(e => e.Contains("No se encontró el interviniente", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task ProcesarClienteAsync_ConIdIntervinientes_TipoFacturacion_DeberiaRetornarExitoSinCliente()
    {
        var idCompania = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var interviniente = CrearInterviniente(idCompania, idInterviniente);
        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);
        var request = new ClienteIntervinienteRequest(IdIntervinientes: idInterviniente);
        var sut = CrearSut();
        var resultado = await sut.ProcesarClienteAsync(request, TipoCliente.Facturacion, idCompania, default);
        Assert.True(resultado.EsExitoso);
        Assert.Equal(Guid.Empty, resultado.Valor!.IdCliente);
        Assert.Equal(idInterviniente, resultado.Valor.IdInterviniente);
        Assert.Equal(TipoCliente.Facturacion, resultado.Valor.Tipo);
    }

    [Fact]
    public async Task ProcesarClienteAsync_ConIdIntervinientes_IntervinienteYClienteEncontrados_DeberiaRetornarExito()
    {
        var idCompania = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var idCliente = Guid.NewGuid();
        var interviniente = CrearInterviniente(idCompania, idInterviniente);
        var cliente = new ClienteEntity(
            idInterviniente,
            new ClienteEntity.ClienteConfiguracion(),
            "test");
        typeof(ClienteEntity).GetProperty(nameof(ClienteEntity.IdClientes))!.SetValue(cliente, idCliente);
        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);
        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);
        var request = new ClienteIntervinienteRequest(IdIntervinientes: idInterviniente);
        var sut = CrearSut();
        var resultado = await sut.ProcesarClienteAsync(request, TipoCliente.Titular, idCompania, default);
        Assert.True(resultado.EsExitoso);
        Assert.Equal(idCliente, resultado.Valor!.IdCliente);
        Assert.Equal(idInterviniente, resultado.Valor.IdInterviniente);
        Assert.False(resultado.Valor.ClienteCreado);
    }

    #endregion

    #region ProcesarClienteAsync - IntervinienteCompleto (nuevo)

    [Fact]
    public async Task ProcesarClienteAsync_ConIntervinienteCompleto_IdentificacionNoExiste_DeberiaRetornarExitoConClienteCreadoTrue()
    {
        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorNumeroIdentificacionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Interviniente?)null);
        var request = new ClienteIntervinienteRequest(
            IntervinienteCompleto: new GuardarIntervinienteCompletaRequest(
                null, Guid.NewGuid(), "CED", "9999999999", "N", "A", "P", "C", "Dir"));
        var sut = CrearSut();
        var resultado = await sut.ProcesarClienteAsync(request, TipoCliente.Contratante, Guid.NewGuid(), default);
        Assert.True(resultado.EsExitoso);
        Assert.True(resultado.Valor!.ClienteCreado);
        Assert.Equal(Guid.Empty, resultado.Valor.IdCliente);
        Assert.Equal(Guid.Empty, resultado.Valor.IdInterviniente);
    }

    /// <summary>
    /// Con Contratante, si el interviniente existe en otra compañía y no se permite, debe retornar fallo.
    /// (Con Titular la lógica de negocio siempre permite crear en otra compañía.)
    /// </summary>
    [Fact]
    public async Task ProcesarClienteAsync_ConIntervinienteCompleto_IntervinienteExisteOtraCompaniaPermitirFalse_DeberiaRetornarFallo()
    {
        var idCompania = Guid.NewGuid();
        var otraCompania = Guid.NewGuid();
        var interviniente = CrearInterviniente(otraCompania);
        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorNumeroIdentificacionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);
        var request = new ClienteIntervinienteRequest(
            IntervinienteCompleto: new GuardarIntervinienteCompletaRequest(
                null, idCompania, "CED", "1234567890", "T", "U", "P", "C", "Dir"),
            PermitirIntervinienteOtraCompania: false);
        var sut = CrearSut();
        var resultado = await sut.ProcesarClienteAsync(request, TipoCliente.Contratante, idCompania, default);
        Assert.True(resultado.EsFallido);
        Assert.True(resultado.Errores.Any(e => e.Contains("otra compañía", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task ProcesarClienteAsync_ConIntervinienteCompleto_IntervinienteExisteOtraCompaniaPermitirTrue_DeberiaRetornarExito()
    {
        var idCompania = Guid.NewGuid();
        var otraCompania = Guid.NewGuid();
        var interviniente = CrearInterviniente(otraCompania);
        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorNumeroIdentificacionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);
        var request = new ClienteIntervinienteRequest(
            IntervinienteCompleto: new GuardarIntervinienteCompletaRequest(
                null, idCompania, "CED", "1234567890", "T", "U", "P", "C", "Dir"),
            PermitirIntervinienteOtraCompania: true);
        var sut = CrearSut();
        var resultado = await sut.ProcesarClienteAsync(request, TipoCliente.Contratante, idCompania, default);
        Assert.True(resultado.EsExitoso);
        Assert.True(resultado.Valor!.ClienteCreado);
        Assert.Equal(Guid.Empty, resultado.Valor.IdCliente);
    }

    [Fact]
    public async Task ProcesarClienteAsync_ConIntervinienteCompleto_IntervinienteExisteMismaCompaniaConCliente_DeberiaRetornarExitoSinCrearCliente()
    {
        var idCompania = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var idCliente = Guid.NewGuid();
        var interviniente = CrearInterviniente(idCompania, idInterviniente);
        var cliente = new ClienteEntity(idInterviniente, new ClienteEntity.ClienteConfiguracion(), "test");
        typeof(ClienteEntity).GetProperty(nameof(ClienteEntity.IdClientes))!.SetValue(cliente, idCliente);
        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorNumeroIdentificacionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);
        _mockClienteRepositorio
            .Setup(r => r.ObtenerPorIdIntervinienteAsync(idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cliente);
        var request = new ClienteIntervinienteRequest(
            IntervinienteCompleto: new GuardarIntervinienteCompletaRequest(
                null, idCompania, "CED", "1234567890", "T", "U", "P", "C", "Dir"));
        var sut = CrearSut();
        var resultado = await sut.ProcesarClienteAsync(request, TipoCliente.Titular, idCompania, default);
        Assert.True(resultado.EsExitoso);
        Assert.False(resultado.Valor!.ClienteCreado);
        Assert.Equal(idCliente, resultado.Valor.IdCliente);
        Assert.Equal(idInterviniente, resultado.Valor.IdInterviniente);
    }

    #endregion

    #region ProcesarIntervinienteFacturacionAsync - Validaciones

    [Fact]
    public async Task ProcesarIntervinienteFacturacionAsync_RequestNull_DeberiaRetornarFallo()
    {
        var sut = CrearSut();
        var resultado = await sut.ProcesarIntervinienteFacturacionAsync(null, Guid.NewGuid(), default);
        Assert.True(resultado.EsFallido);
        Assert.True(resultado.Errores.Any(e => e.Contains("facturación es requerida", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task ProcesarIntervinienteFacturacionAsync_IdYIntervinienteCompleto_DeberiaRetornarFallo()
    {
        var request = new IntervinienteFacturacionRequest(
            IdIntervinientes: Guid.NewGuid(),
            IntervinienteCompleto: new GuardarIntervinienteCompletaRequest(null, Guid.NewGuid(), "CED", "1", "A", "B", "P", "C", "D"));
        var sut = CrearSut();
        var resultado = await sut.ProcesarIntervinienteFacturacionAsync(request, Guid.NewGuid(), default);
        Assert.True(resultado.EsFallido);
        Assert.True(resultado.Errores.Any(e => e.Contains("no puede enviar idIntervinientes y IntervinienteCompleto", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task ProcesarIntervinienteFacturacionAsync_NiIdNiIntervinienteCompleto_DeberiaRetornarFallo()
    {
        var request = new IntervinienteFacturacionRequest(IdIntervinientes: null, IntervinienteCompleto: null);
        var sut = CrearSut();
        var resultado = await sut.ProcesarIntervinienteFacturacionAsync(request, Guid.NewGuid(), default);
        Assert.True(resultado.EsFallido);
        Assert.True(resultado.Errores.Any(e => e.Contains("debe proporcionar idIntervinientes", StringComparison.Ordinal)));
    }

    #endregion

    #region ProcesarIntervinienteFacturacionAsync - Flujos

    [Fact]
    public async Task ProcesarIntervinienteFacturacionAsync_ConIdInterviniente_NoEncontrado_DeberiaRetornarFallo()
    {
        var idInterviniente = Guid.NewGuid();
        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Interviniente?)null);
        var request = new IntervinienteFacturacionRequest(IdIntervinientes: idInterviniente);
        var sut = CrearSut();
        var resultado = await sut.ProcesarIntervinienteFacturacionAsync(request, Guid.NewGuid(), default);
        Assert.True(resultado.EsFallido);
        Assert.True(resultado.Errores.Any(e => e.Contains("No se encontró el interviniente de facturación", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task ProcesarIntervinienteFacturacionAsync_ConIdInterviniente_OtroCompania_DeberiaRetornarFallo()
    {
        var idCompania = Guid.NewGuid();
        var otraCompania = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var interviniente = CrearInterviniente(otraCompania, idInterviniente);
        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);
        var request = new IntervinienteFacturacionRequest(IdIntervinientes: idInterviniente);
        var sut = CrearSut();
        var resultado = await sut.ProcesarIntervinienteFacturacionAsync(request, idCompania, default);
        Assert.True(resultado.EsFallido);
        Assert.True(resultado.Errores.Any(e => e.Contains("no pertenece a la compañía", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task ProcesarIntervinienteFacturacionAsync_ConIdInterviniente_Encontrado_DeberiaRetornarExito()
    {
        var idCompania = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var interviniente = CrearInterviniente(idCompania, idInterviniente);
        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorIdAsync(idInterviniente, It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);
        var request = new IntervinienteFacturacionRequest(IdIntervinientes: idInterviniente);
        var sut = CrearSut();
        var resultado = await sut.ProcesarIntervinienteFacturacionAsync(request, idCompania, default);
        Assert.True(resultado.EsExitoso);
        Assert.Equal(idInterviniente, resultado.Valor!.IdInterviniente);
        Assert.Equal(TipoCliente.Facturacion, resultado.Valor.Tipo);
        Assert.False(resultado.Valor.ClienteCreado);
    }

    [Fact]
    public async Task ProcesarIntervinienteFacturacionAsync_ConIntervinienteNuevo_IdentificacionNoExiste_DeberiaRetornarExitoConClienteCreadoTrue()
    {
        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorNumeroIdentificacionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Interviniente?)null);
        var request = new IntervinienteFacturacionRequest(
            IntervinienteCompleto: new GuardarIntervinienteCompletaRequest(null, Guid.NewGuid(), "CED", "9999999999", "F", "N", "P", "C", "Dir"));
        var sut = CrearSut();
        var resultado = await sut.ProcesarIntervinienteFacturacionAsync(request, Guid.NewGuid(), default);
        Assert.True(resultado.EsExitoso);
        Assert.True(resultado.Valor!.ClienteCreado);
        Assert.Equal(Guid.Empty, resultado.Valor.IdInterviniente);
    }

    [Fact]
    public async Task ProcesarIntervinienteFacturacionAsync_ConIntervinienteNuevo_IdentificacionExisteMismaCompania_DeberiaRetornarExito()
    {
        var idCompania = Guid.NewGuid();
        var idInterviniente = Guid.NewGuid();
        var interviniente = CrearInterviniente(idCompania, idInterviniente);
        _mockIntervinienteRepositorio
            .Setup(r => r.ObtenerPorNumeroIdentificacionAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(interviniente);
        var request = new IntervinienteFacturacionRequest(
            IntervinienteCompleto: new GuardarIntervinienteCompletaRequest(null, idCompania, "CED", "1234567890", "F", "N", "P", "C", "Dir"));
        var sut = CrearSut();
        var resultado = await sut.ProcesarIntervinienteFacturacionAsync(request, idCompania, default);
        Assert.True(resultado.EsExitoso);
        Assert.False(resultado.Valor!.ClienteCreado);
        Assert.Equal(idInterviniente, resultado.Valor.IdInterviniente);
    }

    #endregion
}
