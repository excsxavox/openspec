using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// DTO de venta completa con todas sus relaciones para consultas
/// </summary>
public record VentaCompletaDto(
    VentaDto Venta,
    TitularDto? Titular,
    List<MetodoPagoDto> MetodosPago,
    List<DocumentoDto> Documentos,
    List<InmuebleDto> Inmuebles);
