using SaludSa.Compartido.Logging.Abstractions;
using Xunit;

namespace SaludSa.Compartido.PruebasUnitarias.Logging.Abstractions;

/// <summary>
/// Pruebas unitarias para <see cref="AuditoriaEventoBase"/> (a través de una implementación concreta).
/// </summary>
public class AuditoriaEventoBasePruebasUnitarias
{
    [Fact]
    public void ApiExternaEvento_HeredaPropiedadesBase_AsignacionYLectura()
    {
        var evento = new ApiExternaEvento
        {
            CorrelacionId = "corr-123",
            ServicioOrigen = "Ventas.Api",
            Usuario = "user@test.com",
            IpCliente = "192.168.1.1",
            IdCompania = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            Perfil = "Admin",
            FechaEvento = new DateTime(2025, 2, 1, 12, 0, 0, DateTimeKind.Utc),
            TipoEvento = "auditoria.api.externa"
        };

        Assert.Equal("corr-123", evento.CorrelacionId);
        Assert.Equal("Ventas.Api", evento.ServicioOrigen);
        Assert.Equal("user@test.com", evento.Usuario);
        Assert.Equal("192.168.1.1", evento.IpCliente);
        Assert.NotNull(evento.IdCompania);
        Assert.Equal(Guid.Parse("11111111-1111-1111-1111-111111111111"), evento.IdCompania);
        Assert.Equal("Admin", evento.Perfil);
        Assert.Equal(new DateTime(2025, 2, 1, 12, 0, 0, DateTimeKind.Utc), evento.FechaEvento);
        Assert.Equal("auditoria.api.externa", evento.TipoEvento);
    }

    [Fact]
    public void CambioCriticoEvento_PropiedadesBasePorDefecto_TipoEventoAsignado()
    {
        var evento = new CambioCriticoEvento();
        Assert.Equal("auditoria.cambio.critico", evento.TipoEvento);
        evento.CorrelacionId = "c1";
        evento.ServicioOrigen = "Core";
        Assert.Equal("c1", evento.CorrelacionId);
        Assert.Equal("Core", evento.ServicioOrigen);
    }

    [Fact]
    public void AuditoriaEventoBase_FechaEventoPorDefecto_EsUtcNowAproximado()
    {
        var antes = DateTime.UtcNow;
        var evento = new ApiExternaEvento();
        var despues = DateTime.UtcNow;
        Assert.True(evento.FechaEvento >= antes && evento.FechaEvento <= despues.AddSeconds(1));
    }
}
