using Moq;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.CasosDeUso.Helpers;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.CasosDeUso.Helpers;

/// <summary>
/// Pruebas unitarias para <see cref="JerarquiaHelper"/>.
/// </summary>
public class JerarquiaHelperPruebasUnitarias
{
    private static JerarquiaZona CrearZona(Guid idZona, Guid? idZonaPadre, string tipoZona = "REGION", string nombreZona = "Zona", string rutaZona = "/R/1", int nivel = 0)
    {
        var idCompania = Guid.NewGuid();
        var zona = new JerarquiaZona(idCompania, idZonaPadre, tipoZona, nombreZona, rutaZona, nivel, "sistema");
        // La zona recién creada tiene Activo = true por la base EntidadAuditable
        return zona;
    }

    private static Lugar CrearLugar(Guid idZona, Guid? idLugarPadre, string codigo = "COD", string nombre = "Lugar")
    {
        var idCompania = Guid.NewGuid();
        var lugar = new Lugar(idCompania, idZona, idLugarPadre, codigo, nombre, "sistema");
        return lugar;
    }

    [Fact]
    public async Task ConstruirJerarquiaZonaHaciaArribaAsync_CuandoZonaNoExiste_DeberiaRetornarNull()
    {
        var idZona = Guid.NewGuid();
        var mockZona = new Mock<IJerarquiaZonaRepositorio>();
        var mockLugar = new Mock<ILugarRepositorio>();
        mockZona.Setup(r => r.ObtenerPorIdAsync(idZona, It.IsAny<CancellationToken>())).ReturnsAsync((JerarquiaZona?)null);

        var helper = new JerarquiaHelper(mockZona.Object, mockLugar.Object);
        var resultado = await helper.ConstruirJerarquiaZonaHaciaArribaAsync(idZona, default);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ConstruirJerarquiaZonaHaciaArribaAsync_CuandoZonaInactiva_DeberiaRetornarNull()
    {
        var zona = CrearZona(Guid.NewGuid(), null);
        zona.Desactivar("sistema");
        var mockZona = new Mock<IJerarquiaZonaRepositorio>();
        var mockLugar = new Mock<ILugarRepositorio>();
        mockZona.Setup(r => r.ObtenerPorIdAsync(zona.IdZona, It.IsAny<CancellationToken>())).ReturnsAsync(zona);

        var helper = new JerarquiaHelper(mockZona.Object, mockLugar.Object);
        var resultado = await helper.ConstruirJerarquiaZonaHaciaArribaAsync(zona.IdZona, default);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ConstruirJerarquiaZonaHaciaArribaAsync_CuandoZonaActivaSinPadre_DeberiaRetornarDtoSinZonaPadre()
    {
        var zona = CrearZona(Guid.NewGuid(), null);
        var mockZona = new Mock<IJerarquiaZonaRepositorio>();
        var mockLugar = new Mock<ILugarRepositorio>();
        mockZona.Setup(r => r.ObtenerPorIdAsync(zona.IdZona, It.IsAny<CancellationToken>())).ReturnsAsync(zona);

        var helper = new JerarquiaHelper(mockZona.Object, mockLugar.Object);
        var resultado = await helper.ConstruirJerarquiaZonaHaciaArribaAsync(zona.IdZona, default);

        Assert.NotNull(resultado);
        Assert.Equal(zona.IdZona, resultado.IdZona);
        Assert.Equal(zona.TipoZona, resultado.TipoZona);
        Assert.Equal(zona.NombreZona, resultado.NombreZona);
        Assert.Equal(zona.Nivel, resultado.Nivel);
        Assert.Null(resultado.ZonaPadre);
    }

    [Fact]
    public async Task ConstruirJerarquiaZonaHaciaArribaAsync_CuandoZonaActivaConPadre_DeberiaRetornarDtoConZonaPadre()
    {
        var idCompania = Guid.NewGuid();
        var zonaRaiz = new JerarquiaZona(idCompania, null, "REGION", "Raíz", "/R/1", 0, "sistema");
        var zonaHija = new JerarquiaZona(idCompania, zonaRaiz.IdZona, "ZONA", "Hija", "/R/1/2", 1, "sistema");

        var mockZona = new Mock<IJerarquiaZonaRepositorio>();
        var mockLugar = new Mock<ILugarRepositorio>();
        mockZona.Setup(r => r.ObtenerPorIdAsync(zonaHija.IdZona, It.IsAny<CancellationToken>())).ReturnsAsync(zonaHija);
        mockZona.Setup(r => r.ObtenerPorIdAsync(zonaRaiz.IdZona, It.IsAny<CancellationToken>())).ReturnsAsync(zonaRaiz);

        var helper = new JerarquiaHelper(mockZona.Object, mockLugar.Object);
        var resultado = await helper.ConstruirJerarquiaZonaHaciaArribaAsync(zonaHija.IdZona, default);

        Assert.NotNull(resultado);
        Assert.Equal(zonaHija.IdZona, resultado.IdZona);
        Assert.NotNull(resultado.ZonaPadre);
        Assert.Equal(zonaRaiz.IdZona, resultado.ZonaPadre.IdZona);
        Assert.Null(resultado.ZonaPadre.ZonaPadre);
    }

    [Fact]
    public async Task ConstruirJerarquiaLugarDesdeRaizAsync_CuandoLugarNoExiste_DeberiaRetornarNull()
    {
        var idLugar = Guid.NewGuid();
        var mockZona = new Mock<IJerarquiaZonaRepositorio>();
        var mockLugar = new Mock<ILugarRepositorio>();
        mockLugar.Setup(r => r.ObtenerPorIdAsync(idLugar, It.IsAny<CancellationToken>())).ReturnsAsync((Lugar?)null);

        var helper = new JerarquiaHelper(mockZona.Object, mockLugar.Object);
        var resultado = await helper.ConstruirJerarquiaLugarDesdeRaizAsync(idLugar, null, default);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ConstruirJerarquiaLugarDesdeRaizAsync_CuandoLugarInactivo_DeberiaRetornarNull()
    {
        var idZona = Guid.NewGuid();
        var lugar = CrearLugar(idZona, null);
        lugar.Desactivar("sistema");
        var mockZona = new Mock<IJerarquiaZonaRepositorio>();
        var mockLugar = new Mock<ILugarRepositorio>();
        mockLugar.Setup(r => r.ObtenerPorIdAsync(lugar.IdLugar, It.IsAny<CancellationToken>())).ReturnsAsync(lugar);

        var helper = new JerarquiaHelper(mockZona.Object, mockLugar.Object);
        var resultado = await helper.ConstruirJerarquiaLugarDesdeRaizAsync(lugar.IdLugar, null, default);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ConstruirJerarquiaLugarDesdeRaizAsync_CuandoUnSoloLugar_DeberiaRetornarDtoUnicoConFechaCreacion()
    {
        var idZona = Guid.NewGuid();
        var lugar = CrearLugar(idZona, null);
        var fechaCreacion = new DateTime(2024, 1, 15);
        var mockZona = new Mock<IJerarquiaZonaRepositorio>();
        var mockLugar = new Mock<ILugarRepositorio>();
        mockLugar.Setup(r => r.ObtenerPorIdAsync(lugar.IdLugar, It.IsAny<CancellationToken>())).ReturnsAsync(lugar);

        var helper = new JerarquiaHelper(mockZona.Object, mockLugar.Object);
        var resultado = await helper.ConstruirJerarquiaLugarDesdeRaizAsync(lugar.IdLugar, fechaCreacion, default);

        Assert.NotNull(resultado);
        Assert.Equal(lugar.IdLugar, resultado.IdLugar);
        Assert.Equal(lugar.IdZona, resultado.IdZona);
        Assert.Equal(lugar.CodigoLugar, resultado.CodigoLugar);
        Assert.Equal(lugar.NombreLugar, resultado.NombreLugar);
        Assert.Null(resultado.LugarPadre);
        Assert.Equal(fechaCreacion, resultado.FechaCreacion);
    }

    [Fact]
    public async Task ConstruirJerarquiaLugarDesdeRaizAsync_CuandoHayPadreYPadreInactivo_DeberiaRetornarSoloHojaComoUnico()
    {
        var idZona = Guid.NewGuid();
        var lugarRaiz = CrearLugar(idZona, null);
        lugarRaiz.Desactivar("sistema");
        var lugarHoja = CrearLugar(idZona, lugarRaiz.IdLugar);
        var mockZona = new Mock<IJerarquiaZonaRepositorio>();
        var mockLugar = new Mock<ILugarRepositorio>();
        mockLugar.Setup(r => r.ObtenerPorIdAsync(lugarHoja.IdLugar, It.IsAny<CancellationToken>())).ReturnsAsync(lugarHoja);
        mockLugar.Setup(r => r.ObtenerPorIdAsync(lugarRaiz.IdLugar, It.IsAny<CancellationToken>())).ReturnsAsync(lugarRaiz);

        var helper = new JerarquiaHelper(mockZona.Object, mockLugar.Object);
        var resultado = await helper.ConstruirJerarquiaLugarDesdeRaizAsync(lugarHoja.IdLugar, null, default);

        // Solo se incluye la hoja (el padre inactivo corta la cadena), por tanto un solo elemento -> DTO único
        Assert.NotNull(resultado);
        Assert.Equal(lugarHoja.IdLugar, resultado.IdLugar);
        Assert.Null(resultado.LugarPadre);
    }

    [Fact]
    public async Task ConstruirJerarquiaLugarDesdeRaizAsync_CuandoHayDosLugaresHojaRaiz_DeberiaRetornarJerarquiaConRaizYHoja()
    {
        var idZona = Guid.NewGuid();
        var lugarRaiz = CrearLugar(idZona, null);
        var lugarHoja = CrearLugar(idZona, lugarRaiz.IdLugar);
        var fechaCreacion = new DateTime(2024, 2, 1);
        var mockZona = new Mock<IJerarquiaZonaRepositorio>();
        var mockLugar = new Mock<ILugarRepositorio>();
        mockLugar.Setup(r => r.ObtenerPorIdAsync(lugarHoja.IdLugar, It.IsAny<CancellationToken>())).ReturnsAsync(lugarHoja);
        mockLugar.Setup(r => r.ObtenerPorIdAsync(lugarRaiz.IdLugar, It.IsAny<CancellationToken>())).ReturnsAsync(lugarRaiz);

        var helper = new JerarquiaHelper(mockZona.Object, mockLugar.Object);
        var resultado = await helper.ConstruirJerarquiaLugarDesdeRaizAsync(lugarHoja.IdLugar, fechaCreacion, default);

        Assert.NotNull(resultado);
        // Estructura: resultado = raíz, LugarPadre = hoja; FechaCreacion se asigna al último elemento del recorrido (hoja)
        Assert.Equal(lugarRaiz.IdLugar, resultado.IdLugar);
        Assert.NotNull(resultado.LugarPadre);
        Assert.Equal(lugarHoja.IdLugar, resultado.LugarPadre.IdLugar);
        Assert.Equal(fechaCreacion, resultado.LugarPadre.FechaCreacion);
        Assert.Null(resultado.LugarPadre.LugarPadre);
    }
}
