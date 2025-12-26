using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaludSa.Perfil.Core.Aplicacion.Contratos;
using SaludSa.Perfil.Core.Dominio.Entidades;
using SaludSa.Perfil.Core.Puertos;
using SaludSa.Perfil.Infraestructura.Persistencia;
using PerfilEntidad = SaludSa.Perfil.Core.Dominio.Entidades.Perfil;

namespace SaludSa.Perfil.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Perfil
/// </summary>
public class RepositorioPerfil : IRepositorioPerfil
{
    private readonly PerfilContextoDb _contexto;
    private readonly ILogger<RepositorioPerfil> _logger;

    public RepositorioPerfil(
        PerfilContextoDb contexto,
        ILogger<RepositorioPerfil> logger)
    {
        _contexto = contexto ?? throw new ArgumentNullException(nameof(contexto));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<(List<PerfilItemDto> datos, int totalRegistros)> ConsultarPerfilesAsync(
        Guid? idCompania = null,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Consultando perfiles - IdCompania: {IdCompania}, Pagina: {Pagina}, Tamaño: {TamanoPagina}",
                idCompania, pagina, tamanoPagina);

            // Construir consulta base
            var query = _contexto.Perfiles
                .AsQueryable();

            // Aplicar filtro por compañía si se proporciona
            if (idCompania.HasValue)
            {
                query = query.Where(p => p.IdCompania == idCompania.Value);
            }

            // Contar total antes de paginación
            var totalRegistros = await query.CountAsync(cancellationToken);

            // Aplicar ordenamiento y paginación si se proporciona
            if (pagina.HasValue && tamanoPagina.HasValue)
            {
                query = query
                    .OrderBy(p => p.CodigoPerfil)
                    .Skip((pagina.Value - 1) * tamanoPagina.Value)
                    .Take(tamanoPagina.Value);
            }
            else
            {
                // Sin paginación, solo ordenar
                query = query.OrderBy(p => p.CodigoPerfil);
            }

            // Ejecutar consulta y mapear a DTO
            var resultados = await query
                .Select(p => new PerfilItemDto(
                    IdPerfil: p.IdPerfil,
                    CodigoPerfil: p.CodigoPerfil,
                    NombrePerfil: p.NombrePerfil,
                    Activo: p.Activo,
                    IdCompania: p.IdCompania
                ))
                .ToListAsync(cancellationToken);

            _logger.LogInformation(
                "Consulta completada. Registros encontrados: {Total}, Registros retornados: {Retornados}",
                totalRegistros, resultados.Count);

            return (resultados, totalRegistros);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar perfiles: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<List<PerfilItemDto>> ConsultarTodosLosPerfilesAsync(
        Guid? idCompania = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Consultando todos los perfiles sin paginación - IdCompania: {IdCompania}", idCompania);

            var query = _contexto.Perfiles
                .AsQueryable();

            // Aplicar filtro por compañía si se proporciona
            if (idCompania.HasValue)
            {
                query = query.Where(p => p.IdCompania == idCompania.Value);
            }

            var resultados = await query
                .OrderBy(p => p.CodigoPerfil)
                .Select(p => new PerfilItemDto(
                    IdPerfil: p.IdPerfil,
                    CodigoPerfil: p.CodigoPerfil,
                    NombrePerfil: p.NombrePerfil,
                    Activo: p.Activo,
                    IdCompania: p.IdCompania
                ))
                .ToListAsync(cancellationToken);

            _logger.LogInformation("Consulta completada. Total registros: {Total}", resultados.Count);

            return resultados;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar todos los perfiles: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<PerfilEntidad?> ObtenerPorIdConComponentesAsync(
        Guid idPerfil,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Obteniendo perfil por ID con componentes: {IdPerfil}", idPerfil);

            var perfil = await _contexto.Perfiles
                .Include(p => p.PerfilComponentesUI.Where(pc => pc.Activo))
                .FirstOrDefaultAsync(p => p.IdPerfil == idPerfil, cancellationToken);

            if (perfil != null)
            {
                _logger.LogInformation(
                    "Perfil encontrado: {CodigoPerfil} con {Count} componentes activos",
                    perfil.CodigoPerfil,
                    perfil.PerfilComponentesUI.Count);
            }
            else
            {
                _logger.LogWarning("Perfil no encontrado: {IdPerfil}", idPerfil);
            }

            return perfil;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener perfil por ID: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<bool> ExisteCodigoAsync(
        string codigoPerfil,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Verificando existencia de código de perfil: {CodigoPerfil}", codigoPerfil);
            
            var existe = await _contexto.Perfiles
                .AnyAsync(p => p.CodigoPerfil == codigoPerfil, cancellationToken);
            
            _logger.LogInformation("Código {CodigoPerfil} existe: {Existe}", codigoPerfil, existe);
            
            return existe;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al verificar código de perfil: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<PerfilEntidad> CrearAsync(
        PerfilEntidad perfil,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Creando perfil: {CodigoPerfil} con {Count} componentes",
                perfil.CodigoPerfil,
                perfil.PerfilComponentesUI.Count);
            
            await _contexto.Perfiles.AddAsync(perfil, cancellationToken);
            await _contexto.SaveChangesAsync(cancellationToken);
            
            _logger.LogInformation(
                "Perfil creado exitosamente: {CodigoPerfil} con ID {IdPerfil}",
                perfil.CodigoPerfil,
                perfil.IdPerfil);
            
            return perfil;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear perfil: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<PerfilEntidad?> ObtenerPorIdConTodosLosComponentesAsync(
        Guid idPerfil,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Obteniendo perfil por ID con todos los componentes: {IdPerfil}", idPerfil);

            var perfil = await _contexto.Perfiles
                .Include(p => p.PerfilComponentesUI)  // Sin filtro Where, trae todos (activos e inactivos)
                .FirstOrDefaultAsync(p => p.IdPerfil == idPerfil, cancellationToken);

            if (perfil != null)
            {
                _logger.LogInformation(
                    "Perfil encontrado: {CodigoPerfil} con {Count} componentes (activos e inactivos)",
                    perfil.CodigoPerfil,
                    perfil.PerfilComponentesUI.Count);
            }
            else
            {
                _logger.LogWarning("Perfil no encontrado: {IdPerfil}", idPerfil);
            }

            return perfil;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener perfil por ID con todos los componentes: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task<PerfilEntidad> ActualizarAsync(
        PerfilEntidad perfil,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Actualizando perfil: {CodigoPerfil} con {Count} componentes",
                perfil.CodigoPerfil,
                perfil.PerfilComponentesUI.Count);

            _contexto.Perfiles.Update(perfil);
            await _contexto.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Perfil actualizado exitosamente: {CodigoPerfil} con ID {IdPerfil}",
                perfil.CodigoPerfil,
                perfil.IdPerfil);

            return perfil;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al actualizar perfil: {Mensaje}", ex.Message);
            throw;
        }
    }
}

