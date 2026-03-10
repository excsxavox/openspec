using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Aplicacion.Ventas;

/// <summary>
/// Pruebas unitarias para <see cref="FichaPagosPorVentaResponse"/>.
/// </summary>
public class FichaPagosPorVentaResponsePruebasUnitarias
{
    [Fact]
    public void Constructor_DeberiaAsignarPropiedadesCorrectamente()
    {
        var pagos = new PagosInstalmentosDto
        {
            Total = 100m,
            TotalPagado = 80m
        };
        var dependientes = new List<DependienteDto>
        {
            new()
            {
                Dependent_id = 1,
                Names = "Nombre",
                Surnames = "Apellido"
            }
        };

        var respuesta = new FichaPagosPorVentaResponse(pagos, dependientes);

        Assert.Same(pagos, respuesta.Pagos);
        Assert.Same(dependientes, respuesta.Dependientes);
    }

    [Fact]
    public void Constructor_ConPagosNull_DeberiaPermitirDependientesVacios()
    {
        var dependientes = new List<DependienteDto>();

        var respuesta = new FichaPagosPorVentaResponse(null, dependientes);

        Assert.Null(respuesta.Pagos);
        Assert.Same(dependientes, respuesta.Dependientes);
    }
}
