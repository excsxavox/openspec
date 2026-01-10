namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

/// <summary>
/// Response para consulta de ventas
/// </summary>
public record ConsultarVentasResponse(
    List<VentaDto> Ventas);
