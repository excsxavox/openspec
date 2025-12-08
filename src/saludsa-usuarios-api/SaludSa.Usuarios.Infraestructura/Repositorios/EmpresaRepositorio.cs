using Microsoft.EntityFrameworkCore;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Infraestructura.Persistencia;

namespace SaludSa.Usuarios.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Empresa usando Entity Framework Core
/// </summary>
public class EmpresaRepositorio : IEmpresaRepositorio
{
    private readonly UsuarioContextoDb _contexto;

    public EmpresaRepositorio(UsuarioContextoDb contexto)
    {
        _contexto = contexto;
    }

    public async Task<Empresa?> ObtenerPorIdAsync(Guid idEmpresa, CancellationToken cancellationToken = default)
    {
        return await _contexto.Empresas
            .FirstOrDefaultAsync(e => e.IdEmpresa == idEmpresa, cancellationToken);
    }

    public async Task<Empresa?> ObtenerPorNitAsync(string nit, CancellationToken cancellationToken = default)
    {
        return await _contexto.Empresas
            .FirstOrDefaultAsync(e => e.Nit == nit, cancellationToken);
    }

    public async Task<List<Empresa>> ObtenerActivasAsync(CancellationToken cancellationToken = default)
    {
        return await _contexto.Empresas
            .Where(e => e.EsActiva)
            .OrderBy(e => e.Nombre)
            .ToListAsync(cancellationToken);
    }

    public async Task<(List<Empresa> Empresas, int Total)> ObtenerConPaginacionAsync(
        int numeroPagina,
        int tamanoPagina,
        string? terminoBusqueda = null,
        bool? soloActivas = null,
        CancellationToken cancellationToken = default)
    {
        var consulta = _contexto.Empresas.AsQueryable();

        // Filtrar por término de búsqueda
        if (!string.IsNullOrWhiteSpace(terminoBusqueda))
        {
            consulta = consulta.Where(e =>
                e.Nombre.Contains(terminoBusqueda) ||
                e.Nit.Contains(terminoBusqueda));
        }

        // Filtrar por activas
        if (soloActivas.HasValue)
        {
            consulta = consulta.Where(e => e.EsActiva == soloActivas.Value);
        }

        // Obtener total
        var total = await consulta.CountAsync(cancellationToken);

        // Aplicar paginación
        var empresas = await consulta
            .OrderBy(e => e.Nombre)
            .Skip((numeroPagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .ToListAsync(cancellationToken);

        return (empresas, total);
    }

    public async Task AgregarAsync(Empresa empresa, CancellationToken cancellationToken = default)
    {
        await _contexto.Empresas.AddAsync(empresa, cancellationToken);
    }

    public Task ActualizarAsync(Empresa empresa, CancellationToken cancellationToken = default)
    {
        _contexto.Empresas.Update(empresa);
        return Task.CompletedTask;
    }

    public Task EliminarAsync(Empresa empresa, CancellationToken cancellationToken = default)
    {
        _contexto.Empresas.Remove(empresa);
        return Task.CompletedTask;
    }

    public async Task<bool> ExistePorNitAsync(string nit, CancellationToken cancellationToken = default)
    {
        return await _contexto.Empresas
            .AnyAsync(e => e.Nit == nit, cancellationToken);
    }

    public async Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        return await _contexto.SaveChangesAsync(cancellationToken);
    }
}
