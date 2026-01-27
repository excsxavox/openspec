using System.Text.Json;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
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

            var ventaDto = MapearADto(venta);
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

    private static VentaDto MapearADto(Certificado.Entidades.Venta venta)
    {
        return new VentaDto(
            IdVentas: venta.IdVentas,
            IdVentasPadre: venta.IdVentasPadre,
            IdCompania: venta.IdCompania,
            IdClienteTipoContratante: venta.IdClienteTipoContratante,
            IdClienteTipoTitular: venta.IdClienteTipoTitular,
            IdIntervinienteTipoFacturacion: venta.IdIntervinienteTipoFacturacion,
            IdIntervinienteEmpresa: venta.IdIntervinienteEmpresa,
            IdGrupoProducto: venta.IdGrupoProducto,
            IdProducto: venta.IdProducto,
            IdPlan: venta.IdPlan,
            IdCatPeriodicidadPago: venta.IdCatPeriodicidadPago,
            Monto: venta.Monto,
            IdMetodosPago: ParsearIdMetodosPago(venta.IdMetodosPago), // Parsear JSON string a List<Guid>?
            IdCatEtapa: venta.IdCatEtapa,
            IdCatEstado: venta.IdCatEstado,
            IdCatTipoVenta: venta.IdCatTipoVenta,
            IdVendedor: venta.IdVendedor,
            IdJerarquiaZona: venta.IdJerarquiaZona,
            IdLugar: venta.IdLugar,
            FechaVenta: venta.FechaVenta,
            Activo: venta.Activo,
            FechaCreacion: venta.FechaCreacion,
            FechaModificacion: venta.FechaModificacion,
            FechaEliminacion: venta.FechaEliminacion,
            UsuarioCreacion: venta.UsuarioCreacion,
            UsuarioModificacion: venta.UsuarioModificacion,
            UsuarioEliminacion: venta.UsuarioEliminacion);
    }

    /// <summary>
    /// Parsea IdMetodosPago (JSON string) a List<Guid>?
    /// </summary>
    private static List<Guid>? ParsearIdMetodosPago(string? idMetodosPagoJson)
    {
        if (string.IsNullOrWhiteSpace(idMetodosPagoJson))
        {
            return null;
        }

        try
        {
            var ids = JsonSerializer.Deserialize<List<Guid>>(idMetodosPagoJson);
            return ids;
        }
        catch
        {
            // Si falla el parseo, retornar null
            return null;
        }
    }
}
