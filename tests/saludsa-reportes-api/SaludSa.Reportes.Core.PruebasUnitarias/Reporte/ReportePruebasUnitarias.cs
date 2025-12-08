using Reportes.Dominio.Entidades;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte;

public class ReportePruebasUnitarias
{
    [Fact]
    public void Reporte_Crear_DeberiaCrearInstanciaValida()
    {
        // Arrange & Act
        var reporte = new Reportes.Dominio.Entidades.Reporte();

        // Assert
        Assert.NotNull(reporte);
    }

    [Fact]
    public void Reporte_PropiedadesBasicas_DeberianExistir()
    {
        // Arrange
        var reporte = new Reportes.Dominio.Entidades.Reporte
        {
            Id = Guid.NewGuid(),
            Nombre = "Reporte de Prueba"
        };

        // Assert
        Assert.NotEqual(Guid.Empty, reporte.Id);
        Assert.Equal("Reporte de Prueba", reporte.Nombre);
    }
}
