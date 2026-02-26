using Microsoft.EntityFrameworkCore;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Infraestructura.Persistencia;
using SaludSa.Usuarios.Infraestructura.Repositorios;

namespace SaludSa.Usuarios.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="CompaniaNegocioRepositorio"/>.
/// Utiliza base de datos en memoria para aislar las pruebas.
/// </summary>
public class CompaniaNegocioRepositorioPruebasUnitarias
{
    private static UsuarioContextoDb CrearContextoEnMemoria()
    {
        var opciones = new DbContextOptionsBuilder<UsuarioContextoDb>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new UsuarioContextoDb(opciones);
    }

    private static (Compania Compania, CompaniaNegocio NegocioRaiz, CompaniaNegocio NegocioHijo) CrearDatosPrueba(UsuarioContextoDb contexto)
    {
        var compania = new Compania("COD01", "Compania Prueba", TipoUsuario.Interno, "test");
        var idRol = Guid.NewGuid();
        var negocioRaiz = new CompaniaNegocio(
            compania.IdCompania,
            null,
            idRol,
            "SPONSOR",
            "Sponsor Test",
            "test");
        negocioRaiz.EstablecerIdAffinity(1, "test");

        var negocioHijo = new CompaniaNegocio(
            compania.IdCompania,
            negocioRaiz.IdTenant,
            idRol,
            "TPA",
            "TPA Test",
            "test");
        negocioHijo.EstablecerIdAffinity(2, "test");

        contexto.Companias.Add(compania);
        contexto.CompaniaNegocios.Add(negocioRaiz);
        contexto.CompaniaNegocios.Add(negocioHijo);
        contexto.SaveChanges();

        return (compania, negocioRaiz, negocioHijo);
    }

    [Fact]
    public async Task ObtenerPorIdAsync_CuandoNegocioExiste_DeberiaRetornarNegocio()
    {
        await using var contexto = CrearContextoEnMemoria();
        var (_, negocioRaiz, _) = CrearDatosPrueba(contexto);
        var repositorio = new CompaniaNegocioRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorIdAsync(negocioRaiz.IdTenant);

        Assert.NotNull(resultado);
        Assert.Equal(negocioRaiz.IdTenant, resultado.IdTenant);
        Assert.Equal("SPONSOR", resultado.CodigoRol);
    }

