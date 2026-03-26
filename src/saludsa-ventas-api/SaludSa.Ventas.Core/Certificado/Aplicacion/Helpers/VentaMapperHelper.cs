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
    /// Parsea IdMetodosPago (GUID string o JSON array) a List<Guid>?
    /// Primero intenta parsear como GUID directo (nuevo formato), luego como JSON array (formato antiguo)
    /// </summary>
    public static List<Guid>? ParsearIdMetodosPago(string? idMetodosPagoString)
    {
        if (string.IsNullOrWhiteSpace(idMetodosPagoString))
        {
            return null;
        }

        // Intentar parsear como GUID directo (nuevo formato)
        if (Guid.TryParse(idMetodosPagoString, out var guid))
        {
            return new List<Guid> { guid };
        }

        // Compatibilidad con formato antiguo (JSON array)
        try
        {
            var ids = JsonSerializer.Deserialize<List<Guid>>(idMetodosPagoString);
            return ids;
        }
        catch
        {
            // Si falla el parseo, retornar null
            return null;
        }
    }
}
