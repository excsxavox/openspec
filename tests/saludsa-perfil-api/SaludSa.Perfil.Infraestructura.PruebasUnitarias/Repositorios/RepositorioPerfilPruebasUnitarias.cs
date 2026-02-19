using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Moq;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Perfil.Core.Dominio.Entidades;
using SaludSa.Perfil.Infraestructura.Persistencia;
using SaludSa.Perfil.Infraestructura.Repositorios;
using PerfilEntidad = SaludSa.Perfil.Core.Dominio.Entidades.Perfil;

namespace SaludSa.Perfil.Infraestructura.PruebasUnitarias.Repositorios;

/// <summary>
/// Pruebas unitarias para <see cref="RepositorioPerfil"/>.
/// </summary>
public class RepositorioPerfilPruebasUnitarias
{
    [Fact]
    public async Task ConsultarTodosLosPerfilesAsync_ConDatos_DeberiaRetornarLista()
    {
        await using var contexto = CrearContexto();
        var logger = new Mock<ILoggerPort>();
        contexto.Perfiles.Add(new PerfilEntidad("A", "Perfil A", Guid.NewGuid(), null, "tester"));
        contexto.Perfiles.Add(new PerfilEntidad("B", "Perfil B", Guid.NewGuid(), null, "tester"));
        await contexto.SaveChangesAsync();

        var repositorio = new RepositorioPerfil(contexto, logger.Object);
        var resultado = await repositorio.ConsultarTodosLosPerfilesAsync(cancellationToken: CancellationToken.None);

        Assert.Equal(2, resultado.Count);
    }

    [Fact]
    public async Task ExisteCodigoAsync_CuandoExiste_DeberiaRetornarTrue()
    {
        await using var contexto = CrearContexto();
        var logger = new Mock<ILoggerPort>();
        contexto.Perfiles.Add(new PerfilEntidad("COD1", "Perfil", Guid.NewGuid(), null, "tester"));
        await contexto.SaveChangesAsync();

        var repositorio = new RepositorioPerfil(contexto, logger.Object);
        var existe = await repositorio.ExisteCodigoAsync("COD1", CancellationToken.None);

        Assert.True(existe);
    }

    [Fact]
    public async Task ExisteNombreAsync_CuandoNoExiste_DeberiaRetornarFalse()
    {
        await using var contexto = CrearContexto();
        var logger = new Mock<ILoggerPort>();
        var compania = Guid.NewGuid();
        contexto.Perfiles.Add(new PerfilEntidad("COD1", "Perfil", compania, null, "tester"));
        await contexto.SaveChangesAsync();

        var repositorio = new RepositorioPerfil(contexto, logger.Object);
        var existe = await repositorio.ExisteNombreAsync("Otro", compania, CancellationToken.None);

        Assert.False(existe);
    }

    [Fact]
    public async Task CrearAsync_Exitoso_DeberiaPersistirPerfil()
    {
        await using var contexto = CrearContexto();
        var logger = new Mock<ILoggerPort>();
        var repositorio = new RepositorioPerfil(contexto, logger.Object);
        var perfil = new PerfilEntidad("COD1", "Perfil", Guid.NewGuid(), null, "tester");

        var creado = await repositorio.CrearAsync(perfil, CancellationToken.None);

        Assert.Equal(perfil.IdPerfil, creado.IdPerfil);
        Assert.Equal(1, await contexto.Perfiles.CountAsync());
    }

    [Fact]
    public async Task ObtenerPorIdAsync_CuandoNoExiste_DeberiaRetornarNull()
    {
        await using var contexto = CrearContexto();
        var logger = new Mock<ILoggerPort>();
        var repositorio = new RepositorioPerfil(contexto, logger.Object);

        var perfil = await repositorio.ObtenerPorIdAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.Null(perfil);
    }

    [Fact]
    public async Task ActualizarEstadoAsync_CuandoNoExiste_DeberiaLanzarEntidadNoEncontradaException()
    {
        await using var contexto = CrearContexto();
        var logger = new Mock<ILoggerPort>();
        var repositorio = new RepositorioPerfil(contexto, logger.Object);

        await Assert.ThrowsAsync<EntidadNoEncontradaException>(() =>
            repositorio.ActualizarEstadoAsync(Guid.NewGuid(), true, "tester", CancellationToken.None));
    }

