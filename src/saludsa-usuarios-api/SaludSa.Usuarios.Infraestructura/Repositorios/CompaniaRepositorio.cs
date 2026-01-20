using Microsoft.EntityFrameworkCore;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Infraestructura.Persistencia;

namespace SaludSa.Usuarios.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Compania usando Entity Framework Core
/// </summary>
public class CompaniaRepositorio : ICompaniaRepositorio
{
    private readonly UsuarioContextoDb _contexto;

    public CompaniaRepositorio(UsuarioContextoDb contexto)
    {
        _contexto = contexto;
    }

    public async Task<Compania?> ObtenerPorIdAsync(Guid idCompania, CancellationToken cancellationToken = default)
    {
        return await _contexto.Companias
            .FirstOrDefaultAsync(e => e.IdCompania == idCompania, cancellationToken);
    }

    public async Task<Compania?> ObtenerPorCodigoAsync(string? codigoCompania, CancellationToken cancellationToken = default)
    {
        return await _contexto.Companias
            .FirstOrDefaultAsync(e => e.CodigoCompania == codigoCompania, cancellationToken);
    }

    public async Task<List<Compania>> ObtenerActivasAsync(CancellationToken cancellationToken = default)
    {
        return await _contexto.Companias
            .Where(e => e.Activo)
            .OrderBy(e => e.RazonSocial)
            .ToListAsync(cancellationToken);
    }

    public async Task<(List<Compania> Companias, int Total)> ObtenerConPaginacionAsync(
        int numeroPagina,
        int tamanoPagina,
        string? terminoBusqueda = null,
        bool? soloActivas = null,
        CancellationToken cancellationToken = default)
    {
        var consulta = _contexto.Companias.AsQueryable();

        // Filtrar por término de búsqueda
        if (!string.IsNullOrWhiteSpace(terminoBusqueda))
        {
            consulta = consulta.Where(e =>
                e.RazonSocial.Contains(terminoBusqueda) ||
                (e.CodigoCompania != null && e.CodigoCompania.Contains(terminoBusqueda)));
        }

        // Filtrar por activas
        if (soloActivas.HasValue)
        {
            consulta = consulta.Where(e => e.Activo == soloActivas.Value);
        }

        // Obtener total
        var total = await consulta.CountAsync(cancellationToken);

        // Aplicar paginación
        var companias = await consulta
            .OrderBy(e => e.RazonSocial)
            .Skip((numeroPagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .ToListAsync(cancellationToken);

        return (companias, total);
    }

    public async Task AgregarAsync(Compania compania, CancellationToken cancellationToken = default)
    {
        await _contexto.Companias.AddAsync(compania, cancellationToken);
    }

    public Task ActualizarAsync(Compania compania, CancellationToken cancellationToken = default)
    {
        _contexto.Companias.Update(compania);
        return Task.CompletedTask;
    }

    public Task EliminarAsync(Compania compania, CancellationToken cancellationToken = default)
    {
        _contexto.Companias.Remove(compania);
        return Task.CompletedTask;
    }

    public async Task<bool> ExistePorCodigoAsync(string? codigoCompania, CancellationToken cancellationToken = default)
    {
        return await _contexto.Companias
            .AnyAsync(e => e.CodigoCompania == codigoCompania, cancellationToken);
    }

    public async Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        return await _contexto.SaveChangesAsync(cancellationToken);
    }
}

