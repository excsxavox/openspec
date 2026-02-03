using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Servicio para obtener datos de venta
/// </summary>
public interface IObtencionDatosVentaServicio
{
    /// <summary>
    /// Obtiene una venta por su ID
    /// </summary>
    Task<Venta> ObtenerVentaAsync(Guid idVentas, CancellationToken cancellationToken = default);
}