    [Fact]
    public async Task ActualizarEstadoAsync_Exitoso_DeberiaCambiarEstado()
    {
        await using var contexto = CrearContexto();
        var logger = new Mock<ILoggerPort>();
        var perfil = new PerfilEntidad("COD1", "Perfil", Guid.NewGuid(), null, "tester");
        contexto.Perfiles.Add(perfil);
        await contexto.SaveChangesAsync();

        var repositorio = new RepositorioPerfil(contexto, logger.Object);
        var actualizado = await repositorio.ActualizarEstadoAsync(perfil.IdPerfil, false, "tester", CancellationToken.None);

        Assert.False(actualizado.Activo);
    }

    [Fact]
    public async Task BuscarPerfilesAsync_ConFiltroNombre_DeberiaRetornarCoincidencias()
    {
        await using var contexto = CrearContexto();
        var logger = new Mock<ILoggerPort>();
        var compania = Guid.NewGuid();
        contexto.Perfiles.Add(new PerfilEntidad("COD1", "Administrador", compania, null, "tester"));
        contexto.Perfiles.Add(new PerfilEntidad("COD2", "Usuario", compania, null, "tester"));
        await contexto.SaveChangesAsync();

        var repositorio = new RepositorioPerfil(contexto, logger.Object);
        var (datos, totalRegistros) = await repositorio.BuscarPerfilesAsync(compania, "Admin", null, null, null, CancellationToken.None);

        Assert.Single(datos);
        Assert.Equal(1, totalRegistros);
    }

    [Fact]
    public async Task ExisteNombreParaOtroPerfilAsync_CuandoExisteDuplicado_DeberiaRetornarTrue()
    {
        await using var contexto = CrearContexto();
        var logger = new Mock<ILoggerPort>();
        var compania = Guid.NewGuid();
        var perfilUno = new PerfilEntidad("A", "Nombre Repetido", compania, null, "tester");
        var perfilDos = new PerfilEntidad("B", "Nombre Repetido", compania, null, "tester");
        contexto.Perfiles.AddRange(perfilUno, perfilDos);
        await contexto.SaveChangesAsync();

        var repositorio = new RepositorioPerfil(contexto, logger.Object);
        var existe = await repositorio.ExisteNombreParaOtroPerfilAsync(
            "Nombre Repetido",
            compania,
            perfilUno.IdPerfil,
            CancellationToken.None);

        Assert.True(existe);
    }

