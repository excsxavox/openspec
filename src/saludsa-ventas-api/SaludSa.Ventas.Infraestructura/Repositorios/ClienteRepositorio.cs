using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Logging.Abstractions;
using Entidades = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Infraestructura.DbContext;

#pragma warning disable CA1862, CA1310 // Contains(string) sin StringComparison - se ignora por decisión del equipo; comparaciones usan ToLower() en búsqueda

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
            // Siempre incluir Interviniente para evitar consultas N+1
            // Filtrar solo clientes activos que tienen interviniente válido
            IQueryable<Entidades.Cliente> query = _contexto.Clientes
                .AsNoTracking()
                .Where(c => c.Activo && 
                           c.IdIntervinientes != Guid.Empty &&
                           c.Interviniente != null)
                .Include(c => c.Interviniente);

            // Aplicar filtros (el resultado es IQueryable, compatible con IIncludableQueryable)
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
                .ToListAsync(cancellationToken);
            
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
    /// Aplica los filtros de búsqueda a la consulta de clientes
    /// </summary>
    private IQueryable<Entidades.Cliente> AplicarFiltros(
        IQueryable<Entidades.Cliente> query,
        ConsultarClientesFiltros filtros)
    {
        query = AplicarFiltroRestriccionVentasCompletadasSponsor(query, filtros);
        query = AplicarFiltroIdsClientes(query, filtros);
        query = AplicarFiltroCompania(query, filtros);
        query = AplicarFiltroIdInterviniente(query, filtros);
        query = AplicarFiltroNombresApellidos(query, filtros);
        query = AplicarFiltroNumeroIdentificacion(query, filtros);
        query = AplicarFiltroBusquedaGeneral(query, filtros);
        
        if (!string.IsNullOrWhiteSpace(filtros.TextoBusquedaCombinada))
        {
            query = AplicarFiltroBusquedaCombinada(query, filtros.TextoBusquedaCombinada);
        }

        if (filtros.SoloConClienteEnVentas)
        {
            query = AplicarFiltroClienteEnVentas(query);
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
             (c.Interviniente.Nombres + " " + c.Interviniente.Apellidos).ToLower().Contains(textoBusqueda)));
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
    /// - Si la búsqueda es solo numérica: filtra por cédula/RUC/pasaporte (NumeroIdentificacion) o por número de certificado en documentos.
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
    /// Búsqueda solo numérica: por identificación (cédula/RUC) o por número de certificado en documentos de ventas.
    /// Incluye clientes que son titular o contratante de una venta con documento cuyo NumeroCertificado contiene el texto.
    /// </summary>
    private IQueryable<Entidades.Cliente> AplicarFiltroBusquedaNumericaIncluyendoCertificado(
        IQueryable<Entidades.Cliente> query,
        string textoBusquedaLower)
    {
        var textoLower = textoBusqueda.ToLowerInvariant();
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
        var textoLower = textoBusqueda.ToLowerInvariant();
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
    /// Filtra clientes que aparecen en Ventas como contratante O titular.
    /// Usa UNION para combinar ambos tipos de IDs y evitar duplicados.
    /// </summary>
    private IQueryable<Entidades.Cliente> AplicarFiltroClienteEnVentas(
        IQueryable<Entidades.Cliente> query)
    {
        // Obtener IDs de clientes que aparecen como contratantes
        var idsContratantes = _contexto.Ventas
            .Where(v => v.Activo)
            .Select(v => v.IdClienteTipoContratante)
            .Distinct();

        // Obtener IDs de clientes que aparecen como titulares
        var idsTitulares = _contexto.Ventas
            .Where(v => v.Activo)
            .Select(v => v.IdClienteTipoTitular)
            .Distinct();

        // Combinar ambos conjuntos usando UNION (Entity Framework traduce esto correctamente)
        var idsClientesEnVentas = idsContratantes
            .Union(idsTitulares);

        return query.Where(c => idsClientesEnVentas.Contains(c.IdClientes));
    }
}

#pragma warning restore CA1862, CA1310
