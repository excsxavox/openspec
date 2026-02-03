using System.Text.Json;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Helper para mapear entidades de Venta a DTOs
/// Reduce duplicación de código entre casos de uso
/// </summary>
public static class VentaMapperHelper
{
    /// <summary>
    /// Mapea una entidad Venta a VentaDto
    /// </summary>
    public static VentaDto MapearADto(Venta venta)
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
            IdMetodosPago: ParsearIdMetodosPago(venta.IdMetodosPago),
            IdCatEtapa: venta.IdCatEtapa,
            IdCatEstado: venta.IdCatEstado ?? string.Empty,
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
    public static List<Guid>? ParsearIdMetodosPago(string? idMetodosPagoJson)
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
