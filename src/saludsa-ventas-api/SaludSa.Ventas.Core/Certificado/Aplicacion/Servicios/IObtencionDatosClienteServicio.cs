using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Servicio para obtener datos de cliente
/// </summary>
public interface IObtencionDatosClienteServicio
{
    /// <summary>
    /// Obtiene los datos del cliente (interviniente + fecha de nacimiento)
    /// </summary>
    Task<DatosCliente> ObtenerDatosClienteAsync(Guid idCliente, CancellationToken cancellationToken = default);
}
