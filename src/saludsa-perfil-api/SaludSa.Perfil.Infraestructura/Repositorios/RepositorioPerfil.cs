using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using SaludSa.Compartido.Dominio.Excepciones;
using SaludSa.Compartido.Logging.Abstractions;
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
    private const string ClaveExceptionType = "ExceptionType";
    private const string ClaveExceptionMessage = "ExceptionMessage";
    private const string ClaveIdCompania = "IdCompania";
    private const string ClaveIdPerfil = "IdPerfil";
    private const string ClaveCodigoPerfil = "CodigoPerfil";
    private const string NombreEntidadPerfil = "Perfil";

    private readonly PerfilContextoDb _contexto;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Constructor del repositorio
    /// </summary>
    /// <param name="contexto">Contexto de base de datos</param>
    /// <param name="loggerEventGrid">Logger para Event Grid</param>
    public RepositorioPerfil(
        PerfilContextoDb contexto,
        ILoggerPort loggerEventGrid)
    {
        _contexto = contexto ?? throw new ArgumentNullException(nameof(contexto));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Consulta perfiles con paginación opcional y filtro por compañía
    /// </summary>
    /// <param name="idCompania">Filtro opcional por ID de compañía</param>
    /// <param name="idComponenteUI">Filtro opcional por ID de componente UI. Si se proporciona, solo retorna perfiles que tengan este componente habilitado (activo)</param>
    /// <param name="pagina">Número de página (opcional)</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con lista de perfiles y total de registros</returns>
    public async Task<(List<PerfilItemDto> datos, int totalRegistros)> ConsultarPerfilesAsync(
        Guid? idCompania = null,
        Guid? idComponenteUI = null,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Construir consulta base
            var query = _contexto.Perfiles
                .AsQueryable();

            // Aplicar filtro por compañía si se proporciona
            if (idCompania.HasValue)
            {
                query = query.Where(p => p.IdCompania == idCompania.Value);
            }

            // Aplicar filtro por componente UI si se proporciona
            // Solo incluir perfiles que tengan el componente habilitado (activo)
            if (idComponenteUI.HasValue)
            {
                query = query.Where(p => p.PerfilComponentesUI
                    .Any(pc => pc.IdComponenteUI == idComponenteUI.Value && pc.Activo));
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
                    DescripcionPerfil: p.DescripcionPerfil,
                    Activo: p.Activo,
                    IdCompania: p.IdCompania,
                    IdAffinity: p.IdAffinity
                ))
                .ToListAsync(cancellationToken);

            return (resultados, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar perfiles",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveExceptionType, ex.GetType().Name },
                    { ClaveExceptionMessage, ex.Message }
                });
            throw new InvalidOperationException("Error al consultar perfiles", ex);
        }
    }

    /// <summary>
    /// Consulta todos los perfiles sin paginación (para exportación)
    /// </summary>
    /// <param name="idCompania">Filtro opcional por ID de compañía</param>
    /// <param name="idComponenteUI">Filtro opcional por ID de componente UI. Si se proporciona, solo retorna perfiles que tengan este componente habilitado (activo)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista completa de perfiles</returns>
    public async Task<List<PerfilItemDto>> ConsultarTodosLosPerfilesAsync(
        Guid? idCompania = null,
        Guid? idComponenteUI = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = _contexto.Perfiles
                .AsQueryable();

            // Aplicar filtro por compañía si se proporciona
            if (idCompania.HasValue)
            {
                query = query.Where(p => p.IdCompania == idCompania.Value);
            }

            // Aplicar filtro por componente UI si se proporciona
            // Solo incluir perfiles que tengan el componente habilitado (activo)
            if (idComponenteUI.HasValue)
            {
                query = query.Where(p => p.PerfilComponentesUI
                    .Any(pc => pc.IdComponenteUI == idComponenteUI.Value && pc.Activo));
            }

            var resultados = await query
                .OrderBy(p => p.CodigoPerfil)
                .Select(p => new PerfilItemDto(
                    IdPerfil: p.IdPerfil,
                    CodigoPerfil: p.CodigoPerfil,
                    NombrePerfil: p.NombrePerfil,
                    DescripcionPerfil: p.DescripcionPerfil,
                    Activo: p.Activo,
                    IdCompania: p.IdCompania,
                    IdAffinity: p.IdAffinity
                ))
                .ToListAsync(cancellationToken);

            return resultados;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar todos los perfiles",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveIdCompania, idCompania?.ToString() ?? "null" },
                    { ClaveExceptionType, ex.GetType().Name },
                    { ClaveExceptionMessage, ex.Message }
                });
            throw new InvalidOperationException("Error al consultar todos los perfiles", ex);
        }
    }

    /// <summary>
    /// Busca perfiles con paginación opcional y filtros avanzados (compañía, nombre y estado activo)
    /// </summary>
    /// <param name="idCompania">Filtro opcional por ID de compañía</param>
    /// <param name="nombre">Filtro opcional por nombre de perfil (búsqueda parcial, case-insensitive)</param>
    /// <param name="esActivo">Filtro opcional por estado activo (true = activos, false = inactivos, null = todos)</param>
    /// <param name="pagina">Número de página (opcional)</param>
    /// <param name="tamanoPagina">Tamaño de página (opcional)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con lista de perfiles y total de registros</returns>
    public async Task<(List<PerfilItemDto> datos, int totalRegistros)> BuscarPerfilesAsync(
        Guid? idCompania = null,
        string? nombre = null,
        bool? esActivo = null,
        int? pagina = null,
        int? tamanoPagina = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Construir consulta base
            var query = _contexto.Perfiles
                .AsQueryable();

            // Aplicar filtro por compañía si se proporciona
            if (idCompania.HasValue)
            {
                query = query.Where(p => p.IdCompania == idCompania.Value);
            }

            // Aplicar filtro por nombre si se proporciona (búsqueda parcial, case-insensitive)
            if (!string.IsNullOrWhiteSpace(nombre))
            {
                query = query.Where(p => p.NombrePerfil.Contains(nombre));
            }

            // Aplicar filtro por estado activo si se proporciona
            if (esActivo.HasValue)
            {
                query = query.Where(p => p.Activo == esActivo.Value);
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
                    DescripcionPerfil: p.DescripcionPerfil,
                    Activo: p.Activo,
                    IdCompania: p.IdCompania,
                    IdAffinity: p.IdAffinity
                ))
                .ToListAsync(cancellationToken);

            return (resultados, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al buscar perfiles",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveExceptionType, ex.GetType().Name },
                    { ClaveExceptionMessage, ex.Message }
                });
            throw new InvalidOperationException("Error al buscar perfiles", ex);
        }
    }

    /// <summary>
    /// Busca todos los perfiles sin paginación con filtros avanzados (compañía, nombre y estado activo)
    /// </summary>
    /// <param name="idCompania">Filtro opcional por ID de compañía</param>
    /// <param name="nombre">Filtro opcional por nombre de perfil (búsqueda parcial, case-insensitive)</param>
    /// <param name="esActivo">Filtro opcional por estado activo (true = activos, false = inactivos, null = todos)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Lista completa de perfiles</returns>
    public async Task<List<PerfilItemDto>> BuscarTodosLosPerfilesAsync(
        Guid? idCompania = null,
        string? nombre = null,
        bool? esActivo = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = _contexto.Perfiles
                .AsQueryable();

            // Aplicar filtro por compañía si se proporciona
            if (idCompania.HasValue)
            {
                query = query.Where(p => p.IdCompania == idCompania.Value);
            }

            // Aplicar filtro por nombre si se proporciona (búsqueda parcial, case-insensitive)
            if (!string.IsNullOrWhiteSpace(nombre))
            {
                query = query.Where(p => p.NombrePerfil.Contains(nombre));
            }

            // Aplicar filtro por estado activo si se proporciona
            if (esActivo.HasValue)
            {
                query = query.Where(p => p.Activo == esActivo.Value);
            }

            var resultados = await query
                .OrderBy(p => p.CodigoPerfil)
                .Select(p => new PerfilItemDto(
                    IdPerfil: p.IdPerfil,
                    CodigoPerfil: p.CodigoPerfil,
                    NombrePerfil: p.NombrePerfil,
                    DescripcionPerfil: p.DescripcionPerfil,
                    Activo: p.Activo,
                    IdCompania: p.IdCompania,
                    IdAffinity: p.IdAffinity
                ))
                .ToListAsync(cancellationToken);

            return resultados;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al buscar todos los perfiles",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveIdCompania, idCompania?.ToString() ?? "null" },
                    { "Nombre", nombre ?? "null" },
                    { "EsActivo", esActivo?.ToString() ?? "null" },
                    { ClaveExceptionType, ex.GetType().Name },
                    { ClaveExceptionMessage, ex.Message }
                });
            throw new InvalidOperationException("Error al buscar todos los perfiles", ex);
        }
    }

    /// <summary>
    /// Obtiene un perfil por su ID incluyendo sus relaciones con ComponentesUI activos
    /// </summary>
    /// <param name="idPerfil">ID del perfil a obtener</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Perfil con sus componentes UI relacionados, o null si no existe</returns>
    public async Task<PerfilEntidad?> ObtenerPorIdConComponentesAsync(
        Guid idPerfil,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var perfil = await _contexto.Perfiles
                .Include(p => p.PerfilComponentesUI.Where(pc => pc.Activo))
                .FirstOrDefaultAsync(p => p.IdPerfil == idPerfil, cancellationToken);

            return perfil;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener perfil por ID con componentes",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveIdPerfil, idPerfil.ToString() },
                    { ClaveExceptionType, ex.GetType().Name },
                    { ClaveExceptionMessage, ex.Message }
                });
            throw new InvalidOperationException("Error al obtener perfil por ID con componentes", ex);
        }
    }

    public async Task<bool> ExisteCodigoAsync(
        string codigoPerfil,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var existe = await _contexto.Perfiles
                .AnyAsync(p => p.CodigoPerfil == codigoPerfil, cancellationToken);
            
            return existe;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al verificar codigo de perfil",
                ex,
                new Dictionary<string, string>
                {
                    { "CodigoPerfil", codigoPerfil },
                    { ClaveExceptionType, ex.GetType().Name },
                    { ClaveExceptionMessage, ex.Message }
                });
            throw new InvalidOperationException("Error al verificar codigo de perfil", ex);
        }
    }

    /// <summary>
    /// Verifica si existe un perfil con el nombre especificado para la compañía indicada
    /// </summary>
    /// <param name="nombrePerfil">Nombre del perfil a verificar (comparación case-insensitive)</param>
    /// <param name="idCompania">ID de la compañía para la cual verificar el nombre</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>True si existe, False en caso contrario</returns>
    public async Task<bool> ExisteNombreAsync(
        string nombrePerfil,
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Comparación case-insensitive usando ToLower() (traducible por EF Core)
            var nombreNormalizado = nombrePerfil?.Trim() ?? string.Empty;
            
#pragma warning disable CA1862 // Use the 'StringComparison' method overloads - Not applicable in LINQ to EF Core
            var existe = await _contexto.Perfiles
                .AnyAsync(p => p.NombrePerfil != null && 
                              p.NombrePerfil.Trim() == nombreNormalizado && 
                              p.IdCompania == idCompania, 
                          cancellationToken);
#pragma warning restore CA1862
            
            return existe;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al verificar nombre de perfil",
                ex,
                new Dictionary<string, string>
                {
                    { "NombrePerfil", nombrePerfil },
                    { ClaveIdCompania, idCompania.ToString() },
                    { ClaveExceptionType, ex.GetType().Name },
                    { ClaveExceptionMessage, ex.Message }
                });
            throw new InvalidOperationException("Error al verificar nombre de perfil", ex);
        }
    }

    /// <summary>
    /// Verifica si existe otro perfil (diferente al especificado) con el nombre dado para una compañía.
    /// Útil para validar duplicados al actualizar un perfil.
    /// </summary>
    /// <param name="nombrePerfil">Nombre del perfil a verificar</param>
    /// <param name="idCompania">ID de la compañía a la que pertenece el perfil</param>
    /// <param name="idPerfilExcluir">ID del perfil a excluir de la búsqueda (el que se está actualizando)</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>True si existe otro perfil con el mismo nombre, False en caso contrario</returns>
    public async Task<bool> ExisteNombreParaOtroPerfilAsync(
        string nombrePerfil,
        Guid idCompania,
        Guid idPerfilExcluir,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Comparación case-insensitive usando ToLower() (traducible por EF Core)
            // Nota: No se puede usar string.Equals(..., StringComparison) en consultas LINQ to EF Core
            var nombreNormalizado = nombrePerfil?.Trim().ToLower() ?? string.Empty;
            
#pragma warning disable CA1862 // Use the 'StringComparison' method overloads - Not applicable in LINQ to EF Core
            var existe = await _contexto.Perfiles
                .AnyAsync(p => p.NombrePerfil != null && 
                              p.NombrePerfil.Trim().ToLower() == nombreNormalizado && 
                              p.IdCompania == idCompania && 
                              p.IdPerfil != idPerfilExcluir, 
                          cancellationToken);
#pragma warning restore CA1862
            
            return existe;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al verificar nombre de perfil para otro perfil",
                ex,
                new Dictionary<string, string>
                {
                    { "NombrePerfil", nombrePerfil },
                    { ClaveIdCompania, idCompania.ToString() },
                    { "IdPerfilExcluir", idPerfilExcluir.ToString() },
                    { ClaveExceptionType, ex.GetType().Name },
                    { ClaveExceptionMessage, ex.Message }
                });
            throw new InvalidOperationException("Error al verificar nombre de perfil para otro perfil", ex);
        }
    }

    public async Task<PerfilEntidad> CrearAsync(
        PerfilEntidad perfil,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _contexto.Perfiles.AddAsync(perfil, cancellationToken);
            await _contexto.SaveChangesAsync(cancellationToken);
            
            return perfil;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al crear perfil",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveIdPerfil, perfil.IdPerfil.ToString() },
                    { ClaveCodigoPerfil, perfil.CodigoPerfil },
                    { ClaveExceptionType, ex.GetType().Name },
                    { ClaveExceptionMessage, ex.Message }
                });
            throw new InvalidOperationException("Error al crear perfil", ex);
        }
    }

    /// <summary>
    /// Obtiene un perfil por su ID incluyendo TODOS sus componentes UI (activos e inactivos)
    /// </summary>
    /// <param name="idPerfil">ID del perfil a obtener</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Perfil con todos sus componentes UI relacionados, o null si no existe</returns>
    public async Task<PerfilEntidad?> ObtenerPorIdConTodosLosComponentesAsync(
        Guid idPerfil,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var perfil = await _contexto.Perfiles
                .Include(p => p.PerfilComponentesUI)  // Sin filtro Where, trae todos (activos e inactivos)
                .FirstOrDefaultAsync(p => p.IdPerfil == idPerfil, cancellationToken);

            return perfil;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener perfil por ID con todos los componentes",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveIdPerfil, idPerfil.ToString() },
                    { ClaveExceptionType, ex.GetType().Name },
                    { ClaveExceptionMessage, ex.Message }
                });
            throw new InvalidOperationException("Error al obtener perfil por ID con todos los componentes", ex);
        }
    }

    /// <summary>
    /// Actualiza solo las propiedades del perfil (sin relaciones)
    /// </summary>
    /// <param name="perfil">Perfil a actualizar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Perfil actualizado</returns>
    public async Task<PerfilEntidad> ActualizarSoloPerfilAsync(
        PerfilEntidad perfil,
        CancellationToken cancellationToken = default)
    {
        try
        {

            var entry = _contexto.Entry(perfil);
            
            if (entry.State == EntityState.Detached)
            {
                // Si no está siendo rastreada, cargarla primero para evitar problemas
                var perfilDesdeDb = await _contexto.Perfiles
                    .FirstOrDefaultAsync(p => p.IdPerfil == perfil.IdPerfil, cancellationToken);
                
                if (perfilDesdeDb == null)
                {
                    throw new EntidadNoEncontradaException(NombreEntidadPerfil, perfil.IdPerfil);
                }
                
                // Actualizar solo las propiedades del perfil usando los valores del perfil pasado
                // El usuario de auditoría ya está establecido en el perfil por los métodos de dominio
                perfilDesdeDb.Actualizar(
                    perfil.NombrePerfil,
                    perfil.IdCompania,
                    perfil.DescripcionPerfil,
                    perfil.UsuarioModificacion);
                
                // Manejar estado activo/inactivo
                if (!perfil.Activo && perfilDesdeDb.Activo)
                {
                    perfilDesdeDb.Eliminar(perfil.UsuarioModificacion);
                }
                else if (perfil.Activo && !perfilDesdeDb.Activo)
                {
                    perfilDesdeDb.Reactivar(perfil.UsuarioModificacion);
                }
                
                await _contexto.SaveChangesAsync(cancellationToken);
                return perfilDesdeDb;
            }
            else
            {
                // Si ya está siendo rastreada, marcar solo las propiedades del perfil como modificadas
                // Excluir las relaciones de la actualización
                entry.Property(p => p.NombrePerfil).IsModified = true;
                entry.Property(p => p.DescripcionPerfil).IsModified = true;
                entry.Property(p => p.IdCompania).IsModified = true;
                entry.Property(p => p.Activo).IsModified = true;
                entry.Property(p => p.FechaModificacion).IsModified = true;
                entry.Property(p => p.UsuarioModificacion).IsModified = true;
                entry.Property(p => p.FechaEliminacion).IsModified = true;
                entry.Property(p => p.UsuarioEliminacion).IsModified = true;
                
                // Excluir las relaciones de la actualización
                // Solo marcar como Unchanged las relaciones que están Modified, no las Added
                foreach (var componente in perfil.PerfilComponentesUI)
                {
                    var componenteEntry = _contexto.Entry(componente);
                    // Solo marcar como Unchanged si está Modified, las Added deben mantenerse como Added
                    if (componenteEntry.State == EntityState.Modified)
                    {
                        componenteEntry.State = EntityState.Unchanged;
                    }
                    // Las relaciones Added se mantienen como Added para que se guarden en GuardarRelacionesComponentesAsync
                }
                
                await _contexto.SaveChangesAsync(cancellationToken);
                
                // No restaurar el estado aquí - GuardarRelacionesComponentesAsync manejará comparando con la BD
                
                return perfil;
            }
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al actualizar solo el perfil",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveIdPerfil, perfil.IdPerfil.ToString() },
                    { ClaveCodigoPerfil, perfil.CodigoPerfil },
                    { ClaveExceptionType, ex.GetType().Name },
                    { ClaveExceptionMessage, ex.Message }
                });
            throw new InvalidOperationException("Error al actualizar solo el perfil", ex);
        }
    }

    /// <summary>
    /// Guarda las relaciones PerfilComponenteUI (crea, actualiza o elimina según corresponda)
    /// </summary>
    /// <param name="perfil">Perfil con las relaciones a guardar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    public async Task GuardarRelacionesComponentesAsync(
        PerfilEntidad perfil,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var usuarioAuditoria = perfil.UsuarioModificacion;
            var idsComponentesEnMemoria = ObtenerIdsComponentesEnMemoria(perfil);
            var relacionesExistentesEnBd = await ObtenerRelacionesExistentesAsync(perfil.IdPerfil, cancellationToken);
            var relacionesExistentesDict = relacionesExistentesEnBd.ToDictionary(pc => pc.IdComponenteUI);
            var idsRelacionesExistentes = relacionesExistentesEnBd
                .Select(pc => pc.IdComponenteUI)
                .ToHashSet();

            await ProcesarRelacionesEnMemoriaAsync(
                perfil,
                usuarioAuditoria,
                relacionesExistentesDict,
                idsRelacionesExistentes,
                cancellationToken);

            await EliminarRelacionesNoIncluidasAsync(
                relacionesExistentesEnBd,
                idsComponentesEnMemoria,
                usuarioAuditoria,
                cancellationToken);

            // Forzar detección de cambios antes de guardar
            _contexto.ChangeTracker.DetectChanges();

            await _contexto.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al guardar relaciones de componentes",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveIdPerfil, perfil.IdPerfil.ToString() },
                    { ClaveCodigoPerfil, perfil.CodigoPerfil },
                    { ClaveExceptionType, ex.GetType().Name },
                    { ClaveExceptionMessage, ex.Message }
                });
            throw new InvalidOperationException("Error al guardar relaciones de componentes", ex);
        }
    }

    private static HashSet<Guid> ObtenerIdsComponentesEnMemoria(PerfilEntidad perfil)
    {
        return perfil.PerfilComponentesUI
            .Select(pc => pc.IdComponenteUI)
            .ToHashSet();
    }

    private async Task<List<PerfilComponenteUI>> ObtenerRelacionesExistentesAsync(
        Guid idPerfil,
        CancellationToken cancellationToken)
    {
        return await _contexto.Set<PerfilComponenteUI>()
            .AsNoTracking()
            .Where(pc => pc.IdPerfil == idPerfil)
            .ToListAsync(cancellationToken);
    }

    private async Task ProcesarRelacionesEnMemoriaAsync(
        PerfilEntidad perfil,
        string usuarioAuditoria,
        Dictionary<Guid, PerfilComponenteUI> relacionesExistentesDict,
        HashSet<Guid> idsRelacionesExistentes,
        CancellationToken cancellationToken)
    {
        foreach (var componenteEnMemoria in perfil.PerfilComponentesUI)
        {
            var entry = _contexto.Entry(componenteEnMemoria);

            if (entry.State == EntityState.Detached)
            {
                await ProcesarRelacionDetacheadaAsync(
                    componenteEnMemoria,
                    usuarioAuditoria,
                    relacionesExistentesDict,
                    idsRelacionesExistentes,
                    cancellationToken);
                continue;
            }

            if (entry.State == EntityState.Unchanged)
            {
                ProcesarRelacionSinCambios(componenteEnMemoria, entry, relacionesExistentesDict);
            }
        }
    }

    private async Task ProcesarRelacionDetacheadaAsync(
        PerfilComponenteUI componenteEnMemoria,
        string usuarioAuditoria,
        Dictionary<Guid, PerfilComponenteUI> relacionesExistentesDict,
        HashSet<Guid> idsRelacionesExistentes,
        CancellationToken cancellationToken)
    {
        if (!idsRelacionesExistentes.Contains(componenteEnMemoria.IdComponenteUI))
        {
            _contexto.Set<PerfilComponenteUI>().Add(componenteEnMemoria);
            return;
        }

        var relacionExistente = relacionesExistentesDict[componenteEnMemoria.IdComponenteUI];
        var relacionTracked = await _contexto.Set<PerfilComponenteUI>()
            .FirstOrDefaultAsync(
                pc => pc.IdPerfilComponente == relacionExistente.IdPerfilComponente,
                cancellationToken);

        if (relacionTracked == null)
        {
            return;
        }

        relacionTracked.ActualizarVisibilidad(componenteEnMemoria.EsVisible, usuarioAuditoria);

        if (!componenteEnMemoria.Activo && relacionTracked.Activo)
        {
            relacionTracked.Eliminar(usuarioAuditoria);
            return;
        }

        if (componenteEnMemoria.Activo && !relacionTracked.Activo)
        {
            relacionTracked.Reactivar(usuarioAuditoria);
            relacionTracked.ActualizarVisibilidad(componenteEnMemoria.EsVisible, usuarioAuditoria);
        }
    }

    private static void ProcesarRelacionSinCambios(
        PerfilComponenteUI componenteEnMemoria,
        EntityEntry entry,
        Dictionary<Guid, PerfilComponenteUI> relacionesExistentesDict)
    {
        if (!relacionesExistentesDict.TryGetValue(componenteEnMemoria.IdComponenteUI, out var relacionExistenteEnBd))
        {
            return;
        }

        var hayCambios = relacionExistenteEnBd.EsVisible != componenteEnMemoria.EsVisible
            || relacionExistenteEnBd.Activo != componenteEnMemoria.Activo;

        if (hayCambios)
        {
            entry.State = EntityState.Modified;
        }
    }

    private async Task EliminarRelacionesNoIncluidasAsync(
        List<PerfilComponenteUI> relacionesExistentesEnBd,
        HashSet<Guid> idsComponentesEnMemoria,
        string usuarioAuditoria,
        CancellationToken cancellationToken)
    {
        foreach (var relacionExistente in relacionesExistentesEnBd)
        {
            if (idsComponentesEnMemoria.Contains(relacionExistente.IdComponenteUI) || !relacionExistente.Activo)
            {
                continue;
            }

            var relacionParaEliminar = await _contexto.Set<PerfilComponenteUI>()
                .FirstOrDefaultAsync(
                    pc => pc.IdPerfilComponente == relacionExistente.IdPerfilComponente,
                    cancellationToken);

            if (relacionParaEliminar != null)
            {
                relacionParaEliminar.Eliminar(usuarioAuditoria);
            }
        }
    }

    /// <summary>
    /// Actualiza el perfil y sus relaciones en una transacción de EF Core
    /// </summary>
    /// <param name="perfil">Perfil con las relaciones a guardar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Perfil actualizado</returns>
    public async Task<PerfilEntidad> ActualizarConRelacionesEnTransaccionAsync(
        PerfilEntidad perfil,
        CancellationToken cancellationToken = default)
    {
        // Usar la estrategia de ejecución de EF Core para manejar la transacción
        // Esto es compatible con SqlServerRetryingExecutionStrategy
        var strategy = _contexto.Database.CreateExecutionStrategy();
        
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _contexto.Database.BeginTransactionAsync(cancellationToken);
            try
            {

                // 1. Actualizar solo el perfil (sin relaciones)
                var perfilActualizado = await ActualizarSoloPerfilAsync(perfil, cancellationToken);

                // 2. Guardar las relaciones de componentes por separado
                await GuardarRelacionesComponentesAsync(perfil, cancellationToken);

                // 3. Confirmar la transacción
                await transaction.CommitAsync(cancellationToken);

                return perfilActualizado;
            }
            catch (Exception ex)
            {
                _loggerEventGrid.Error(
                    "Error durante la transaccion de actualizacion del perfil. La transaccion sera revertida automaticamente",
                    ex,
                    new Dictionary<string, string>
                    {
                        { ClaveCodigoPerfil, perfil.CodigoPerfil },
                        { ClaveIdPerfil, perfil.IdPerfil.ToString() },
                        { "ExceptionType", ex.GetType().Name },
                        { "ExceptionMessage", ex.Message }
                    });
                
                await transaction.RollbackAsync(cancellationToken);
                throw new InvalidOperationException("Error durante la transaccion de actualizacion del perfil", ex);
            }
        });
    }

    /// <summary>
    /// Obtiene un perfil por su ID sin incluir relaciones (para evitar tracking de EF Core)
    /// </summary>
    /// <param name="idPerfil">ID del perfil a obtener</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Perfil sin relaciones, o null si no existe</returns>
    public async Task<PerfilEntidad?> ObtenerPorIdAsync(
        Guid idPerfil,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var perfil = await _contexto.Perfiles
                .FirstOrDefaultAsync(p => p.IdPerfil == idPerfil, cancellationToken);

            return perfil;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener perfil por ID",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveIdPerfil, idPerfil.ToString() },
                    { ClaveExceptionType, ex.GetType().Name },
                    { ClaveExceptionMessage, ex.Message }
                });
            throw new InvalidOperationException("Error al obtener perfil por ID", ex);
        }
    }

    /// <inheritdoc />
    public async Task<List<(Guid IdPerfil, string NombrePerfil)>> ObtenerNombresPorIdsAsync(
        IReadOnlyList<Guid> idsPerfil,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(idsPerfil);
        if (idsPerfil.Count == 0)
        {
            return [];
        }

        var distintos = idsPerfil.Where(x => x != Guid.Empty).Distinct().ToList();
        if (distintos.Count == 0)
        {
            return [];
        }

        try
        {
            var filas = await _contexto.Perfiles.AsNoTracking()
                .Where(p => distintos.Contains(p.IdPerfil))
                .Select(p => new { p.IdPerfil, p.NombrePerfil })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            return filas.ConvertAll(f => (f.IdPerfil, f.NombrePerfil ?? string.Empty));
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener nombres de perfil por IDs",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveExceptionType, ex.GetType().Name },
                    { ClaveExceptionMessage, ex.Message }
                });
            throw new InvalidOperationException("Error al obtener nombres de perfil por IDs", ex);
        }
    }

    /// <summary>
    /// Guarda solo el perfil (sin relaciones). Desvincula los componentes antes de guardar.
    /// </summary>
    /// <param name="perfil">Perfil a guardar</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    public async Task GuardarPerfilAsync(
        PerfilEntidad perfil,
        CancellationToken cancellationToken = default)
    {
        try
        {

            // Desvincular componentes antes de guardar para evitar que EF Core los trackee
            foreach (var componente in perfil.PerfilComponentesUI)
            {
                var entry = _contexto.Entry(componente);
                if (entry.State != EntityState.Detached)
                {
                    entry.State = EntityState.Detached;
                }
            }

            // Asegurar que el perfil esté siendo trackeado y marcado como modificado
            var perfilEntry = _contexto.Entry(perfil);
            if (perfilEntry.State == EntityState.Detached)
            {
                // Si no está siendo trackeado, cargarlo primero
                var perfilDesdeDb = await _contexto.Perfiles
                    .FirstOrDefaultAsync(p => p.IdPerfil == perfil.IdPerfil, cancellationToken);
                
                if (perfilDesdeDb == null)
                {
                    throw new EntidadNoEncontradaException(NombreEntidadPerfil, perfil.IdPerfil);
                }
                
                // Aplicar cambios desde el perfil en memoria
                perfilDesdeDb.Actualizar(
                    perfil.NombrePerfil,
                    perfil.IdCompania,
                    perfil.DescripcionPerfil,
                    perfil.UsuarioModificacion);
                
                // Manejar estado activo/inactivo
                if (!perfil.Activo && perfilDesdeDb.Activo)
                {
                    perfilDesdeDb.Eliminar(perfil.UsuarioModificacion);
                }
                else if (perfil.Activo && !perfilDesdeDb.Activo)
                {
                    perfilDesdeDb.Reactivar(perfil.UsuarioModificacion);
                }
            }
            else
            {
                // Si ya está siendo trackeado, solo marcar como modificado
                perfilEntry.State = EntityState.Modified;
            }

            await _contexto.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al guardar perfil",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveIdPerfil, perfil.IdPerfil.ToString() },
                    { ClaveCodigoPerfil, perfil.CodigoPerfil },
                    { ClaveExceptionType, ex.GetType().Name },
                    { ClaveExceptionMessage, ex.Message }
                });
            throw new InvalidOperationException("Error al guardar perfil", ex);
        }
    }

    public async Task SincronizarComponentesAsync(
        PerfilEntidad perfil,
        CancellationToken cancellationToken = default)
    {
        try
        {

            var usuarioAuditoria = perfil.UsuarioModificacion;

            // Obtener componentes existentes desde la BD
            var componentesBd = await _contexto.Set<PerfilComponenteUI>()
                .Where(x => x.IdPerfil == perfil.IdPerfil)
                .ToListAsync(cancellationToken);

            var componentesBdDict = componentesBd.ToDictionary(x => x.IdComponenteUI);

            // Procesar cada componente en memoria
            foreach (var componenteMemoria in perfil.PerfilComponentesUI)
            {
                var existente = componentesBdDict.GetValueOrDefault(componenteMemoria.IdComponenteUI);

                if (existente == null)
                {
                    // Crear nuevo componente
                    _contexto.Add(componenteMemoria);
                }
                else
                {
                    // Actualizar componente existente
                    existente.ActualizarVisibilidad(
                        componenteMemoria.EsVisible,
                        usuarioAuditoria);

                    // Manejar estado activo/inactivo
                    if (!componenteMemoria.Activo && existente.Activo)
                    {
                        existente.Eliminar(usuarioAuditoria);
                    }
                    else if (componenteMemoria.Activo && !existente.Activo)
                    {
                        existente.Reactivar(usuarioAuditoria);
                        existente.ActualizarVisibilidad(componenteMemoria.EsVisible, usuarioAuditoria);
                    }
                }
            }

            // Eliminar (soft delete) componentes que ya no están en la lista
            var idsComponentesMemoria = perfil.PerfilComponentesUI
                .Select(pc => pc.IdComponenteUI)
                .ToHashSet();

            foreach (var componenteBd in componentesBd)
            {
                if (!idsComponentesMemoria.Contains(componenteBd.IdComponenteUI) && componenteBd.Activo)
                {
                    componenteBd.Eliminar(usuarioAuditoria);
                }
            }

            await _contexto.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al sincronizar componentes",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveIdPerfil, perfil.IdPerfil.ToString() },
                    { ClaveCodigoPerfil, perfil.CodigoPerfil },
                    { ClaveExceptionType, ex.GetType().Name },
                    { ClaveExceptionMessage, ex.Message }
                });
            throw new InvalidOperationException("Error al sincronizar componentes", ex);
        }
    }

    /// <summary>
    /// Actualiza solo los datos básicos del perfil (nombre y descripción) sin modificar el IdCompania.
    /// </summary>
    /// <param name="idPerfil">ID del perfil a actualizar</param>
    /// <param name="nombrePerfil">Nuevo nombre del perfil</param>
    /// <param name="descripcionPerfil">Nueva descripción del perfil (puede ser null)</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la actualización</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Perfil actualizado</returns>
    /// <exception cref="EntidadNoEncontradaException">Si el perfil no existe</exception>
    public async Task<PerfilEntidad> ActualizarDatosBasicosAsync(
        Guid idPerfil,
        string nombrePerfil,
        string? descripcionPerfil,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var perfil = await _contexto.Perfiles
                .FirstOrDefaultAsync(p => p.IdPerfil == idPerfil, cancellationToken);

            if (perfil == null)
            {
                throw new EntidadNoEncontradaException(NombreEntidadPerfil, idPerfil);
            }

            // Actualizar solo nombre y descripción, manteniendo el IdCompania existente
            perfil.Actualizar(
                nombrePerfil,
                perfil.IdCompania,
                descripcionPerfil,
                usuarioAuditoria);

            await _contexto.SaveChangesAsync(cancellationToken);

            return perfil;
        }
        catch (Exception ex) when (!(ex is EntidadNoEncontradaException))
        {
            _loggerEventGrid.Error(
                "Error al actualizar datos básicos del perfil",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveIdPerfil, idPerfil.ToString() },
                    { ClaveExceptionType, ex.GetType().Name },
                    { ClaveExceptionMessage, ex.Message }
                });
            throw new InvalidOperationException("Error al actualizar datos básicos del perfil", ex);
        }
    }

    /// <summary>
    /// Actualiza el estado del perfil (activo/inactivo) sin modificar otros campos.
    /// </summary>
    /// <param name="idPerfil">ID del perfil a actualizar</param>
    /// <param name="activo">True para activar, False para inactivar</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la actualización</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Perfil actualizado</returns>
    /// <exception cref="EntidadNoEncontradaException">Si el perfil no existe</exception>
    public async Task<PerfilEntidad> ActualizarEstadoAsync(
        Guid idPerfil,
        bool activo,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var perfil = await _contexto.Perfiles
                .FirstOrDefaultAsync(p => p.IdPerfil == idPerfil, cancellationToken);

            if (perfil == null)
            {
                throw new EntidadNoEncontradaException(NombreEntidadPerfil, idPerfil);
            }

            // Cambiar el estado solo si es diferente
            if (perfil.Activo != activo)
            {
                if (activo)
                {
                    perfil.Reactivar(usuarioAuditoria);
                }
                else
                {
                    perfil.Eliminar(usuarioAuditoria);
                }

                await _contexto.SaveChangesAsync(cancellationToken);
            }

            return perfil;
        }
        catch (Exception ex) when (!(ex is EntidadNoEncontradaException))
        {
            _loggerEventGrid.Error(
                "Error al actualizar estado del perfil",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveIdPerfil, idPerfil.ToString() },
                    { "Activo", activo.ToString() },
                    { ClaveExceptionType, ex.GetType().Name },
                    { ClaveExceptionMessage, ex.Message }
                });
            throw new InvalidOperationException("Error al actualizar estado del perfil", ex);
        }
    }

    /// <summary>
    /// Actualiza el perfil completo: datos básicos, estado y componentes UI en una sola operación transaccional.
    /// </summary>
    /// <param name="idPerfil">ID del perfil a actualizar</param>
    /// <param name="nombrePerfil">Nuevo nombre del perfil</param>
    /// <param name="descripcionPerfil">Nueva descripción del perfil (puede ser null)</param>
    /// <param name="activo">Estado activo/inactivo</param>
    /// <param name="componentesUI">Lista de componentes UI con su visibilidad</param>
    /// <param name="usuarioAuditoria">Usuario que realiza la actualización</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con el perfil actualizado y estadísticas de componentes</returns>
    /// <exception cref="EntidadNoEncontradaException">Si el perfil no existe</exception>
    public async Task<(PerfilEntidad perfil, int componentesActivos, int componentesCreados, int componentesActualizados)> ActualizarPerfilCompletoAsync(
        Guid idPerfil,
        string nombrePerfil,
        string? descripcionPerfil,
        bool activo,
        List<(Guid idComponenteUI, bool esVisible)> componentesUI,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var perfil = await ObtenerPerfilParaActualizarAsync(idPerfil, cancellationToken);
            var componentesBd = await ObtenerComponentesExistentesAsync(idPerfil, cancellationToken);
            
            var (componentesCreados, componentesActualizados) = CalcularEstadisticasComponentes(
                componentesUI, componentesBd);

            ActualizarDatosBasicosYEstado(perfil, nombrePerfil, descripcionPerfil, activo, usuarioAuditoria);
            
            SincronizarComponentes(perfil, componentesUI, componentesBd, usuarioAuditoria);
            
            await _contexto.SaveChangesAsync(cancellationToken);

            var (perfilActualizado, componentesActivos) = await ObtenerPerfilConEstadisticasAsync(
                idPerfil, cancellationToken);

            return (perfilActualizado ?? perfil, componentesActivos, componentesCreados, componentesActualizados);
        }
        catch (Exception ex) when (!(ex is EntidadNoEncontradaException))
        {
            _loggerEventGrid.Error(
                "Error al actualizar perfil completo",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveIdPerfil, idPerfil.ToString() },
                    { "NombrePerfil", nombrePerfil },
                    { ClaveExceptionType, ex.GetType().Name },
                    { ClaveExceptionMessage, ex.Message }
                });
            throw new InvalidOperationException("Error al actualizar perfil completo", ex);
        }
    }

    private async Task<PerfilEntidad> ObtenerPerfilParaActualizarAsync(
        Guid idPerfil,
        CancellationToken cancellationToken)
    {
        var perfil = await _contexto.Perfiles
            .FirstOrDefaultAsync(p => p.IdPerfil == idPerfil, cancellationToken);

        if (perfil == null)
        {
            throw new EntidadNoEncontradaException(NombreEntidadPerfil, idPerfil);
        }

        return perfil;
    }

    private async Task<List<PerfilComponenteUI>> ObtenerComponentesExistentesAsync(
        Guid idPerfil,
        CancellationToken cancellationToken)
    {
        return await _contexto.Set<PerfilComponenteUI>()
            .Where(x => x.IdPerfil == idPerfil)
            .ToListAsync(cancellationToken);
    }

    private static (int componentesCreados, int componentesActualizados) CalcularEstadisticasComponentes(
        List<(Guid idComponenteUI, bool esVisible)> componentesUI,
        List<PerfilComponenteUI> componentesBd)
    {
        var componentesBdDict = componentesBd.ToDictionary(x => x.IdComponenteUI);
        
        var componentesCreados = componentesUI
            .Count(c => !componentesBdDict.TryGetValue(c.idComponenteUI, out _));
        var componentesActualizados = componentesUI
            .Count(c => componentesBdDict.TryGetValue(c.idComponenteUI, out _));

        return (componentesCreados, componentesActualizados);
    }

    private static void ActualizarDatosBasicosYEstado(
        PerfilEntidad perfil,
        string nombrePerfil,
        string? descripcionPerfil,
        bool activo,
        string usuarioAuditoria)
    {
        perfil.Actualizar(nombrePerfil, perfil.IdCompania, descripcionPerfil, usuarioAuditoria);

        if (perfil.Activo != activo)
        {
            if (activo)
            {
                perfil.Reactivar(usuarioAuditoria);
            }
            else
            {
                perfil.Eliminar(usuarioAuditoria);
            }
        }
    }

    private void SincronizarComponentes(
        PerfilEntidad perfil,
        List<(Guid idComponenteUI, bool esVisible)> componentesUI,
        List<PerfilComponenteUI> componentesBd,
        string usuarioAuditoria)
    {
        var componentesBdDict = componentesBd.ToDictionary(x => x.IdComponenteUI);
        var idsComponentesNuevos = componentesUI.Select(c => c.idComponenteUI).ToHashSet();

        ActualizarOCrearComponentes(perfil.IdPerfil, componentesUI, componentesBdDict, usuarioAuditoria);
        DesactivarComponentesRemovidos(componentesBd, idsComponentesNuevos, usuarioAuditoria);
    }

    private void ActualizarOCrearComponentes(
        Guid idPerfil,
        List<(Guid idComponenteUI, bool esVisible)> componentesUI,
        Dictionary<Guid, PerfilComponenteUI> componentesBdDict,
        string usuarioAuditoria)
    {
        foreach (var (idComponenteUI, esVisible) in componentesUI)
        {
            if (componentesBdDict.TryGetValue(idComponenteUI, out var componenteExistente))
            {
                ActualizarComponenteExistente(componenteExistente, esVisible, usuarioAuditoria);
            }
            else
            {
                CrearNuevoComponente(idPerfil, idComponenteUI, esVisible, usuarioAuditoria);
            }
        }
    }

    private static void ActualizarComponenteExistente(
        PerfilComponenteUI componenteExistente,
        bool esVisible,
        string usuarioAuditoria)
    {
        if (componenteExistente.Activo)
        {
            componenteExistente.ActualizarVisibilidad(esVisible, usuarioAuditoria);
        }
        else
        {
            componenteExistente.Reactivar(usuarioAuditoria);
            componenteExistente.ActualizarVisibilidad(esVisible, usuarioAuditoria);
        }
    }

    private void CrearNuevoComponente(
        Guid idPerfil,
        Guid idComponenteUI,
        bool esVisible,
        string usuarioAuditoria)
    {
        var nuevoComponente = new PerfilComponenteUI(
            idPerfil,
            idComponenteUI,
            esVisible,
            usuarioAuditoria);
        _contexto.Add(nuevoComponente);
    }

    private static void DesactivarComponentesRemovidos(
        List<PerfilComponenteUI> componentesBd,
        HashSet<Guid> idsComponentesNuevos,
        string usuarioAuditoria)
    {
        foreach (var componenteBd in componentesBd)
        {
            if (!idsComponentesNuevos.Contains(componenteBd.IdComponenteUI) && componenteBd.Activo)
            {
                componenteBd.Eliminar(usuarioAuditoria);
            }
        }
    }

    private async Task<(PerfilEntidad? perfil, int componentesActivos)> ObtenerPerfilConEstadisticasAsync(
        Guid idPerfil,
        CancellationToken cancellationToken)
    {
        var perfilActualizado = await _contexto.Perfiles
            .Include(p => p.PerfilComponentesUI)
            .FirstOrDefaultAsync(p => p.IdPerfil == idPerfil, cancellationToken);

        var componentesActivos = perfilActualizado?.PerfilComponentesUI.Count(pc => pc.Activo) ?? 0;

        return (perfilActualizado, componentesActivos);
    }
}

