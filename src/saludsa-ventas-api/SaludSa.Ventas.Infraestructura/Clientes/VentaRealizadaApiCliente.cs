using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace SaludSa.Ventas.Infraestructura.Clientes;

public class VentaRealizadaApiCliente : IVentaRealizadaApiCliente
{
    private readonly IVentasRealizadasRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public VentaRealizadaApiCliente(
        IVentasRealizadasRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<IEnumerable<VentaRealizadaApiDto>> ObtenerAsync(
        int usuarioId,
        CancellationToken cancellationToken)
    {
        _loggerEventGrid.Info(
            "Obteniendo ventas realizadas para usuario desde repositorio",
            new Dictionary<string, string> { { "UsuarioId", usuarioId.ToString() } });

        var resultados = await _repositorio.ObtenerRealizadasAsync(usuarioId, cancellationToken);
        
        // Mapear de object a VentaRealizadaApiDto usando reflexión o casting dinámico
        return resultados.Cast<dynamic>().Select(r => new VentaRealizadaApiDto
        {
            VentaId = r.VentaId,
            UsuarioId = r.UsuarioId,
            Estado = r.Estado,
            FechaCreacion = r.FechaCreacion,
            FechaRealizacion = r.FechaRealizacion,
            Producto = r.Producto,
            Canal = r.Canal,
            NumeroOperacion = r.NumeroOperacion,
            Monto = r.Monto
        });
    }
}
