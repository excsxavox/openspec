using Microsoft.EntityFrameworkCore;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Entidades;
using SaludSa.Autenticacion.Core.Autenticacion.Dominio.Repositorios;
using SaludSa.Autenticacion.Infraestructura.Persistencia;

namespace SaludSa.Autenticacion.Infraestructura.Repositorios;

public class UsuarioHistorialAccesoRepositorio : IUsuarioHistorialAccesoRepositorio
{
    private readonly AutenticacionContextoDb _contexto;

    public UsuarioHistorialAccesoRepositorio(AutenticacionContextoDb contexto)
    {
        _contexto = contexto;
    }

    public async Task RegistrarEventoAsync(UsuarioHistorialAcceso evento, CancellationToken cancellationToken = default)
    {
        _contexto.HistorialAccesos.Add(evento);
        await _contexto.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<UsuarioHistorialAcceso>> ObtenerHistorialPorUsuarioAsync(
        Guid idUsuario, 
        int limite = 100, 
        CancellationToken cancellationToken = default)
    {
        return await _contexto.HistorialAccesos
            .Where(h => h.IdUsuario == idUsuario)
            .OrderByDescending(h => h.FechaEvento)
            .Take(limite)
            .ToListAsync(cancellationToken);
    }
}

