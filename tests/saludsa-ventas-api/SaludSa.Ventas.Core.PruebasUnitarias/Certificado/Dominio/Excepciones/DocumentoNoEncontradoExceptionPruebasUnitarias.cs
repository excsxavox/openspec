using SaludSa.Ventas.Core.Certificado.Dominio.Excepciones;
using Xunit;

namespace SaludSa.Ventas.Core.PruebasUnitarias.Certificado.Dominio.Excepciones;

/// <summary>
/// Pruebas unitarias para <see cref="DocumentoNoEncontradoException"/>.
/// </summary>
public class DocumentoNoEncontradoExceptionPruebasUnitarias
{
    [Fact]
    public void Constructor_ConIdVentas_DeberiaIncluirMensajeDeVenta()
    {
        var idVentas = Guid.NewGuid();
        var ex = new DocumentoNoEncontradoException(idVentas);

        Assert.NotNull(ex.Message);
        Assert.Contains("documento", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("venta", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Constructor_ConIdDocumentoYPorIdDocumento_DeberiaIncluirIdEnMensaje()
    {
        var idDocumento = Guid.NewGuid();
        var ex = new DocumentoNoEncontradoException(idDocumento, true);

        Assert.NotNull(ex.Message);
        Assert.Contains(idDocumento.ToString(), ex.Message);
        Assert.Contains("documento", ex.Message, StringComparison.OrdinalIgnoreCase);
    }
}
