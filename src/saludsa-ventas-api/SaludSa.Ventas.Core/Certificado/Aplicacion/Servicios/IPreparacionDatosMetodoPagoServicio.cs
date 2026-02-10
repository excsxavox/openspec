using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Servicio para preparar datos de método de pago para Affinity
/// </summary>
public interface IPreparacionDatosMetodoPagoServicio
{
    /// <summary>
    /// Prepara los datos de método de pago para persona
    /// </summary>
    Task<(string? tipoCuenta, string numeroCuenta, int tipoCuentaId)> PrepararDatosMetodoPagoAsync(
        MetodoPagoCliente? metodoPagoActivo,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Prepara los datos de método de pago para bienes
    /// </summary>
    Task<(string? tipoCuenta, string numeroCuenta, int tipoCuentaIdAffinity)> PrepararDatosMetodoPagoParaBienesAsync(
        MetodoPagoCliente? metodoPagoActivo,
        CancellationToken cancellationToken = default);
}
