using SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Servicio para obtener y procesar métodos de pago
/// </summary>
public interface IObtencionMetodosPagoServicio
{
    /// <summary>
    /// Obtiene los métodos de pago de una venta
    /// </summary>
    Task<List<MetodoPagoCliente>> ObtenerMetodosPagoAsync(Venta venta, CancellationToken cancellationToken = default);

    /// <summary>
    /// Extrae datos del método de pago (idTipoPago, tipoCuenta, numeroCuenta, idAffinity)
    /// Desencripta el número de cuenta si está encriptado
    /// </summary>
    Task<(long idTipoPago, string? tipoCuenta, string? numeroCuenta, int? idAffinity)> ExtraerDatosMetodoPagoAsync(MetodoPagoCliente? metodoPago, CancellationToken cancellationToken = default);
}
