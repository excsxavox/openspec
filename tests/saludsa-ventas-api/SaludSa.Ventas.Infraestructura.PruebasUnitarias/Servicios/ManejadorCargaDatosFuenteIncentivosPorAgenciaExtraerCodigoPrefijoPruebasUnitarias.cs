using SaludSa.Ventas.Infraestructura.Incentivos.ManejadoresTablaIncentivosPorAgencia;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ManejadorCargaDatosFuenteIncentivosPorAgencia.ExtraerCodigoPrefijoNumericoDesdeNombre"/>.
/// </summary>
public class ManejadorCargaDatosFuenteIncentivosPorAgenciaExtraerCodigoPrefijoPruebasUnitarias
{
    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData("123 Oficina Centro", "123")]
    [InlineData("  456  Agencia Norte", "456")]
    [InlineData("007", "007")]
    [InlineData("SinPrefijoNumerico", null)]
    [InlineData("x123", null)]
    [InlineData("12 34 Mixto", "12")]
    public void ExtraerCodigoPrefijoNumericoDesdeNombre_CasosEsperados_DeberiaRetornarCodigoONull(
        string? nombre,
        string? esperado)
    {
        var resultado = ManejadorCargaDatosFuenteIncentivosPorAgencia.ExtraerCodigoPrefijoNumericoDesdeNombre(nombre);
        Assert.Equal(esperado, resultado);
    }
}
