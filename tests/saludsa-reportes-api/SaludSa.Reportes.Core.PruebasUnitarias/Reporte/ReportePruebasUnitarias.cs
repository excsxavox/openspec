namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte;

public class ReportePruebasUnitarias
{
    [Fact]
    public void Reporte_Crear_DeberiaCrearInstanciaValida()
    {
        // Arrange & Act
        var reporte = new global::Reportes.Dominio.Entidades.Reporte("Reporte de Prueba", "Descripción del reporte");

        // Assert
        Assert.NotNull(reporte);
        Assert.NotEqual(Guid.Empty, reporte.Id);
    }

    [Fact]
    public void Reporte_PropiedadesBasicas_DeberianExistir()
    {
        // Arrange
        var reporte = new global::Reportes.Dominio.Entidades.Reporte("Reporte de Prueba", "Descripción del reporte");

        // Assert
        Assert.NotEqual(Guid.Empty, reporte.Id);
        Assert.Equal("Reporte de Prueba", reporte.Titulo);
        Assert.Equal("Descripción del reporte", reporte.Descripcion);
        Assert.Equal("Pendiente", reporte.Estado);
    }
}
