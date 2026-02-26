using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Puertos;

namespace SaludSa.Ventas.Core.Digitalizacion.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso que obtiene el nombre de archivo de digitalización por idVenta.
/// Resuelve la venta, toma IdContratoAffinity y consulta el nombre vía gRPC a Conexión Externa.
/// </summary>
public class ObtenerNombreArchivoPorIdVentaCasoDeUso : IObtenerNombreArchivoPorIdVentaCasoDeUso
{
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IObtenerNombreArchivoDigitalizacionServicio _obtenerNombreArchivoDigitalizacionServicio;

    /// <summary>
    /// Inicializa el caso de uso con el repositorio de ventas y el servicio de nombre de archivo (gRPC Conexión Externa).
    /// </summary>
    /// <param name="ventaRepositorio">Repositorio de ventas para obtener la venta por ID.</param>
    /// <param name="obtenerNombreArchivoDigitalizacionServicio">Servicio que consulta el nombre de archivo vía gRPC a Conexión Externa.</param>
    public ObtenerNombreArchivoPorIdVentaCasoDeUso(
        IVentaRepositorio ventaRepositorio,
        IObtenerNombreArchivoDigitalizacionServicio obtenerNombreArchivoDigitalizacionServicio)
    {
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _obtenerNombreArchivoDigitalizacionServicio = obtenerNombreArchivoDigitalizacionServicio ?? throw new ArgumentNullException(nameof(obtenerNombreArchivoDigitalizacionServicio));
    }

    /// <inheritdoc />
    public async Task<ObtenerNombreArchivoPorIdVentaResponse> EjecutarAsync(
        Guid idVenta,
        CancellationToken cancellationToken = default)
    {
        var venta = await _ventaRepositorio.ObtenerPorIdAsync(idVenta, cancellationToken);
        if (venta == null)
        {
            return new ObtenerNombreArchivoPorIdVentaResponse(NombreArchivo: null);
        }

        if (!venta.IdContratoAffinity.HasValue ||
            venta.IdContratoAffinity.Value < int.MinValue ||
            venta.IdContratoAffinity.Value > int.MaxValue)
        {
            return new ObtenerNombreArchivoPorIdVentaResponse(NombreArchivo: null);
        }

        var nombreArchivo = await _obtenerNombreArchivoDigitalizacionServicio.ObtenerNombreArchivoAsync(
            (int)venta.IdContratoAffinity.Value,
            cancellationToken);

        return new ObtenerNombreArchivoPorIdVentaResponse(NombreArchivo: nombreArchivo);
    }
}
