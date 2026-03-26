using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Infraestructura.Clientes;

public class VentasApiCliente : IVentasApiCliente
{
    private readonly IVentaRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public VentasApiCliente(
        IVentaRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public Task<VentaEstadoActual?> ObtenerEstadoVentaAsync(
        Guid ventaId,
        CancellationToken cancellationToken)
    {
        _loggerEventGrid.Info(
            "Obteniendo estado de venta desde repositorio",
            new Dictionary<string, string> { { "VentaId", ventaId.ToString() } });

        return _repositorio.ObtenerEstadoActualAsync(ventaId, cancellationToken);
    }

    public Task<bool> ActualizarEstadoVentaAsync(
        Guid ventaId,
        string nuevoEstado,
        int usuarioId,
        string? observacion,
        long? idContratoAffinity = null,
        string? idCatTipoVenta = null,
        CancellationToken cancellationToken = default)
    {
        _loggerEventGrid.Info(
            "Actualizando estado de venta desde repositorio",
            new Dictionary<string, string>
            {
                { "VentaId", ventaId.ToString() },
                { "NuevoEstado", nuevoEstado },
                { "IdContratoAffinity", idContratoAffinity?.ToString() ?? "N/A" },
                { "IdCatTipoVenta", idCatTipoVenta ?? "N/A" }
            });

        return _repositorio.ActualizarEstadoAsync(
            ventaId,
            nuevoEstado,
            usuarioId,
            observacion,
            idContratoAffinity,
            idCatTipoVenta,
            cancellationToken);
    }
}