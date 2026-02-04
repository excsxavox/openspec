using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Infraestructura.Clientes;

public class VentasPendientesApiCliente : IVentasPendientesApiCliente
{
    private readonly IVentasPendientesRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public VentasPendientesApiCliente(
        IVentasPendientesRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public Task<IReadOnlyCollection<VentaPendiente>> ObtenerPendientesAsync(
        int usuarioId,
        CancellationToken cancellationToken)
    {
        _loggerEventGrid.Info(
            "Obteniendo ventas pendientes para usuario desde repositorio",
            new Dictionary<string, string> { { "UsuarioId", usuarioId.ToString() } });

        return _repositorio.ObtenerPendientesAsync(usuarioId, cancellationToken);
    }

    public Task<bool> ReabrirAsync(
        Guid ventaId,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        _loggerEventGrid.Info(
            "Reabriendo venta para usuario desde repositorio",
            new Dictionary<string, string>
            {
                { "VentaId", ventaId.ToString() },
                { "UsuarioId", usuarioId.ToString() }
            });

        return _repositorio.ReabrirAsync(ventaId, usuarioId, cancellationToken);
    }
}
