using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Excepciones;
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
                    DescripcionPerfil: p.DescripcionPerfil,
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
                    DescripcionPerfil: p.DescripcionPerfil,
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

    public async Task<PerfilEntidad> ActualizarSoloPerfilAsync(
        PerfilEntidad perfil,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Actualizando solo el perfil (sin relaciones): {CodigoPerfil}",
                perfil.CodigoPerfil);

            var entry = _contexto.Entry(perfil);
            
            if (entry.State == EntityState.Detached)
            {
                // Si no está siendo rastreada, cargarla primero para evitar problemas
                var perfilDesdeDb = await _contexto.Perfiles
                    .FirstOrDefaultAsync(p => p.IdPerfil == perfil.IdPerfil, cancellationToken);
                
                if (perfilDesdeDb == null)
                {
                    throw new EntidadNoEncontradaExcepcion("Perfil", perfil.IdPerfil);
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
                
                // No restaurar el estado aquí - GuardarRelacionesComponentesAsync manejará todo comparando con la BD
                
                _logger.LogInformation(
                    "Perfil actualizado exitosamente (sin relaciones): {CodigoPerfil} con ID {IdPerfil}",
                    perfil.CodigoPerfil,
                    perfil.IdPerfil);
                
                return perfil;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al actualizar solo el perfil: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task GuardarRelacionesComponentesAsync(
        PerfilEntidad perfil,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Guardando relaciones de componentes para perfil: {CodigoPerfil} con {Count} componentes",
                perfil.CodigoPerfil,
                perfil.PerfilComponentesUI.Count);

            var usuarioAuditoria = perfil.UsuarioModificacion;

            // Obtener IDs de componentes que deben estar activos según la solicitud
            var idsComponentesEnMemoria = perfil.PerfilComponentesUI
                .Select(pc => pc.IdComponenteUI)
                .ToHashSet();

            // Obtener todas las relaciones existentes desde la BD (sin tracking para comparar)
            var relacionesExistentesEnBd = await _contexto.Set<PerfilComponenteUI>()
                .AsNoTracking()
                .Where(pc => pc.IdPerfil == perfil.IdPerfil)
                .ToListAsync(cancellationToken);

            var relacionesExistentesDict = relacionesExistentesEnBd
                .ToDictionary(pc => pc.IdComponenteUI);

            var idsRelacionesExistentes = relacionesExistentesEnBd
                .Select(pc => pc.IdComponenteUI)
                .ToHashSet();

            // Procesar cada componente en memoria (ya sincronizado por SincronizarComponentes)
            // Los cambios ya están aplicados en las instancias después de SincronizarComponentes
            foreach (var componenteEnMemoria in perfil.PerfilComponentesUI)
            {
                var entry = _contexto.Entry(componenteEnMemoria);
                
                if (entry.State == EntityState.Detached)
                {
                    // La relación no está siendo rastreada
                    if (idsRelacionesExistentes.Contains(componenteEnMemoria.IdComponenteUI))
                    {
                        // Existe en la BD, cargarla con tracking y aplicar los cambios desde componenteEnMemoria
                        var relacionExistente = relacionesExistentesDict[componenteEnMemoria.IdComponenteUI];
                        
                        var relacionTracked = await _contexto.Set<PerfilComponenteUI>()
                            .FirstOrDefaultAsync(pc => pc.IdPerfilComponente == relacionExistente.IdPerfilComponente, cancellationToken);
                        
                        if (relacionTracked != null)
                        {
                            // Aplicar todos los cambios desde componenteEnMemoria
                            relacionTracked.ActualizarVisibilidad(componenteEnMemoria.EsVisible, usuarioAuditoria);
                            
                            if (!componenteEnMemoria.Activo && relacionTracked.Activo)
                            {
                                relacionTracked.Eliminar(usuarioAuditoria);
                            }
                            else if (componenteEnMemoria.Activo && !relacionTracked.Activo)
                            {
                                relacionTracked.Reactivar(usuarioAuditoria);
                                relacionTracked.ActualizarVisibilidad(componenteEnMemoria.EsVisible, usuarioAuditoria);
                            }
                            
                            _logger.LogInformation(
                                "Relación actualizada - IdComponenteUI: {IdComponenteUI}, EsVisible: {EsVisible}, Activo: {Activo}",
                                relacionTracked.IdComponenteUI,
                                relacionTracked.EsVisible,
                                relacionTracked.Activo);
                        }
                    }
                    else
                    {
                        // Es una nueva relación, agregarla al contexto
                        _contexto.Set<PerfilComponenteUI>().Add(componenteEnMemoria);
                        _logger.LogInformation(
                            "Nueva relación agregada - IdComponenteUI: {IdComponenteUI}, EsVisible: {EsVisible}",
                            componenteEnMemoria.IdComponenteUI,
                            componenteEnMemoria.EsVisible);
                    }
                }
                else if (entry.State == EntityState.Unchanged)
                {
                    // La relación está siendo rastreada pero fue marcada como Unchanged en ActualizarSoloPerfilAsync
                    // Los valores ya están correctos en componenteEnMemoria (aplicados por SincronizarComponentes)
                    // Comparar con los valores en la BD para detectar cambios y cambiar el estado a Modified
                    if (relacionesExistentesDict.TryGetValue(componenteEnMemoria.IdComponenteUI, out var relacionExistenteEnBd))
                    {
                        // Verificar si hay cambios comparando con la BD
                        bool hayCambios = relacionExistenteEnBd.EsVisible != componenteEnMemoria.EsVisible ||
                                         relacionExistenteEnBd.Activo != componenteEnMemoria.Activo;
                        
                        if (hayCambios)
                        {
                            // Cambiar el estado de la entidad completa a Modified para que EF Core detecte todos los cambios
                            // Los valores ya están correctos en componenteEnMemoria, solo necesitamos que EF Core los persista
                            entry.State = EntityState.Modified;
                            _logger.LogInformation(
                                "Relación marcada como Modified - IdComponenteUI: {IdComponenteUI}, EsVisible: {EsVisible} (era {EsVisibleAnterior}), Activo: {Activo} (era {ActivoAnterior})",
                                componenteEnMemoria.IdComponenteUI,
                                componenteEnMemoria.EsVisible,
                                relacionExistenteEnBd.EsVisible,
                                componenteEnMemoria.Activo,
                                relacionExistenteEnBd.Activo);
                        }
                    }
                }
                else if (entry.State == EntityState.Modified || entry.State == EntityState.Added)
                {
                    // La relación ya tiene cambios detectados, no hacer nada adicional
                    _logger.LogInformation(
                        "Relación ya tiene cambios detectados - IdComponenteUI: {IdComponenteUI}, Estado: {Estado}",
                        componenteEnMemoria.IdComponenteUI,
                        entry.State);
                }
            }

            // Eliminar (soft delete) relaciones que ya no están en la lista nueva
            foreach (var relacionExistente in relacionesExistentesEnBd)
            {
                if (!idsComponentesEnMemoria.Contains(relacionExistente.IdComponenteUI) && relacionExistente.Activo)
                {
                    // Cargar con tracking para poder modificarla
                    var relacionParaEliminar = await _contexto.Set<PerfilComponenteUI>()
                        .FirstOrDefaultAsync(pc => pc.IdPerfilComponente == relacionExistente.IdPerfilComponente, cancellationToken);
                    
                    if (relacionParaEliminar != null)
                    {
                        relacionParaEliminar.Eliminar(usuarioAuditoria);
                        _logger.LogInformation(
                            "Relación eliminada (soft delete) - IdComponenteUI: {IdComponenteUI}",
                            relacionParaEliminar.IdComponenteUI);
                    }
                }
            }
            
            // Forzar detección de cambios antes de guardar
            _contexto.ChangeTracker.DetectChanges();

            await _contexto.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Relaciones de componentes guardadas exitosamente para perfil: {CodigoPerfil}",
                perfil.CodigoPerfil);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al guardar relaciones de componentes: {Mensaje}", ex.Message);
            throw;
        }
    }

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
                _logger.LogInformation(
                    "Iniciando transacción para actualizar perfil: {CodigoPerfil} con {Count} componentes",
                    perfil.CodigoPerfil,
                    perfil.PerfilComponentesUI.Count);

                // 1. Actualizar solo el perfil (sin relaciones)
                var perfilActualizado = await ActualizarSoloPerfilAsync(perfil, cancellationToken);
                
                _logger.LogInformation(
                    "Perfil actualizado (sin relaciones): {CodigoPerfil} con ID {IdPerfil}",
                    perfilActualizado.CodigoPerfil,
                    perfilActualizado.IdPerfil);

                // 2. Guardar las relaciones de componentes por separado
                await GuardarRelacionesComponentesAsync(perfil, cancellationToken);
                
                _logger.LogInformation(
                    "Relaciones de componentes guardadas para perfil: {CodigoPerfil}",
                    perfilActualizado.CodigoPerfil);

                // 3. Confirmar la transacción
                await transaction.CommitAsync(cancellationToken);
                
                _logger.LogInformation(
                    "Transacción completada exitosamente para perfil: {CodigoPerfil}",
                    perfilActualizado.CodigoPerfil);

                return perfilActualizado;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Error durante la transacción de actualización del perfil: {CodigoPerfil}. " +
                    "La transacción será revertida automáticamente.",
                    perfil.CodigoPerfil);
                
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        });
    }

    public async Task<PerfilEntidad?> ObtenerPorIdAsync(
        Guid idPerfil,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Obteniendo perfil por ID (sin relaciones): {IdPerfil}", idPerfil);

            var perfil = await _contexto.Perfiles
                .FirstOrDefaultAsync(p => p.IdPerfil == idPerfil, cancellationToken);

            if (perfil != null)
            {
                _logger.LogInformation(
                    "Perfil encontrado: {CodigoPerfil}",
                    perfil.CodigoPerfil);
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

    public async Task GuardarPerfilAsync(
        PerfilEntidad perfil,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Guardando solo el perfil (sin relaciones): {CodigoPerfil}",
                perfil.CodigoPerfil);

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
                    throw new EntidadNoEncontradaExcepcion("Perfil", perfil.IdPerfil);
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

            _logger.LogInformation(
                "Perfil guardado exitosamente: {CodigoPerfil} con ID {IdPerfil}",
                perfil.CodigoPerfil,
                perfil.IdPerfil);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al guardar perfil: {Mensaje}", ex.Message);
            throw;
        }
    }

    public async Task SincronizarComponentesAsync(
        PerfilEntidad perfil,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation(
                "Sincronizando componentes para perfil: {CodigoPerfil} con {Count} componentes en memoria",
                perfil.CodigoPerfil,
                perfil.PerfilComponentesUI.Count);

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
                    _logger.LogInformation(
                        "Nuevo componente agregado - IdComponenteUI: {IdComponenteUI}, EsVisible: {EsVisible}",
                        componenteMemoria.IdComponenteUI,
                        componenteMemoria.EsVisible);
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

                    _logger.LogInformation(
                        "Componente actualizado - IdComponenteUI: {IdComponenteUI}, EsVisible: {EsVisible}, Activo: {Activo}",
                        existente.IdComponenteUI,
                        existente.EsVisible,
                        existente.Activo);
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
                    _logger.LogInformation(
                        "Componente eliminado (soft delete) - IdComponenteUI: {IdComponenteUI}",
                        componenteBd.IdComponenteUI);
                }
            }

            await _contexto.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Componentes sincronizados exitosamente para perfil: {CodigoPerfil}",
                perfil.CodigoPerfil);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al sincronizar componentes: {Mensaje}", ex.Message);
            throw;
        }
    }
}

