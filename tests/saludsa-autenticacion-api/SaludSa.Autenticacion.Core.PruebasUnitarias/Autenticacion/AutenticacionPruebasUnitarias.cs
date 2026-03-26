namespace SaludSa.Autenticacion.Core.PruebasUnitarias.Autenticacion;

public class AutenticacionPruebasUnitarias
{
    [Fact]
    public void Autenticacion_InyeccionDependencias_DeberiaExistir()
    {
        // Arrange & Act
        var tipo = typeof(SaludSa.Autenticacion.Core.InyeccionDependencias);

        // Assert
        Assert.NotNull(tipo);
    }

    [Fact]
    public void Autenticacion_MetodoAgregarAplicacion_DeberiaExistir()
    {
        // Arrange
        var metodo = typeof(SaludSa.Autenticacion.Core.InyeccionDependencias)
            .GetMethod("AgregarNucleoAutenticacion");

        // Assert
        Assert.NotNull(metodo);
    }
}
