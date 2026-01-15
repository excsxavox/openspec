using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para obtener una venta por ID
/// </summary>
public class ObtenerVentaCasoDeUso
{
    private readonly IVentaRepositorio _repositorio;
    private readonly ILogger<ObtenerVentaCasoDeUso> _logger;

    public ObtenerVentaCasoDeUso(
        IVentaRepositorio repositorio,
        ILogger<ObtenerVentaCasoDeUso> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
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

            var ventaDto = MapearADto(venta);
            var response = new ObtenerVentaResponse(Venta: ventaDto);

            _logger.LogInformation(
                "Venta obtenida exitosamente. IdVentas: {IdVentas}",
                request.IdVentas);

            return Resultado<ObtenerVentaResponse>.Exito(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener venta: {Mensaje}", ex.Message);
            return Resultado<ObtenerVentaResponse>.Fallo(
                $"Error al obtener venta: {ex.Message}");
        }
    }

    private static VentaDto MapearADto(Certificado.Entidades.Venta venta)
    {
        return new VentaDto(
            IdVentas: venta.IdVentas,
            IdVentasPadre: venta.IdVentasPadre,
            IdCompania: venta.IdCompania,
            IdClienteTipoContratante: venta.IdClienteTipoContratante,
            IdClienteTipoTitular: venta.IdClienteTipoTitular,
            IdIntervinienteTipoFacturacion: venta.IdIntervinienteTipoFacturacion,
            IdGrupoProducto: venta.IdGrupoProducto,
            IdProducto: venta.IdProducto,
            IdPlan: venta.IdPlan,
            IdCatPeriodicidadPago: venta.IdCatPeriodicidadPago,
            Monto: venta.Monto,
            IdCatFormaPago: venta.IdCatFormaPago,
            IdCatEtapa: venta.IdCatEtapa,
            IdCatEstado: venta.IdCatEstado,
            IdCatTipoVenta: venta.IdCatTipoVenta,
            IdVendedor: venta.IdVendedor,
            IdJerarquiaZona: venta.IdJerarquiaZona,
            IdLugar: venta.IdLugar,
            Activo: venta.Activo,
            FechaCreacion: venta.FechaCreacion,
            FechaModificacion: venta.FechaModificacion,
            FechaEliminacion: venta.FechaEliminacion,
            UsuarioCreacion: venta.UsuarioCreacion,
            UsuarioModificacion: venta.UsuarioModificacion,
            UsuarioEliminacion: venta.UsuarioEliminacion);
    }
}
