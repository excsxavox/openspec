using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Helpers;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para obtener una venta por ID
/// </summary>
public class ObtenerVentaCasoDeUso
{
    private readonly IVentaRepositorio _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public ObtenerVentaCasoDeUso(
        IVentaRepositorio repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la obtención de una venta por ID
    /// </summary>
    public async Task<Resultado<ObtenerVentaResponse>> EjecutarAsync(
        ObtenerVentaRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var venta = await _repositorio.ObtenerPorIdAsync(
                request.IdVentas,
                cancellationToken);

            if (venta == null)
            {
                return Resultado<ObtenerVentaResponse>.Fallo(
                    $"No se encontró la venta con ID {request.IdVentas}");
            }

            var ventaDto = VentaMapperHelper.MapearADto(venta);
            var response = new ObtenerVentaResponse(Venta: ventaDto);

            return Resultado<ObtenerVentaResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener venta",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message }
                });
            return Resultado<ObtenerVentaResponse>.Fallo(
                $"Error al obtener venta: {ex.Message}");
        }
    }

}
