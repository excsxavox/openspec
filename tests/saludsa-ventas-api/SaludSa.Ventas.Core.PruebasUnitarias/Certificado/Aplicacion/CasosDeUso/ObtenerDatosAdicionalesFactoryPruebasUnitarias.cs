using Moq;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Pruebas unitarias para <see cref="ObtenerDatosAdicionalesFactory"/>.
/// </summary>
public class ObtenerDatosAdicionalesFactoryPruebasUnitarias
{
    private readonly Mock<IObtenerDatosAdicionalesBienesCasoDeUso> _mockBienes;
    private readonly Mock<IObtenerDatosAdicionalesPersonaContratanteDiferenteCasoDeUso> _mockPersonaDiferente;
    private readonly Mock<IObtenerDatosAdicionalesPersonaContratanteIgualCasoDeUso> _mockPersonaIgual;

    public ObtenerDatosAdicionalesFactoryPruebasUnitarias()
    {
        _mockBienes = new Mock<IObtenerDatosAdicionalesBienesCasoDeUso>();
        _mockPersonaDiferente = new Mock<IObtenerDatosAdicionalesPersonaContratanteDiferenteCasoDeUso>();
        _mockPersonaIgual = new Mock<IObtenerDatosAdicionalesPersonaContratanteIgualCasoDeUso>();
    }

    private ObtenerDatosAdicionalesFactory CrearFactory() =>
        new(_mockBienes.Object, _mockPersonaDiferente.Object, _mockPersonaIgual.Object);

    #region Constructor null checks

    /// <summary>
    /// Verifica que lance excepción cuando casoDeUsoBienes es null.
    /// </summary>
    [Fact]
    public void Constructor_ConBienesNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerDatosAdicionalesFactory(null!, _mockPersonaDiferente.Object, _mockPersonaIgual.Object));
        Assert.Equal("casoDeUsoBienes", ex.ParamName);
    }

    /// <summary>
    /// Verifica que lance excepción cuando casoDeUsoPersonaContratanteDiferente es null.
    /// </summary>
    [Fact]
    public void Constructor_ConPersonaDiferenteNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerDatosAdicionalesFactory(_mockBienes.Object, null!, _mockPersonaIgual.Object));
        Assert.Equal("casoDeUsoPersonaContratanteDiferente", ex.ParamName);
    }

    /// <summary>
    /// Verifica que lance excepción cuando casoDeUsoPersonaContratanteIgual es null.
    /// </summary>
    [Fact]
    public void Constructor_ConPersonaIgualNull_DeberiaLanzarArgumentNullException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            new ObtenerDatosAdicionalesFactory(_mockBienes.Object, _mockPersonaDiferente.Object, null!));
        Assert.Equal("casoDeUsoPersonaContratanteIgual", ex.ParamName);
    }

    /// <summary>
    /// Verifica que el constructor no lance excepción con parámetros válidos.
    /// </summary>
    [Fact]
    public void Constructor_ConParametrosValidos_NoDeberiaLanzarExcepcion()
    {
        var factory = CrearFactory();
        Assert.NotNull(factory);
    }

    #endregion

    #region ObtenerCasoDeUso

    /// <summary>
    /// Cuando el plan NO es de persona (esPersona=false), debería retornar el caso de uso de bienes.
    /// </summary>
    [Fact]
    public void ObtenerCasoDeUso_CuandoNoEsPersona_DeberiaRetornarBienes()
    {
        var factory = CrearFactory();

        var resultado = factory.ObtenerCasoDeUso(esPersona: false, idTipoCliente: 1);

        Assert.Same(_mockBienes.Object, resultado);
    }

    /// <summary>
    /// Cuando el plan NO es de persona y el idTipoCliente indica contratante diferente,
    /// igual debería retornar bienes porque esPersona tiene prioridad.
    /// </summary>
    [Fact]
    public void ObtenerCasoDeUso_CuandoNoEsPersonaConTipoClienteDiferente_DeberiaRetornarBienes()
    {
        var factory = CrearFactory();

        var resultado = factory.ObtenerCasoDeUso(
            esPersona: false,
            idTipoCliente: ValoresAdicionales.IdTipoClienteContratanteTitularDiferentes);

        Assert.Same(_mockBienes.Object, resultado);
    }

    /// <summary>
    /// Cuando es persona y contratante != titular, debería retornar el caso de uso de persona diferente.
    /// </summary>
    [Fact]
    public void ObtenerCasoDeUso_CuandoEsPersonaYContratanteDiferente_DeberiaRetornarPersonaDiferente()
    {
        var factory = CrearFactory();

        var resultado = factory.ObtenerCasoDeUso(
            esPersona: true,
            idTipoCliente: ValoresAdicionales.IdTipoClienteContratanteTitularDiferentes);

        Assert.Same(_mockPersonaDiferente.Object, resultado);
    }

    /// <summary>
    /// Cuando es persona y contratante == titular, debería retornar el caso de uso de persona igual.
    /// </summary>
    [Fact]
    public void ObtenerCasoDeUso_CuandoEsPersonaYContratanteIgual_DeberiaRetornarPersonaIgual()
    {
        var factory = CrearFactory();

        var resultado = factory.ObtenerCasoDeUso(
            esPersona: true,
            idTipoCliente: ValoresAdicionales.IdTipoClienteMismoContratanteTitular);

        Assert.Same(_mockPersonaIgual.Object, resultado);
    }

    /// <summary>
    /// Cuando es persona y el idTipoCliente no es 2, debería retornar persona igual (fallback).
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(99)]
    public void ObtenerCasoDeUso_CuandoEsPersonaYTipoClienteNoEs2_DeberiaRetornarPersonaIgual(long idTipoCliente)
    {
        var factory = CrearFactory();

        var resultado = factory.ObtenerCasoDeUso(esPersona: true, idTipoCliente: idTipoCliente);

        Assert.Same(_mockPersonaIgual.Object, resultado);
    }

    #endregion
}
