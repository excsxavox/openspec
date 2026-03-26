using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio para obtener datos de venta
/// </summary>
public class ObtencionDatosVentaServicio : IObtencionDatosVentaServicio
{
    private readonly DependenciasRepositoriosVenta _repositorios;

    public ObtencionDatosVentaServicio(DependenciasRepositoriosVenta repositorios)
    {
        _repositorios = repositorios ?? throw new ArgumentNullException(nameof(repositorios));
    }

    public async Task<Venta> ObtenerVentaAsync(Guid idVentas, CancellationToken cancellationToken = default)
    {
        var venta = await _repositorios.VentaRepositorio.ObtenerPorIdAsync(idVentas, cancellationToken);
        if (venta == null)
        {
            throw new InvalidOperationException($"No se encontró la venta con ID {idVentas}");
        }

        return venta;
    }
}
