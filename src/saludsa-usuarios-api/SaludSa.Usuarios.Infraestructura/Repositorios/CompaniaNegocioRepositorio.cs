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

    /// <summary>
    /// Obtiene CompaniaNegocio con Compania por IdTenant
    /// </summary>
    public async Task<(CompaniaNegocio Negocio, Compania Compania)?> ObtenerPorIdConCompaniaAsync(Guid idTenant, CancellationToken cancellationToken = default)
    {
        var resultado = await (from negocio in _contexto.CompaniaNegocios
                              join compania in _contexto.Companias
                                  on negocio.IdCompania equals compania.IdCompania
                              where negocio.IdTenant == idTenant
                              select new { Negocio = negocio, Compania = compania })
                              .FirstOrDefaultAsync(cancellationToken);

        return resultado == null ? null : (resultado.Negocio, resultado.Compania);
    }

    /// <inheritdoc />
    public async Task<(CompaniaNegocio Negocio, Compania Compania)?> ObtenerPrimeroActivoPorIdCompaniaTablaCompaniasAsync(
        Guid idCompaniaTablaCompanias,
        CancellationToken cancellationToken = default)
    {
        var resultado = await (from negocio in _contexto.CompaniaNegocios
                              join compania in _contexto.Companias
                                  on negocio.IdCompania equals compania.IdCompania
                              where negocio.IdCompania == idCompaniaTablaCompanias && negocio.Activo
                              orderby negocio.IdTenant
                              select new { Negocio = negocio, Compania = compania })
            .FirstOrDefaultAsync(cancellationToken);

        return resultado == null ? null : (resultado.Negocio, resultado.Compania);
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
        // Estrategia ultra-optimizada: cargar TODOS los datos de una vez y construir la jerarquía en memoria
        // Esto elimina completamente el problema N+1, incluso con jerarquías muy grandes
        
        // Paso 1: Cargar TODOS los CompaniaNegocio activos de una vez (1 consulta SQL)
        var todosLosNegocios = await _contexto.CompaniaNegocios
            .Where(cn => cn.Activo)
            .ToListAsync(cancellationToken);

        // Paso 2: Verificar que la raíz existe
        var negocioRaiz = todosLosNegocios.FirstOrDefault(cn => cn.IdTenant == idTenantRaiz);
        if (negocioRaiz == null)
        {
            return new Dictionary<Guid, (CompaniaNegocio Negocio, Compania Compania)>();
        }

        // Paso 3: Construir diccionario de relaciones en memoria (padre -> hijos)
        var relacionesPorPadre = todosLosNegocios
            .Where(cn => cn.IdCompaniaRelacionada.HasValue)
            .GroupBy(cn => cn.IdCompaniaRelacionada!.Value)
            .ToDictionary(g => g.Key, g => g.Select(cn => cn.IdTenant).ToList());

        // Paso 4: Expandir la jerarquía desde la raíz usando el diccionario en memoria
        var todosLosTenantsEnJerarquia = new HashSet<Guid> { idTenantRaiz };
        var tenantsPorProcesar = new Queue<Guid>();
        tenantsPorProcesar.Enqueue(idTenantRaiz);

        while (tenantsPorProcesar.Count > 0)
        {
            var tenantActual = tenantsPorProcesar.Dequeue();
            
            if (relacionesPorPadre.TryGetValue(tenantActual, out var hijosIds))
            {
                foreach (var hijoId in hijosIds.Where(hijoId => todosLosTenantsEnJerarquia.Add(hijoId)))
                {
                    tenantsPorProcesar.Enqueue(hijoId);
                }
            }
        }

        // Paso 5: Filtrar solo los negocios de la jerarquía
        var negociosEnJerarquia = todosLosNegocios
            .Where(cn => todosLosTenantsEnJerarquia.Contains(cn.IdTenant))
            .ToList();

        // Paso 6: Obtener IDs únicos de compañías y cargar todas de una vez (1 consulta SQL)
        var todosLosIdsCompania = negociosEnJerarquia
            .Select(cn => cn.IdCompania)
            .Distinct()
            .ToList();

        var todasLasCompanias = await _contexto.Companias
            .Where(c => todosLosIdsCompania.Contains(c.IdCompania))
            .ToDictionaryAsync(c => c.IdCompania, cancellationToken);

        // Paso 7: Construir el diccionario resultado: IdTenant -> (CompaniaNegocio, Compania)
        var resultado = new Dictionary<Guid, (CompaniaNegocio Negocio, Compania Compania)>();
        
        foreach (var negocio in negociosEnJerarquia)
        {
            if (todasLasCompanias.TryGetValue(negocio.IdCompania, out var compania))
            {
                resultado[negocio.IdTenant] = (negocio, compania);
            }
        }

        return resultado;
    }

    public async Task<List<JerarquiaCompletaDto>> ObtenerJerarquiaCompletaRecursivaAsync(
        Guid idTenantRaiz,
        Guid? idCodigoRol = null,
        CancellationToken cancellationToken = default)
    {
        // Paso 1: Verificar que el tenant raíz existe (sin filtro de rol)
        var raizNegocio = await _contexto.CompaniaNegocios
            .FirstOrDefaultAsync(cn => cn.IdTenant == idTenantRaiz && cn.Activo, cancellationToken);
        
        if (raizNegocio == null)
        {
            return new List<JerarquiaCompletaDto>();
        }

        // Paso 2-4: Construir jerarquía usando método helper compartido
        var (negociosConCompania, nivelesPorTenant) = await ConstruirJerarquiaCompletaAsync(
            idTenantRaiz, 
            cancellationToken);

        // Paso 5: Filtrar solo los negocios de la jerarquía y construir DTOs ordenados por nivel
        // Si hay filtro por rol, aplicar el filtro aquí en los resultados finales
        var resultados = negociosConCompania
            .Where(x => nivelesPorTenant.ContainsKey(x.Negocio.IdTenant))
            // Si hay filtro por rol, aplicar el filtro aquí
            .Where(x => !idCodigoRol.HasValue || x.Negocio.IdCodigoRol == idCodigoRol.Value)
            .Select(x => CrearJerarquiaCompletaDto(x, nivelesPorTenant[x.Negocio.IdTenant]))
            .OrderBy(x => x.Nivel)
            .ThenBy(x => x.IdCompaniaRelacionada)
            .ThenBy(x => x.IdTenant)
            .ToList();

        return resultados;
    }

    public async Task<(List<JerarquiaCompletaDto> Negocios, int Total)> ObtenerJerarquiaPorRolConPaginacionAsync(
        ObtenerNegociosPorRolOpciones opciones,
        CancellationToken cancellationToken = default)
    {
        // Paso 1: Verificar que el tenant raíz existe (sin filtro de rol)
        var raizNegocio = await _contexto.CompaniaNegocios
            .FirstOrDefaultAsync(cn => cn.IdTenant == opciones.IdTenantRaiz && cn.Activo, cancellationToken);
        
        if (raizNegocio == null)
        {
            return (new List<JerarquiaCompletaDto>(), 0);
        }

        // Paso 2-4: Construir jerarquía usando método helper compartido
        var (negociosConCompania, nivelesPorTenant) = await ConstruirJerarquiaCompletaAsync(
            opciones.IdTenantRaiz, 
            cancellationToken);

        // Paso 5: Construir lista completa con filtros aplicados (jerarquía + rol + nombre compañía) y ordenar
        var todosLosNegocios = negociosConCompania
            .Where(x => nivelesPorTenant.ContainsKey(x.Negocio.IdTenant))
            .Where(x => x.Negocio.IdCodigoRol == opciones.IdCodigoRol)
            .Where(x => string.IsNullOrWhiteSpace(opciones.NombreCompania) 
                || x.Compania.RazonSocial.Contains(opciones.NombreCompania, StringComparison.OrdinalIgnoreCase))
            .Select(x => CrearJerarquiaCompletaDto(x, nivelesPorTenant[x.Negocio.IdTenant]))
            .OrderBy(x => x.Nivel)
            .ThenBy(x => x.IdCompaniaRelacionada)
            .ThenBy(x => x.IdTenant)
            .ToList();

        // Paso 6: Obtener total ANTES de aplicar paginación
        var total = todosLosNegocios.Count;

        // Paso 7: Aplicar paginación con LINQ (Skip/Take) sobre la colección en memoria
        // Si TamanoPagina es 0 o menor, retornar todos los registros sin paginación
        if (opciones.TamanoPagina <= 0)
        {
            return (todosLosNegocios, total);
        }

        var skip = (opciones.NumeroPagina - 1) * opciones.TamanoPagina;
        var negociosPaginados = todosLosNegocios
            .Skip(skip)
            .Take(opciones.TamanoPagina)
            .ToList();

        return (negociosPaginados, total);
    }

    public async Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        return await _contexto.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Método helper privado para construir la jerarquía completa de negocios
    /// Extrae la lógica común entre ObtenerJerarquiaCompletaRecursivaAsync y ObtenerJerarquiaPorRolConPaginacionAsync
    /// </summary>
    /// <param name="idTenantRaiz">IdTenant raíz desde donde comenzar la carga</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Tupla con lista de negocios con compañía y diccionario de niveles por tenant</returns>
    private async Task<(List<(CompaniaNegocio Negocio, Compania Compania)> NegociosConCompania, Dictionary<Guid, int> NivelesPorTenant)> ConstruirJerarquiaCompletaAsync(
        Guid idTenantRaiz,
        CancellationToken cancellationToken)
    {
        // Paso 1: Cargar CompaniaNegocio activos con JOIN a Compania usando LINQ (1 consulta SQL)
        var negociosConCompania = await (from negocio in _contexto.CompaniaNegocios
                                        join compania in _contexto.Companias
                                            on negocio.IdCompania equals compania.IdCompania
                                        where negocio.Activo
                                        select new { Negocio = negocio, Compania = compania })
                                        .ToListAsync(cancellationToken);

        // Convertir a tuplas para evitar problemas con tipos anónimos
        var negociosTupla = negociosConCompania.Select(x => (x.Negocio, x.Compania)).ToList();

        // Paso 2: Construir diccionario de relaciones en memoria (padre -> hijos)
        var relacionesPorPadre = negociosTupla
            .Where(x => x.Negocio.IdCompaniaRelacionada.HasValue)
            .GroupBy(x => x.Negocio.IdCompaniaRelacionada!.Value)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Negocio.IdTenant).ToList());

        // Paso 3: Expandir jerarquía y calcular niveles en memoria
        var nivelesPorTenant = new Dictionary<Guid, int> { { idTenantRaiz, 0 } };
        var tenantsPorProcesar = new Queue<(Guid TenantId, int Nivel)>();
        tenantsPorProcesar.Enqueue((idTenantRaiz, 0));

        while (tenantsPorProcesar.Count > 0)
        {
            var (tenantActual, nivelActual) = tenantsPorProcesar.Dequeue();
            
            if (relacionesPorPadre.TryGetValue(tenantActual, out var hijosIds))
            {
                var siguienteNivel = nivelActual + 1;
                foreach (var hijoId in hijosIds.Where(hijoId => !nivelesPorTenant.ContainsKey(hijoId)))
                {
                    nivelesPorTenant[hijoId] = siguienteNivel;
                    tenantsPorProcesar.Enqueue((hijoId, siguienteNivel));
                }
            }
        }

        return (negociosTupla, nivelesPorTenant);
    }

    /// <summary>
    /// Método helper privado para crear un JerarquiaCompletaDto desde una tupla de negocio y compañía
    /// </summary>
    /// <param name="negocioConCompania">Tupla con Negocio y Compania</param>
    /// <param name="nivel">Nivel jerárquico del negocio</param>
    /// <returns>DTO de jerarquía completa</returns>
    private static JerarquiaCompletaDto CrearJerarquiaCompletaDto((CompaniaNegocio Negocio, Compania Compania) negocioConCompania, int nivel)
    {
        return new JerarquiaCompletaDto
        {
            IdTenant = negocioConCompania.Negocio.IdTenant,
            IdCompania = negocioConCompania.Negocio.IdCompania,
            IdCompaniaRelacionada = negocioConCompania.Negocio.IdCompaniaRelacionada,
            IdCodigoRol = negocioConCompania.Negocio.IdCodigoRol,
            CodigoRol = negocioConCompania.Negocio.CodigoRol,
            NombreRol = negocioConCompania.Negocio.NombreRol,
            IdAffinity = negocioConCompania.Negocio.IdAffinity,
            Activo = negocioConCompania.Negocio.Activo,
            FechaCreacion = negocioConCompania.Negocio.FechaCreacion,
            FechaModificacion = negocioConCompania.Negocio.FechaModificacion,
            Nivel = nivel,
            CompaniaIdCompania = negocioConCompania.Compania.IdCompania,
            CodigoCompania = negocioConCompania.Compania.CodigoCompania,
            RazonSocial = negocioConCompania.Compania.RazonSocial,
            TipoCompania = (int)negocioConCompania.Compania.TipoCompania,
            CompaniaActivo = negocioConCompania.Compania.Activo
        };
    }
}