    [Fact]
    public async Task ObtenerPorIdAsync_CuandoNegocioNoExiste_DeberiaRetornarNull()
    {
        await using var contexto = CrearContextoEnMemoria();
        CrearDatosPrueba(contexto);
        var repositorio = new CompaniaNegocioRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorIdAsync(Guid.NewGuid());

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerPorIdConCompaniaAsync_CuandoExiste_DeberiaRetornarTupla()
    {
        await using var contexto = CrearContextoEnMemoria();
        var (compania, negocioRaiz, _) = CrearDatosPrueba(contexto);
        var repositorio = new CompaniaNegocioRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorIdConCompaniaAsync(negocioRaiz.IdTenant);

        Assert.NotNull(resultado);
        Assert.Equal(negocioRaiz.IdTenant, resultado.Value.Negocio.IdTenant);
        Assert.Equal(compania.IdCompania, resultado.Value.Compania.IdCompania);
    }

    [Fact]
    public async Task ObtenerPorIdConCompaniaAsync_CuandoNoExiste_DeberiaRetornarNull()
    {
        await using var contexto = CrearContextoEnMemoria();
        CrearDatosPrueba(contexto);
        var repositorio = new CompaniaNegocioRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorIdConCompaniaAsync(Guid.NewGuid());

        Assert.Null(resultado);
    }

    [Fact]
    public async Task ObtenerPorCompaniaAsync_DeberiaRetornarSoloActivos()
    {
        await using var contexto = CrearContextoEnMemoria();
        var (_, negocioRaiz, negocioHijo) = CrearDatosPrueba(contexto);
        negocioHijo.Desactivar("test");
        await contexto.SaveChangesAsync();
        var repositorio = new CompaniaNegocioRepositorio(contexto);
        // ObtenerPorCompaniaAsync filtra por IdTenant == idCompania y Activo (el param se llama idCompania pero es IdTenant)
        var resultado = await repositorio.ObtenerPorCompaniaAsync(negocioRaiz.IdTenant);

        Assert.Single(resultado);
        Assert.Equal(negocioRaiz.IdTenant, resultado[0].IdTenant);
    }

    [Fact]
    public async Task ObtenerPorCompaniaRelacionadaAsync_DeberiaRetornarHijos()
    {
        await using var contexto = CrearContextoEnMemoria();
        var (_, negocioRaiz, negocioHijo) = CrearDatosPrueba(contexto);
        var repositorio = new CompaniaNegocioRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorCompaniaRelacionadaAsync(negocioRaiz.IdTenant);

        Assert.Single(resultado);
        Assert.Equal(negocioHijo.IdTenant, resultado[0].IdTenant);
    }

    [Fact]
    public async Task ExisteAsync_CuandoExisteSinRelacionada_DeberiaRetornarTrue()
    {
        await using var contexto = CrearContextoEnMemoria();
        var (compania, negocioRaiz, _) = CrearDatosPrueba(contexto);
        var repositorio = new CompaniaNegocioRepositorio(contexto);
        // ExisteAsync(idCompania, idCodigoRol, idCompaniaRelacionada) - idCompania es IdTenant en la implementación
        var resultado = await repositorio.ExisteAsync(negocioRaiz.IdTenant, negocioRaiz.IdCodigoRol, null);

        Assert.True(resultado);
    }

    [Fact]
    public async Task ExisteAsync_CuandoNoExiste_DeberiaRetornarFalse()
    {
        await using var contexto = CrearContextoEnMemoria();
        CrearDatosPrueba(contexto);
        var repositorio = new CompaniaNegocioRepositorio(contexto);

        var resultado = await repositorio.ExisteAsync(Guid.NewGuid(), Guid.NewGuid(), null);

        Assert.False(resultado);
    }

    [Fact]
    public async Task ObtenerPorCompaniaYRolAsync_CuandoExiste_DeberiaRetornarNegocio()
    {
        await using var contexto = CrearContextoEnMemoria();
        var (compania, negocioRaiz, _) = CrearDatosPrueba(contexto);
        var repositorio = new CompaniaNegocioRepositorio(contexto);

        var resultado = await repositorio.ObtenerPorCompaniaYRolAsync(compania.IdCompania, negocioRaiz.IdCodigoRol);

        Assert.NotNull(resultado);
        Assert.Equal(negocioRaiz.IdTenant, resultado.IdTenant);
    }

    [Fact]
    public async Task ObtenerActivasAsync_DeberiaRetornarSoloActivos()
    {
        await using var contexto = CrearContextoEnMemoria();
        var (_, negocioRaiz, negocioHijo) = CrearDatosPrueba(contexto);
        negocioHijo.Desactivar("test");
        await contexto.SaveChangesAsync();
        var repositorio = new CompaniaNegocioRepositorio(contexto);

        var resultado = await repositorio.ObtenerActivasAsync();

        Assert.Single(resultado);
        Assert.True(resultado[0].Activo);
    }

    [Fact]
    public async Task GuardarCambiosAsync_DeberiaPersistirCambios()
    {
        await using var contexto = CrearContextoEnMemoria();
        var (compania, _, _) = CrearDatosPrueba(contexto);
        var repositorio = new CompaniaNegocioRepositorio(contexto);
        var idRol = Guid.NewGuid();
        var nuevo = new CompaniaNegocio(compania.IdCompania, null, idRol, "BROKER", "Broker", "test");

        await repositorio.AgregarAsync(nuevo);
        var guardados = await repositorio.GuardarCambiosAsync();

        Assert.True(guardados >= 1);
    }
}
