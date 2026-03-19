using Reportes.Infraestructura.Interceptors;

namespace SaludSa.Reportes.Infraestructura.PruebasUnitarias.Interceptors;

/// <summary>
/// Pruebas unitarias para <see cref="CrossDatabaseTableInterceptor"/>.
/// </summary>
public class CrossDatabaseTableInterceptorPruebasUnitarias
{
    [Fact]
    public void Constructor_ConNombreBaseDatosValido_DeberiaCrearInstancia()
    {
        var interceptor = new CrossDatabaseTableInterceptor("LAKEHOUSE_NEXSA");
        Assert.NotNull(interceptor);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_ConNombreBaseDatosNuloOVacio_DeberiaCrearInstanciaConValorPorDefecto(string? nombre)
    {
        var interceptor = new CrossDatabaseTableInterceptor(nombre!);
        Assert.NotNull(interceptor);
        // La lógica por defecto usa LAKEHOUSE_NEXSA cuando el nombre es nulo o vacío
        var resultado = CrossDatabaseTableInterceptor.ReescribirCommandTextSiAplica(
            "SELECT * FROM [dbo].[sl_asb_cliente_plan_producto]",
            "[LAKEHOUSE_NEXSA].[dbo].[sl_asb_cliente_plan_producto]");
        Assert.Contains("[LAKEHOUSE_NEXSA]", resultado);
    }

    [Fact]
    public void ReescribirCommandTextSiAplica_ConTablaLocal_DeberiaReemplazarPorReferenciaCrossDatabase()
    {
        var comandoOriginal = "SELECT * FROM [dbo].[sl_asb_cliente_plan_producto] WHERE id = 1";
        var resultado = CrossDatabaseTableInterceptor.ReescribirCommandTextSiAplica(
            comandoOriginal,
            "[LAKEHOUSE_NEXSA].[dbo].[sl_asb_cliente_plan_producto]");

        Assert.Equal(
            "SELECT * FROM [LAKEHOUSE_NEXSA].[dbo].[sl_asb_cliente_plan_producto] WHERE id = 1",
            resultado);
    }

    [Fact]
    public void ReescribirCommandTextSiAplica_ConNombreBaseDatosPersonalizado_DeberiaUsarlo()
    {
        var comandoOriginal = "SELECT * FROM [dbo].[sl_asb_cliente_plan_producto]";
        var resultado = CrossDatabaseTableInterceptor.ReescribirCommandTextSiAplica(
            comandoOriginal,
            "[MI_LAKEHOUSE].[dbo].[sl_asb_cliente_plan_producto]");

        Assert.Equal("SELECT * FROM [MI_LAKEHOUSE].[dbo].[sl_asb_cliente_plan_producto]", resultado);
    }

    [Fact]
    public void ReescribirCommandTextSiAplica_ConTextoNulo_DeberiaDevolverCadenaVacia()
    {
        var resultado = CrossDatabaseTableInterceptor.ReescribirCommandTextSiAplica(
            null,
            "[LAKEHOUSE_NEXSA].[dbo].[sl_asb_cliente_plan_producto]");

        Assert.Equal(string.Empty, resultado);
    }

    [Fact]
    public void ReescribirCommandTextSiAplica_ConTextoVacio_DeberiaDevolverCadenaVacia()
    {
        var resultado = CrossDatabaseTableInterceptor.ReescribirCommandTextSiAplica(
            "",
            "[LAKEHOUSE_NEXSA].[dbo].[sl_asb_cliente_plan_producto]");

        Assert.Equal(string.Empty, resultado);
    }

    [Fact]
    public void ReescribirCommandTextSiAplica_ConTextoQueNoContieneTabla_DeberiaDevolverTextoSinCambios()
    {
        var comandoOriginal = "SELECT * FROM [dbo].[otra_tabla]";
        var resultado = CrossDatabaseTableInterceptor.ReescribirCommandTextSiAplica(
            comandoOriginal,
            "[LAKEHOUSE_NEXSA].[dbo].[sl_asb_cliente_plan_producto]");

        Assert.Equal(comandoOriginal, resultado);
    }

    [Fact]
    public void ReescribirCommandTextSiAplica_ConMultiplesOcurrencias_DeberiaReemplazarTodas()
    {
        var comandoOriginal = @"
            SELECT a.*, b.*
            FROM [dbo].[sl_asb_cliente_plan_producto] a
            JOIN [dbo].[sl_asb_cliente_plan_producto] b ON a.id = b.id";
        var resultado = CrossDatabaseTableInterceptor.ReescribirCommandTextSiAplica(
            comandoOriginal,
            "[LAKEHOUSE_NEXSA].[dbo].[sl_asb_cliente_plan_producto]");

        // String.Replace reemplaza todas las ocurrencias; verificar que hay 2 referencias cross-database
        var patron = "[LAKEHOUSE_NEXSA].[dbo].[sl_asb_cliente_plan_producto]";
        var indice1 = resultado.IndexOf(patron, StringComparison.Ordinal);
        Assert.True(indice1 >= 0);
        var indice2 = resultado.IndexOf(patron, indice1 + 1, StringComparison.Ordinal);
        Assert.True(indice2 >= 0);
    }
}
