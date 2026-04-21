using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Logging.Abstractions;
using Entidades = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Infraestructura.DbContext;

#pragma warning disable CA1310 // Contains(string) sin StringComparison: búsqueda con ToLower() en LINQ a EF Core; CA1862 suprimido a nivel de ensamblado (GlobalSuppressions) para Repositorios.

namespace SaludSa.Ventas.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de Cliente
/// </summary>
public class ClienteRepositorio : IClienteRepositorio
{
    private const string ClaveLogIdInterviniente = "IdInterviniente";
    private const string ClaveLogIdCliente = "IdCliente";

    /// <summary>
    /// Mensajes de logging para evitar literales repetidos (S1192).
    /// </summary>
    private static class MensajesLog
    {
        public const string ErrorConsultarClientes = "Error al consultar clientes";
        public const string ErrorConsultarTodosLosClientes = "Error al consultar todos los clientes";
        public const string ErrorConsultarClientesConInterviniente = "Error al consultar clientes con interviniente";
        public const string ErrorConsultarTodosConInterviniente = "Error al consultar todos los clientes con interviniente";
        public const string ErrorObtenerClientePorId = "Error al obtener cliente por ID";
        public const string ErrorObtenerClientePorIdConTracking = "Error al obtener cliente por ID con tracking";
        public const string ErrorObtenerClientePorIdInterviniente = "Error al obtener cliente por ID de interviniente";
        public const string ErrorObtenerClientesPorIdsInterviniente = "Error al obtener clientes por IDs con interviniente";
        public const string ErrorCrearCliente = "Error al crear cliente";
        public const string ErrorActualizarCliente = "Error al actualizar cliente";
    }

    private readonly VentasDbContext _contexto;
    private readonly ILoggerPort _loggerEventGrid;

    public ClienteRepositorio(
        VentasDbContext contexto,
        ILoggerPort loggerEventGrid)
    {
        _contexto = contexto ?? throw new ArgumentNullException(nameof(contexto));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<(List<Entidades.Cliente> Datos, int TotalRegistros)> ConsultarAsync(
        ConsultarClientesFiltros filtros,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Construir query base con Include de Interviniente (siempre necesario para filtros LIKE o respuesta completa)
            var necesitaJoinInterviniente = NecesitaJoinInterviniente(filtros);
            IQueryable<Entidades.Cliente> query = _contexto.Clientes
                .AsNoTracking()
                .Where(c => c.Activo);

            // Siempre incluir Interviniente cuando se necesitan filtros LIKE o cuando se requiere en la respuesta
            // IMPORTANTE: Filtrar por IdIntervinientes != Guid.Empty e Interviniente != null antes del Include
            // para evitar errores de "Data is Null" cuando se accede a propiedades de Interviniente
            if (necesitaJoinInterviniente)
            {
                query = query
                    .Where(c => c.IdIntervinientes != Guid.Empty && c.Interviniente != null)
                    .Include(c => c.Interviniente);
            }

            // Aplicar filtros
            query = AplicarFiltros(query, filtros);

            // Contar total (optimizado)
            var totalRegistros = await query.CountOptimizadoAsync(cancellationToken);

            // Aplicar ordenamiento y paginación
            var resultados = await query
                .OrderByDescending(c => c.FechaCreacion)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            return (resultados, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                MensajesLog.ErrorConsultarClientes,
                ex,
                new Dictionary<string, string>
                {
                    { "Pagina", pagina.ToString() },
                    { "TamanoPagina", tamanoPagina.ToString() },
                    { ClaveLogIdInterviniente, filtros.IdInterviniente?.ToString() ?? "N/A" }
                });
            throw new InvalidOperationException($"Error al consultar clientes con paginación. Página: {pagina}, Tamaño: {tamanoPagina}", ex);
        }
    }

