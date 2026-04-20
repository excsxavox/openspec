using Microsoft.EntityFrameworkCore;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;
using SaludSa.Ventas.Core.ZonificacionVenta.Entidades;
using SaludSa.Ventas.Infraestructura.DbContext;
using SaludSa.Ventas.Infraestructura.Repositorios;

namespace SaludSa.Ventas.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="ZonificacionVentaRepositorio"/> enfocadas en filtros de consulta.
/// </summary>
public sealed class ZonificacionVentaRepositorioPruebasUnitarias
{
    private static VentasDbContext CrearContextoEnMemoria()
    {
        var options = new DbContextOptionsBuilder<VentasDbContext>()
            .UseInMemoryDatabase(databaseName: $"ZonificacionVentaRepositorio_{Guid.NewGuid()}")
            .Options;

        return new VentasDbContext(options);
    }

    private static ZonificacionVenta CrearZona(Guid idCompania, Guid? idPerfil, string codigoPerfil = "VENDEDOR")
    {
        var ahora = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Utc);
        return new ZonificacionVenta
        {
            IdZonificacionVenta = Guid.NewGuid(),
            IdCompania = idCompania,
            IdLugar = Guid.NewGuid(),
            IdUsuario = Guid.NewGuid(),
            Activo = true,
            FechaCreacion = ahora,
            FechaModificacion = ahora,
            UsuarioCreacion = "test",
            UsuarioModificacion = "test",
            IdPerfil = idPerfil,
            CodigoPerfil = codigoPerfil
        };
    }

    /// <summary>
    /// Cuando <see cref="ConsultarZonificacionVentaFiltros.IdsPerfilIncluidos"/> tiene valores, EF debe restringir por <c>IdPerfil</c>
    /// o incluir filas migradas con <c>IdPerfil</c> nulo si <c>CodigoPerfil</c> contiene GERENTE/COMISIONA/VENDEDOR.
    /// </summary>
    [Fact]
    public async Task ConsultarTodosAsync_ConIdsPerfilIncluidos_DeberiaDevolverSoloCoincidencias()
    {
        var idCompania = Guid.NewGuid();
        var idPerfilA = Guid.NewGuid();
        var idPerfilB = Guid.NewGuid();

        await using var ctx = CrearContextoEnMemoria();
        ctx.ZonificacionesVenta.AddRange(
            CrearZona(idCompania, idPerfilA),
            CrearZona(idCompania, idPerfilB),
            CrearZona(idCompania, null, codigoPerfil: "ROL_SIN_INCENTIVOS"));
        await ctx.SaveChangesAsync();

        var logger = new Mock<ILoggerPort>();
        var sut = new ZonificacionVentaRepositorio(ctx, logger.Object);

        var resultado = await sut.ConsultarTodosAsync(
                new ConsultarZonificacionVentaFiltros(
                    IdCompania: idCompania,
                    IdsPerfilIncluidos: new List<Guid> { idPerfilA }),
                CancellationToken.None);

        Assert.Single(resultado);
        Assert.Equal(idPerfilA, resultado[0].IdPerfil);
    }

    /// <summary>
    /// Lista solo con <see cref="Guid.Empty"/> no debe aplicar predicado por perfil (equivalente a no filtrar por ids).
    /// </summary>
    [Fact]
    public async Task ConsultarTodosAsync_ConIdsPerfilSoloVacios_DeberiaIgnorarFiltroPorPerfil()
    {
        var idCompania = Guid.NewGuid();
        await using var ctx = CrearContextoEnMemoria();
        ctx.ZonificacionesVenta.Add(CrearZona(idCompania, Guid.NewGuid()));
        await ctx.SaveChangesAsync();

        var logger = new Mock<ILoggerPort>();
        var sut = new ZonificacionVentaRepositorio(ctx, logger.Object);

        var resultado = await sut.ConsultarTodosAsync(
                new ConsultarZonificacionVentaFiltros(
                    IdCompania: idCompania,
                    IdsPerfilIncluidos: new List<Guid> { Guid.Empty }),
                CancellationToken.None);

        Assert.Single(resultado);
    }
}
