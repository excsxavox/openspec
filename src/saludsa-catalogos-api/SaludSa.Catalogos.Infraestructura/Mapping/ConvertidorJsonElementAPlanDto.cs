using AutoMapper;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using System.Text.Json;

namespace SaludSa.Catalogos.Infraestructura.Mapping;

/// <summary>
/// Convertidor de AutoMapper que transforma JsonElement a PlanDto
/// </summary>
public class ConvertidorJsonElementAPlanDto : ITypeConverter<JsonElement, PlanDto>
{
    public PlanDto Convert(JsonElement origen, PlanDto destino, ResolutionContext context)
    {
        try
        {
            var planId = ValidarYObtenerPlanId(origen);
            var nombrePlan = ObtenerNombrePlan(origen, planId);
            var (productoId, nombreProducto) = ObtenerDatosProducto(origen);
            var (grupoProductoId, nombreGrupoProducto) = ObtenerDatosGrupoProducto(origen);
            var precioBase = ObtenerPrecioBase(origen);
            var descripcion = ObtenerDescripcion(origen);
            var tipoClientePermitido = ObtenerTipoClientePermitido(origen);
            var metadata = ObtenerMetadata(origen);

            return new PlanDto(
                Id: planId,
                Nombre: nombrePlan,
                Orden: (int)planId,
                ProductoId: productoId,
                NombreProducto: nombreProducto,
                GrupoProductoId: grupoProductoId,
                NombreGrupoProducto: nombreGrupoProducto,
                NombrePersonalizado: null,
                Disponible: true,
                PrecioBase: precioBase,
                Descripcion: descripcion,
                TipoCliente: tipoClientePermitido,
                Metadata: metadata.Count > 0 ? metadata : null
            );
        }
        catch (AutoMapperMappingException)
        {
            throw;
        }
        catch
        {
            throw new AutoMapperMappingException("Error al convertir JsonElement a PlanDto");
        }
    }

    private static long ValidarYObtenerPlanId(JsonElement origen)
    {
        if (!origen.TryGetProperty("plan_id", out var planIdProp))
        {
            throw new AutoMapperMappingException("No se encontró plan_id en el JsonElement");
        }

        var planId = ObtenerValorLong(planIdProp);
        if (!planId.HasValue || planId.Value <= 0)
        {
            throw new AutoMapperMappingException($"plan_id inválido: {planIdProp}");
        }

        return planId.Value;
    }

    private static string ObtenerNombrePlan(JsonElement origen, long planId)
    {
        if (origen.TryGetProperty("plan_name", out var planName))
        {
            return planName.GetString() ?? $"Plan {planId}";
        }
        return "Plan sin nombre";
    }

    private static (long productoId, string? nombreProducto) ObtenerDatosProducto(JsonElement origen)
    {
        long productoId = 0;
        if (origen.TryGetProperty("product_id", out var productIdProp))
        {
            var prodId = ObtenerValorLong(productIdProp);
            if (prodId.HasValue)
            {
                productoId = prodId.Value;
            }
        }

        string? nombreProducto = null;
        if (origen.TryGetProperty("product_name", out var productName))
        {
            nombreProducto = productName.GetString();
        }

        return (productoId, nombreProducto);
    }

    private static (long grupoProductoId, string? nombreGrupoProducto) ObtenerDatosGrupoProducto(JsonElement origen)
    {
        long grupoProductoId = 0;
        if (origen.TryGetProperty("product_group_id", out var groupIdProp))
        {
            var grpId = ObtenerValorLong(groupIdProp);
            if (grpId.HasValue)
            {
                grupoProductoId = grpId.Value;
            }
        }

        string? nombreGrupoProducto = null;
        if (origen.TryGetProperty("product_group_name", out var groupName))
        {
            nombreGrupoProducto = groupName.GetString();
        }

        return (grupoProductoId, nombreGrupoProducto);
    }

    private static decimal? ObtenerPrecioBase(JsonElement origen)
    {
        if (origen.TryGetProperty("base_price", out var basePrice) && basePrice.TryGetDecimal(out var precio))
        {
            return precio;
        }
        return null;
    }

    private static string? ObtenerDescripcion(JsonElement origen)
    {
        if (origen.TryGetProperty("description", out var desc))
        {
            return desc.GetString();
        }
        return null;
    }

    private static string? ObtenerTipoClientePermitido(JsonElement origen)
    {
        if (!origen.TryGetProperty("plan_product_type_code", out var typeCode))
        {
            return null;
        }

        var code = typeCode.GetString();
        return code switch
        {
            "P" => "NATURAL",
            "B" => "JURIDICO",
            _ => null
        };
    }

    private static Dictionary<string, object> ObtenerMetadata(JsonElement origen)
    {
        var metadata = new Dictionary<string, object>();

        if (origen.TryGetProperty("plan_product_type_name", out var typeName) &&
            !string.IsNullOrEmpty(typeName.GetString()))
        {
            metadata["tipoProducto"] = typeName.GetString()!;
        }

        if (origen.TryGetProperty("is_digitalization_required", out var requiresDigit) &&
            requiresDigit.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            metadata["requiereDigitalizacion"] = requiresDigit.GetBoolean();
        }

        return metadata;
    }

    private static long? ObtenerValorLong(JsonElement elemento)
    {
        if (elemento.ValueKind == JsonValueKind.Number)
        {
            if (elemento.TryGetInt64(out var longValue))
            {
                return longValue;
            }

            if (elemento.TryGetDouble(out var doubleValue))
            {
                return (long)doubleValue;
            }
        }

        return null;
    }
}
