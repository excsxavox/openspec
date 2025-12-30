using Microsoft.EntityFrameworkCore;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Nucleo.Usuario.Dominio.Repositorios;
using SaludSa.Usuarios.Infraestructura.Persistencia;

namespace SaludSa.Usuarios.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de JerarquiaZona usando Entity Framework Core
/// </summary>
public class JerarquiaZonaRepositorio : IJerarquiaZonaRepositorio
{
    private readonly UsuarioContextoDb _contexto;

    public JerarquiaZonaRepositorio(UsuarioContextoDb contexto)
    {
        _contexto = contexto;
    }

    public async Task<JerarquiaZona?> ObtenerPorIdAsync(Guid idZona, CancellationToken cancellationToken = default)
    {
        return await _contexto.JerarquiaZonas
            .FirstOrDefaultAsync(z => z.IdZona == idZona, cancellationToken);
    }

    public async Task<bool> ExisteYEstaActivaAsync(Guid idZona, CancellationToken cancellationToken = default)
    {
        return await _contexto.JerarquiaZonas
            .AnyAsync(z => z.IdZona == idZona && z.Activo, cancellationToken);
    }
}

