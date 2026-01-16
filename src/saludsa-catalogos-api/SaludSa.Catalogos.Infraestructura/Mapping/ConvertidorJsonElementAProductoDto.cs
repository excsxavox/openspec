using AutoMapper;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using System.Text.Json;

namespace SaludSa.Catalogos.Infraestructura.Mapping;

/// <summary>
/// Convertidor de AutoMapper que transforma JsonElement a ProductoDto
/// </summary>
public class ConvertidorJsonElementAProductoDto : ITypeConverter<JsonElement, ProductoDto>
{
    public ProductoDto Convert(JsonElement origen, ProductoDto destino, ResolutionContext context)
    {
        try
        {
            var productId = ValidarYObtenerProductId(origen);
            var nombreProducto = ObtenerNombreProducto(origen, productId);
            var (grupoProductoId, nombreGrupo) = ObtenerDatosGrupoProducto(origen);
            var metadata = ObtenerMetadata(origen);

            return new ProductoDto(
                Id: productId,
                Nombre: nombreProducto,
                Orden: (int)productId,
                GrupoProductoId: grupoProductoId,
                NombreGrupo: nombreGrupo,
                NombrePersonalizado: null,
                Disponible: true,
                Metadata: metadata.Count > 0 ? metadata : null
            );
        }
        catch (AutoMapperMappingException)
        {
            throw;
        }
        catch
        {
            throw new AutoMapperMappingException("Error al convertir JsonElement a ProductoDto");
        }
    }

    private static long ValidarYObtenerProductId(JsonElement origen)
    {
        if (!origen.TryGetProperty("product_id", out var productIdProp))
        {
            throw new AutoMapperMappingException("No se encontró product_id en el JsonElement");
        }

        var productId = ObtenerValorLong(productIdProp);
        if (!productId.HasValue || productId.Value <= 0)
        {
            throw new AutoMapperMappingException($"product_id inválido: {productIdProp}");
        }

        return productId.Value;
    }

    private static string ObtenerNombreProducto(JsonElement origen, long productId)
    {
        if (origen.TryGetProperty("product_name", out var productName))
        {
            return productName.GetString() ?? $"Producto {productId}";
        }
        
        if (origen.TryGetProperty("plan_name", out var planName))
        {
            return planName.GetString() ?? $"Producto {productId}";
        }

        return "Producto sin nombre";
    }

    private static (long grupoProductoId, string? nombreGrupo) ObtenerDatosGrupoProducto(JsonElement origen)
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

        string? nombreGrupo = null;
        if (origen.TryGetProperty("product_group_name", out var groupName))
        {
            nombreGrupo = groupName.GetString();
        }

        return (grupoProductoId, nombreGrupo);
    }

    private static Dictionary<string, object> ObtenerMetadata(JsonElement origen)
    {
        var metadata = new Dictionary<string, object>();

        if (origen.TryGetProperty("plan_product_type_name", out var typeName))
        {
            var typeNameStr = typeName.GetString();
            if (!string.IsNullOrEmpty(typeNameStr))
            {
                metadata["tipoProducto"] = typeNameStr;
            }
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
