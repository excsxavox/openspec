using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;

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
    Guid IdPersonaTipoFacturacion,
    int IdGrupoProducto,
    int IdProducto,
    int IdPlan,
    Guid IdCatPeriodicidadPago,
    decimal Monto,
    Guid IdCatFormaPago,
    Guid IdCatEtapa,
    Guid IdCatEstado,
    Guid IdCatTipoVenta,
    Guid IdVendedor,
    Guid IdJerarquiaZona,
    Guid IdLugar,
    
    // OBLIGATORIO en creación, OPCIONAL en actualización
    List<MetodoPagoCompletoRequest>? MetodosPago = null,
    List<DocumentoCompletoRequest>? Documentos = null,
    List<InmuebleCompletoRequest>? Inmuebles = null);

/// <summary>
/// Request para método de pago completo (sin IdVentas porque viene del padre)
/// </summary>
public record MetodoPagoCompletoRequest(
    Guid? IdMetodosPago,  // null = nuevo, valor = actualizar existente
    Guid IdCatTipoMetodoPago,
    TarjetaCreditoRequest? TarjetaCredito = null,
    TransferenciaBancariaRequest? TransferenciaBancaria = null,
    string? Observaciones = null);

/// <summary>
/// Request para documento completo (sin IdVentas porque viene del padre)
/// </summary>
public record DocumentoCompletoRequest(
    Guid? IdDocumentos,  // null = nuevo, valor = actualizar existente
    Guid IdCatTipoDocumento,
    string NumeroCertificado,
    string Repositorio,
    string NombreArchivo,
    string Extension,
    int Tamanio,
    Guid IdCatEstadoDocumento,
    Guid IdGeneradoPorUsuario,
    DateTime? FechaGeneracion = null,
    string? ReferenciaExterna = null);

/// <summary>
/// Request para inmueble completo (sin IdVentas porque viene del padre)
/// </summary>
public record InmuebleCompletoRequest(
    Guid? IdInmuebles,  // null = nuevo, valor = actualizar existente
    Guid IdCatTipoBien,
    Guid IdCatProvincia,
    Guid IdCatCiudad,
    string CallePrincipal,
    string? CalleSecundaria = null,
    string Sector = "",
    string? NombreConjunto = null,
    string? NumeroManzana = null,
    string NumeroCasa = "",
    int? AnioConstruccion = null,
    int? NumeroPisos = null,
    decimal? DistanciaMarMetros = null,
    bool? EsRegionInsular = null,
    bool? EsZonaUrbana = null,
    bool CumpleValidaciones = false,
    string? Observaciones = null);