    [Fact]
    public async Task ObtenerPorIdConTodosLosComponentesAsync_DeberiaRetornarPerfilConRelaciones()
    {
        await using var contexto = CrearContexto();
        var logger = new Mock<ILoggerPort>();
        var perfil = new PerfilEntidad("COD1", "Perfil", Guid.NewGuid(), null, "tester");
        perfil.AsignarComponentes(new List<(Guid idComponenteUI, bool esVisible)>
        {
            (Guid.NewGuid(), true),
            (Guid.NewGuid(), false)
        }, "tester");
        contexto.Perfiles.Add(perfil);
        await contexto.SaveChangesAsync();

        var repositorio = new RepositorioPerfil(contexto, logger.Object);
        var resultado = await repositorio.ObtenerPorIdConTodosLosComponentesAsync(perfil.IdPerfil, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal(2, resultado!.PerfilComponentesUI.Count);
    }

    [Fact]
    public async Task ActualizarDatosBasicosAsync_Exitoso_DeberiaActualizarNombreYDescripcion()
    {
        await using var contexto = CrearContexto();
        var logger = new Mock<ILoggerPort>();
        var perfil = new PerfilEntidad("COD1", "Perfil", Guid.NewGuid(), null, "tester");
        contexto.Perfiles.Add(perfil);
        await contexto.SaveChangesAsync();

        var repositorio = new RepositorioPerfil(contexto, logger.Object);
        var actualizado = await repositorio.ActualizarDatosBasicosAsync(
            perfil.IdPerfil,
            "Perfil actualizado",
            "nueva descripcion",
            "auditor",
            CancellationToken.None);

        Assert.Equal("Perfil actualizado", actualizado.NombrePerfil);
        Assert.Equal("nueva descripcion", actualizado.DescripcionPerfil);
    }

    [Fact]
    public async Task GuardarPerfilAsync_ConEntidadDetacheada_DeberiaPersistirCambios()
    {
        await using var contexto = CrearContexto();
        var logger = new Mock<ILoggerPort>();
        var perfil = new PerfilEntidad("COD1", "Perfil", Guid.NewGuid(), "desc", "tester");
        contexto.Perfiles.Add(perfil);
        await contexto.SaveChangesAsync();

        contexto.Entry(perfil).State = EntityState.Detached;
        perfil.Actualizar("Perfil actualizado", perfil.IdCompania, "desc nueva", "auditor");

        var repositorio = new RepositorioPerfil(contexto, logger.Object);
        await repositorio.GuardarPerfilAsync(perfil, CancellationToken.None);

        var desdeDb = await contexto.Perfiles.FirstAsync(x => x.IdPerfil == perfil.IdPerfil);
        Assert.Equal("Perfil actualizado", desdeDb.NombrePerfil);
    }

    [Fact]
    public async Task ActualizarSoloPerfilAsync_ConEntidadTrackeada_DeberiaActualizarCamposBasicos()
    {
        await using var contexto = CrearContexto();
        var logger = new Mock<ILoggerPort>();
        var perfil = new PerfilEntidad("COD1", "Perfil", Guid.NewGuid(), "desc", "tester");
        contexto.Perfiles.Add(perfil);
        await contexto.SaveChangesAsync();

        perfil.Actualizar("Nuevo nombre", perfil.IdCompania, "nueva desc", "auditor");
        var repositorio = new RepositorioPerfil(contexto, logger.Object);
        var actualizado = await repositorio.ActualizarSoloPerfilAsync(perfil, CancellationToken.None);

        Assert.Equal("Nuevo nombre", actualizado.NombrePerfil);
        Assert.Equal("nueva desc", actualizado.DescripcionPerfil);
    }

    [Fact]
    public async Task SincronizarComponentesAsync_DeberiaCrearYDesactivarRelaciones()
    {
        await using var contexto = CrearContexto();
        var logger = new Mock<ILoggerPort>();
        var idComponenteUno = Guid.NewGuid();
        var idComponenteDos = Guid.NewGuid();
        var idComponenteTres = Guid.NewGuid();

        var perfil = new PerfilEntidad("COD1", "Perfil", Guid.NewGuid(), null, "tester");
        perfil.AsignarComponentes(new List<(Guid idComponenteUI, bool esVisible)>
        {
            (idComponenteUno, true),
            (idComponenteDos, true)
        }, "tester");
        contexto.Perfiles.Add(perfil);
        await contexto.SaveChangesAsync();

        var perfilConRelaciones = await contexto.Perfiles
            .Include(x => x.PerfilComponentesUI)
            .FirstAsync(x => x.IdPerfil == perfil.IdPerfil);

        perfilConRelaciones.SincronizarComponentes(
            new List<(Guid idComponenteUI, bool esVisible)>
            {
                (idComponenteDos, false),
                (idComponenteTres, true)
            },
            perfilConRelaciones.PerfilComponentesUI.ToDictionary(x => x.IdComponenteUI),
            "auditor");

        var repositorio = new RepositorioPerfil(contexto, logger.Object);
        await repositorio.SincronizarComponentesAsync(perfilConRelaciones, CancellationToken.None);

        var relaciones = await contexto.Set<PerfilComponenteUI>()
            .Where(x => x.IdPerfil == perfil.IdPerfil)
            .ToListAsync();

        Assert.Contains(relaciones, x => x.IdComponenteUI == idComponenteTres);
        Assert.Contains(relaciones, x => x.IdComponenteUI == idComponenteUno && !x.Activo);
    }

    [Fact]
    public async Task ActualizarPerfilCompletoAsync_Exitoso_DeberiaRetornarEstadisticas()
    {
        await using var contexto = CrearContexto();
        var logger = new Mock<ILoggerPort>();
        var idComponenteExistente = Guid.NewGuid();
        var idComponenteNuevo = Guid.NewGuid();

        var perfil = new PerfilEntidad("COD1", "Perfil", Guid.NewGuid(), "desc", "tester");
        perfil.AsignarComponentes(new List<(Guid idComponenteUI, bool esVisible)>
        {
            (idComponenteExistente, true)
        }, "tester");
        contexto.Perfiles.Add(perfil);
        await contexto.SaveChangesAsync();

        var repositorio = new RepositorioPerfil(contexto, logger.Object);
        var (perfilActualizado, componentesActivos, componentesCreados, componentesActualizados) =
            await repositorio.ActualizarPerfilCompletoAsync(
                perfil.IdPerfil,
                "Perfil editado",
                "desc editada",
                true,
                new List<(Guid idComponenteUI, bool esVisible)>
                {
                    (idComponenteExistente, false),
                    (idComponenteNuevo, true)
                },
                "auditor",
                CancellationToken.None);

        Assert.Equal("Perfil editado", perfilActualizado.NombrePerfil);
        Assert.True(componentesActivos >= 1);
        Assert.Equal(1, componentesCreados);
        Assert.Equal(1, componentesActualizados);
    }

    [Fact]
    public async Task ConsultarPerfilesAsync_ConPaginacionYFiltroComponente_DeberiaRetornarSoloCoincidencias()
    {
        await using var contexto = CrearContexto();
        var logger = new Mock<ILoggerPort>();
        var compania = Guid.NewGuid();
        var componenteFiltro = Guid.NewGuid();

        var perfilUno = new PerfilEntidad("A", "Perfil A", compania, null, "tester");
        perfilUno.AsignarComponentes(new List<(Guid idComponenteUI, bool esVisible)>
        {
            (componenteFiltro, true)
        }, "tester");

        var perfilDos = new PerfilEntidad("B", "Perfil B", compania, null, "tester");
        perfilDos.AsignarComponentes(new List<(Guid idComponenteUI, bool esVisible)>
        {
            (Guid.NewGuid(), true)
        }, "tester");

        contexto.Perfiles.AddRange(perfilUno, perfilDos);
        await contexto.SaveChangesAsync();

        var repositorio = new RepositorioPerfil(contexto, logger.Object);
        var (datos, totalRegistros) = await repositorio.ConsultarPerfilesAsync(
            compania,
            componenteFiltro,
            1,
            10,
            CancellationToken.None);

        Assert.Single(datos);
        Assert.Equal(1, totalRegistros);
    }

    [Fact]
    public async Task BuscarTodosLosPerfilesAsync_ConFiltroActivo_DeberiaRetornarSoloActivos()
    {
        await using var contexto = CrearContexto();
        var logger = new Mock<ILoggerPort>();
        var compania = Guid.NewGuid();
        var activo = new PerfilEntidad("A", "Activo", compania, null, "tester");
        var inactivo = new PerfilEntidad("B", "Inactivo", compania, null, "tester");
        inactivo.Eliminar("tester");

        contexto.Perfiles.AddRange(activo, inactivo);
        await contexto.SaveChangesAsync();

        var repositorio = new RepositorioPerfil(contexto, logger.Object);
        var datos = await repositorio.BuscarTodosLosPerfilesAsync(compania, null, true, CancellationToken.None);

        Assert.Single(datos);
        Assert.Equal("A", datos[0].CodigoPerfil);
    }

    [Fact]
    public async Task ObtenerPorIdConComponentesAsync_DeberiaRetornarPerfilConComponentes()
    {
        await using var contexto = CrearContexto();
        var logger = new Mock<ILoggerPort>();
        var perfil = new PerfilEntidad("COD", "Perfil", Guid.NewGuid(), null, "tester");
        perfil.AsignarComponentes(new List<(Guid idComponenteUI, bool esVisible)>
        {
            (Guid.NewGuid(), true),
            (Guid.NewGuid(), true)
        }, "tester");
        perfil.PerfilComponentesUI.First().Eliminar("tester");
        contexto.Perfiles.Add(perfil);
        await contexto.SaveChangesAsync();

        var repositorio = new RepositorioPerfil(contexto, logger.Object);
        var resultado = await repositorio.ObtenerPorIdConComponentesAsync(perfil.IdPerfil, CancellationToken.None);

        Assert.NotNull(resultado);
        Assert.Equal(2, resultado!.PerfilComponentesUI.Count);
        Assert.Single(resultado.PerfilComponentesUI, x => x.Activo);
    }

    [Fact]
    public async Task ConsultarTodosLosPerfilesAsync_ConContextoEliminado_DeberiaLanzarInvalidOperationException()
    {
        var logger = new Mock<ILoggerPort>();
        var contexto = CrearContexto();
        var repositorio = new RepositorioPerfil(contexto, logger.Object);
        await contexto.DisposeAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            repositorio.ConsultarTodosLosPerfilesAsync(cancellationToken: CancellationToken.None));
    }

