using Moq;
using SaludSa.Menu.Core.Aplicacion.Servicios;
using SaludSa.Menu.Core.Dominio.Entidades;
using SaludSa.Menu.Core.Puertos.Salida;

namespace SaludSa.Menu.Core.PruebasUnitarias.Aplicacion.Servicios;

/// <summary>
/// Pruebas unitarias para servicios de consulta de componentes y menú.
/// </summary>
public class ObtenerComponentesYMenuServicioPruebasUnitarias
{
    [Fact]
    public async Task ObtenerComponentesAsync_ConIdsVacios_DeberiaRetornarColeccionVacia()
    {
        var mockRepositorio = new Mock<IComponenteUIRepositorio>();
        var servicio = new ObtenerComponentesServicio(mockRepositorio.Object);

        var resultado = await servicio.ObtenerComponentesAsync(Array.Empty<Guid>(), CancellationToken.None);

        Assert.Empty(resultado);
        mockRepositorio.Verify(r => r.ObtenerPorIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ObtenerComponentesAsync_ConJerarquia_DeberiaIncluirAncestrosSinDuplicar()
    {
        var raiz = CrearComponente("MENU_RAIZ", "Raiz", null, 1);
        var hijo = CrearComponente("MENU_HIJO", "Hijo", raiz.IdComponenteUI, 2);
        var nieto = CrearComponente("MENU_NIETO", "Nieto", hijo.IdComponenteUI, 3);

        var componentes = new Dictionary<Guid, ComponenteUI>
        {
            [raiz.IdComponenteUI] = raiz,
            [hijo.IdComponenteUI] = hijo,
            [nieto.IdComponenteUI] = nieto
        };

        var mockRepositorio = new Mock<IComponenteUIRepositorio>();
        mockRepositorio
            .Setup(r => r.ObtenerPorIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<Guid> ids, CancellationToken _) =>
                ids.Where(componentes.ContainsKey).Select(id => componentes[id]).ToList());

        var servicio = new ObtenerComponentesServicio(mockRepositorio.Object);

        var resultado = (await servicio.ObtenerComponentesAsync(new[] { nieto.IdComponenteUI }, CancellationToken.None)).ToList();

        Assert.Equal(3, resultado.Count);
        Assert.Contains(resultado, x => x.Id == raiz.IdComponenteUI);
        Assert.Contains(resultado, x => x.Id == hijo.IdComponenteUI);
        Assert.Contains(resultado, x => x.Id == nieto.IdComponenteUI);
        mockRepositorio.Verify(r => r.ObtenerPorIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()), Times.Exactly(3));
    }

    [Fact]
    public async Task ObtenerPorCodigoAsync_CuandoNoExiste_DeberiaRetornarNull()
    {
        var mockRepositorio = new Mock<IComponenteUIRepositorio>();
        mockRepositorio
            .Setup(r => r.ObtenerPorCodigoAsync("NO_EXISTE", It.IsAny<CancellationToken>()))
            .ReturnsAsync((ComponenteUI?)null);

        var servicio = new ObtenerComponentesServicio(mockRepositorio.Object);

        var resultado = await servicio.ObtenerPorCodigoAsync("NO_EXISTE", CancellationToken.None);

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerPorCodigoAsync_ConComponente_DeberiaMapearCorrectamente()
    {
        var componente = new ComponenteUI(new DatosComponenteUI(
            CodigoComponente: "MENU_FACTURAS",
            NombreComponente: "Facturas",
            Ruta: null,
            Icono: null,
            Orden: 5,
            EsVisible: true,
            IdComponentePadre: null,
            UsuarioAuditoria: "tester"));

        var mockRepositorio = new Mock<IComponenteUIRepositorio>();
        mockRepositorio
            .Setup(r => r.ObtenerPorCodigoAsync("MENU_FACTURAS", It.IsAny<CancellationToken>()))
            .ReturnsAsync(componente);

        var servicio = new ObtenerComponentesServicio(mockRepositorio.Object);

        var resultado = await servicio.ObtenerPorCodigoAsync("MENU_FACTURAS", CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal("MENU_FACTURAS", resultado!.Codigo);
        Assert.Equal(string.Empty, resultado.Icono);
        Assert.Equal(string.Empty, resultado.Ruta);
    }

    [Fact]
    public async Task ObtenerMenuCompletoAsync_ConComponentesJerarquicos_DeberiaRetornarArbol()
    {
        var raiz = CrearComponente("MENU_PRINCIPAL", "Principal", null, 1);
        var hijo = CrearComponente("MENU_CONFIG", "Configuracion", raiz.IdComponenteUI, 2);
        var hoja = CrearComponente("MENU_USUARIOS", "Usuarios", hijo.IdComponenteUI, 3);

        var mockRepositorio = new Mock<IComponenteUIRepositorio>();
        mockRepositorio
            .Setup(r => r.ObtenerTodosActivosYVisiblesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { raiz, hijo, hoja });

        var servicio = new ObtenerMenuCompletoServicio(mockRepositorio.Object);

        var resultado = await servicio.ObtenerMenuCompletoAsync(CancellationToken.None);

        Assert.Single(resultado);
        Assert.Equal("MENU_PRINCIPAL", resultado[0].Codigo);
        Assert.Single(resultado[0].Children);
        Assert.Equal("MENU_CONFIG", resultado[0].Children[0].Codigo);
        Assert.Single(resultado[0].Children[0].Children);
        Assert.Equal("MENU_USUARIOS", resultado[0].Children[0].Children[0].Codigo);
    }

    private static ComponenteUI CrearComponente(string codigo, string nombre, Guid? idPadre, int orden)
    {
        return new ComponenteUI(new DatosComponenteUI(
            CodigoComponente: codigo,
            NombreComponente: nombre,
            Ruta: $"/{codigo.ToLowerInvariant()}",
            Icono: "icon",
            Orden: orden,
            EsVisible: true,
            IdComponentePadre: idPadre,
            UsuarioAuditoria: "tester"));
    }
}
