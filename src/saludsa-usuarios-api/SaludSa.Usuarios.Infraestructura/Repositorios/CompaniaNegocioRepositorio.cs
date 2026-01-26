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
        // NOTA: El parámetro idCompania es realmente un IdTenant
        return await _contexto.CompaniaNegocios
            .Where(cn => cn.IdTenant == idCompania && cn.Activo)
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
        // NOTA: El parámetro idCompania es realmente un IdTenant
        var query = _contexto.CompaniaNegocios
            .Where(cn => cn.IdTenant == idCompania && cn.IdCodigoRol == idCodigoRol);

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

    public async Task<Dictionary<Guid, (CompaniaNegocio Negocio, Compania Compania)>> ObtenerJerarquiaCompletaAsync(
        Guid idTenantRaiz,
        CancellationToken cancellationToken = default)
    {
        Console.WriteLine($"[ObtenerJerarquiaCompletaAsync] Inicio - IdTenantRaiz: {idTenantRaiz}");
        var inicioTotal = DateTime.UtcNow;

        // Estrategia ultra-optimizada: cargar TODOS los datos de una vez y construir la jerarquía en memoria
        // Esto elimina completamente el problema N+1, incluso con jerarquías muy grandes
        
        // Paso 1: Cargar TODOS los CompaniaNegocio activos de una vez (1 consulta SQL)
        var inicioCargaNegocios = DateTime.UtcNow;
        Console.WriteLine("[ObtenerJerarquiaCompletaAsync] Paso 1: Cargando TODOS los CompaniaNegocio activos...");
        var todosLosNegocios = await _contexto.CompaniaNegocios
            .Where(cn => cn.Activo)
            .ToListAsync(cancellationToken);
        var tiempoCargaNegocios = (DateTime.UtcNow - inicioCargaNegocios).TotalMilliseconds;
        Console.WriteLine($"[ObtenerJerarquiaCompletaAsync] Paso 1 completado: {todosLosNegocios.Count} negocios cargados en {tiempoCargaNegocios:F2}ms");

        // Paso 2: Verificar que la raíz existe
        var negocioRaiz = todosLosNegocios.FirstOrDefault(cn => cn.IdTenant == idTenantRaiz);
        if (negocioRaiz == null)
        {
            Console.WriteLine($"[ObtenerJerarquiaCompletaAsync] ERROR: No se encontró el negocio raíz con IdTenant: {idTenantRaiz}");
            return new Dictionary<Guid, (CompaniaNegocio Negocio, Compania Compania)>();
        }
        Console.WriteLine($"[ObtenerJerarquiaCompletaAsync] Paso 2: Negocio raíz encontrado - IdCompania: {negocioRaiz.IdCompania}, IdCompaniaRelacionada: {negocioRaiz.IdCompaniaRelacionada}");

        // Paso 3: Construir diccionario de relaciones en memoria (padre -> hijos)
        var inicioConstruccionRelaciones = DateTime.UtcNow;
        Console.WriteLine("[ObtenerJerarquiaCompletaAsync] Paso 3: Construyendo diccionario de relaciones en memoria...");
        var relacionesPorPadre = todosLosNegocios
            .Where(cn => cn.IdCompaniaRelacionada.HasValue)
            .GroupBy(cn => cn.IdCompaniaRelacionada!.Value)
            .ToDictionary(g => g.Key, g => g.Select(cn => cn.IdTenant).ToList());
        var tiempoConstruccionRelaciones = (DateTime.UtcNow - inicioConstruccionRelaciones).TotalMilliseconds;
        Console.WriteLine($"[ObtenerJerarquiaCompletaAsync] Paso 3 completado: {relacionesPorPadre.Count} relaciones padre->hijos en {tiempoConstruccionRelaciones:F2}ms");

        // Paso 4: Expandir la jerarquía desde la raíz usando el diccionario en memoria
        var inicioExpansion = DateTime.UtcNow;
        Console.WriteLine("[ObtenerJerarquiaCompletaAsync] Paso 4: Expandiendo jerarquía desde la raíz...");
        var todosLosTenantsEnJerarquia = new HashSet<Guid> { idTenantRaiz };
        var tenantsPorProcesar = new Queue<Guid>();
        tenantsPorProcesar.Enqueue(idTenantRaiz);
        var nivelesProcesados = 0;

        while (tenantsPorProcesar.Count > 0)
        {
            nivelesProcesados++;
            var tenantActual = tenantsPorProcesar.Dequeue();
            
            // Buscar hijos en el diccionario en memoria (sin consulta SQL)
            if (relacionesPorPadre.TryGetValue(tenantActual, out var hijosIds))
            {
                Console.WriteLine($"[ObtenerJerarquiaCompletaAsync] Nivel {nivelesProcesados}: Tenant {tenantActual} tiene {hijosIds.Count} hijos");
                foreach (var hijoId in hijosIds)
                {
                    if (todosLosTenantsEnJerarquia.Add(hijoId))
                    {
                        tenantsPorProcesar.Enqueue(hijoId);
                    }
                }
            }
            else
            {
                Console.WriteLine($"[ObtenerJerarquiaCompletaAsync] Nivel {nivelesProcesados}: Tenant {tenantActual} no tiene hijos (es hoja)");
            }
        }
        var tiempoExpansion = (DateTime.UtcNow - inicioExpansion).TotalMilliseconds;
        Console.WriteLine($"[ObtenerJerarquiaCompletaAsync] Paso 4 completado: {todosLosTenantsEnJerarquia.Count} tenants en jerarquía, {nivelesProcesados} niveles procesados en {tiempoExpansion:F2}ms");

        // Paso 5: Filtrar solo los negocios de la jerarquía
        var inicioFiltrado = DateTime.UtcNow;
        Console.WriteLine("[ObtenerJerarquiaCompletaAsync] Paso 5: Filtrando negocios de la jerarquía...");
        var negociosEnJerarquia = todosLosNegocios
            .Where(cn => todosLosTenantsEnJerarquia.Contains(cn.IdTenant))
            .ToList();
        var tiempoFiltrado = (DateTime.UtcNow - inicioFiltrado).TotalMilliseconds;
        Console.WriteLine($"[ObtenerJerarquiaCompletaAsync] Paso 5 completado: {negociosEnJerarquia.Count} negocios filtrados en {tiempoFiltrado:F2}ms");

        // Paso 6: Obtener IDs únicos de compañías y cargar todas de una vez (1 consulta SQL)
        var inicioCargaCompanias = DateTime.UtcNow;
        Console.WriteLine("[ObtenerJerarquiaCompletaAsync] Paso 6: Cargando Compania...");
        var todosLosIdsCompania = negociosEnJerarquia
            .Select(cn => cn.IdCompania)
            .Distinct()
            .ToList();
        Console.WriteLine($"[ObtenerJerarquiaCompletaAsync] Cargando {todosLosIdsCompania.Count} compañías únicas...");

        var todasLasCompanias = await _contexto.Companias
            .Where(c => todosLosIdsCompania.Contains(c.IdCompania))
            .ToDictionaryAsync(c => c.IdCompania, cancellationToken);
        var tiempoCargaCompanias = (DateTime.UtcNow - inicioCargaCompanias).TotalMilliseconds;
        Console.WriteLine($"[ObtenerJerarquiaCompletaAsync] Paso 6 completado: {todasLasCompanias.Count} compañías cargadas en {tiempoCargaCompanias:F2}ms");

        // Paso 7: Construir el diccionario resultado: IdTenant -> (CompaniaNegocio, Compania)
        var inicioConstruccionResultado = DateTime.UtcNow;
        Console.WriteLine("[ObtenerJerarquiaCompletaAsync] Paso 7: Construyendo diccionario resultado...");
        var resultado = new Dictionary<Guid, (CompaniaNegocio Negocio, Compania Compania)>();
        
        foreach (var negocio in negociosEnJerarquia)
        {
            if (todasLasCompanias.TryGetValue(negocio.IdCompania, out var compania))
            {
                resultado[negocio.IdTenant] = (negocio, compania);
            }
            else
            {
                Console.WriteLine($"[ObtenerJerarquiaCompletaAsync] ADVERTENCIA: No se encontró Compania con IdCompania: {negocio.IdCompania} para negocio IdTenant: {negocio.IdTenant}");
            }
        }
        var tiempoConstruccionResultado = (DateTime.UtcNow - inicioConstruccionResultado).TotalMilliseconds;
        var tiempoTotal = (DateTime.UtcNow - inicioTotal).TotalMilliseconds;
        Console.WriteLine($"[ObtenerJerarquiaCompletaAsync] Paso 7 completado: {resultado.Count} elementos en resultado en {tiempoConstruccionResultado:F2}ms");
        Console.WriteLine($"[ObtenerJerarquiaCompletaAsync] FIN - Tiempo total: {tiempoTotal:F2}ms");

        return resultado;
    }

    public async Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        return await _contexto.SaveChangesAsync(cancellationToken);
    }
}
