using Microsoft.Extensions.DependencyInjection;
using SaludSa.Requerimientos.Core;
using SaludSa.Requerimientos.Core.Aplicacion.CasosDeUso;

namespace SaludSa.Requerimientos.Core.PruebasUnitarias;

/// <summary>
/// Pruebas unitarias para <see cref="InyeccionDependenciasCore"/>.
/// Verifica que los casos de uso se registren correctamente en el contenedor de dependencias.
/// </summary>
public class InyeccionDependenciasCorePruebasUnitarias
{
    [Fact]
    public void AgregarNucleoRequerimientos_DeberiaRegistrarCasosDeUso()
    {
        var servicios = new ServiceCollection();
        servicios.AgregarNucleoRequerimientos();

        Assert.Contains(servicios, x => x.ServiceType == typeof(GenerarRequerimientoCasoDeUso));
        Assert.Contains(servicios, x => x.ServiceType == typeof(ConsultarRequerimientosCasoDeUso));
        Assert.Contains(servicios, x => x.ServiceType == typeof(ObtenerProductosRequerimientoCasoDeUso));
    }

    [Fact]
    public void AgregarNucleoRequerimientos_DeberiaRetornarMismaColeccionParaEncadenamiento()
    {
        var servicios = new ServiceCollection();
        var resultado = servicios.AgregarNucleoRequerimientos();

        Assert.Same(servicios, resultado);
    }
}
