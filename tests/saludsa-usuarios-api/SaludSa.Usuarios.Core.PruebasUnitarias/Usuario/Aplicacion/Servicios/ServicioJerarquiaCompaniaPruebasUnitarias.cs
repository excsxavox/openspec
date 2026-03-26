using Moq;
using SaludSa.Usuarios.Nucleo.Usuario.Aplicacion.Servicios;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades.Composite;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;

namespace SaludSa.Usuarios.Core.PruebasUnitarias.Usuario.Aplicacion.Servicios;

/// <summary>
/// Pruebas unitarias para <see cref="ServicioJerarquiaCompania"/>.
/// </summary>
public class ServicioJerarquiaCompaniaPruebasUnitarias
{
    private static JerarquiaCompletaDto CrearDto(Guid idTenant, Guid companiaIdCompania, Guid? idCompaniaRelacionada, int nivel, string codigo = "COD", string razonSocial = "Razón")
    {
        return new JerarquiaCompletaDto
        {
            IdTenant = idTenant,
            CompaniaIdCompania = companiaIdCompania,
            IdCompaniaRelacionada = idCompaniaRelacionada,
            Nivel = nivel,
            CodigoCompania = codigo,
            RazonSocial = razonSocial
        };
    }

    [Fact]
    public async Task ConstruirJerarquiaAsync_CuandoListaVacia_DeberiaLanzarInvalidOperationException()
    {
        var idRaiz = Guid.NewGuid();
        var mockRepo = new Mock<ICompaniaNegocioRepositorio>();
        mockRepo
            .Setup(r => r.ObtenerJerarquiaCompletaRecursivaAsync(idRaiz, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<JerarquiaCompletaDto>());

        var servicio = new ServicioJerarquiaCompania(mockRepo.Object);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.ConstruirJerarquiaAsync(idRaiz, default));

        Assert.Contains(idRaiz.ToString(), ex.Message);
    }

    [Fact]
    public async Task ConstruirJerarquiaAsync_CuandoPrimerRegistroNoEsRaiz_DeberiaLanzarInvalidOperationException()
    {
        var idRaiz = Guid.NewGuid();
        var dto = CrearDto(idRaiz, idRaiz, null, nivel: 1);
        var mockRepo = new Mock<ICompaniaNegocioRepositorio>();
        mockRepo
            .Setup(r => r.ObtenerJerarquiaCompletaRecursivaAsync(idRaiz, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<JerarquiaCompletaDto> { dto });

        var servicio = new ServicioJerarquiaCompania(mockRepo.Object);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servicio.ConstruirJerarquiaAsync(idRaiz, default));

        Assert.Contains("raíz", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ConstruirJerarquiaAsync_CuandoSoloRaiz_DeberiaRetornarCompaniaHoja()
    {
        var idRaiz = Guid.NewGuid();
        var dto = CrearDto(idRaiz, idRaiz, null, nivel: 0, "R01", "Compañía Raíz");
        var mockRepo = new Mock<ICompaniaNegocioRepositorio>();
        mockRepo
            .Setup(r => r.ObtenerJerarquiaCompletaRecursivaAsync(idRaiz, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<JerarquiaCompletaDto> { dto });

        var servicio = new ServicioJerarquiaCompania(mockRepo.Object);
        var resultado = await servicio.ConstruirJerarquiaAsync(idRaiz, default);

        var hoja = Assert.IsType<CompaniaHoja>(resultado);
        Assert.Equal(idRaiz, hoja.IdCompania);
        Assert.Equal("R01", hoja.CodigoCompania);
        Assert.Equal("Compañía Raíz", hoja.RazonSocial);
        Assert.Single(hoja.ObtenerTodasLasCompanias());
    }

    [Fact]
    public async Task ConstruirJerarquiaAsync_CuandoRaizConUnHijo_DeberiaRetornarCompositeConHijo()
    {
        var idRaiz = Guid.NewGuid();
        var idHijo = Guid.NewGuid();
        var raiz = CrearDto(idRaiz, idRaiz, null, 0, "R", "Raíz");
        var hijo = CrearDto(idHijo, idHijo, idRaiz, 1, "H", "Hijo");
        var mockRepo = new Mock<ICompaniaNegocioRepositorio>();
        mockRepo
            .Setup(r => r.ObtenerJerarquiaCompletaRecursivaAsync(idRaiz, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<JerarquiaCompletaDto> { raiz, hijo });

        var servicio = new ServicioJerarquiaCompania(mockRepo.Object);
        var resultado = await servicio.ConstruirJerarquiaAsync(idRaiz, default);

        var composite = Assert.IsType<CompaniaComposite>(resultado);
        Assert.Equal(idRaiz, composite.IdCompania);
        var hijos = composite.ObtenerHijos();
        Assert.Single(hijos);
        var hijoComponente = Assert.IsType<CompaniaHoja>(hijos[0]);
        Assert.Equal(idHijo, hijoComponente.IdCompania);
        Assert.Equal("Hijo", hijoComponente.RazonSocial);
    }

    [Fact]
    public async Task ConstruirJerarquiaAsync_CuandoHijoTieneHijos_DeberiaRetornarCompositeAnidado()
    {
        var idRaiz = Guid.NewGuid();
        var idHijo = Guid.NewGuid();
        var idNieto = Guid.NewGuid();
        var raiz = CrearDto(idRaiz, idRaiz, null, 0, "R", "Raíz");
        var hijo = CrearDto(idHijo, idHijo, idRaiz, 1, "H", "Hijo");
        var nieto = CrearDto(idNieto, idNieto, idHijo, 2, "N", "Nieto");
        var mockRepo = new Mock<ICompaniaNegocioRepositorio>();
        mockRepo
            .Setup(r => r.ObtenerJerarquiaCompletaRecursivaAsync(idRaiz, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<JerarquiaCompletaDto> { raiz, hijo, nieto });

        var servicio = new ServicioJerarquiaCompania(mockRepo.Object);
        var resultado = await servicio.ConstruirJerarquiaAsync(idRaiz, default);

        var compositeRaiz = Assert.IsType<CompaniaComposite>(resultado);
        Assert.Single(compositeRaiz.ObtenerHijos());
        var compositeHijo = Assert.IsType<CompaniaComposite>(compositeRaiz.ObtenerHijos()[0]);
        Assert.Single(compositeHijo.ObtenerHijos());
        var hojaNieto = Assert.IsType<CompaniaHoja>(compositeHijo.ObtenerHijos()[0]);
        Assert.Equal("Nieto", hojaNieto.RazonSocial);
    }
}
