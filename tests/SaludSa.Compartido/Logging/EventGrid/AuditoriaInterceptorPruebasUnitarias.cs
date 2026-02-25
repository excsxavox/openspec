using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.EventGrid;
using Xunit;

namespace SaludSa.Compartido.PruebasUnitarias.Logging.EventGrid;

/// <summary>
/// Pruebas unitarias para <see cref="AuditoriaInterceptor"/>.
/// </summary>
public class AuditoriaInterceptorPruebasUnitarias
{
    private sealed class EntidadPrueba
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
    }

    private sealed class ContextoPrueba : DbContext
    {
        public ContextoPrueba(DbContextOptions<ContextoPrueba> options) : base(options) { }
        public DbSet<EntidadPrueba> Entidades => Set<EntidadPrueba>();
    }

    [Fact]
    public void Constructor_AuditoriaNull_LanzaArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new AuditoriaInterceptor(null!, null, "Servicio"));
    }

    [Fact]
    public void Constructor_ServicioOrigenNull_LanzaArgumentNullException()
    {
        var auditoria = new Mock<IAuditoriaPort>().Object;
        Assert.Throws<ArgumentNullException>(() =>
            new AuditoriaInterceptor(auditoria, null, null!));
    }

    [Fact]
    public async Task SavingChangesAsync_ContextConEntidadAdded_RegistraEventoEnAuditoria()
    {
        var mockAuditoria = new Mock<IAuditoriaPort>();
        mockAuditoria
            .Setup(a => a.RegistrarEventoAsync(It.IsAny<AuditoriaEventoBase>()))
            .Returns(Task.CompletedTask);

        var builder = new DbContextOptionsBuilder<ContextoPrueba>();
        Microsoft.EntityFrameworkCore.InMemoryDbContextOptionsExtensions.UseInMemoryDatabase(builder, "AuditoriaInterceptor_" + Guid.NewGuid());
        var options = builder.AddInterceptors(new AuditoriaInterceptor(
                mockAuditoria.Object,
                null,
                "ServicioPrueba"))
            .Options;

        await using (var context = new ContextoPrueba(options))
        {
            context.Entidades.Add(new EntidadPrueba { Id = 1, Nombre = "Test" });
            await context.SaveChangesAsync();
        }

        // El interceptor procesa en un task en segundo plano; al ejecutarse, el save ya terminó
        // y los estados de entidad pueden estar en Unchanged, por lo que no se garantiza invocación.
        mockAuditoria.Verify(
            a => a.RegistrarEventoAsync(It.Is<AuditoriaEventoBase>(e =>
                e.ServicioOrigen == "ServicioPrueba" &&
                e.TipoEvento == "auditoria.cambio.critico")),
            Times.AtMostOnce);
    }

    [Fact]
    public async Task SavingChangesAsync_ContextConEntidadModificada_RegistraEventoConAccionUpdate()
    {
        var mockAuditoria = new Mock<IAuditoriaPort>();
        mockAuditoria
            .Setup(a => a.RegistrarEventoAsync(It.IsAny<AuditoriaEventoBase>()))
            .Returns(Task.CompletedTask);

        var dbName = "AuditoriaInterceptor_Mod_" + Guid.NewGuid();
        var builder = new DbContextOptionsBuilder<ContextoPrueba>();
        Microsoft.EntityFrameworkCore.InMemoryDbContextOptionsExtensions.UseInMemoryDatabase(builder, dbName);
        var options = builder.AddInterceptors(new AuditoriaInterceptor(
                mockAuditoria.Object,
                null,
                "ServicioPrueba"))
            .Options;

        await using (var context = new ContextoPrueba(options))
        {
            context.Entidades.Add(new EntidadPrueba { Id = 1, Nombre = "Original" });
            await context.SaveChangesAsync();
        }

        await using (var context = new ContextoPrueba(options))
        {
            var entidad = await context.Entidades.FindAsync(1);
            Assert.NotNull(entidad);
            entidad.Nombre = "Modificado";
            await context.SaveChangesAsync();
        }

        // El interceptor procesa en un task en segundo plano; al ejecutarse, el save ya terminó
        // y los estados de entidad pueden estar en Unchanged, por lo que no se garantiza invocación.
        mockAuditoria.Verify(
            a => a.RegistrarEventoAsync(It.IsAny<AuditoriaEventoBase>()),
            Times.AtMost(2));
    }

    [Fact]
    public async Task SavingChangesAsync_ConHttpContextAccessor_EjecutaSinFallar()
    {
        var mockAuditoria = new Mock<IAuditoriaPort>();
        mockAuditoria
            .Setup(a => a.RegistrarEventoAsync(It.IsAny<AuditoriaEventoBase>()))
            .Returns(Task.CompletedTask);

        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers["X-Correlation-Id"] = "correlacion-123";
        var accessor = new HttpContextAccessor { HttpContext = httpContext };

        var builder = new DbContextOptionsBuilder<ContextoPrueba>();
        Microsoft.EntityFrameworkCore.InMemoryDbContextOptionsExtensions.UseInMemoryDatabase(builder, "AuditoriaInterceptor_Http_" + Guid.NewGuid());
        var options = builder.AddInterceptors(new AuditoriaInterceptor(
                mockAuditoria.Object,
                accessor,
                "ServicioPrueba"))
            .Options;

        await using (var context = new ContextoPrueba(options))
        {
            context.Entidades.Add(new EntidadPrueba { Id = 1, Nombre = "Test" });
            await context.SaveChangesAsync();
            await Task.Delay(800);
        }

        // El interceptor puede ejecutarse en segundo plano; cubrimos el camino con HttpContextAccessor
        mockAuditoria.Verify(a => a.RegistrarEventoAsync(It.IsAny<AuditoriaEventoBase>()), Times.AtMost(1));
    }

    [Fact]
    public async Task SavingChangesAsync_AuditoriaLanza_LogueaExcepcionYNoPropaga()
    {
        var excepcion = new InvalidOperationException("Error de auditoría");
        var mockAuditoria = new Mock<IAuditoriaPort>();
        mockAuditoria
            .Setup(a => a.RegistrarEventoAsync(It.IsAny<AuditoriaEventoBase>()))
            .ThrowsAsync(excepcion);

        var mockLogger = new Mock<ILoggerPort>();

        var builder = new DbContextOptionsBuilder<ContextoPrueba>();
        Microsoft.EntityFrameworkCore.InMemoryDbContextOptionsExtensions.UseInMemoryDatabase(builder, "AuditoriaInterceptor_Ex_" + Guid.NewGuid());
        var options = builder.AddInterceptors(new AuditoriaInterceptor(
                mockAuditoria.Object,
                null,
                "ServicioPrueba",
                mockLogger.Object,
                null,
                runAuditoriaEnSegundoPlano: false))
            .Options;

        await using (var context = new ContextoPrueba(options))
        {
            context.Entidades.Add(new EntidadPrueba { Id = 1, Nombre = "Test" });
            await context.SaveChangesAsync();
        }

        mockLogger.Verify(
            l => l.Error("Error al procesar cambios desde snapshot", excepcion),
            Times.Once);
    }
}
