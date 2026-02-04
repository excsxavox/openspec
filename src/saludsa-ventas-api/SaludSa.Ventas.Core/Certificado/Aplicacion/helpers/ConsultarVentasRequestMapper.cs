using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.helpers;

/// <summary>
/// Helper para construir objetos ConsultarVentasRequest desde diferentes parámetros
/// Centraliza la lógica de construcción de requests para evitar duplicación en controladores
/// </summary>
public static class ConsultarVentasRequestMapper
{
    /// <summary>
    /// Construye el request de consulta de ventas desde los parámetros del query string
    /// Utilizado por el controlador de digitalización
    /// </summary>
    /// <param name="idCatEstado">Estado de la venta (opcional)</param>
    /// <param name="idGrupoProducto">ID del grupo de producto (opcional)</param>
    /// <param name="idProducto">ID del producto (opcional)</param>
    /// <param name="idPlan">ID del plan (opcional)</param>
    /// <param name="idJerarquiaZona">ID de jerarquía zona (opcional)</param>
    /// <param name="fechaVentaDesde">Fecha de venta desde (opcional)</param>
    /// <param name="fechaVentaHasta">Fecha de venta hasta (opcional)</param>
    /// <param name="idsClientes">Lista de IDs de clientes (opcional)</param>
    /// <returns>Request de consulta de ventas configurado con los parámetros proporcionados</returns>
    public static ConsultarVentasRequest ConstruirDesdeParametrosDigitalizacion(
        string? idCatEstado = null,
        int? idGrupoProducto = null,
        int? idProducto = null,
        int? idPlan = null,
        Guid? idJerarquiaZona = null,
        DateTime? fechaVentaDesde = null,
        DateTime? fechaVentaHasta = null,
        List<Guid>? idsClientes = null)
    {
        return new ConsultarVentasRequest(
            IdCatEstado: idCatEstado,
            IdGrupoProducto: idGrupoProducto,
            IdProducto: idProducto,
            IdPlan: idPlan,
            IdJerarquiaZona: idJerarquiaZona,
            FechaVentaDesde: fechaVentaDesde,
            FechaVentaHasta: fechaVentaHasta,
            IdsClientes: idsClientes);
    }
}
