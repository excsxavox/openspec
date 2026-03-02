using System;

using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Parámetros de filtro para consulta de digitalización.
/// Agrupa los criterios usados por el controlador y el servicio gRPC de digitalización.
/// </summary>
/// <param name="IdCatEstado">Estado de la venta único (opcional)</param>
/// <param name="IdsCatEstado">Lista de estados de la venta (opcional, para filtrar por varios)</param>
/// <param name="IdGrupoProducto">ID del grupo de producto (opcional, valor único)</param>
/// <param name="IdProducto">ID del producto (opcional, valor único)</param>
/// <param name="IdPlan">ID del plan (opcional, valor único)</param>
/// <param name="IdsGrupoProducto">Lista de IDs de grupos de producto (opcional)</param>
/// <param name="IdsProducto">Lista de IDs de productos (opcional)</param>
/// <param name="IdsPlan">Lista de IDs de planes (opcional)</param>
/// <param name="IdJerarquiaZona">ID de jerarquía zona (opcional)</param>
/// <param name="IdLugar">ID de lugar/agencia (opcional)</param>
/// <param name="FechaVentaDesde">Fecha de venta desde (opcional)</param>
/// <param name="FechaVentaHasta">Fecha de venta hasta (opcional)</param>
/// <param name="IdsClientes">Lista de IDs de clientes (opcional)</param>
/// <param name="IdsLugares">Lista de IDs de lugares (WHERE IdLugar IN; lugares enviados + hijos desde gRPC) (opcional)</param>
/// <param name="IdsVendedores">Lista de IDs de vendedores (WHERE IdVendedor IN; ej. filtro asesor) (opcional)</param>
/// <param name="IdVendedor">ID de vendedor/asesor único (WHERE IdVendedor =; ej. desde filtro asesor) (opcional)</param>
/// <param name="EstadosAffinity">Lista de códigos EstadoAffinity para WHERE IN (opcional)</param>
/// <param name="SoloVentasConDocumentoConNumeroCertificado">true = solo ventas con documento con NumeroCertificado (opcional)</param>
/// <param name="SoloVentasPendientesDigitalizacion">true = tienen certificado y ningún documento con CodigoDigitalizacion (opcional)</param>
/// <param name="SoloVentasDigitalizadas">true = al menos un documento con CodigoDigitalizacion (opcional)</param>
public record ParametrosConsultaDigitalizacion(
    string? IdCatEstado = null,
    IEnumerable<string>? IdsCatEstado = null,
    IEnumerable<string>? EstadosAffinity = null,
    bool? SoloVentasConDocumentoConNumeroCertificado = null,
    bool? SoloVentasPendientesDigitalizacion = null,
    bool? SoloVentasDigitalizadas = null,
    int? IdGrupoProducto = null,
    int? IdProducto = null,
    int? IdPlan = null,
    IEnumerable<int>? IdsGrupoProducto = null,
    IEnumerable<int>? IdsProducto = null,
    IEnumerable<int>? IdsPlan = null,
    Guid? IdJerarquiaZona = null,
    Guid? IdLugar = null,
    List<Guid>? IdsLugares = null,
    DateTime? FechaVentaDesde = null,
    DateTime? FechaVentaHasta = null,
    List<Guid>? IdsClientes = null,
    List<Guid>? IdsVendedores = null,
    Guid? IdVendedor = null);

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
            EstadosAffinity: parametros.EstadosAffinity,
            SoloVentasConDocumentoConNumeroCertificado: parametros.SoloVentasConDocumentoConNumeroCertificado,
            SoloVentasPendientesDigitalizacion: parametros.SoloVentasPendientesDigitalizacion,
            SoloVentasDigitalizadas: parametros.SoloVentasDigitalizadas,
            NoForzarEstadoCompletadoPorDefecto: true, // Digitalización: no forzar COMPLETADO cuando no se envía "estados"
            IdGrupoProducto: parametros.IdGrupoProducto,
            IdProducto: parametros.IdProducto,
            IdPlan: parametros.IdPlan,
            IdsGrupoProducto: parametros.IdsGrupoProducto,
            IdsProducto: parametros.IdsProducto,
            IdsPlan: parametros.IdsPlan,
            IdJerarquiaZona: parametros.IdJerarquiaZona,
            IdLugar: parametros.IdLugar,
            IdsLugares: parametros.IdsLugares,
            FechaVentaDesde: parametros.FechaVentaDesde,
            FechaVentaHasta: parametros.FechaVentaHasta,
            IdsClientes: parametros.IdsClientes,
            IdsVendedores: parametros.IdsVendedores,
            IdVendedor: parametros.IdVendedor);
    }
}
