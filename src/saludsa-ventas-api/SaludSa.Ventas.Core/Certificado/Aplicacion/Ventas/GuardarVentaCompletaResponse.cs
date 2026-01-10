using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Response de venta completa con todas sus relaciones
/// </summary>
public record GuardarVentaCompletaResponse(
    VentaDto Venta,
    List<MetodoPagoDto> MetodosPago,
    List<DocumentoDto> Documentos,
    List<InmuebleDto> Inmuebles);
