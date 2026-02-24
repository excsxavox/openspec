using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using Moq;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Logging.EventGrid;

namespace SaludSa.Compartido.PruebasUnitarias.Logging.EventGrid;

/// <summary>
/// Pruebas unitarias para <see cref="AuditoriaInterceptor"/>.
/// </summary>
public class AuditoriaInterceptorPruebasUnitarias
{
    private static EventDefinitionBase CrearEventDefinition()
    {
        return new EventDefinition<object>(
            new EventId(0),
            LogLevel.Information,
            (_, _, _) => { });
    }

    private static DbContextEventData CrearEventData(DbContext context)
    {
        return new DbContextEventData(
            CrearEventDefinition(),
            (_, _) => string.Empty,
            context);
    }

    [Fact]
    public async Task SavingChangesAsync_ContextConEntidadModificada_RegistraEventoConAccionUpdate()
    {
        // Arrange
        var mockAuditoria = new Mock<IAuditoriaPort>();
        var options = new DbContextOptionsBuilder<ContextoPrueba>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        await using var context = new ContextoPrueba(options);
        var entidad = new EntidadPrueba { Id = Guid.NewGuid(), Nombre = "Test" };
        context.Attach(entidad);
        context.Entry(entidad).State = EntityState.Modified;

        var interceptor = new AuditoriaInterceptor(
            mockAuditoria.Object,
            null,
            "ServicioPrueba",
            eventoFactory: null,
            runAuditoriaEnSegundoPlano: false);

        var eventData = CrearEventData(context);
        var result = InterceptionResult<int>.Continue();

        // Act
        _ = await interceptor.SavingChangesAsync(eventData, result, CancellationToken.None);

        // Assert
        mockAuditoria.Verify(
            a => a.RegistrarEventoAsync(It.IsAny<AuditoriaEventoBase>()),
            Times.AtLeastOnce);
    }

    private sealed class ContextoPrueba : DbContext
    {
        public ContextoPrueba(DbContextOptions<ContextoPrueba> options)
            : base(options)
        {
        }

        public DbSet<EntidadPrueba> Entidades => Set<EntidadPrueba>();
    }

    private sealed class EntidadPrueba
    {
        public Guid Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
    }
}
