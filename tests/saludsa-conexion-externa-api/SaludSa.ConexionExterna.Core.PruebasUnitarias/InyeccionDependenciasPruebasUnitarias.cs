using Microsoft.Extensions.DependencyInjection;
using SaludSa.ConexionExterna.Core;
using SaludSa.ConexionExterna.Core.Aplicacion.Puertos;

namespace SaludSa.ConexionExterna.Core.PruebasUnitarias;

/// <summary>
/// Pruebas unitarias para <see cref="InyeccionDependencias"/> de ConexionExterna.Core.
/// Verifica que los casos de uso se registren correctamente en el contenedor de dependencias.
/// </summary>
public class InyeccionDependenciasPruebasUnitarias
{
    [Fact]
    public void AgregarNucleoConexionExterna_DeberiaRegistrarCasosDeUso()
    {
        var servicios = new ServiceCollection();
        servicios.AgregarNucleoConexionExterna();

        Assert.Contains(servicios, x => x.ServiceType == typeof(IEjecutarLlamadaExternaCasoDeUso));
        Assert.Contains(servicios, x => x.ServiceType == typeof(IObtenerDependientesAffinityCasoDeUso));
        Assert.Contains(servicios, x => x.ServiceType == typeof(IObtenerPagosInstalmentosAffinityCasoDeUso));
        Assert.Contains(servicios, x => x.ServiceType == typeof(IObtenerProductosRequerimientoAffinityCasoDeUso));
        Assert.Contains(servicios, x => x.ServiceType == typeof(IGenerarRequerimientoAffinityCasoDeUso));
        Assert.Contains(servicios, x => x.ServiceType == typeof(IObtenerCancelacionesCustomerSupportCasoDeUso));
        Assert.Contains(servicios, x => x.ServiceType == typeof(IObtenerIncidentesCustomerSupportCasoDeUso));
        Assert.Contains(servicios, x => x.ServiceType == typeof(IObtenerControlCalidadCustomerSupportCasoDeUso));
        Assert.Contains(servicios, x => x.ServiceType == typeof(IObtenerCitasCustomerSupportCasoDeUso));
        Assert.Contains(servicios, x => x.ServiceType == typeof(IObtenerNombreArchivoDigitalizacionCasoDeUso));
    }

    [Fact]
    public void AgregarNucleoConexionExterna_DeberiaRetornarMismaColeccionParaEncadenamiento()
    {
        var servicios = new ServiceCollection();
        var resultado = servicios.AgregarNucleoConexionExterna();

        Assert.Same(servicios, resultado);
    }
}
