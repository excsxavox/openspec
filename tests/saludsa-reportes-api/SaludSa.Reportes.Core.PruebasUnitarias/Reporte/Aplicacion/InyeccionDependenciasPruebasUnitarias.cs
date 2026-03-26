using Microsoft.Extensions.DependencyInjection;
using Reportes.Aplicacion;

namespace SaludSa.Reportes.Core.PruebasUnitarias.Reporte.Aplicacion;

/// <summary>
/// Pruebas unitarias para <see cref="InyeccionDependencias"/> (capa Core).
/// Ejecuta el registro de servicios para cubrir líneas nuevas (p. ej. casos de uso y providers de Detalle Pagos Grupales).
/// </summary>
public class InyeccionDependenciasPruebasUnitarias
{
    [Fact]
    public void AgregarAplicacion_NoDebeLanzarYRetornaMismaColeccion()
    {
        var services = new ServiceCollection();

        var resultado = services.AgregarAplicacion();

        Assert.Same(services, resultado);
        Assert.NotEmpty(services);
    }
}
