using Microsoft.EntityFrameworkCore;
using SaludSa.Autenticacion.Infraestructura.Persistencia;
using SaludSa.Autenticacion.Nucleo.Autenticacion.Dominio.Entidades;
using SaludSa.Autenticacion.Nucleo.Autenticacion.Dominio.Repositorios;

namespace SaludSa.Autenticacion.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio para intentos incorrectos usando EF Core.
/// </summary>
public class IntentoIncorrectoRepositorio : IIntentoIncorrectoRepositorio
{
    private readonly AutenticacionContextoDb _contexto;

    public IntentoIncorrectoRepositorio(AutenticacionContextoDb contexto)
    {
        _contexto = contexto;
    }

    public async Task<IntentoIncorrecto> CrearAsync(IntentoIncorrecto intento)
    {
        _contexto.IntentosIncorrectos.Add(intento);
        await _contexto.SaveChangesAsync();
        return intento;
    }

    public async Task<List<IntentoIncorrecto>> ObtenerPorUsuarioYPeriodoAsync(Guid idUsuario, int horas)
    {
        var fechaLimite = DateTime.UtcNow.AddHours(-horas);

        return await _contexto.IntentosIncorrectos
            .Where(i => i.IdUsuario == idUsuario && i.Timestamp >= fechaLimite)
            .OrderByDescending(i => i.Timestamp)
            .ToListAsync();
    }

    public async Task<int> ContarPorUsuarioYPeriodoAsync(Guid idUsuario, int horas)
    {
        var fechaLimite = DateTime.UtcNow.AddHours(-horas);

        return await _contexto.IntentosIncorrectos
            .CountAsync(i => i.IdUsuario == idUsuario && i.Timestamp >= fechaLimite);
    }

    public async Task<List<IntentoIncorrecto>> ObtenerPorIpYPeriodoAsync(string ipAddress, int horas)
    {
        var fechaLimite = DateTime.UtcNow.AddHours(-horas);

        return await _contexto.IntentosIncorrectos
            .Where(i => i.IpAddress == ipAddress && i.Timestamp >= fechaLimite)
            .OrderByDescending(i => i.Timestamp)
            .ToListAsync();
    }

    public async Task EliminarAntiguosAsync(int diasAntiguedad)
    {
        var fechaLimite = DateTime.UtcNow.AddDays(-diasAntiguedad);

        var antiguos = await _contexto.IntentosIncorrectos
            .Where(i => i.Timestamp < fechaLimite)
            .ToListAsync();

        _contexto.IntentosIncorrectos.RemoveRange(antiguos);
        await _contexto.SaveChangesAsync();
    }
}
