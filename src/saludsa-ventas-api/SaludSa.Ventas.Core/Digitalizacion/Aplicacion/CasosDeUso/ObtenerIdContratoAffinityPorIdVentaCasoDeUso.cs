using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Puertos;

namespace SaludSa.Ventas.Core.Digitalizacion.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que obtiene el IdContratoAffinity de una venta por su identificador.
/// </summary>
public class ObtenerIdContratoAffinityPorIdVentaCasoDeUso : IObtenerIdContratoAffinityPorIdVentaCasoDeUso
{
    private readonly IVentaRepositorio _ventaRepositorio;

    /// <summary>
    /// Inicializa una nueva instancia del caso de uso con el repositorio de ventas.
    /// </summary>
    /// <param name="ventaRepositorio">Repositorio de ventas para obtener la venta por ID.</param>
    public ObtenerIdContratoAffinityPorIdVentaCasoDeUso(
        IVentaRepositorio ventaRepositorio)
    {
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
    }

    /// <inheritdoc />
    public async Task<ObtenerIdContratoAffinityPorIdVentaResponse> EjecutarAsync(
        Guid idVenta,
        CancellationToken cancellationToken = default)
    {
        var venta = await _ventaRepositorio.ObtenerPorIdAsync(idVenta, cancellationToken).ConfigureAwait(false);
        if (venta == null)
        {
            return new ObtenerIdContratoAffinityPorIdVentaResponse(IdContratoAffinity: null);
        }

        return new ObtenerIdContratoAffinityPorIdVentaResponse(venta.IdContratoAffinity);
    }
}

