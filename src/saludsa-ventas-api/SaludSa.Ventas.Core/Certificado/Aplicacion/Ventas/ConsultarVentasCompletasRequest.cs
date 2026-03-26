namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Request para consultar ventas completas con filtros y paginación opcional
/// </summary>
public record ConsultarVentasCompletasRequest(
    Guid IdCompania,  // Requerido
    Guid? IdVentas = null,
    Guid? IdInterviniente = null,  // Si se envía, busca en Clientes para obtener IdClienteTipoContratante e IdClienteTipoTitular, y también busca por IdIntervinienteTipoFacturacion
    string? NumeroIdentificacion = null,  // Si se envía, busca primero el IdInterviniente por número de identificación y luego reutiliza la búsqueda por IdInterviniente
    Guid? IdClienteTipoContratante = null,
    Guid? IdClienteTipoTitular = null,
    string? IdCatEtapa = null,
    string? IdCatEstado = null,
    string? IdCatTipoVenta = null,
    Guid? IdVendedor = null,
    int? IdGrupoProducto = null,
    int? IdProducto = null,
    int? IdPlan = null,
    decimal? MontoMinimo = null,
    decimal? MontoMaximo = null,
    DateTime? FechaCreacionDesde = null,
    DateTime? FechaCreacionHasta = null,
    
    // Filtros opcionales para Métodos de Pago
    string? IdCatTipoMetodoPago = null,
    
    // Filtros opcionales para Documentos
    string? IdCatTipoDocumento = null,
    string? IdCatEstadoDocumento = null,
    string? NumeroCertificado = null,
    Guid? IdGeneradoPorUsuario = null,
    DateTime? FechaGeneracionDesde = null,
    DateTime? FechaGeneracionHasta = null,
    
    // Filtros opcionales para Inmuebles
    string? IdCatTipoBien = null,
    string? IdCatProvincia = null,
    string? IdCatCiudad = null,
    string? Sector = null,
    bool? CumpleValidaciones = null,
    
    // ID del Sponsor para consultar catálogos (viene del frontend)
    long? IdSponsor = null);
