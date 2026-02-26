namespace SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;

/// <summary>
/// Respuesta de la consulta de nombre de archivo de digitalización por idVenta.
/// El nombre se obtiene vía gRPC a Conexión Externa (getFileName por IdContratoAffinity).
/// </summary>
/// <param name="NombreArchivo">Nombre del archivo si la venta tiene IdContratoAffinity y el servicio externo lo retorna; null en caso contrario.</param>
public record ObtenerNombreArchivoPorIdVentaResponse(string? NombreArchivo);
