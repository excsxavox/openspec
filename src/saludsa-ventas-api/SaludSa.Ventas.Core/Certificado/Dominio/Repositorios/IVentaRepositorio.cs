using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;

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
    /// Cuenta ventas en estado completado con <c>IdContratoAffinity</c> informado, de la compañía y lugares indicados,
    /// cuya <see cref="Venta.FechaVenta"/> cae en el mes de <paramref name="primerDiaMes"/> (inclusive).
    /// Si <paramref name="excluirIdVendedor"/> tiene valor distinto de vacío, no cuenta las ventas de ese vendedor
    /// (p. ej. excluir ventas propias del gerente para dejar solo el equipo de asesores).
    /// </summary>
    /// <param name="idCompania">Tenant de negocio.</param>
    /// <param name="idsLugar">Lugares (agencia / filtro de zonificación); si está vacío devuelve 0.</param>
    /// <param name="primerDiaMes">Primer día del mes calendario (se usa solo año-mes).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <param name="excluirIdVendedor">Opcional. Vendedor cuyas ventas se omiten del conteo; null o vacío no excluye.</param>
    /// <returns>Cantidad de ventas que cumplen criterios.</returns>
    Task<int> ContarVentasCompletadasConContratoAffinityPorLugaresYMesAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid> idsLugar,
        DateTime primerDiaMes,
        CancellationToken cancellationToken = default,
        Guid? excluirIdVendedor = null);

    /// <summary>
    /// Cuenta ventas completadas del vendedor en el mes de <paramref name="primerDiaMes"/>, con <c>IdContratoAffinity</c>
    /// informado y positivo y <see cref="Venta.FechaVenta"/> en ese mes (mismo universo «Affinity mensual» que por lugares, acotado al vendedor).
    /// </summary>
    /// <param name="idCompania">Tenant de negocio.</param>
    /// <param name="idVendedor">Vendedor autenticado; si es vacío devuelve 0.</param>
    /// <param name="primerDiaMes">Primer día del mes calendario (solo año-mes).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Cantidad de ventas que cumplen criterios.</returns>
    Task<int> ContarVentasCompletadasConContratoAffinityPorVendedorYMesAsync(
        Guid idCompania,
        Guid idVendedor,
        DateTime primerDiaMes,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Cuenta <see cref="Venta.IdVendedor"/> distintos (no vacío) con al menos una venta en el mismo universo que
    /// <see cref="ContarVentasCompletadasConContratoAffinityPorLugaresYMesAsync"/>; no consulta <c>ZonificacionVenta</c>.
    /// </summary>
    /// <param name="idCompania">Tenant de negocio.</param>
    /// <param name="idsLugar">Lugares del reporte; si está vacío devuelve 0.</param>
    /// <param name="primerDiaMes">Primer día del mes calendario de <see cref="Venta.FechaVenta"/>.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Cantidad de vendedores distintos que cumplen criterios.</returns>
    Task<int> ContarVendedoresDistintosPorVentasCompletadasConAffinityPorLugaresYMesAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid> idsLugar,
        DateTime primerDiaMes,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Cuenta <see cref="Venta.IdVendedor"/> distintos (no vacío) con al menos una venta en el mismo universo que
    /// <see cref="ContarVentasCompletadasConAffinityYPrimeraCuotaCubPagadaEnMesPorLugaresAsync"/>: ventas completadas con <c>IdContratoAffinity</c> y <see cref="Venta.FechaVenta"/> en el mes,
    /// con fila en <c>TEMP_HIS_CUB_PRIMER_CUOTA</c> donde <c>ID_CLIENTE_PLAN_PRODUCTO</c> coincide con el contrato
    /// y <c>CMP_FECHA_PAGADA</c> cae en ese mismo mes calendario.
    /// </summary>
    /// <param name="idCompania">Tenant de negocio.</param>
    /// <param name="idsLugar">Lugares del reporte; si está vacío devuelve 0.</param>
    /// <param name="primerDiaMes">Primer día del mes calendario (de venta y de <c>CMP_FECHA_PAGADA</c> en CUB).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Cantidad de vendedores distintos que aportan al cómputo de puntos cobrados del mes.</returns>
    Task<int> ContarVendedoresDistintosPorVentasCompletadasConAffinityYCubPrimeraCuotaPorLugaresYMesAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid> idsLugar,
        DateTime primerDiaMes,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Igual criterio que <see cref="ContarVendedoresDistintosPorVentasCompletadasConAffinityYCubPrimeraCuotaPorLugaresYMesAsync"/>,
    /// pero devuelve un conteo por cada <c>IdLugar</c> solicitado (0 si no hubo ventas válidas en ese lugar).
    /// </summary>
    Task<Dictionary<Guid, int>> ContarVendedoresDistintosCubPorCadaLugarEnMesAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid> idsLugar,
        DateTime primerDiaMes,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Igual universo que <see cref="ContarVentasCompletadasConContratoAffinityPorLugaresYMesAsync"/> desglosado por lugar.
    /// </summary>
    Task<Dictionary<Guid, int>> ContarVentasAffinityCompletadasPorCadaLugarEnMesAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid> idsLugar,
        DateTime primerDiaMes,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Igual universo que <see cref="ContarVentasCompletadasConAffinityYPrimeraCuotaCubPagadaEnMesPorLugaresAsync"/> desglosado por lugar.
    /// </summary>
    Task<Dictionary<Guid, int>> ContarVentasCubPagadasEnMesPorCadaLugarAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid> idsLugar,
        DateTime primerDiaMes,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Igual universo que <see cref="ContarVentasCompletadasConContratoAffinityYDocumentoDigitalizadoPorLugaresYMesAsync"/> desglosado por lugar.
    /// </summary>
    Task<Dictionary<Guid, int>> ContarVentasAffinityDigitalizadasPorCadaLugarEnMesAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid> idsLugar,
        DateTime primerDiaMes,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Cuenta ventas en el mismo universo que <see cref="ContarVentasCompletadasConContratoAffinityPorLugaresYMesAsync"/> que además
    /// tienen al menos un documento activo en <c>[Ventas].[Documentos]</c> con <c>CodigoDigitalizacion</c> no blanco.
    /// </summary>
    Task<int> ContarVentasCompletadasConContratoAffinityYDocumentoDigitalizadoPorLugaresYMesAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid> idsLugar,
        DateTime primerDiaMes,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Cuenta ventas completadas con <c>IdContratoAffinity</c> y <see cref="Venta.FechaVenta"/> en el mes de <paramref name="primerDiaMes"/>,
    /// con registro de primera cuota pagada en ese mes en <c>TEMP_HIS_CUB_PRIMER_CUOTA</c>
    /// (<c>ID_CLIENTE_PLAN_PRODUCTO</c> = contrato, <c>CMP_FECHA_PAGADA</c> en el mes). Un conteo por venta (validación de pago), no suma ponderada por plan.
    /// </summary>
    Task<int> ContarVentasCompletadasConAffinityYPrimeraCuotaCubPagadaEnMesPorLugaresAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid> idsLugar,
        DateTime primerDiaMes,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Cuenta ventas completadas de un vendedor en el mes indicado, con contrato Affinity y evidencia de primera cuota pagada en CUB en el mismo mes calendario.
    /// </summary>
    Task<int> ContarVentasCompletadasConAffinityYPrimeraCuotaCubPagadaEnMesPorVendedorAsync(
        Guid idCompania,
        Guid idVendedor,
        DateTime primerDiaMes,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene por lote el estado agregado de primera cuota en CUB (<c>TEMP_HIS_CUB_PRIMER_CUOTA</c>)
    /// para cada <c>IdContratoAffinity</c> (existencia y máxima <c>CmpFechaPagada</c>); no aplica filtro por mes calendario.
    /// </summary>
    /// <param name="idsContratoAffinity">Identificadores de contrato Affinity; vacío devuelve diccionario vacío.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Diccionario por id de contrato; contratos sin filas no aparecen.</returns>
    Task<Dictionary<long, PrimeraCuotaPorContratoAffinityLectura>> ObtenerPrimeraCuotaPorContratosAffinityAsync(
        IReadOnlyCollection<long> idsContratoAffinity,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Devuelve los <c>IdVentas</c> que tienen al menos un documento <b>activo</b> en <c>Ventas.Documentos</c>
    /// con <c>CodigoDigitalizacion</c> no nulo, no vacío y no solo espacios (tras <c>TRIM</c> en base de datos).
    /// </summary>
    Task<HashSet<Guid>> ObtenerIdsVentasConCodigoDigitalizacionAsync(
        IReadOnlyCollection<Guid> idsVentas,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Devuelve los <c>IdVentas</c> que tienen al menos un documento <b>activo</b> en <c>Ventas.Documentos</c>
    /// con <c>NumeroCertificado</c> no nulo, no vacío y no solo espacios (tras <c>TRIM</c> en base de datos).
    /// </summary>
    Task<HashSet<Guid>> ObtenerIdsVentasConNumeroCertificadoEnDocumentosActivosAsync(
        IReadOnlyCollection<Guid> idsVentas,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lista ventas completadas con <c>IdContratoAffinity</c> y <see cref="Venta.FechaVenta"/> en el mes de <paramref name="primerDiaMes"/>,
    /// con registro de pago en CUB en ese mes (<c>ID_CLIENTE_PLAN_PRODUCTO</c> / <c>CMP_FECHA_PAGADA</c>); mismo criterio que <see cref="ContarVentasCompletadasConAffinityYPrimeraCuotaCubPagadaEnMesPorLugaresAsync"/>.
    /// </summary>
    Task<List<Venta>> ListarVentasParaDetallePuntosPorMesEnLugaresAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid> idsLugar,
        DateTime primerDiaMes,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lista ventas completadas cuya <see cref="Venta.FechaVenta"/> cae en el rango indicado,
    /// con <see cref="Venta.IdContratoAffinity"/> informado y estrictamente positivo (excluye nulo, cero y negativos),
    /// unidas a <c>TEMP_HIS_CUB_PRIMER_CUOTA</c> por <c>ID_CLIENTE_PLAN_PRODUCTO</c> = <see cref="Venta.IdContratoAffinity"/>
    /// (solo filas CUB con identificador de contrato positivo).
    /// Tras un único acceso a BD, agrupa el resultado por mes calendario de <see cref="Venta.FechaVenta"/>.
    /// El filtro temporal aplica solo a la fecha de venta; no restringe <c>CMP_FECHA_PAGADA</c>.
    /// </summary>
    /// <param name="idCompania">Tenant de negocio.</param>
    /// <param name="idsLugar">Si tiene elementos, restringe <c>IdLugar</c>; si es null o vacío no filtra por lugar.</param>
    /// <param name="fechaVentaDesde">Inicio inclusivo del rango (parte fecha).</param>
    /// <param name="fechaVentaHastaInclusive">Fin inclusivo del rango (parte fecha).</param>
    /// <param name="idVendedor">Si tiene valor distinto de <see cref="Guid.Empty"/>, restringe <c>IdVendedor</c> de la venta.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Meses con al menos una fila (orden cronológico); no incluye meses sin ventas (usar completado de rango en capa aplicación si aplica).</returns>
    Task<List<VentasPrimeraCuotaCubPorMesLectura>> ListarVentasConPrimeraCuotaCubPorRangoFechaVentaAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid>? idsLugar,
        DateTime fechaVentaDesde,
        DateTime fechaVentaHastaInclusive,
        Guid? idVendedor = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Agrupa por mes calendario de <see cref="Venta.FechaVenta"/> las ventas completadas y activas con <c>IdContratoAffinity</c> informado y positivo,
    /// sin consultar <c>TEMP_HIS_CUB_PRIMER_CUOTA</c>. <see cref="VentasPrimeraCuotaCubPorMesLectura.Filas"/> queda vacío; <see cref="VentasPrimeraCuotaCubPorMesLectura.Cantidad"/>
    /// es el número de ventas en el mes y <see cref="VentasPrimeraCuotaCubPorMesLectura.NumeroEjecutivosDistintos"/> los <c>IdVendedor</c> distintos.
    /// </summary>
    /// <param name="idCompania">Tenant de negocio.</param>
    /// <param name="idsLugar">Si tiene elementos, restringe <c>IdLugar</c>; si es null o vacío no filtra por lugar.</param>
    /// <param name="fechaVentaDesde">Inicio inclusivo del rango (parte fecha).</param>
    /// <param name="fechaVentaHastaInclusive">Fin inclusivo del rango (parte fecha).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Meses con al menos una venta (orden cronológico); no completa meses vacíos del rango.</returns>
    Task<List<VentasPrimeraCuotaCubPorMesLectura>> AgruparVentasCompletadasConContratoAffinityPorRangoFechaVentaAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid>? idsLugar,
        DateTime fechaVentaDesde,
        DateTime fechaVentaHastaInclusive,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Incentivos por agencia (flujo Hunter): ventas completadas y activas cuya <see cref="Venta.FechaVenta"/> cae en el rango,
    /// enlazadas a <c>Ventas.ZonificacionVenta</c> activa de la misma compañía con <c>IdUsuario</c> = <see cref="Venta.IdVendedor"/>.
    /// Si <paramref name="idsLugar"/> tiene elementos, solo zonificaciones con <c>IdLugar</c> en ese conjunto. No usa CUB ni <c>IdContratoAffinity</c>.
    /// Agrupa por mes calendario de <see cref="Venta.FechaVenta"/>; <see cref="VentasPrimeraCuotaCubPorMesLectura.Cantidad"/> es número de <c>IdVentas</c> distintos
    /// (evita duplicar si un vendedor tiene varias filas de zonificación). <see cref="VentasPrimeraCuotaCubPorMesLectura.NumeroEjecutivosDistintos"/> es número de <c>IdVendedor</c> distintos en ese mes en el mismo conjunto.
    /// <see cref="VentasPrimeraCuotaCubPorMesLectura.Filas"/> queda vacío.
    /// </summary>
    /// <param name="idCompania">Compañía de venta y zonificación.</param>
    /// <param name="idsLugar">Lugares permitidos en zonificación (no vacío en la precarga Hunter).</param>
    /// <param name="fechaVentaDesde">Inicio inclusivo (fecha).</param>
    /// <param name="fechaVentaHastaInclusive">Fin inclusivo (fecha).</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Meses con al menos una venta (orden cronológico).</returns>
    Task<List<VentasPrimeraCuotaCubPorMesLectura>> AgruparConteoVentasCompletadasPorMesConZonificacionPorVendedorAsync(
        Guid idCompania,
        IReadOnlyCollection<Guid> idsLugar,
        DateTime fechaVentaDesde,
        DateTime fechaVentaHastaInclusive,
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
/// Agregación de filas CUB de primera cuota por contrato Affinity (<c>IdClientePlanProducto</c>).
/// </summary>
/// <param name="IdContratoAffinity">Mismo valor que <see cref="Venta.IdContratoAffinity"/>.</param>
/// <param name="ExisteFilaPrincipal">Existe al menos una fila en <c>TEMP_HIS_CUB_PRIMER_CUOTA</c>.</param>
/// <param name="MaxCmpFechaPagadaPrincipal">Máximo <c>CmpFechaPagada</c> en la tabla principal (puede ser null si todas nulas).</param>
/// <param name="ExisteFilaInt">Siempre <c>false</c>: la tabla <c>TEMP_HIS_CUB_PRIMER_CUOTA_INT</c> fue eliminada.</param>
/// <param name="MaxCmpFechaPagadaInt">Siempre <c>null</c> (reservado por compatibilidad del contrato).</param>
public record PrimeraCuotaPorContratoAffinityLectura(
    long IdContratoAffinity,
    bool ExisteFilaPrincipal,
    DateTime? MaxCmpFechaPagadaPrincipal,
    bool ExisteFilaInt,
    DateTime? MaxCmpFechaPagadaInt);

/// <summary>
/// Venta completada enlazada a una fila de <c>TEMP_HIS_CUB_PRIMER_CUOTA</c> por contrato Affinity.
/// </summary>
/// <param name="IdVentas">Identificador de la venta.</param>
/// <param name="IdCompania">Compañía de la venta.</param>
/// <param name="IdLugar">Lugar (agencia) de la venta.</param>
/// <param name="IdContratoAffinity">Contrato en Affinity; coincide con <c>ID_CLIENTE_PLAN_PRODUCTO</c> en CUB.</param>
/// <param name="FechaVenta">Fecha de venta usada en el filtro de rango.</param>
/// <param name="IdPlan">Plan de la venta.</param>
/// <param name="IdVendedor">Vendedor de la venta.</param>
/// <param name="IdCatEstado">Estado catálogo de la venta (completado, alineado al filtro de la consulta).</param>
/// <param name="IdVentasPadre">Venta origen si aplica upgrade; null si es venta nueva.</param>
/// <param name="IdClientePlanProducto">Clave en <c>TEMP_HIS_CUB_PRIMER_CUOTA</c> (mismo valor que <see cref="IdContratoAffinity"/> en entero).</param>
/// <param name="CmpFechaPagada">Fecha pagada registrada en CUB.</param>
/// <param name="IdEstadoDePago">Estado de pago en CUB si existe.</param>
/// <param name="IdGrupoProducto"><c>Ventas.IdGrupoProducto</c>; usado con parametrización <c>AGRUPACION_POR_GRUPO_PRODUCTO</c>.</param>
public record VentaConPrimeraCuotaCubPorRangoLectura(
    Guid IdVentas,
    Guid IdCompania,
    Guid IdLugar,
    long IdContratoAffinity,
    DateTime? FechaVenta,
    int IdPlan,
    Guid IdVendedor,
    string IdCatEstado,
    Guid? IdVentasPadre,
    int IdClientePlanProducto,
    DateTime? CmpFechaPagada,
    int? IdEstadoDePago,
    int IdGrupoProducto);

/// <summary>
/// Resultado agregado por mes calendario de <see cref="VentaConPrimeraCuotaCubPorRangoLectura.FechaVenta"/> tras la consulta ventas + CUB
/// o, en flujo Hunter, ventas + <c>ZonificacionVenta</c> sin filas detalle en <paramref name="Filas"/>.
/// </summary>
/// <param name="PrimerDiaMesCalendario">Primer día del mes (año-mes) de agrupación.</param>
/// <param name="Filas">Filas de ese mes (origen: join ventas + CUB y agrupación por mes en <c>ListarVentasConPrimeraCuotaCubPorRangoFechaVentaAsync</c>).</param>
/// <param name="Cantidad">Número de ventas (filas distintas) del mes en el universo de la consulta; en Hunter coincide con ventas completadas tras join con zonificación.</param>
/// <param name="NumeroEjecutivosDistintos">
/// Cantidad de <c>IdVendedor</c> distintos en ese mes con el mismo universo que <paramref name="Cantidad"/>; en CUB se deriva de <paramref name="Filas"/>.
/// </param>
public record VentasPrimeraCuotaCubPorMesLectura(
    DateTime PrimerDiaMesCalendario,
    List<VentaConPrimeraCuotaCubPorRangoLectura> Filas,
    int Cantidad,
    int NumeroEjecutivosDistintos = 0);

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