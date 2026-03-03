using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Infraestructura.Clientes;

namespace SaludSa.Ventas.Infraestructura.Servicios;

public class ServicioVenta : IServicioVenta
{
    private readonly IVentasApiCliente _ventasApiCliente;

    public ServicioVenta(
        IVentasApiCliente ventasApiCliente)
    {
        _ventasApiCliente = ventasApiCliente;
    }

    public async Task<VentaEstadoActual?> ObtenerEstadoActualAsync(
        Guid ventaId,
        CancellationToken cancellationToken)
    {
        // Nota: La API externa ya acepta Guid directamente
        return await _ventasApiCliente.ObtenerEstadoVentaAsync(
            ventaId,
            cancellationToken);
    }

    public async Task<bool> ActualizarEstadoAsync(
        Guid ventaId,
        string nuevoEstado,
        int usuarioId,
        string? observacion,
        long? idContratoAffinity = null,
        string? idCatTipoVenta = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _ventasApiCliente.ActualizarEstadoVentaAsync(
                ventaId,
                nuevoEstado,
                usuarioId,
                observacion,
                idContratoAffinity,
                idCatTipoVenta,
                cancellationToken);
        }
        catch (Exception)
        {
            return false;
        }
    }
}