    public async Task<List<Entidades.Cliente>> ConsultarTodosAsync(
        ConsultarClientesFiltros filtros,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Construir query base con Include de Interviniente (siempre necesario para filtros LIKE o respuesta completa)
            var necesitaJoinInterviniente = NecesitaJoinInterviniente(filtros);
            IQueryable<Entidades.Cliente> query = _contexto.Clientes
                .AsNoTracking()
                .Where(c => c.Activo);

            // Siempre incluir Interviniente cuando se necesitan filtros LIKE o cuando se requiere en la respuesta
            // IMPORTANTE: Filtrar por IdIntervinientes != Guid.Empty e Interviniente != null antes del Include
            // para evitar errores de "Data is Null" cuando se accede a propiedades de Interviniente
            if (necesitaJoinInterviniente)
            {
                query = query
                    .Where(c => c.IdIntervinientes != Guid.Empty && c.Interviniente != null)
                    .Include(c => c.Interviniente);
            }

            // Aplicar filtros
            query = AplicarFiltros(query, filtros);

            // Aplicar ordenamiento
            var resultados = await query
                .OrderByDescending(c => c.FechaCreacion)
                .ToListAsync(cancellationToken);

            return resultados;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                MensajesLog.ErrorConsultarTodosLosClientes,
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdInterviniente, filtros.IdInterviniente?.ToString() ?? "N/A" },
                    { "IdCatGenero", filtros.IdCatGenero ?? "N/A" }
                });
            throw new InvalidOperationException($"Error al consultar todos los clientes. {ClaveLogIdInterviniente}: {filtros.IdInterviniente}", ex);
        }
    }

    public async Task<(List<Entidades.Cliente> Datos, int TotalRegistros)> ConsultarConIntervinienteAsync(
        ConsultarClientesFiltros filtros,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var (returnEmpty, idsIntervinientes, idsClientesCertificado) = await ResolverIdsPreResueltosParaBusquedaAsync(filtros, cancellationToken)
                .ConfigureAwait(false);
            if (returnEmpty)
            {
                return (new List<Entidades.Cliente>(), 0);
            }

            IQueryable<Entidades.Cliente> queryBase = _contexto.Clientes
                .AsNoTracking()
                .Where(c => c.Activo &&
                           c.IdIntervinientes != Guid.Empty &&
                           c.Interviniente != null);

            queryBase = AplicarFiltros(queryBase, filtros, idsIntervinientes, idsClientesCertificado);

            bool necesitaJoin = idsIntervinientes == null && idsClientesCertificado == null && NecesitaJoinInterviniente(filtros);
            int totalRegistros = await ObtenerTotalRegistrosConIntervinienteAsync(queryBase, necesitaJoin, cancellationToken)
                .ConfigureAwait(false);
            List<Entidades.Cliente> resultados = await ObtenerResultadosPaginadosConIntervinienteAsync(queryBase, pagina, tamanoPagina, necesitaJoin, cancellationToken)
                .ConfigureAwait(false);

            return (resultados, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                MensajesLog.ErrorConsultarClientesConInterviniente,
                ex,
                new Dictionary<string, string>
                {
                    { "Pagina", pagina.ToString() },
                    { "TamanoPagina", tamanoPagina.ToString() },
                    { ClaveLogIdInterviniente, filtros.IdInterviniente?.ToString() ?? "N/A" }
                });
            throw new InvalidOperationException($"Error al consultar clientes con interviniente. Página: {pagina}, Tamaño: {tamanoPagina}", ex);
        }
    }

    /// <summary>
    /// Resuelve IDs de intervinientes y/o clientes por certificado cuando el único filtro es Busqueda o TextoBusquedaCombinada, para evitar JOIN costoso.
    /// </summary>
    /// <returns>DebeRetornarVacio=true si no hay resultados; si no, (false, idsIntervinientes, idsClientesCertificado).</returns>
    private async Task<(bool DebeRetornarVacio, IReadOnlyList<Guid>? IdsIntervinientes, IReadOnlyList<Guid>? IdsClientesCertificado)> ResolverIdsPreResueltosParaBusquedaAsync(
        ConsultarClientesFiltros filtros,
        CancellationToken cancellationToken)
    {
        // GET clientes/buscar: solo TextoBusquedaCombinada (nombre, identificación, razón social). Resolver desde Intervinientes.
        if (SePuedeResolverTextoBusquedaCombinadaDesdeIntervinientes(filtros))
        {
            var ids = await ObtenerIdsIntervinientesPorBusquedaTextoAsync(
                filtros.TextoBusquedaCombinada!.Trim(),
                filtros.IdCompania,
                cancellationToken).ConfigureAwait(false);
            if (ids.Count == 0)
            {
                return (true, null, null);
            }

            return (false, ids, null);
        }

        if (!SePuedeResolverBusquedaDesdeIntervinientes(filtros))
        {
            return (false, null, null);
        }

        var busquedaTrim = filtros.Busqueda!.Trim();
        var esSoloNumerico = busquedaTrim.Length > 0 && busquedaTrim.All(char.IsDigit);

        if (esSoloNumerico)
        {
            return await ResolverIdsParaBusquedaNumericaAsync(busquedaTrim, cancellationToken).ConfigureAwait(false);
        }

        var idsBusqueda = await ObtenerIdsIntervinientesPorBusquedaTextoAsync(busquedaTrim, null, cancellationToken).ConfigureAwait(false);
        if (idsBusqueda.Count == 0)
        {
            return (true, null, null);
        }

        return (false, idsBusqueda, null);
    }

    /// <summary>
    /// Indica si la búsqueda se puede resolver solo desde Intervinientes cuando el único filtro de texto es TextoBusquedaCombinada (GET clientes/buscar).
    /// </summary>
    private static bool SePuedeResolverTextoBusquedaCombinadaDesdeIntervinientes(ConsultarClientesFiltros filtros)
    {
        return !string.IsNullOrWhiteSpace(filtros.TextoBusquedaCombinada) &&
               string.IsNullOrWhiteSpace(filtros.Busqueda) &&
               string.IsNullOrWhiteSpace(filtros.NombresApellidos) &&
               string.IsNullOrWhiteSpace(filtros.NumeroIdentificacion);
    }

    /// <summary>
    /// Resuelve IDs de clientes para búsqueda solo numérica (identificación + certificado).
    /// </summary>
    private async Task<(bool DebeRetornarVacio, IReadOnlyList<Guid>? IdsIntervinientes, IReadOnlyList<Guid>? IdsClientesCertificado)> ResolverIdsParaBusquedaNumericaAsync(
        string busquedaTrim,
        CancellationToken cancellationToken)
    {
        var idsInt = await ObtenerIdsIntervinientesPorBusquedaNumericaAsync(busquedaTrim, cancellationToken);
        var idsCert = await ObtenerIdsClientesPorNumeroCertificadoAsync(busquedaTrim, cancellationToken);
        if (idsInt.Count == 0 && idsCert.Count == 0)
        {
            return (true, null, null);
        }

        var idsClientesPorInterviniente = idsInt.Count > 0
            ? await _contexto.Clientes
                .AsNoTracking()
                .Where(c => c.Activo && idsInt.Contains(c.IdIntervinientes))
                .Select(c => c.IdClientes)
                .ToListAsync(cancellationToken)
            : new List<Guid>();
        var idsCombinados = idsClientesPorInterviniente.Union(idsCert).Where(id => id != Guid.Empty).Distinct().ToList();
        if (idsCombinados.Count == 0)
        {
            return (true, null, null);
        }

        return (false, null, idsCombinados);
    }

    /// <summary>
    /// Obtiene el total de registros de la query, con o sin Include de Interviniente según el flujo.
    /// </summary>
    private static async Task<int> ObtenerTotalRegistrosConIntervinienteAsync(
        IQueryable<Entidades.Cliente> queryBase,
        bool necesitaJoin,
        CancellationToken cancellationToken)
    {
        if (necesitaJoin)
        {
            return await queryBase.Include(c => c.Interviniente).CountOptimizadoAsync(cancellationToken);
        }

        return await queryBase.CountOptimizadoAsync(cancellationToken);
    }

    /// <summary>
    /// Obtiene la página de resultados: con Include directo o por IDs y luego carga con Include preservando orden.
    /// </summary>
    private async Task<List<Entidades.Cliente>> ObtenerResultadosPaginadosConIntervinienteAsync(
        IQueryable<Entidades.Cliente> queryBase,
        int pagina,
        int tamanoPagina,
        bool necesitaJoin,
        CancellationToken cancellationToken)
    {
        if (necesitaJoin)
        {
            return await queryBase
                .Include(c => c.Interviniente)
                .OrderByDescending(c => c.FechaCreacion)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);
        }

        var idsPagina = await queryBase
            .OrderByDescending(c => c.FechaCreacion)
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .Select(c => c.IdClientes)
            .ToListAsync(cancellationToken);

        if (idsPagina.Count == 0)
        {
            return new List<Entidades.Cliente>();
        }

        var cargados = await _contexto.Clientes
            .AsNoTracking()
            .Where(c => idsPagina.Contains(c.IdClientes))
            .Include(c => c.Interviniente)
            .ToListAsync(cancellationToken);

        var ordenPorId = idsPagina
            .Select((id, idx) => (id, idx))
            .ToDictionary(x => x.id, x => x.idx);
        return cargados
            .OrderBy(c => ordenPorId.TryGetValue(c.IdClientes, out var pos) ? pos : int.MaxValue)
            .ToList();
    }

    public async Task<List<Entidades.Cliente>> ConsultarTodosConIntervinienteAsync(
        ConsultarClientesFiltros filtros,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Siempre incluir Interviniente para evitar consultas N+1
            // Filtrar solo clientes activos que tienen interviniente
            // LIMITAR desde el inicio para evitar bucles infinitos
            IQueryable<Entidades.Cliente> query = _contexto.Clientes
                .AsNoTracking()
                .Where(c => c.Activo &&
                           c.IdIntervinientes != Guid.Empty &&
                           c.Interviniente != null)
                .Include(c => c.Interviniente)
                .Take(100); // Limitar a 100 registros máximo para evitar problemas

            // Aplicar filtros (el resultado es IQueryable, compatible con IIncludableQueryable)
            query = AplicarFiltros(query, filtros);

            // Aplicar ordenamiento y materializar
            var resultados = await query
                .OrderByDescending(c => c.FechaCreacion)
                .ToListAsync(cancellationToken).ConfigureAwait(false);

            return resultados;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                MensajesLog.ErrorConsultarTodosConInterviniente,
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdInterviniente, filtros.IdInterviniente?.ToString() ?? "N/A" }
                });
            throw new InvalidOperationException($"Error al consultar todos los clientes con interviniente. {ClaveLogIdInterviniente}: {filtros.IdInterviniente}", ex);
        }
    }

    public async Task<Entidades.Cliente?> ObtenerPorIdAsync(
        Guid idCliente,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _contexto.Clientes
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.IdClientes == idCliente && c.Activo, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                MensajesLog.ErrorObtenerClientePorId,
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdCliente, idCliente.ToString() }
                });
            throw new InvalidOperationException($"Error al obtener cliente por ID: {idCliente}", ex);
        }
    }

    public async Task<Entidades.Cliente?> ObtenerPorIdConTrackingAsync(
        Guid idCliente,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _contexto.Clientes
                .FirstOrDefaultAsync(c => c.IdClientes == idCliente && c.Activo, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                MensajesLog.ErrorObtenerClientePorIdConTracking,
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdCliente, idCliente.ToString() }
                });
            throw new InvalidOperationException($"Error al obtener cliente por ID con tracking: {idCliente}", ex);
        }
    }

    public async Task<Entidades.Cliente?> ObtenerPorIdIntervinienteAsync(
        Guid idInterviniente,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _contexto.Clientes
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.IdIntervinientes == idInterviniente && c.Activo, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                MensajesLog.ErrorObtenerClientePorIdInterviniente,
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdInterviniente, idInterviniente.ToString() }
                });
            throw new InvalidOperationException($"Error al obtener cliente por ID de interviniente: {idInterviniente}", ex);
        }
    }

    public async Task<List<Entidades.Cliente>> ObtenerPorIdsConIntervinienteAsync(
        IEnumerable<Guid> idsClientes,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var idsList = idsClientes.ToList();
            if (idsList.Count == 0)
            {
                return new List<Entidades.Cliente>();
            }

            return await _contexto.Clientes
                .AsNoTracking()
                .Where(c => idsList.Contains(c.IdClientes) && c.Activo)
                .Include(c => c.Interviniente)
                .ToListAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                MensajesLog.ErrorObtenerClientesPorIdsInterviniente,
                ex,
                new Dictionary<string, string>
                {
                    { "CantidadIds", idsClientes.Count().ToString() }
                });
            throw new InvalidOperationException("Error al obtener clientes por IDs con interviniente", ex);
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<Guid, List<Entidades.Cliente>>> ObtenerTitularesAsociadosPorContratantesAsync(
        IReadOnlyList<Guid> idsContratantes,
        CancellationToken cancellationToken = default)
    {
        if (idsContratantes == null || idsContratantes.Count == 0)
        {
            return new Dictionary<Guid, List<Entidades.Cliente>>();
        }

        var idsList = idsContratantes.Distinct().ToList();

        var paresContratanteTitular = await _contexto.Ventas
            .AsNoTracking()
            .Where(v => v.Activo
                && idsList.Contains(v.IdClienteTipoContratante)
                && v.IdClienteTipoTitular != Guid.Empty
                && v.IdClienteTipoContratante != v.IdClienteTipoTitular)
            .Select(v => new { v.IdClienteTipoContratante, v.IdClienteTipoTitular })
            .Distinct()
            .ToListAsync(cancellationToken);

        if (paresContratanteTitular.Count == 0)
        {
            return idsList.ToDictionary(id => id, _ => new List<Entidades.Cliente>());
        }

        var idsTitularesUnicos = paresContratanteTitular
            .Select(p => p.IdClienteTipoTitular)
            .Distinct()
            .ToList();
        var titularesCargados = await ObtenerPorIdsConIntervinienteAsync(idsTitularesUnicos, cancellationToken);
        var dictTitularesPorId = titularesCargados.ToDictionary(c => c.IdClientes, c => c);

        var resultado = new Dictionary<Guid, List<Entidades.Cliente>>();
        foreach (var idContratante in idsList)
        {
            var idsTitularesDeEste = paresContratanteTitular
                .Where(p => p.IdClienteTipoContratante == idContratante)
                .Select(p => p.IdClienteTipoTitular)
                .Distinct()
                .ToList();
            var listaTitulares = idsTitularesDeEste
                .Where(id => dictTitularesPorId.ContainsKey(id))
                .Select(id => dictTitularesPorId[id])
                .ToList();
            resultado[idContratante] = listaTitulares;
        }

        return resultado;
    }

    /// <inheritdoc />
    public async Task<(List<Guid> IdsClientes, int TotalRegistros)> ConsultarIdsClientesParaListadoDesdeIntervinientesAsync(
        ConsultarClientesFiltros filtros,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // 1. Intervinientes: filtro por IdCompania y Busqueda
            IQueryable<Entidades.Interviniente> queryIntervinientes = _contexto.Intervinientes
                .AsNoTracking()
                .Where(i => i.Activo);

            if (filtros.IdCompania.HasValue)
            {
                queryIntervinientes = queryIntervinientes.Where(i => i.IdCompania == filtros.IdCompania.Value);
            }

            var busquedaTrim = filtros.Busqueda?.Trim() ?? string.Empty;
            if (EsBusquedaSoloNumerica(busquedaTrim))
            {
                // Búsqueda numérica: resolver por cédula y por número de certificado en consultas ligeras para evitar timeout.
                // Secuencial para no usar el mismo DbContext en paralelo.
                var textoLower = busquedaTrim.ToLower();
                var idsIntervinientesCedula = await ObtenerIdsIntervinientesPorBusquedaNumericaAsync(textoLower, cancellationToken)
                    .ConfigureAwait(false);
                var idsClientesCertificado = await ObtenerIdsClientesPorNumeroCertificadoAsync(textoLower, cancellationToken)
                    .ConfigureAwait(false);

                List<Guid>? idsIntervinientesFiltro = null;
                if (idsClientesCertificado.Count > 0)
                {
                    var idsIntervinientesCertificado = await _contexto.Clientes
                        .AsNoTracking()
                        .Where(c => idsClientesCertificado.Contains(c.IdClientes))
                        .Select(c => c.IdIntervinientes)
                        .Distinct()
                        .ToListAsync(cancellationToken);
                    idsIntervinientesFiltro = idsIntervinientesCedula.Union(idsIntervinientesCertificado).Distinct().ToList();
                }
                else
                {
                    idsIntervinientesFiltro = idsIntervinientesCedula;
                }

                if (idsIntervinientesFiltro.Count > 0)
                {
                    queryIntervinientes = queryIntervinientes.Where(i => idsIntervinientesFiltro.Contains(i.IdIntervinientes));
                }
                else
                {
                    return (new List<Guid>(), 0);
                }
            }
            else
            {
                queryIntervinientes = AplicarFiltroBusquedaEnIntervinientes(queryIntervinientes, filtros.Busqueda);
            }

            // 2. Join Clientes (activos) y 3. Restricción Ventas completadas del sponsor
            var estadosCompletado = filtros.IdsCatEstadoCompletadoRestriccion?
                .Where(e => !string.IsNullOrWhiteSpace(e))
                .Select(e => e!.Trim())
                .Distinct()
                .ToList() ?? new List<string>();

            IQueryable<Guid> queryIdsClientes = from i in queryIntervinientes
                                               join c in _contexto.Clientes on i.IdIntervinientes equals c.IdIntervinientes
                                               where c.Activo
                                               select c.IdClientes;

            if (filtros.IdSponsorRestriccionVentasCompletadas.HasValue && estadosCompletado.Count > 0)
            {
                var idSponsor = filtros.IdSponsorRestriccionVentasCompletadas.Value;
                queryIdsClientes = queryIdsClientes.Where(idCliente =>
                    _contexto.Ventas.Any(v =>
                        v.Activo
                        && v.IdCompania == idSponsor
                        && v.IdCatEstado != null
                        && estadosCompletado.Contains(v.IdCatEstado)
                        && (v.IdClienteTipoContratante == idCliente || v.IdClienteTipoTitular == idCliente)));
            }

            var totalRegistros = await queryIdsClientes.CountAsync(cancellationToken);
            if (totalRegistros == 0)
            {
                return (new List<Guid>(), 0);
            }

            var idsOrdenados = await queryIdsClientes
                .OrderBy(id => id)
                .Skip((pagina - 1) * tamanoPagina)
                .Take(tamanoPagina)
                .ToListAsync(cancellationToken);

            return (idsOrdenados, totalRegistros);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al consultar IDs de clientes para listado desde intervinientes",
                ex,
                new Dictionary<string, string>
                {
                    { "Pagina", pagina.ToString() },
                    { "TamanoPagina", tamanoPagina.ToString() },
                    { ClaveLogIdInterviniente, filtros.IdCompania?.ToString() ?? "N/A" }
                });
            throw new InvalidOperationException("Error al consultar IDs de clientes para listado desde intervinientes", ex);
        }
    }

    /// <summary>
    /// Aplica el filtro de búsqueda general sobre una query de Intervinientes (misma lógica que en clientes: texto o numérico con certificado).
    /// </summary>
    private IQueryable<Entidades.Interviniente> AplicarFiltroBusquedaEnIntervinientes(
        IQueryable<Entidades.Interviniente> query,
        string? busqueda)
    {
        if (string.IsNullOrWhiteSpace(busqueda))
        {
            return query;
        }

        var busquedaTrim = busqueda.Trim();
        var textoLower = busquedaTrim.ToLower();
        if (EsBusquedaSoloNumerica(busquedaTrim))
        {
            return AplicarFiltroBusquedaNumericaEnIntervinientes(query, textoLower);
        }

        return AplicarFiltroBusquedaTextoEnIntervinientes(query, textoLower);
    }

    /// <summary>
    /// Indica si la búsqueda está formada solo por dígitos.
    /// </summary>
    private static bool EsBusquedaSoloNumerica(string busquedaTrim)
    {
        return busquedaTrim.Length > 0 && busquedaTrim.All(char.IsDigit);
    }

    /// <summary>
    /// Aplica filtro numérico: identificación y número de certificado en Documentos.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "CodeQuality",
        "S3776:Cognitive Complexity of methods should not be too high",
        Justification = "Consulta LINQ anidada necesaria para filtro numérico en EF Core; refactorizar rompería la proyección a SQL.")]
    private IQueryable<Entidades.Interviniente> AplicarFiltroBusquedaNumericaEnIntervinientes(
        IQueryable<Entidades.Interviniente> query,
        string textoLower)
    {
#pragma warning disable CS9236 // Lambda binding complexity - consulta LINQ anidada necesaria para EF Core
        return query.Where<Entidades.Interviniente>((Entidades.Interviniente i) =>
            (i.NumeroIdentificacion != null && i.NumeroIdentificacion.ToLower().Contains(textoLower))
            || _contexto.Clientes.Any<Entidades.Cliente>((Entidades.Cliente c) =>
                c.IdIntervinientes == i.IdIntervinientes
                && c.Activo
                && _contexto.Ventas.Any<Venta>((Venta v) =>
                    (v.IdClienteTipoTitular == c.IdClientes || v.IdClienteTipoContratante == c.IdClientes)
                    && _contexto.Documentos.Any<Documento>((Documento d) =>
                        d.IdVentas == v.IdVentas
                        && d.NumeroCertificado != null
                        && d.NumeroCertificado.ToLower().Contains(textoLower)))));
#pragma warning restore CS9236
    }

    /// <summary>
    /// Aplica filtro por texto: nombres, apellidos, razón social, identificación, ciudad.
    /// </summary>
    private static IQueryable<Entidades.Interviniente> AplicarFiltroBusquedaTextoEnIntervinientes(
        IQueryable<Entidades.Interviniente> query,
        string textoLower)
    {
        return query.Where(i =>
            (i.Nombres != null && i.Nombres.ToLower().Contains(textoLower))
            || (i.Apellidos != null && i.Apellidos.ToLower().Contains(textoLower))
            || (i.Nombres != null && i.Apellidos != null && (i.Nombres + " " + i.Apellidos).ToLower().Contains(textoLower))
            || (i.RazonSocial != null && i.RazonSocial.ToLower().Contains(textoLower))
            || (i.NumeroIdentificacion != null && i.NumeroIdentificacion.ToLower().Contains(textoLower))
            || (i.IdCatCiudad != null && i.IdCatCiudad.ToLower().Contains(textoLower)));
    }

    public async Task<Entidades.Cliente> CrearAsync(
        Entidades.Cliente cliente,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _contexto.Clientes.AddAsync(cliente, cancellationToken);
            await _contexto.SaveChangesAsync(cancellationToken);
            return cliente;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                MensajesLog.ErrorCrearCliente,
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdCliente, cliente.IdClientes.ToString() },
                    { ClaveLogIdInterviniente, cliente.IdIntervinientes.ToString() }
                });
            throw new InvalidOperationException($"Error al crear cliente. {ClaveLogIdInterviniente}: {cliente.IdIntervinientes}", ex);
        }
    }

    public async Task<Entidades.Cliente> ActualizarAsync(
        Entidades.Cliente cliente,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // La entidad ya debe estar siendo trackeada cuando llega aquí
            // Solo guardar cambios
            await _contexto.SaveChangesAsync(cancellationToken);
            return cliente;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                MensajesLog.ErrorActualizarCliente,
                ex,
                new Dictionary<string, string>
                {
                    { ClaveLogIdCliente, cliente.IdClientes.ToString() },
                    { ClaveLogIdInterviniente, cliente.IdIntervinientes.ToString() }
                });
            throw new InvalidOperationException($"Error al actualizar cliente. ID: {cliente.IdClientes}", ex);
        }
    }

    /// <summary>
    /// Determina si se necesita hacer JOIN con Interviniente para aplicar filtros LIKE
    /// Siempre retorna true cuando hay filtros de búsqueda LIKE o IdCompania,
    /// ya que estos requieren acceso al Interviniente
    /// </summary>
    private static bool NecesitaJoinInterviniente(ConsultarClientesFiltros filtros)
    {
        return !string.IsNullOrWhiteSpace(filtros.NombresApellidos) ||
               !string.IsNullOrWhiteSpace(filtros.NumeroIdentificacion) ||
               !string.IsNullOrWhiteSpace(filtros.TextoBusquedaCombinada) ||
               !string.IsNullOrWhiteSpace(filtros.Busqueda) ||
               filtros.IdCompania.HasValue;
    }

    /// <summary>
    /// Indica si la búsqueda se puede resolver solo desde Intervinientes (texto o solo numérico por cédula/RUC)
    /// sin usar JOIN Clientes+Intervinientes ni Documentos. Solo cuando el único filtro es Busqueda.
    /// </summary>
    private static bool SePuedeResolverBusquedaDesdeIntervinientes(ConsultarClientesFiltros filtros)
    {
        if (string.IsNullOrWhiteSpace(filtros.Busqueda) || filtros.Busqueda.Trim().Length == 0)
        {
            return false;
        }

        return !filtros.IdCompania.HasValue &&
               string.IsNullOrWhiteSpace(filtros.NombresApellidos) &&
               string.IsNullOrWhiteSpace(filtros.NumeroIdentificacion) &&
               string.IsNullOrWhiteSpace(filtros.TextoBusquedaCombinada);
    }

    private const int MaxIdsIntervinientesResueltos = 10000;

    /// <summary>
    /// Obtiene IdIntervinientes que coinciden con la búsqueda por texto (nombre, apellido, identificación, razón social, ciudad).
    /// Si se indica idCompania, filtra por esa compañía (p. ej. GET clientes/buscar).
    /// </summary>
    private async Task<List<Guid>> ObtenerIdsIntervinientesPorBusquedaTextoAsync(
        string textoBusqueda,
        Guid? idCompania = null,
        CancellationToken cancellationToken = default)
    {
        var textoLower = textoBusqueda.Trim().ToLower();
        IQueryable<Entidades.Interviniente> q = _contexto.Intervinientes
            .AsNoTracking()
            .Where(i => i.Activo &&
                ((i.Nombres != null && i.Nombres.ToLower().Contains(textoLower)) ||
                 (i.Apellidos != null && i.Apellidos.ToLower().Contains(textoLower)) ||
                 (i.Nombres != null && i.Apellidos != null && (i.Nombres + " " + i.Apellidos).ToLower().Contains(textoLower)) ||
                 (i.RazonSocial != null && i.RazonSocial.ToLower().Contains(textoLower)) ||
                 (i.NumeroIdentificacion != null && i.NumeroIdentificacion.ToLower().Contains(textoLower)) ||
                 (i.IdCatCiudad != null && i.IdCatCiudad.ToLower().Contains(textoLower))));
        if (idCompania.HasValue)
        {
            q = q.Where(i => i.IdCompania == idCompania.Value);
        }

        var ids = await q
            .Select(i => i.IdIntervinientes)
            .OrderBy(id => id)
            .Take(MaxIdsIntervinientesResueltos)
            .ToListAsync(cancellationToken);

        return ids;
    }

    /// <summary>
    /// Obtiene IdIntervinientes que coinciden con la búsqueda solo numérica (cédula, RUC, pasaporte).
    /// </summary>
    private async Task<List<Guid>> ObtenerIdsIntervinientesPorBusquedaNumericaAsync(
        string textoNumerico,
        CancellationToken cancellationToken = default)
    {
        var textoLower = textoNumerico.Trim().ToLower();
        var ids = await _contexto.Intervinientes
            .AsNoTracking()
            .Where(i => i.Activo &&
                        i.NumeroIdentificacion != null &&
                        i.NumeroIdentificacion.ToLower().Contains(textoLower))
            .Select(i => i.IdIntervinientes)
            .OrderBy(id => id)
            .Take(MaxIdsIntervinientesResueltos)
            .ToListAsync(cancellationToken);

        return ids;
    }

    /// <summary>
    /// Obtiene IdClientes que son titular o contratante de una venta con documento cuyo NumeroCertificado contiene el texto.
    /// </summary>
    private async Task<List<Guid>> ObtenerIdsClientesPorNumeroCertificadoAsync(
        string textoNumerico,
        CancellationToken cancellationToken = default)
    {
        var textoLower = textoNumerico.Trim().ToLower();
        var idsTitular = _contexto.Documentos
            .AsNoTracking()
            .Where(d => d.NumeroCertificado != null && d.NumeroCertificado.ToLower().Contains(textoLower))
            .Join(_contexto.Ventas, d => d.IdVentas, v => v.IdVentas, (_, v) => v.IdClienteTipoTitular);
        var idsContratante = _contexto.Documentos
            .AsNoTracking()
            .Where(d => d.NumeroCertificado != null && d.NumeroCertificado.ToLower().Contains(textoLower))
            .Join(_contexto.Ventas, d => d.IdVentas, v => v.IdVentas, (_, v) => v.IdClienteTipoContratante);
        var ids = await idsTitular
            .Union(idsContratante)
            .Where(id => id != Guid.Empty)
            .Distinct()
            .OrderBy(id => id)
            .Take(MaxIdsIntervinientesResueltos)
            .ToListAsync(cancellationToken);

        return ids;
    }

    /// <summary>
    /// Aplica los filtros de búsqueda a la consulta de clientes.
    /// Si se pasan IDs pre-resueltos (por Intervinientes y/o por Documentos), se filtra por ellos y no se aplican
    /// filtros que dependen de Interviniente ni de Documentos.
    /// </summary>
    private IQueryable<Entidades.Cliente> AplicarFiltros(
        IQueryable<Entidades.Cliente> query,
        ConsultarClientesFiltros filtros,
        IReadOnlyList<Guid>? idsIntervinientesPreResueltos = null,
        IReadOnlyList<Guid>? idsClientesPorCertificadoPreResueltos = null)
    {
        var tieneIdsIntervinientes = idsIntervinientesPreResueltos != null && idsIntervinientesPreResueltos.Count > 0;
        var tieneIdsCertificado = idsClientesPorCertificadoPreResueltos != null && idsClientesPorCertificadoPreResueltos.Count > 0;
        if (tieneIdsIntervinientes || tieneIdsCertificado)
        {
            if (tieneIdsIntervinientes && tieneIdsCertificado)
            {
                query = query.Where(c => idsIntervinientesPreResueltos!.Contains(c.IdIntervinientes) || idsClientesPorCertificadoPreResueltos!.Contains(c.IdClientes));
            }
            else if (tieneIdsIntervinientes)
            {
                query = query.Where(c => idsIntervinientesPreResueltos!.Contains(c.IdIntervinientes));
            }
            else
            {
                query = query.Where(c => idsClientesPorCertificadoPreResueltos!.Contains(c.IdClientes));
            }
        }
        else
        {
            query = AplicarFiltroCompania(query, filtros);
            query = AplicarFiltroIdInterviniente(query, filtros);
            query = AplicarFiltroNombresApellidos(query, filtros);
            query = AplicarFiltroNumeroIdentificacion(query, filtros);
            query = AplicarFiltroBusquedaGeneral(query, filtros);

            if (!string.IsNullOrWhiteSpace(filtros.TextoBusquedaCombinada))
            {
                query = AplicarFiltroBusquedaCombinada(query, filtros.TextoBusquedaCombinada);
            }
        }

        query = AplicarFiltroRestriccionVentasCompletadasSponsor(query, filtros);
        query = AplicarFiltroIdsClientes(query, filtros);

        if (filtros.SoloConClienteEnVentas)
        {
            query = AplicarFiltroClienteEnVentas(query, filtros);
        }

        query = AplicarFiltrosCatalogo(query, filtros);

        return query;
    }

    /// <summary>
    /// Restringe a clientes que aparecen como contratante o titular en ventas completadas del sponsor.
    /// Evita materializar una lista enorme de IDs; la restricción se resuelve en BD con EXISTS.
    /// </summary>
    private IQueryable<Entidades.Cliente> AplicarFiltroRestriccionVentasCompletadasSponsor(
        IQueryable<Entidades.Cliente> query,
        ConsultarClientesFiltros filtros)
    {
        if (!filtros.IdSponsorRestriccionVentasCompletadas.HasValue ||
            filtros.IdsCatEstadoCompletadoRestriccion == null ||
            !filtros.IdsCatEstadoCompletadoRestriccion.Any())
        {
            return query;
        }

        var idSponsor = filtros.IdSponsorRestriccionVentasCompletadas.Value;
        var estadosLista = filtros.IdsCatEstadoCompletadoRestriccion
            .Where(e => !string.IsNullOrWhiteSpace(e))
            .Select(e => e!.Trim())
            .Distinct()
            .ToList();
        if (estadosLista.Count == 0)
        {
            return query;
        }

        return query.Where(c =>
            _contexto.Ventas.Any(v =>
                v.Activo
                && v.IdCompania == idSponsor
                && v.IdCatEstado != null
                && estadosLista.Contains(v.IdCatEstado)
                && (v.IdClienteTipoContratante == c.IdClientes || v.IdClienteTipoTitular == c.IdClientes)));
    }

    /// <summary>
    /// Restringe la consulta a clientes cuyo IdClientes está en la lista (ej. IDs obtenidos de ventas completadas).
    /// No se aplica si ya está activa la restricción por IdSponsorRestriccionVentasCompletadas (evita IN con miles de IDs).
    /// </summary>
    private static IQueryable<Entidades.Cliente> AplicarFiltroIdsClientes(
        IQueryable<Entidades.Cliente> query,
        ConsultarClientesFiltros filtros)
    {
        if (filtros.IdSponsorRestriccionVentasCompletadas.HasValue)
        {
            return query;
        }

        if (filtros.IdsClientes == null || !filtros.IdsClientes.Any())
        {
            return query;
        }

        var idsLista = filtros.IdsClientes.ToList();
        return query.Where(c => idsLista.Contains(c.IdClientes));
    }

    /// <summary>
    /// Aplica el filtro por compañía (obligatorio para búsquedas LIKE)
    /// </summary>
    private static IQueryable<Entidades.Cliente> AplicarFiltroCompania(
        IQueryable<Entidades.Cliente> query,
        ConsultarClientesFiltros filtros)
    {
        if (!filtros.IdCompania.HasValue)
        {
            return query;
        }

        return query.Where(c => c.Interviniente != null &&
                               c.Interviniente.IdCompania == filtros.IdCompania.Value &&
                               c.Interviniente.Activo);
    }

    /// <summary>
    /// Aplica el filtro por identificador de interviniente
    /// </summary>
    private static IQueryable<Entidades.Cliente> AplicarFiltroIdInterviniente(
        IQueryable<Entidades.Cliente> query,
        ConsultarClientesFiltros filtros)
    {
        if (!filtros.IdInterviniente.HasValue)
        {
            return query;
        }

        return query.Where(c => c.IdIntervinientes == filtros.IdInterviniente.Value);
    }

    /// <summary>
    /// Aplica el filtro LIKE en nombres y apellidos del Interviniente (case-insensitive)
    /// </summary>
    private static IQueryable<Entidades.Cliente> AplicarFiltroNombresApellidos(
        IQueryable<Entidades.Cliente> query,
        ConsultarClientesFiltros filtros)
    {
        if (string.IsNullOrWhiteSpace(filtros.NombresApellidos))
        {
            return query;
        }

        var textoBusqueda = filtros.NombresApellidos!.Trim().ToLower();
        return query.Where(c =>
            (c.Interviniente.Nombres != null && c.Interviniente.Nombres.ToLower().Contains(textoBusqueda)) ||
            (c.Interviniente.Apellidos != null && c.Interviniente.Apellidos.ToLower().Contains(textoBusqueda)) ||
            (c.Interviniente.Nombres != null && c.Interviniente.Apellidos != null &&
            (c.Interviniente.Nombres + " " + c.Interviniente.Apellidos).ToLower().Contains(textoBusqueda)) ||
            (c.Interviniente.RazonSocial != null && c.Interviniente.RazonSocial.ToLower().Contains(textoBusqueda)));
    }

    /// <summary>
    /// Aplica el filtro LIKE en número de identificación del Interviniente (case-insensitive)
    /// </summary>
    private static IQueryable<Entidades.Cliente> AplicarFiltroNumeroIdentificacion(
        IQueryable<Entidades.Cliente> query,
        ConsultarClientesFiltros filtros)
    {
        if (string.IsNullOrWhiteSpace(filtros.NumeroIdentificacion))
        {
            return query;
        }

        var numeroBusqueda = filtros.NumeroIdentificacion!.Trim().ToLower();
        return query.Where(c => c.Interviniente != null &&
                               c.Interviniente.NumeroIdentificacion != null &&
                               c.Interviniente.NumeroIdentificacion.ToLower().Contains(numeroBusqueda));
    }

    /// <summary>
    /// Aplica el filtro de búsqueda general:
    /// - Si la búsqueda es solo numérica: filtra por cédula/RUC/pasaporte (NumeroIdentificacion) o por número de certificado en Documentos.
    /// - Si incluye letras: busca en nombres, apellidos, razón social, número de identificación y ciudad.
    /// </summary>
    private IQueryable<Entidades.Cliente> AplicarFiltroBusquedaGeneral(
        IQueryable<Entidades.Cliente> query,
        ConsultarClientesFiltros filtros)
    {
        if (string.IsNullOrWhiteSpace(filtros.Busqueda))
        {
            return query;
        }

        var busquedaTrim = filtros.Busqueda!.Trim();
        var textoBusquedaLower = busquedaTrim.ToLower();
        var esSoloNumerico = busquedaTrim.Length > 0 && busquedaTrim.All(char.IsDigit);

        return esSoloNumerico
            ? AplicarFiltroBusquedaNumericaIncluyendoCertificado(query, textoBusquedaLower)
            : AplicarFiltroBusquedaPorInterviniente(query, textoBusquedaLower);
    }

    /// <summary>
    /// Búsqueda solo numérica: por identificación (cédula/RUC/pasaporte) en Intervinientes o por número de certificado en Documentos.
    /// </summary>
    private IQueryable<Entidades.Cliente> AplicarFiltroBusquedaNumericaIncluyendoCertificado(
        IQueryable<Entidades.Cliente> query,
        string textoBusquedaLower)
    {
        return query.Where(c =>
            (c.Interviniente != null &&
             c.Interviniente.NumeroIdentificacion != null &&
             c.Interviniente.NumeroIdentificacion.ToLower().Contains(textoBusquedaLower))
            ||
            _contexto.Ventas.Any(v =>
                (v.IdClienteTipoTitular == c.IdClientes || v.IdClienteTipoContratante == c.IdClientes)
                && _contexto.Documentos.Any(d =>
                    d.IdVentas == v.IdVentas
                    && d.NumeroCertificado != null
                    && d.NumeroCertificado.ToLower().Contains(textoBusquedaLower))));
    }

    /// <summary>
    /// Búsqueda por cédula, RUC, pasaporte (NumeroIdentificacion), nombres, apellidos, razón social o ciudad.
    /// </summary>
    private static IQueryable<Entidades.Cliente> AplicarFiltroBusquedaPorInterviniente(
        IQueryable<Entidades.Cliente> query,
        string textoBusquedaLower)
    {
        return query.Where(c => c.Interviniente != null &&
            (
                (c.Interviniente.Nombres != null && c.Interviniente.Nombres.ToLower().Contains(textoBusquedaLower)) ||
                (c.Interviniente.Apellidos != null && c.Interviniente.Apellidos.ToLower().Contains(textoBusquedaLower)) ||
                (c.Interviniente.Nombres != null && c.Interviniente.Apellidos != null &&
                 (c.Interviniente.Nombres + " " + c.Interviniente.Apellidos).ToLower().Contains(textoBusquedaLower)) ||
                (c.Interviniente.RazonSocial != null && c.Interviniente.RazonSocial.ToLower().Contains(textoBusquedaLower)) ||
                (c.Interviniente.NumeroIdentificacion != null && c.Interviniente.NumeroIdentificacion.ToLower().Contains(textoBusquedaLower)) ||
                (c.Interviniente.IdCatCiudad != null && c.Interviniente.IdCatCiudad.ToLower().Contains(textoBusquedaLower))
            ));
    }

    /// <summary>
    /// Aplica los filtros por catálogos (género, estado civil, provincia y ciudad de residencia)
    /// </summary>
    private static IQueryable<Entidades.Cliente> AplicarFiltrosCatalogo(
        IQueryable<Entidades.Cliente> query,
        ConsultarClientesFiltros filtros)
    {
        if (!string.IsNullOrWhiteSpace(filtros.IdCatGenero))
        {
            query = query.Where(c => c.IdCatGenero == filtros.IdCatGenero);
        }

        if (!string.IsNullOrWhiteSpace(filtros.IdCatEstadoCivil))
        {
            query = query.Where(c => c.IdCatEstadoCivil == filtros.IdCatEstadoCivil);
        }

        if (!string.IsNullOrWhiteSpace(filtros.IdCatProvinciaResidencia))
        {
            query = query.Where(c => c.IdCatProvinciaResidencia == filtros.IdCatProvinciaResidencia);
        }

        if (!string.IsNullOrWhiteSpace(filtros.IdCatCiudadResidencia))
        {
            query = query.Where(c => c.IdCatCiudadResidencia == filtros.IdCatCiudadResidencia);
        }

        return query;
    }

    /// <summary>
    /// Aplica búsqueda combinada: identificación (exacto/LIKE) O nombres/apellidos (LIKE) O razón social/nombre comercial (LIKE)
    /// </summary>
    private static IQueryable<Entidades.Cliente> AplicarFiltroBusquedaCombinada(
        IQueryable<Entidades.Cliente> query,
        string textoBusqueda)
    {
        var texto = textoBusqueda.Trim().ToLower();
        return query.Where(c =>
            c.Interviniente != null && (
                (c.Interviniente.NumeroIdentificacion != null &&
                 (c.Interviniente.NumeroIdentificacion.ToLower() == texto ||
                  c.Interviniente.NumeroIdentificacion.ToLower().Contains(texto))) ||
                (c.Interviniente.Nombres != null &&
                 c.Interviniente.Nombres.ToLower().Contains(texto)) ||
                (c.Interviniente.Apellidos != null &&
                 c.Interviniente.Apellidos.ToLower().Contains(texto)) ||
                (c.Interviniente.Nombres != null && c.Interviniente.Apellidos != null &&
                 (c.Interviniente.Nombres + " " + c.Interviniente.Apellidos).ToLower().Contains(texto)) ||
                (c.Interviniente.RazonSocial != null &&
                 c.Interviniente.RazonSocial.ToLower().Contains(texto)) ||
                (c.Interviniente.NombreComercial != null &&
                 c.Interviniente.NombreComercial.ToLower().Contains(texto))));
    }

    /// <summary>
    /// Filtra clientes que aparecen en Ventas como contratante O titular (incluye empresas cuando son contratante/titular).
    /// Si hay IdCompania en filtros, también restringe las ventas por compañía para mejorar el rendimiento.
    /// Usa EXISTS en BD para incluir explícitamente ambos roles y evitar problemas de traducción de Union+Contains en EF Core.
    /// </summary>
    private IQueryable<Entidades.Cliente> AplicarFiltroClienteEnVentas(
        IQueryable<Entidades.Cliente> query,
        ConsultarClientesFiltros filtros)
    {
        if (filtros.IdCompania.HasValue)
        {
            var idCompania = filtros.IdCompania.Value;
            return query.Where(c =>
                _contexto.Ventas.Any(v =>
                    v.Activo
                    && v.IdCompania == idCompania
                    && (v.IdClienteTipoContratante == c.IdClientes || v.IdClienteTipoTitular == c.IdClientes)));
        }

        return query.Where(c =>
            _contexto.Ventas.Any(v =>
                v.Activo
                && (v.IdClienteTipoContratante == c.IdClientes || v.IdClienteTipoTitular == c.IdClientes)));
    }
}

#pragma warning restore CA1310
