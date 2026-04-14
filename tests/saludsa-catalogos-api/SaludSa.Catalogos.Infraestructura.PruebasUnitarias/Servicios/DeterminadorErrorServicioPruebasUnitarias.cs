using SaludSa.Catalogos.Infraestructura.Servicios;

namespace SaludSa.Catalogos.Infraestructura.PruebasUnitarias.Servicios;

public class DeterminadorErrorServicioPruebasUnitarias
{
    private readonly DeterminadorErrorServicio _servicio = new();

    [Theory]
    [InlineData(null, "ERROR_DESCONOCIDO")]
    [InlineData("", "ERROR_DESCONOCIDO")]
    [InlineData("   ", "ERROR_DESCONOCIDO")]
    public void DeterminarCodigoError_ConMensajeVacio_DeberiaRetornarDesconocido(string? mensaje, string esperado)
    {
        Assert.Equal(esperado, _servicio.DeterminarCodigoError(mensaje));
    }

    [Theory]
    [InlineData("El tipo de documento no existe", "TIPO_DOCUMENTO_NO_ENCONTRADO")]
    [InlineData("Tipo de documento not found", "TIPO_DOCUMENTO_NO_ENCONTRADO")]
    [InlineData("El catálogo no está disponible", "CATALOGO_NO_DISPONIBLE")]
    [InlineData("El sponsor no existe en el sistema", "SPONSOR_NO_ENCONTRADO")]
    [InlineData("sponsor not found", "SPONSOR_NO_ENCONTRADO")]
    [InlineData("El sponsor no está activo", "SPONSOR_INACTIVO")]
    [InlineData("sponsor inactivo", "SPONSOR_INACTIVO")]
    [InlineData("No es un sponsor válido", "SPONSOR_INVALIDO")]
    [InlineData("no es válido para operar", "SPONSOR_INVALIDO")]
    [InlineData("No se encontraron planes", "PLANES_NO_DISPONIBLES")]
    [InlineData("planes no disponibles", "PLANES_NO_DISPONIBLES")]
    [InlineData("Servicio temporalmente no disponible", "SERVICIO_NO_DISPONIBLE")]
    [InlineData("temporarily unavailable", "SERVICIO_NO_DISPONIBLE")]
    [InlineData("Otro mensaje de negocio genérico", "ERROR_NEGOCIO")]
    public void DeterminarCodigoError_ConPatronesConocidos_DeberiaMapearCodigo(string mensaje, string codigoEsperado)
    {
        Assert.Equal(codigoEsperado, _servicio.DeterminarCodigoError(mensaje));
    }

    [Theory]
    [InlineData("SPONSOR_NO_ENCONTRADO", 404)]
    [InlineData("TIPO_DOCUMENTO_NO_ENCONTRADO", 404)]
    [InlineData("PLANES_NO_DISPONIBLES", 404)]
    [InlineData("SPONSOR_INACTIVO", 400)]
    [InlineData("SPONSOR_INVALIDO", 400)]
    [InlineData("VALIDACION_FALLIDA", 400)]
    [InlineData("CATALOGO_NO_DISPONIBLE", 503)]
    [InlineData("SERVICIO_NO_DISPONIBLE", 503)]
    [InlineData("ERROR_NEGOCIO", 500)]
    [InlineData("ERROR_DESCONOCIDO", 500)]
    public void DeterminarStatusCode_ConCodigoConocido_DeberiaRetornarHttpEsperado(string codigo, int statusEsperado)
    {
        Assert.Equal(statusEsperado, _servicio.DeterminarStatusCode(codigo));
    }
}