    [Fact]
    public async Task BuscarPerfilesAsync_ConContextoEliminado_DeberiaLanzarInvalidOperationException()
    {
        var logger = new Mock<ILoggerPort>();
        var contexto = CrearContexto();
        var repositorio = new RepositorioPerfil(contexto, logger.Object);
        await contexto.DisposeAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            repositorio.BuscarPerfilesAsync(cancellationToken: CancellationToken.None));
    }

    [Fact]
    public async Task CrearAsync_ConContextoEliminado_DeberiaLanzarInvalidOperationException()
    {
        var logger = new Mock<ILoggerPort>();
        var contexto = CrearContexto();
        var repositorio = new RepositorioPerfil(contexto, logger.Object);
        var perfil = new PerfilEntidad("COD", "Perfil", Guid.NewGuid(), null, "tester");
        await contexto.DisposeAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            repositorio.CrearAsync(perfil, CancellationToken.None));
    }

    [Fact]
    public async Task ExisteCodigoAsync_ConContextoEliminado_DeberiaLanzarInvalidOperationException()
    {
        var logger = new Mock<ILoggerPort>();
        var contexto = CrearContexto();
        var repositorio = new RepositorioPerfil(contexto, logger.Object);
        await contexto.DisposeAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            repositorio.ExisteCodigoAsync("COD", CancellationToken.None));
    }

    [Fact]
    public async Task GuardarPerfilAsync_CuandoNoExistePerfil_DeberiaLanzarInvalidOperationException()
    {
        await using var contexto = CrearContexto();
        var logger = new Mock<ILoggerPort>();
        var repositorio = new RepositorioPerfil(contexto, logger.Object);
        var perfilNoPersistido = new PerfilEntidad("COD", "Perfil", Guid.NewGuid(), null, "tester");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            repositorio.GuardarPerfilAsync(perfilNoPersistido, CancellationToken.None));
    }

    [Fact]
    public async Task ActualizarDatosBasicosAsync_CuandoNoExiste_DeberiaLanzarEntidadNoEncontradaException()
    {
        await using var contexto = CrearContexto();
        var logger = new Mock<ILoggerPort>();
        var repositorio = new RepositorioPerfil(contexto, logger.Object);

        await Assert.ThrowsAsync<EntidadNoEncontradaException>(() =>
            repositorio.ActualizarDatosBasicosAsync(
                Guid.NewGuid(),
                "Nombre",
                "Descripcion",
                "auditor",
                CancellationToken.None));
    }

    [Fact]
    public async Task ActualizarPerfilCompletoAsync_CuandoNoExiste_DeberiaLanzarEntidadNoEncontradaException()
    {
        await using var contexto = CrearContexto();
        var logger = new Mock<ILoggerPort>();
        var repositorio = new RepositorioPerfil(contexto, logger.Object);

        await Assert.ThrowsAsync<EntidadNoEncontradaException>(() =>
            repositorio.ActualizarPerfilCompletoAsync(
                Guid.NewGuid(),
                "Nombre",
                "Descripcion",
                true,
                new List<(Guid idComponenteUI, bool esVisible)>(),
                "auditor",
                CancellationToken.None));
    }

    [Fact]
    public async Task ObtenerPorIdConTodosLosComponentesAsync_ConContextoEliminado_DeberiaLanzarInvalidOperationException()
    {
        var logger = new Mock<ILoggerPort>();
        var contexto = CrearContexto();
        var repositorio = new RepositorioPerfil(contexto, logger.Object);
        await contexto.DisposeAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            repositorio.ObtenerPorIdConTodosLosComponentesAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task ExisteNombreParaOtroPerfilAsync_ConContextoEliminado_DeberiaLanzarInvalidOperationException()
    {
        var logger = new Mock<ILoggerPort>();
        var contexto = CrearContexto();
        var repositorio = new RepositorioPerfil(contexto, logger.Object);
        await contexto.DisposeAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            repositorio.ExisteNombreParaOtroPerfilAsync(
                "Nombre",
                Guid.NewGuid(),
                Guid.NewGuid(),
                CancellationToken.None));
    }

    [Fact]
    public async Task SincronizarComponentesAsync_ConContextoEliminado_DeberiaLanzarInvalidOperationException()
    {
        var logger = new Mock<ILoggerPort>();
        var contexto = CrearContexto();
        var repositorio = new RepositorioPerfil(contexto, logger.Object);
        var perfil = new PerfilEntidad("COD", "Perfil", Guid.NewGuid(), null, "tester");
        await contexto.DisposeAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            repositorio.SincronizarComponentesAsync(perfil, CancellationToken.None));
    }

    [Fact]
    public async Task ActualizarSoloPerfilAsync_ConEntidadDetacheada_DeberiaActualizarPerfil()
    {
        await using var contexto = CrearContexto();
        var logger = new Mock<ILoggerPort>();
        var perfil = new PerfilEntidad("COD", "Perfil", Guid.NewGuid(), "desc", "tester");
        contexto.Perfiles.Add(perfil);
        await contexto.SaveChangesAsync();

        contexto.Entry(perfil).State = EntityState.Detached;
        perfil.Actualizar("Perfil nuevo", perfil.IdCompania, "desc nueva", "auditor");

        var repositorio = new RepositorioPerfil(contexto, logger.Object);
        var resultado = await repositorio.ActualizarSoloPerfilAsync(perfil, CancellationToken.None);

        Assert.Equal("Perfil nuevo", resultado.NombrePerfil);
    }

    [Fact]
    public async Task GuardarRelacionesComponentesAsync_CuandoFallaPersistencia_DeberiaLanzarInvalidOperationException()
    {
        await using var contexto = CrearContexto();
        var logger = new Mock<ILoggerPort>();
        var idComponenteUno = Guid.NewGuid();
        var idComponenteDos = Guid.NewGuid();
        var idComponenteTres = Guid.NewGuid();

        var perfil = new PerfilEntidad("COD", "Perfil", Guid.NewGuid(), null, "tester");
        perfil.AsignarComponentes(new List<(Guid idComponenteUI, bool esVisible)>
        {
            (idComponenteUno, true),
            (idComponenteDos, true)
        }, "tester");
        contexto.Perfiles.Add(perfil);
        await contexto.SaveChangesAsync();

        var perfilConRelaciones = await contexto.Perfiles
            .Include(x => x.PerfilComponentesUI)
            .FirstAsync(x => x.IdPerfil == perfil.IdPerfil);

        perfilConRelaciones.SincronizarComponentes(
            new List<(Guid idComponenteUI, bool esVisible)>
            {
                (idComponenteDos, false),
                (idComponenteTres, true)
            },
            perfilConRelaciones.PerfilComponentesUI.ToDictionary(x => x.IdComponenteUI),
            "auditor");

        var repositorio = new RepositorioPerfil(contexto, logger.Object);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            repositorio.GuardarRelacionesComponentesAsync(perfilConRelaciones, CancellationToken.None));
    }

    [Fact]
    public async Task ActualizarConRelacionesEnTransaccionAsync_Exitoso_DeberiaPersistirCambios()
    {
        await using var conexion = new SqliteConnection("Data Source=:memory:");
        await conexion.OpenAsync();
        await using var contexto = CrearContextoSqlite(conexion);
        await contexto.Database.EnsureCreatedAsync();

        var logger = new Mock<ILoggerPort>();
        var idComponenteUno = Guid.NewGuid();
        var idComponenteDos = Guid.NewGuid();
        var perfil = new PerfilEntidad("COD", "Perfil", Guid.NewGuid(), "desc", "tester");
        perfil.AsignarComponentes(new List<(Guid idComponenteUI, bool esVisible)>
        {
            (idComponenteUno, true)
        }, "tester");
        contexto.Perfiles.Add(perfil);
        await contexto.SaveChangesAsync();

        perfil.Actualizar("Perfil editado", perfil.IdCompania, "desc editada", "auditor");
        perfil.SincronizarComponentes(
            new List<(Guid idComponenteUI, bool esVisible)>
            {
                (idComponenteDos, true)
            },
            perfil.PerfilComponentesUI.ToDictionary(x => x.IdComponenteUI),
            "auditor");

        var repositorio = new RepositorioPerfil(contexto, logger.Object);
        var actualizado = await repositorio.ActualizarConRelacionesEnTransaccionAsync(perfil, CancellationToken.None);

        Assert.Equal("Perfil editado", actualizado.NombrePerfil);
    }

    private static PerfilContextoDb CrearContexto()
    {
        var opciones = new DbContextOptionsBuilder<PerfilContextoDb>()
            .UseInMemoryDatabase($"perfil-repo-db-{Guid.NewGuid()}")
            .Options;

        return new PerfilContextoDb(opciones);
    }

    private static PerfilContextoDb CrearContextoSqlite(SqliteConnection conexion)
    {
        var opciones = new DbContextOptionsBuilder<PerfilContextoDb>()
            .UseSqlite(conexion)
            .Options;

        return new PerfilContextoDb(opciones);
    }
}
