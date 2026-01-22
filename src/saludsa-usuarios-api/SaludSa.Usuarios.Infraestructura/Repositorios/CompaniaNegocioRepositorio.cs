using Microsoft.EntityFrameworkCore;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Infraestructura.Persistencia;

namespace SaludSa.Usuarios.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de CompaniaNegocio usando Entity Framework Core
/// </summary>
public class CompaniaNegocioRepositorio : ICompaniaNegocioRepositorio
{
    private readonly UsuarioContextoDb _contexto;

    public CompaniaNegocioRepositorio(UsuarioContextoDb contexto)
    {
        _contexto = contexto;
    }

    public async Task<CompaniaNegocio?> ObtenerPorIdAsync(Guid idTenant, CancellationToken cancellationToken = default)
    {
        return await _contexto.CompaniaNegocios
            .FirstOrDefaultAsync(cn => cn.IdTenant == idTenant, cancellationToken);
    }

    public async Task<List<CompaniaNegocio>> ObtenerPorCompaniaAsync(Guid idCompania, CancellationToken cancellationToken = default)
    {
        return await _contexto.CompaniaNegocios
            .Where(cn => cn.IdCompania == idCompania && cn.Activo)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<CompaniaNegocio>> ObtenerPorCompaniaRelacionadaAsync(Guid idCompaniaRelacionada, CancellationToken cancellationToken = default)
    {
        return await _contexto.CompaniaNegocios
            .Where(cn => cn.IdCompaniaRelacionada == idCompaniaRelacionada && cn.Activo)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<CompaniaNegocio>> ObtenerPorRolAsync(Guid idCodigoRol, CancellationToken cancellationToken = default)
    {
        return await _contexto.CompaniaNegocios
            .Where(cn => cn.IdCodigoRol == idCodigoRol && cn.Activo)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<(CompaniaNegocio Negocio, Compania Compania)>> ObtenerPorRolConCompaniaAsync(
        Guid idCodigoRol, 
        CancellationToken cancellationToken = default)
    {
        var query = from negocio in _contexto.CompaniaNegocios
                    join compania in _contexto.Companias
                        on negocio.IdCompania equals compania.IdCompania
                    where negocio.IdCodigoRol == idCodigoRol && negocio.Activo
                    select new { Negocio = negocio, Compania = compania };

        var resultados = await query.ToListAsync(cancellationToken);
        
        return resultados.Select(r => (r.Negocio, r.Compania)).ToList();
    }

    public async Task<List<(CompaniaNegocio Negocio, Compania Compania)>> ObtenerConFiltrosOpcionalesAsync(
        Guid? idCodigoRol = null,
        int? idAffinity = null,
        CancellationToken cancellationToken = default)
    {
        var query = from negocio in _contexto.CompaniaNegocios
                    join compania in _contexto.Companias
                        on negocio.IdCompania equals compania.IdCompania
                    where negocio.Activo
                    select new { Negocio = negocio, Compania = compania };

        // Aplicar filtro por rol si se proporciona
        if (idCodigoRol.HasValue)
        {
            query = query.Where(x => x.Negocio.IdCodigoRol == idCodigoRol.Value);
        }

        // Aplicar filtro por Affinity si se proporciona
        if (idAffinity.HasValue)
        {
            query = query.Where(x => x.Negocio.IdAffinity == idAffinity.Value);
        }

        var resultados = await query.ToListAsync(cancellationToken);
        
        return resultados.Select(r => (r.Negocio, r.Compania)).ToList();
    }

    public async Task<CompaniaNegocio?> ObtenerPorCompaniaYRolAsync(Guid idCompania, Guid idCodigoRol, CancellationToken cancellationToken = default)
    {
        return await _contexto.CompaniaNegocios
            .FirstOrDefaultAsync(
                cn => cn.IdCompania == idCompania 
                    && cn.IdCodigoRol == idCodigoRol 
                    && cn.IdCompaniaRelacionada == null, 
                cancellationToken);
    }

    public async Task<CompaniaNegocio?> ObtenerPorCompaniaRelacionadaYRolAsync(
        Guid idCompania, 
        Guid idCompaniaRelacionada, 
        Guid idCodigoRol, 
        CancellationToken cancellationToken = default)
    {
        return await _contexto.CompaniaNegocios
            .FirstOrDefaultAsync(
                cn => cn.IdCompania == idCompania 
                    && cn.IdCompaniaRelacionada == idCompaniaRelacionada 
                    && cn.IdCodigoRol == idCodigoRol, 
                cancellationToken);
    }

    public async Task<List<CompaniaNegocio>> ObtenerActivasAsync(CancellationToken cancellationToken = default)
    {
        return await _contexto.CompaniaNegocios
            .Where(cn => cn.Activo)
            .ToListAsync(cancellationToken);
    }

    public async Task AgregarAsync(CompaniaNegocio companiaNegocio, CancellationToken cancellationToken = default)
    {
        await _contexto.CompaniaNegocios.AddAsync(companiaNegocio, cancellationToken);
    }

    public Task ActualizarAsync(CompaniaNegocio companiaNegocio, CancellationToken cancellationToken = default)
    {
        _contexto.CompaniaNegocios.Update(companiaNegocio);
        return Task.CompletedTask;
    }

    public Task EliminarAsync(CompaniaNegocio companiaNegocio, CancellationToken cancellationToken = default)
    {
        _contexto.CompaniaNegocios.Remove(companiaNegocio);
        return Task.CompletedTask;
    }

    public async Task<bool> ExisteAsync(Guid idCompania, Guid idCodigoRol, Guid? idCompaniaRelacionada = null, CancellationToken cancellationToken = default)
    {
        var query = _contexto.CompaniaNegocios
            .Where(cn => cn.IdCompania == idCompania && cn.IdCodigoRol == idCodigoRol);

        if (idCompaniaRelacionada.HasValue)
        {
            query = query.Where(cn => cn.IdCompaniaRelacionada == idCompaniaRelacionada.Value);
        }
        else
        {
            query = query.Where(cn => cn.IdCompaniaRelacionada == null);
        }

        return await query.AnyAsync(cancellationToken);
    }

    public async Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        return await _contexto.SaveChangesAsync(cancellationToken);
    }
}
