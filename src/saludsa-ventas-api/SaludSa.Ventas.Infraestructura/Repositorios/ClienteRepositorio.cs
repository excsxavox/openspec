using Microsoft.EntityFrameworkCore;
using SaludSa.Compartido.Aplicacion.Helpers;
using SaludSa.Compartido.Logging.Abstractions;
using Entidades = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Infraestructura.DbContext;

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

        var textoBusqueda = filtros.NombresApellidos!.Trim().ToUpper();
#pragma warning disable CA1862 // Prefer using 'string.Equals(string, StringComparison)' - Falso positivo: EF Core traduce ToUpper() a SQL eficientemente
        return query.Where(c =>
            (c.Interviniente.Nombres != null && c.Interviniente.Nombres.ToUpper().Contains(textoBusqueda)) ||
            (c.Interviniente.Apellidos != null && c.Interviniente.Apellidos.ToUpper().Contains(textoBusqueda)) ||
            (c.Interviniente.Nombres != null && c.Interviniente.Apellidos != null &&
             (c.Interviniente.Nombres.ToUpper() + " " + c.Interviniente.Apellidos.ToUpper()).Contains(textoBusqueda)));
#pragma warning restore CA1862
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

        var numeroBusqueda = filtros.NumeroIdentificacion!.Trim();
#pragma warning disable CA1862 // Prefer using 'string.Equals(string, StringComparison)' - Falso positivo: EF Core traduce ToUpper() a SQL eficientemente
        return query.Where(c => c.Interviniente != null &&
                               c.Interviniente.NumeroIdentificacion != null &&
                               c.Interviniente.NumeroIdentificacion.ToUpper().Contains(numeroBusqueda));
