namespace SaludSa.Autenticacion.Core.PruebasUnitarias.Autenticacion;

public class AutenticacionPruebasUnitarias
{
    [Fact]
    public void Autenticacion_InyeccionDependencias_DeberiaExistir()
    {
        // Arrange & Act
        var tipo = typeof(Autenticacion.Aplicacion.InyeccionDependencias);

        // Assert
        Assert.NotNull(tipo);
    }

    [Fact]
    public void Autenticacion_MetodoAgregarAplicacion_DeberiaExistir()
    {
        // Arrange
        var metodo = typeof(Autenticacion.Aplicacion.InyeccionDependencias)
            .GetMethod("AgregarAplicacion");

        // Assert
        Assert.NotNull(metodo);
    }
}
