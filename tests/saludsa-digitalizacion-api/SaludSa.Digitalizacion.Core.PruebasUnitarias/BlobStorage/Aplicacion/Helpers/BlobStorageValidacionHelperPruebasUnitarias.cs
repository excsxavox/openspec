using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Helpers;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Dominio.Repositorios;

namespace SaludSa.Digitalizacion.Core.PruebasUnitarias.BlobStorage.Aplicacion.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="BlobStorageValidacionHelper"/>.
/// </summary>
public class BlobStorageValidacionHelperPruebasUnitarias
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ValidarContenedor_ConContenedorVacio_DeberiaRetornarFallo(string? contenedor)
    {
        var resultado = BlobStorageValidacionHelper.ValidarContenedor<BlobDto>(contenedor!);

        Assert.NotNull(resultado);
        Assert.False(resultado.EsExitoso);
        Assert.Contains("contenedor es requerido", resultado.Error ?? string.Empty);
    }

    [Fact]
    public void ValidarContenedor_ConContenedorValido_DeberiaRetornarNull()
    {
        var resultado = BlobStorageValidacionHelper.ValidarContenedor<BlobDto>("contenedor-valido");

        Assert.Null(resultado);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ValidarNombreBlob_ConNombreBlobVacio_DeberiaRetornarFallo(string? nombreBlob)
    {
        var resultado = BlobStorageValidacionHelper.ValidarNombreBlob<BlobDto>(nombreBlob!);

        Assert.NotNull(resultado);
        Assert.False(resultado.EsExitoso);
        Assert.Contains("blob es requerido", resultado.Error ?? string.Empty);
    }

    [Fact]
    public void ValidarNombreBlob_ConNombreBlobValido_DeberiaRetornarNull()
    {
        var resultado = BlobStorageValidacionHelper.ValidarNombreBlob<BlobDto>("archivo.pdf");

        Assert.Null(resultado);
    }

    [Fact]
    public void ValidarContenido_ConContenidoNull_DeberiaRetornarFallo()
    {
        var resultado = BlobStorageValidacionHelper.ValidarContenido<BlobDto>(null);

        Assert.NotNull(resultado);
        Assert.False(resultado.EsExitoso);
        Assert.Contains("contenido", resultado.Error ?? string.Empty);
    }

    [Fact]
    public void ValidarContenido_ConContenidoVacio_DeberiaRetornarFallo()
    {
        var resultado = BlobStorageValidacionHelper.ValidarContenido<BlobDto>([]);

        Assert.NotNull(resultado);
        Assert.False(resultado.EsExitoso);
    }

    [Fact]
    public void ValidarContenido_ConContenidoValido_DeberiaRetornarNull()
    {
        var resultado = BlobStorageValidacionHelper.ValidarContenido<BlobDto>([1, 2, 3]);

        Assert.Null(resultado);
    }

    [Fact]
    public void ValidarContenedorYNombreBlob_ConContenedorVacio_DeberiaRetornarFalloContenedor()
    {
        var resultado = BlobStorageValidacionHelper.ValidarContenedorYNombreBlob<BlobDto>("", "archivo.pdf");

        Assert.NotNull(resultado);
        Assert.False(resultado.EsExitoso);
        Assert.Contains("contenedor", resultado.Error ?? string.Empty);
    }

    [Fact]
    public void ValidarContenedorYNombreBlob_ConNombreBlobVacio_DeberiaRetornarFalloNombreBlob()
    {
        var resultado = BlobStorageValidacionHelper.ValidarContenedorYNombreBlob<BlobDto>("contenedor", "");

        Assert.NotNull(resultado);
        Assert.False(resultado.EsExitoso);
        Assert.Contains("blob", resultado.Error ?? string.Empty);
    }

    [Fact]
    public void ValidarContenedorYNombreBlob_ConValoresValidos_DeberiaRetornarNull()
    {
        var resultado = BlobStorageValidacionHelper.ValidarContenedorYNombreBlob<BlobDto>("contenedor", "archivo.pdf");

        Assert.Null(resultado);
    }

    [Fact]
    public void ValidarBlobCompleto_ConContenidoVacio_DeberiaRetornarFallo()
    {
        var resultado = BlobStorageValidacionHelper.ValidarBlobCompleto<BlobDto>("contenedor", "archivo.pdf", null);

        Assert.NotNull(resultado);
        Assert.False(resultado.EsExitoso);
    }

    [Fact]
    public void ValidarBlobCompleto_ConValoresValidos_DeberiaRetornarNull()
    {
        var resultado = BlobStorageValidacionHelper.ValidarBlobCompleto<BlobDto>(
            "contenedor", "archivo.pdf", [1, 2, 3]);

        Assert.Null(resultado);
    }

    [Fact]
    public void ConstruirBlobDto_DeberiaRetornarBlobDtoConInformacionCorrecta()
    {
        var informacion = new BlobInfo
        {
            Uri = "https://storage.blob/core.windows.net/cont/doc.pdf",
            TipoContenido = "application/pdf",
            Tamanio = 1024,
            FechaModificacion = DateTimeOffset.UtcNow,
            Metadatos = new Dictionary<string, string> { { "clave", "valor" } }
        };

        var resultado = BlobStorageValidacionHelper.ConstruirBlobDto(
            "contenedor", "doc.pdf", "https://uri.com", informacion);

        Assert.Equal("contenedor", resultado.Contenedor);
        Assert.Equal("doc.pdf", resultado.NombreBlob);
        Assert.Equal("https://uri.com", resultado.Uri);
        Assert.Equal("application/pdf", resultado.TipoContenido);
        Assert.Equal(1024, resultado.Tamanio);
        Assert.Equal(informacion.FechaModificacion, resultado.FechaModificacion);
        Assert.Equal("valor", resultado.Metadatos["clave"]);
    }
}