#pragma warning restore CA1862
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
        var textoBusqueda = busquedaTrim.ToUpper();
        var esSoloNumerico = busquedaTrim.Length > 0 && busquedaTrim.All(char.IsDigit);

        return esSoloNumerico
            ? AplicarFiltroBusquedaNumericaIncluyendoCertificado(query, textoBusqueda)
            : AplicarFiltroBusquedaPorInterviniente(query, textoBusqueda);
    }

    /// <summary>
    /// Búsqueda solo numérica: por identificación (cédula/RUC) o por número de certificado en documentos de ventas.
    /// Incluye clientes que son titular o contratante de una venta con documento cuyo NumeroCertificado contiene el texto.
    /// </summary>
    private IQueryable<Entidades.Cliente> AplicarFiltroBusquedaNumericaIncluyendoCertificado(
        IQueryable<Entidades.Cliente> query,
        string textoBusqueda)
    {
        return query.Where(c =>
            (c.Interviniente != null &&
             c.Interviniente.NumeroIdentificacion != null &&
             c.Interviniente.NumeroIdentificacion.ToUpper().Contains(textoBusqueda))
            ||
            _contexto.Ventas.Any(v =>
                (v.IdClienteTipoTitular == c.IdClientes || v.IdClienteTipoContratante == c.IdClientes)
                && _contexto.Documentos.Any(d =>
                    d.IdVentas == v.IdVentas
                    && d.NumeroCertificado != null
                    && d.NumeroCertificado.ToUpper().Contains(textoBusqueda))));
    }

    /// <summary>
    /// Filtra solo por número de identificación (cédula, RUC, pasaporte). Se usa cuando la búsqueda es únicamente numérica.
    /// </summary>
    private static IQueryable<Entidades.Cliente> AplicarFiltroBusquedaSoloPorIdentificacion(
        IQueryable<Entidades.Cliente> query,
        string textoBusqueda)
    {
        return query.Where(c => c.Interviniente != null &&
                               c.Interviniente.NumeroIdentificacion != null &&
                               c.Interviniente.NumeroIdentificacion.ToUpper().Contains(textoBusqueda));
    }

    /// <summary>
    /// Búsqueda por número de certificado (menor a 9 dígitos): documentos + ventas y coincidencia por interviniente o por ID de cliente en certificados.
    /// Usa ToUpper().Contains para que EF Core pueda traducir a SQL.
    /// </summary>
    private IQueryable<Entidades.Cliente> AplicarFiltroBusquedaPorCertificado(
        IQueryable<Entidades.Cliente> query,
        string textoBusqueda)
    {
        var documentosConCertificado = _contexto.Documentos
            .Where(d => d.NumeroCertificado != null && d.NumeroCertificado.ToUpper().Contains(textoBusqueda))
            .Join(_contexto.Ventas, d => d.IdVentas, v => v.IdVentas, (_, v) => v);
        var idsTitulares = documentosConCertificado.Select(v => v.IdClienteTipoTitular).Where(id => id != Guid.Empty);
        var idsContratantes = documentosConCertificado.Select(v => v.IdClienteTipoContratante).Where(id => id != Guid.Empty);
        var idsClientesPorCertificado = idsTitulares.Union(idsContratantes);

        return query.Where(c => c.Interviniente != null &&
            (
                (c.Interviniente.Nombres != null && c.Interviniente.Nombres.ToUpper().Contains(textoBusqueda)) ||
                (c.Interviniente.Apellidos != null && c.Interviniente.Apellidos.ToUpper().Contains(textoBusqueda)) ||
                (c.Interviniente.Nombres != null && c.Interviniente.Apellidos != null &&
                 (c.Interviniente.Nombres.ToUpper() + " " + c.Interviniente.Apellidos.ToUpper()).Contains(textoBusqueda)) ||
                (c.Interviniente.RazonSocial != null && c.Interviniente.RazonSocial.ToUpper().Contains(textoBusqueda)) ||
                (c.Interviniente.NumeroIdentificacion != null && c.Interviniente.NumeroIdentificacion.ToUpper().Contains(textoBusqueda)) ||
                (c.Interviniente.IdCatCiudad != null && c.Interviniente.IdCatCiudad.ToUpper().Contains(textoBusqueda)) ||
                idsClientesPorCertificado.Contains(c.IdClientes)
            ));
    }

    /// <summary>
    /// Búsqueda por cédula, RUC, pasaporte (NumeroIdentificacion), nombres, apellidos, razón social o ciudad.
    /// Usa ToUpper().Contains para que EF Core pueda traducir a SQL (Contains con StringComparison no se traduce).
    /// </summary>
    private static IQueryable<Entidades.Cliente> AplicarFiltroBusquedaPorInterviniente(
        IQueryable<Entidades.Cliente> query,
        string textoBusqueda)
    {
        return query.Where(c => c.Interviniente != null &&
            (
                (c.Interviniente.Nombres != null && c.Interviniente.Nombres.ToUpper().Contains(textoBusqueda)) ||
                (c.Interviniente.Apellidos != null && c.Interviniente.Apellidos.ToUpper().Contains(textoBusqueda)) ||
                (c.Interviniente.Nombres != null && c.Interviniente.Apellidos != null &&
                 (c.Interviniente.Nombres.ToUpper() + " " + c.Interviniente.Apellidos.ToUpper()).Contains(textoBusqueda)) ||
                (c.Interviniente.RazonSocial != null && c.Interviniente.RazonSocial.ToUpper().Contains(textoBusqueda)) ||
                (c.Interviniente.NumeroIdentificacion != null && c.Interviniente.NumeroIdentificacion.ToUpper().Contains(textoBusqueda)) ||
                (c.Interviniente.IdCatCiudad != null && c.Interviniente.IdCatCiudad.ToUpper().Contains(textoBusqueda))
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
        var texto = textoBusqueda.Trim().ToUpper();

#pragma warning disable CA1862 // EF Core traduce ToUpper() a SQL eficientemente
        return query.Where(c =>
            c.Interviniente != null && (
                (c.Interviniente.NumeroIdentificacion != null &&
                 (c.Interviniente.NumeroIdentificacion == textoBusqueda.Trim() ||
                  c.Interviniente.NumeroIdentificacion.ToUpper().Contains(texto))) ||
                (c.Interviniente.Nombres != null &&
                 c.Interviniente.Nombres.ToUpper().Contains(texto)) ||
                (c.Interviniente.Apellidos != null &&
                 c.Interviniente.Apellidos.ToUpper().Contains(texto)) ||
                (c.Interviniente.Nombres != null && c.Interviniente.Apellidos != null &&
                 (c.Interviniente.Nombres.ToUpper() + " " + c.Interviniente.Apellidos.ToUpper()).Contains(texto)) ||
                (c.Interviniente.RazonSocial != null &&
                 c.Interviniente.RazonSocial.ToUpper().Contains(texto)) ||
                (c.Interviniente.NombreComercial != null &&
                 c.Interviniente.NombreComercial.ToUpper().Contains(texto))));
#pragma warning restore CA1862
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
