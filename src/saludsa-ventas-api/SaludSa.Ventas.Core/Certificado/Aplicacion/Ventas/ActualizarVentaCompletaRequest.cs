using SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para actualización parcial de una venta completa
/// Solo se actualizan los campos que vengan en el request (no null)
/// Los campos que no vengan se mantienen como están en la base de datos
/// </summary>
public class ActualizarVentaCompletaRequest
{
    // Campos OBLIGATORIOS (solo IDs para identificar la venta)
    public Guid IdVentas { get; set; }  // Se asigna automáticamente desde la ruta - no requiere venir en el body
    public Guid IdCompania { get; set; }  // Requerido - para validación de pertenencia
    
    // Campos OPCIONALES (solo se actualizan si vienen)
    public Guid? IdVentasPadre { get; set; }
    public Guid? IdClienteTipoContratante { get; set; }
    public Guid? IdClienteTipoTitular { get; set; }
    public Guid? IdIntervinienteTipoFacturacion { get; set; }
    public Guid? IdIntervinienteEmpresa { get; set; }
    public int? IdGrupoProducto { get; set; }
    public int? IdProducto { get; set; }
    public int? IdPlan { get; set; }
    public string? IdCatPeriodicidadPago { get; set; }
    public decimal? Monto { get; set; }
    public string? IdCatFormaPago { get; set; }
    public string? IdCatEtapa { get; set; }
    public string? IdCatEstado { get; set; }
    public string? IdCatTipoVenta { get; set; }
    public Guid? IdVendedor { get; set; }
    public Guid? IdJerarquiaZona { get; set; }
    public Guid? IdLugar { get; set; }
    public DateTime? FechaVenta { get; set; }
    
    // Listas OPCIONALES (solo se actualizan si vienen)
    // Si viene un item con ID → actualizar ese item
    // Si viene un item sin ID → crear nuevo
    // Si no viene la lista → no tocar los existentes
    public List<ActualizarMetodoPagoRequest>? MetodosPago { get; set; }
    public List<ActualizarDocumentoRequest>? Documentos { get; set; }
    public List<ActualizarInmuebleRequest>? Inmuebles { get; set; }
}

/// <summary>
/// Request para actualización parcial de método de pago
/// </summary>
public class ActualizarMetodoPagoRequest
{
    // ID OBLIGATORIO si se quiere actualizar un método de pago existente
    // Si es null, se crea un nuevo método de pago
    public Guid? IdMetodosPago { get; set; }
    
    // Campos OPCIONALES (solo se actualizan si vienen)
    public string? IdCatTipoMetodoPago { get; set; }
    public TarjetaCreditoRequest? TarjetaCredito { get; set; }
    public TransferenciaBancariaRequest? TransferenciaBancaria { get; set; }
    public string? Observaciones { get; set; }
    
    // Campo especial para actualizar InformacionMetodoPago directamente como JSON string
    // Si viene este campo, se usa en lugar de TarjetaCredito/TransferenciaBancaria
    public string? InformacionMetodoPago { get; set; }
}

/// <summary>
/// Request para actualización parcial de documento
/// </summary>
public class ActualizarDocumentoRequest
{
    // ID OBLIGATORIO si se quiere actualizar un documento existente
    // Si es null, se crea un nuevo documento
    public Guid? IdDocumentos { get; set; }
    
    // Campos OPCIONALES (solo se actualizan si vienen)
    public string? IdCatTipoDocumento { get; set; }
    public string? NumeroCertificado { get; set; }
    public string? Repositorio { get; set; }
    public string? NombreArchivo { get; set; }
    public string? Extension { get; set; }
    public int? Tamanio { get; set; }
    public string? IdCatEstadoDocumento { get; set; }
    public Guid? IdGeneradoPorUsuario { get; set; }
    public DateTime? FechaGeneracion { get; set; }
    public string? ReferenciaExterna { get; set; }
    public int? IdContratoAffinity { get; set; }
}

/// <summary>
/// Request para actualización parcial de inmueble
/// </summary>
public class ActualizarInmuebleRequest
{
    // ID OBLIGATORIO si se quiere actualizar un inmueble existente
    // Si es null, se crea un nuevo inmueble
    public Guid? IdInmuebles { get; set; }
    
    // Campos OPCIONALES (solo se actualizan si vienen)
    public string? IdCatTipoBien { get; set; }
    public string? IdCatProvincia { get; set; }
    public string? IdCatCiudad { get; set; }
    public string? CallePrincipal { get; set; }
    public string? CalleSecundaria { get; set; }
    public string? Sector { get; set; }
    public string? NombreConjunto { get; set; }
    public string? NumeroManzana { get; set; }
    public string? NumeroCasa { get; set; }
    public int? AnioConstruccion { get; set; }
    public int? NumeroPisos { get; set; }
    public decimal? DistanciaMarMetros { get; set; }
    public bool? EsRegionInsular { get; set; }
    public bool? EsZonaUrbana { get; set; }
    public bool? CumpleValidaciones { get; set; }
    public string? Observaciones { get; set; }
    public List<DetalleEstructuraItemDto>? DetalleEstructura { get; set; }
}
