using Entidades = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;

/// <summary>
/// Repositorio para operaciones de Cliente
/// </summary>
public interface IClienteRepositorio
{
    /// <summary>
    /// Consulta clientes con filtros y paginación
    /// </summary>
    Task<(List<Entidades.Cliente> Datos, int TotalRegistros)> ConsultarAsync(
        ConsultarClientesFiltros filtros,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta todos los clientes con filtros (sin paginación)
    /// </summary>
    Task<List<Entidades.Cliente>> ConsultarTodosAsync(
        ConsultarClientesFiltros filtros,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta clientes con filtros y paginación, siempre incluyendo Interviniente
    /// </summary>
    Task<(List<Entidades.Cliente> Datos, int TotalRegistros)> ConsultarConIntervinienteAsync(
        ConsultarClientesFiltros filtros,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta todos los clientes con filtros (sin paginación), siempre incluyendo Interviniente
    /// </summary>
    Task<List<Entidades.Cliente>> ConsultarTodosConIntervinienteAsync(
        ConsultarClientesFiltros filtros,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un cliente por su ID (sin tracking, para consultas)
    /// </summary>
    Task<Entidades.Cliente?> ObtenerPorIdAsync(
        Guid idCliente,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un cliente por su ID con tracking (para actualizaciones)
    /// </summary>
    Task<Entidades.Cliente?> ObtenerPorIdConTrackingAsync(
        Guid idCliente,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un cliente por ID de interviniente
    /// (Renombrado de Persona para mejor entendimiento de negocio)
    /// </summary>
    Task<Entidades.Cliente?> ObtenerPorIdIntervinienteAsync(
        Guid idInterviniente,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene múltiples clientes por sus IDs con sus intervinientes cargados
    /// </summary>
    Task<List<Entidades.Cliente>> ObtenerPorIdsConIntervinienteAsync(
        IEnumerable<Guid> idsClientes,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los titulares asociados a cada contratante en ventas activas (IdClienteTipoTitular distinto de IdClienteTipoContratante).
    /// </summary>
    Task<IReadOnlyDictionary<Guid, List<Entidades.Cliente>>> ObtenerTitularesAsociadosPorContratantesAsync(
        IReadOnlyList<Guid> idsContratantes,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta IDs de clientes para listado ficha cliente con flujo Intervinientes → Clientes → Ventas.
    /// Primero filtra intervinientes (IdCompania, Busqueda), luego clientes activos, luego restringe a ventas completadas del sponsor.
    /// </summary>
    Task<(List<Guid> IdsClientes, int TotalRegistros)> ConsultarIdsClientesParaListadoDesdeIntervinientesAsync(
        ConsultarClientesFiltros filtros,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea un nuevo cliente
    /// </summary>
    Task<Entidades.Cliente> CrearAsync(
        Entidades.Cliente cliente,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza un cliente existente
    /// </summary>
    Task<Entidades.Cliente> ActualizarAsync(
        Entidades.Cliente cliente,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Filtros para consultar clientes
/// </summary>
public record ConsultarClientesFiltros(
    Guid? IdCompania = null,  // Filtro por compañía (obligatorio para búsquedas LIKE)
    Guid? IdInterviniente = null,  // Renombrado de IdPersona para mejor entendimiento de negocio
    string? IdCatGenero = null,
    string? IdCatEstadoCivil = null,
    string? IdCatProvinciaResidencia = null,
    string? IdCatCiudadResidencia = null,
    string? NombresApellidos = null,  // Búsqueda LIKE en Nombres + Apellidos del Interviniente relacionado
    string? NumeroIdentificacion = null,  // Búsqueda LIKE en NumeroIdentificacion del Interviniente relacionado
    string? TextoBusquedaCombinada = null,  // Búsqueda combinada: identificación O nombres/apellidos O razón social/nombre comercial
    bool SoloConClienteEnVentas = false,  // Solo clientes que aparecen en Ventas como contratante O titular
    string? Busqueda = null,  // Búsqueda general: nombre, identificación, ubicación del Interviniente y/o Ventas.Documentos.NumeroCertificado
    IEnumerable<Guid>? IdsClientes = null,  // Si está definido y no vacío, solo se devuelven clientes cuyo IdClientes está en esta lista (ej. IDs de ventas completadas)
    Guid? IdSponsorRestriccionVentasCompletadas = null,  // Si está definido, restringe a clientes que aparecen en ventas completadas de este sponsor (evita pasar IdsClientes con muchos IDs)
    IEnumerable<string>? IdsCatEstadoCompletadoRestriccion = null);  // Códigos/GUID de estado completado para la restricción anterior
