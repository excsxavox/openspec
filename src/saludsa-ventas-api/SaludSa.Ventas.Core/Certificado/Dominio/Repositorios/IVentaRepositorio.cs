using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

/// <summary>
/// Repositorio para operaciones de Venta
/// </summary>
public interface IVentaRepositorio
{
    /// <summary>
    /// Obtiene el estado actual de una venta
    /// </summary>
    Task<VentaEstadoActual?> ObtenerEstadoActualAsync(
        Guid ventaId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Actualiza el estado de una venta y opcionalmente la columna IdCatTipoVenta (GUID del catálogo CLASIFICACION_TIPO_VENTA).
    /// </summary>
    Task<bool> ActualizarEstadoAsync(
        Guid ventaId,
        string nuevoEstado,
        int usuarioId,
        string? observacion,
        long? idContratoAffinity = null,
        string? idCatTipoVenta = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta ventas con filtros y paginación
    /// </summary>
    Task<(List<Venta> Datos, int TotalRegistros)> ConsultarAsync(
        ConsultarVentasFiltros filtros,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta todas las ventas con filtros (sin paginación)
    /// </summary>
    Task<List<Venta>> ConsultarTodosAsync(
        ConsultarVentasFiltros filtros,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene una venta por su ID (sin tracking, para consultas)
    /// </summary>
    Task<Venta?> ObtenerPorIdAsync(
        Guid idVentas,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene una venta por IdContratoAffinity (sin tracking, para consultas).
    /// Aprovecha el índice IX_Ventas_IdContratoAffinity.
    /// </summary>
    /// <param name="idContratoAffinity">Identificador del contrato en Affinity.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Venta encontrada o null si no existe.</returns>
    Task<Venta?> ObtenerPorIdContratoAffinityAsync(
        long idContratoAffinity,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene una venta por su ID con tracking (para actualizaciones)
    /// </summary>
    Task<Venta?> ObtenerPorIdConTrackingAsync(
        Guid idVentas,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea una nueva venta
    /// </summary>
    Task<Venta> CrearAsync(
        Venta venta,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza una venta existente
    /// </summary>
    Task<Venta> ActualizarAsync(
        Venta venta,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Cuenta las ventas completadas de un vendedor en un rango de fechas
    /// </summary>
    Task<int> ContarVentasCompletadasAsync(
        Guid idVendedor,
        DateTime fechaDesde,
        DateTime fechaHasta,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta ventas con filtros y carga en la misma consulta el documento principal (activo, más reciente por FechaCreacion).
    /// Un solo round-trip a BD; útil para listados de productos del cliente.
    /// </summary>
    Task<List<VentaConDocumentoPrincipal>> ConsultarVentasConDocumentoPrincipalAsync(
        ConsultarVentasFiltros filtros,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los IDs de clientes únicos que aparecen como contratante o titular en ventas completadas del sponsor.
    /// Optimizado: solo proyecta IDs en BD (sin cargar entidades completas). Usar para listado ficha-cliente/clientes.
    /// </summary>
    Task<List<Guid>> ObtenerIdsClientesUnicosVentasCompletadasAsync(
        Guid idSponsor,
        IEnumerable<string> idsCatEstadoCompletado,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene una página de IDs de clientes únicos (contratante/titular) en ventas completadas del sponsor, con total de registros.
    /// La paginación se aplica en BD sobre el conjunto de IDs únicos; evita cargar 100k+ IDs en memoria.
    /// </summary>
    Task<(List<Guid> Ids, int TotalRegistros)> ObtenerIdsClientesUnicosVentasCompletadasPaginadoAsync(
        Guid idSponsor,
        IEnumerable<string> idsCatEstadoCompletado,
        int pagina,
        int tamanoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene solo IdCliente, IdCompania y flags de rol (Titular/Contratante) para ventas completadas de los clientes indicados.
    /// Evita cargar entidades Venta completas; usar para listado ficha-cliente/clientes.
    /// </summary>
    Task<List<VentaRolMinimo>> ObtenerVentasRolMinimoParaClientesAsync(
        IEnumerable<Guid> idsClientes,
        Guid? idCompania,
        IEnumerable<string> idsCatEstadoCompletado,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los IdClientes distintos: los de la lista semilla más titular y contratante de ventas activas de la compañía
    /// donde algún id semilla figura como titular o contratante. Permite consultar métodos de pago del contratante al buscar por cédula del titular.
    /// </summary>
    /// <param name="idsClientesSemilla">IDs de cliente obtenidos por interviniente (cédula).</param>
    /// <param name="idCompania">Compañía del tenant.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Conjunto unión de semilla, titulares y contratantes vinculados en ventas activas.</returns>
    Task<List<Guid>> ObtenerIdsClientesVinculadosTitularContratanteEnVentasAsync(
        IReadOnlyList<Guid> idsClientesSemilla,
        Guid idCompania,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Dato mínimo de venta para determinar rol del cliente (Titular/Contratante) e IdCompania.
/// El rol lo define la venta: IdClienteTipoContratante e IdClienteTipoTitular en Ventas relacionan IdCliente con su rol en esa venta.
/// </summary>
public record VentaRolMinimo(Guid IdCliente, Guid IdCompania, bool EsTitular, bool EsContratante);

/// <summary>
/// Resultado de venta con su documento principal (el más reciente activo).
/// </summary>
public record VentaConDocumentoPrincipal(Venta Venta, Documento? DocumentoPrincipal);

/// <summary>
/// Filtros para consultar ventas
/// </summary>
public record ConsultarVentasFiltros(
    Guid? IdCompania = null,
    /// <summary>Si tiene valores, filtra <c>Ventas.IdCompania IN (...)</c> (ej. tenants hijos de Administrador de Servicios). Tiene prioridad sobre <see cref="IdCompania"/>.</summary>
    IEnumerable<Guid>? IdsCompania = null,
    Guid? IdVentas = null,
    Guid? IdCliente = null,
    IEnumerable<Guid>? IdsClientes = null, // Para buscar por múltiples clientes (contratante o titular)
    Guid? IdInterviniente = null,  // Renombrado de IdPersona para mejor entendimiento de negocio
    string? IdCatEtapa = null,
    string? IdCatEstado = null,
    IEnumerable<string>? IdsCatEstado = null, // Para filtrar por múltiples estados (ej. Activo, Anulado, Cancelado)
    IEnumerable<string>? EstadosAffinity = null, // Filtro directo por campo EstadoAffinity de la tabla Ventas (WHERE IN)
    bool? SoloVentasConDocumentoConNumeroCertificado = null, // true = solo ventas que tienen al menos un documento con NumeroCertificado
    bool? SoloVentasPendientesDigitalizacion = null, // true = tienen certificado y ningún documento con CodigoDigitalizacion
    bool? SoloVentasDigitalizadas = null, // true = al menos un documento con CodigoDigitalizacion
    string? IdCatTipoVenta = null,
    Guid? IdVendedor = null,
    IEnumerable<Guid>? IdsVendedores = null, // Filtro por múltiples vendedores (WHERE IdVendedor IN)
    int? IdGrupoProducto = null,
    int? IdProducto = null,
    int? IdPlan = null,
    IEnumerable<int>? IdsGrupoProducto = null,
    IEnumerable<int>? IdsProducto = null,
    IEnumerable<int>? IdsPlan = null,
    Guid? IdJerarquiaZona = null,
    IEnumerable<Guid>? IdsJerarquiaZona = null,
    Guid? IdLugar = null,
    IEnumerable<Guid>? IdsLugares = null,
    decimal? MontoMinimo = null,
    decimal? MontoMaximo = null,
    DateTime? FechaCreacionDesde = null,
    DateTime? FechaCreacionHasta = null,
    DateTime? FechaVentaDesde = null,
    DateTime? FechaVentaHasta = null,
    /// <summary>Cuando es true (default), solo se devuelven ventas con Activo = true. Cuando es false, se incluyen activas e inactivas.</summary>
    bool SoloVentasActivas = true);