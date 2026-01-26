using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// DTO con información del contratante de la venta
/// </summary>
public record ContratanteDto(
    Guid IdClientes,
    Guid IdIntervinientes,
    string? NumeroIdentificacion,
    string? TipoIdentificacion,
    string? Nombres,
    string? Apellidos,
    string? NombreCompleto,
    string? RazonSocial,
    string? CorreoElectronico,
    string? Telefono,
    string? Celular);

/// <summary>
/// DTO con información del facturador de la venta
/// </summary>
public record FacturacionDto(
    Guid IdIntervinientes,
    string? NumeroIdentificacion,
    string? TipoIdentificacion,
    string? Nombres,
    string? Apellidos,
    string? NombreCompleto,
    string? RazonSocial,
    string? CorreoElectronico,
    string? Telefono,
    string? Celular);

/// <summary>
/// DTO de venta completa con todas sus relaciones para consultas
/// </summary>
public record VentaCompletaDto(
    VentaDto Venta,
    TitularDto? Titular,
    ContratanteDto? Contratante,
    FacturacionDto? Facturacion,
    List<MetodoPagoDto> MetodosPago,
    List<DocumentoDto> Documentos,
    List<InmuebleDto> Inmuebles);
