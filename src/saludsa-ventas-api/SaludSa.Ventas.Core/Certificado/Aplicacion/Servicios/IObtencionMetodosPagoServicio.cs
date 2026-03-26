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

    /// <summary>
    /// Resuelve la descripción legible del tipo de cuenta a partir de su ID numérico,
    /// consultando el catálogo de tipos de cuenta vía gRPC.
    /// Por ejemplo: "13" → "TARJETA MASTER CARD", "1" → "CUENTA AHORROS"
    /// </summary>
    /// <param name="tipoCuentaIdOCodigo">ID numérico o código del tipo de cuenta extraído del JSON del método de pago</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Descripción legible del tipo de cuenta, o el valor original si no se puede resolver</returns>
    Task<string?> ResolverDescripcionTipoCuentaAsync(string? tipoCuentaIdOCodigo, CancellationToken cancellationToken = default);
}
