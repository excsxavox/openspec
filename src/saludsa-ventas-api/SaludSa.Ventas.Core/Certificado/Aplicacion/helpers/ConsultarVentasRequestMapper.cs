using System;

using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Parámetros de filtro para consulta de digitalización.
/// Agrupa los criterios usados por el controlador y el servicio gRPC de digitalización.
/// </summary>
/// <param name="IdCatEstado">Estado de la venta único (opcional)</param>
/// <param name="IdsCatEstado">Lista de estados de la venta (opcional, para filtrar por varios)</param>
/// <param name="IdGrupoProducto">ID del grupo de producto (opcional)</param>
/// <param name="IdProducto">ID del producto (opcional)</param>
/// <param name="IdPlan">ID del plan (opcional)</param>
/// <param name="IdJerarquiaZona">ID de jerarquía zona (opcional)</param>
/// <param name="IdLugar">ID de lugar/agencia (opcional)</param>
/// <param name="FechaVentaDesde">Fecha de venta desde (opcional)</param>
/// <param name="FechaVentaHasta">Fecha de venta hasta (opcional)</param>
/// <param name="IdsClientes">Lista de IDs de clientes (opcional)</param>
public record ParametrosConsultaDigitalizacion(
    string? IdCatEstado = null,
    IEnumerable<string>? IdsCatEstado = null,
    int? IdGrupoProducto = null,
    int? IdProducto = null,
    int? IdPlan = null,
    Guid? IdJerarquiaZona = null,
    Guid? IdLugar = null,
    DateTime? FechaVentaDesde = null,
    DateTime? FechaVentaHasta = null,
    List<Guid>? IdsClientes = null);

/// <summary>
/// Helper para construir objetos ConsultarVentasRequest desde diferentes parámetros.
/// Centraliza la lógica de construcción de requests para evitar duplicación en controladores.
/// </summary>
public static class ConsultarVentasRequestMapper
{
    /// <summary>
    /// Construye el request de consulta de ventas desde los parámetros de digitalización.
    /// Utilizado por el controlador y el servicio gRPC de digitalización.
    /// </summary>
    /// <param name="parametros">Parámetros de filtro de la consulta de digitalización</param>
    /// <returns>Request de consulta de ventas configurado con los parámetros proporcionados</returns>
    public static ConsultarVentasRequest ConstruirDesdeParametrosDigitalizacion(
        ParametrosConsultaDigitalizacion parametros)
    {
        return new ConsultarVentasRequest(
            IdCatEstado: parametros.IdCatEstado,
            IdsCatEstado: parametros.IdsCatEstado,
            IdGrupoProducto: parametros.IdGrupoProducto,
            IdProducto: parametros.IdProducto,
            IdPlan: parametros.IdPlan,
            IdJerarquiaZona: parametros.IdJerarquiaZona,
            IdLugar: parametros.IdLugar,
            FechaVentaDesde: parametros.FechaVentaDesde,
            FechaVentaHasta: parametros.FechaVentaHasta,
            IdsClientes: parametros.IdsClientes);
    }
}
