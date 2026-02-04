using System.Text.Json;
using ClavesJsonCore = SaludSa.Ventas.Core.Certificado.Dominio.Constantes.ClavesJson;
using ValoresTipoPlan = SaludSa.Ventas.Core.Certificado.Dominio.Constantes.ValoresTipoPlan;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;

/// <summary>
/// Helper para buscar y determinar el tipo de plan (persona/bienes) desde respuestas JSON
/// </summary>
public static class TipoPlanHelper
{
    /// <summary>
    /// Busca el tipo de plan (persona/bienes) en diferentes ubicaciones del elemento plan JSON
    /// </summary>
    public static bool? BuscarTipoPlanEnPlan(JsonElement plan)
    {
        var resultado = BuscarTipoPlanEnMetadata(plan);
        if (resultado.HasValue)
        {
            return resultado.Value;
        }

        resultado = BuscarTipoPlanPorPlanProductTypeName(plan);
        if (resultado.HasValue)
        {
            return resultado.Value;
        }

        resultado = BuscarTipoPlanPorTipoCliente(plan);
        if (resultado.HasValue)
        {
            return resultado.Value;
        }

        resultado = BuscarTipoPlanPorTipoProducto(plan);
        if (resultado.HasValue)
        {
            return resultado.Value;
        }

        return null;
    }

    /// <summary>
    /// Busca el tipo de plan en la sección metadata del JSON
    /// </summary>
    private static bool? BuscarTipoPlanEnMetadata(JsonElement plan)
    {
        if (!plan.TryGetProperty(ClavesJsonCore.Metadata, out var metadataElement))
            return null;

        if (!metadataElement.TryGetProperty(ClavesJsonCore.TipoProducto, out var tipoProductoElement))
            return null;

        var tipoProducto = tipoProductoElement.GetString();
        if (string.IsNullOrWhiteSpace(tipoProducto))
            return null;

        return ConvertirTipoProductoATipoPlan(tipoProducto);
    }

    /// <summary>
    /// Busca el tipo de plan por plan_product_type_name
    /// </summary>
    private static bool? BuscarTipoPlanPorPlanProductTypeName(JsonElement plan)
    {
        if (!plan.TryGetProperty(ClavesJsonCore.PlanProductTypeName, out var planProductTypeElement))
            return null;

        var planProductType = planProductTypeElement.GetString();
        if (string.IsNullOrWhiteSpace(planProductType))
            return null;

        return ConvertirTipoProductoATipoPlan(planProductType);
    }

    /// <summary>
    /// Busca el tipo de plan por tipoCliente
    /// </summary>
    private static bool? BuscarTipoPlanPorTipoCliente(JsonElement plan)
    {
        if (!plan.TryGetProperty(ClavesJsonCore.TipoCliente, out var tipoClienteElement))
            return null;

        var tipoCliente = tipoClienteElement.GetString();
        if (string.IsNullOrWhiteSpace(tipoCliente))
            return null;

        var tipoClienteUpper = tipoCliente.ToUpperInvariant();
        if (tipoClienteUpper == ValoresTipoPlan.Natural)
            return true;
        if (tipoClienteUpper == ValoresTipoPlan.Juridica || tipoClienteUpper == ValoresTipoPlan.JuridicaConAcento)
            return false;

        return null;
    }

    /// <summary>
    /// Busca el tipo de plan por tipoProducto
    /// </summary>
    private static bool? BuscarTipoPlanPorTipoProducto(JsonElement plan)
    {
        if (!plan.TryGetProperty(ClavesJsonCore.TipoProducto, out var tipoProductoDirecto))
            return null;

        var tipoProducto = tipoProductoDirecto.GetString();
        if (string.IsNullOrWhiteSpace(tipoProducto))
            return null;

        return ConvertirTipoProductoATipoPlan(tipoProducto);
    }

    /// <summary>
    /// Convierte un string de tipo producto a bool? (true = persona, false = bienes, null = desconocido)
    /// </summary>
    private static bool? ConvertirTipoProductoATipoPlan(string tipoProducto)
    {
        var tipoProductoUpper = tipoProducto.ToUpperInvariant();
        if (tipoProductoUpper == ValoresTipoPlan.Persona)
            return true;
        if (tipoProductoUpper == ValoresTipoPlan.Bienes || tipoProductoUpper == ValoresTipoPlan.Propiedad || tipoProductoUpper == ValoresTipoPlan.Propiedades)
            return false;
        return null;
    }
}
