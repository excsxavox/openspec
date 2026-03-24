using SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para guardar una venta completa (crear o actualizar) con todas sus relaciones
/// </summary>
public record GuardarVentaCompletaRequest(
    Guid? IdVentas,  // null o Guid.Empty = Creación, valor = Actualización
    Guid IdCompania,
    Guid? IdVentasPadre,
    Guid IdClienteTipoContratante,
    Guid IdClienteTipoTitular,
    Guid IdIntervinienteTipoFacturacion,
    int IdGrupoProducto,
    int IdProducto,
    int IdPlan,
    string IdCatPeriodicidadPago,
    decimal Monto,
    string IdCatEtapa,
    string IdCatTipoVenta,
    Guid IdVendedor,
    Guid IdJerarquiaZona,
    Guid IdLugar,
    Guid? IdIntervinienteEmpresa = null,
    DateTime? FechaVenta = null,  // Opcional: fecha de la venta
    string? IdCatEstado = null,  // Opcional: si no se envía, se establece "PENDIENTE" por defecto
    string? NumeroPoliza = null,
    DateTime? FechaCancelacion = null,
   // List<Guid>? IdMetodosPago = null,  // IDs de los métodos de pago guardados en MetodosPago (se llena después de guardar)
    
    // OPCIONAL - Los métodos de pago pueden ir vacíos o null
    List<MetodoPagoCompletoRequest>? MetodosPago = null,
    List<DocumentoCompletoRequest>? Documentos = null,
    List<InmuebleCompletoRequest>? Inmuebles = null);

/// <summary>
/// Request para método de pago completo (sin IdVentas porque viene del padre)
/// </summary>
public record MetodoPagoCompletoRequest(
    Guid? IdMetodosPago,  // null = nuevo, valor = actualizar existente
    string IdCatTipoMetodoPago,
    Guid? IdMetodosPagoCliente = null,  // Si viene, usar método de pago del cliente existente
    TarjetaCreditoRequest? TarjetaCredito = null,
    TransferenciaBancariaRequest? TransferenciaBancaria = null,
    string? Observaciones = null);

/// <summary>
/// Request para documento completo (sin IdVentas porque viene del padre).
/// En actualización (<see cref="IdDocumentos"/> con valor), los campos null o en blanco no modifican la entidad existente.
/// </summary>
public record DocumentoCompletoRequest(
    Guid? IdDocumentos = null,
    string? IdCatTipoDocumento = null,
    string? NumeroCertificado = null,
    string? Repositorio = null,
    string? NombreArchivo = null,
    string? Extension = null,
    int? Tamanio = null,
    string? IdCatEstadoDocumento = null,
    Guid? IdGeneradoPorUsuario = null,
    DateTime? FechaGeneracion = null,
    string? ReferenciaExterna = null,
    int? IdContratoAffinity = null,
    string? CodigoDigitalizacion = null);

/// <summary>
/// Request para inmueble completo (sin IdVentas porque viene del padre)
/// </summary>
public record InmuebleCompletoRequest(
    Guid? IdInmuebles,  // null = nuevo, valor = actualizar existente
    string IdCatTipoBien,
    string IdCatProvincia,
    string IdCatCiudad,
    string CallePrincipal,
    string? CalleSecundaria = null,
    string Sector = "",
    string? NombreConjunto = null,
    string? NumeroManzana = null,
    string NumeroCasa = "",
    string? Numeracion = null,
    int? AnioConstruccion = null,
    int? NumeroPisos = null,
    decimal? DistanciaMarMetros = null,
    bool? EsRegionInsular = null,
    bool? EsZonaUrbana = null,
    bool CumpleValidaciones = false,
    string? Observaciones = null,
    List<DetalleEstructuraItemDto>? DetalleEstructura = null);
