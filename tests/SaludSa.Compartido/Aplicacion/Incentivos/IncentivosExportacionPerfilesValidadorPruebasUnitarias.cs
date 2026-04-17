using SaludSa.Compartido.Aplicacion.Contratos;
using SaludSa.Compartido.Aplicacion.Incentivos;

namespace SaludSa.Compartido.PruebasUnitarias.Aplicacion.Incentivos;

/// <summary>
/// Pruebas de validación del contrato <c>perfiles</c> para exportaciones e incentivos.
/// </summary>
public sealed class IncentivosExportacionPerfilesValidadorPruebasUnitarias
{
    private static PerfilIncentivoExportacionEntrada Item(Guid id, string? codigo) =>
        new() { IdPerfil = id, CodigoPerfil = codigo };

    [Theory]
    [InlineData("VENDEDOR,COMISIONA")]
    [InlineData("VENDEDOR, COMISIONA")]
    [InlineData("VENDEDOR , COMISIONA")]
    [InlineData(" GERENTE , COMISIONA ")]
    public void ObtenerMensajeErrorSiInvalido_CodigoPerfilConEspaciosAlrededorDeComa_DeberiaSerValido(string codigo)
    {
        var perfiles = new List<PerfilIncentivoExportacionEntrada>
        {
            Item(Guid.Parse("11111111-1111-1111-1111-111111111111"), codigo)
        };

        Assert.Null(IncentivosExportacionPerfilesValidador.ObtenerMensajeErrorSiInvalido(perfiles));
    }

    [Fact]
    public void ObtenerMensajeErrorSiInvalido_SoloComisiona_DeberiaRetornarError()
    {
        var perfiles = new List<PerfilIncentivoExportacionEntrada>
        {
            Item(Guid.Parse("22222222-2222-2222-2222-222222222222"), "COMISIONA")
        };

        Assert.NotNull(IncentivosExportacionPerfilesValidador.ObtenerMensajeErrorSiInvalido(perfiles));
    }
}
