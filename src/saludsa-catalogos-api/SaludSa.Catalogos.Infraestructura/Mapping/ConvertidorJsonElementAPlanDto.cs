using AutoMapper;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using System.Text.Json;

namespace SaludSa.Catalogos.Infraestructura.Mapping;

/// <summary>
/// Convertidor de AutoMapper que transforma JsonElement a PlanDto
/// </summary>
public class ConvertidorJsonElementAPlanDto : ITypeConverter<JsonElement, PlanDto>
{
    public PlanDto Convert(JsonElement origen, PlanDto destino, ResolutionContext contexto)
    {
        try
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

            string nombrePlan = "Plan sin nombre";
            if (origen.TryGetProperty("plan_name", out var planName))
            {
                nombrePlan = planName.GetString() ?? $"Plan {planId}";
            }

            long productoId = 0;
            string? nombreProducto = null;
            if (origen.TryGetProperty("product_id", out var productIdProp))
            {
                var prodId = ObtenerValorLong(productIdProp);
                if (prodId.HasValue)
                {
                    productoId = prodId.Value;
                }
            }

            if (origen.TryGetProperty("product_name", out var productName))
            {
                nombreProducto = productName.GetString();
            }

            long grupoProductoId = 0;
            string? nombreGrupoProducto = null;
            if (origen.TryGetProperty("product_group_id", out var groupIdProp))
            {
                var grpId = ObtenerValorLong(groupIdProp);
                if (grpId.HasValue)
                {
                    grupoProductoId = grpId.Value;
                }
            }

            if (origen.TryGetProperty("product_group_name", out var groupName))
            {
                nombreGrupoProducto = groupName.GetString();
            }

            decimal? precioBase = null;
            if (origen.TryGetProperty("base_price", out var basePrice))
            {
                if (basePrice.TryGetDecimal(out var precio))
                {
                    precioBase = precio;
                }
            }

            string? descripcion = null;
            if (origen.TryGetProperty("description", out var desc))
            {
                descripcion = desc.GetString();
            }

            string? tipoClientePermitido = null;
            if (origen.TryGetProperty("plan_product_type_code", out var typeCode))
            {
                var code = typeCode.GetString();
                tipoClientePermitido = code == "P" ? "NATURAL" : code == "B" ? "JURIDICO" : null;
            }

            int orden = (int)planId.Value;

            var metadata = new Dictionary<string, object>();

            if (origen.TryGetProperty("plan_product_type_name", out var typeName))
            {
                var typeNameStr = typeName.GetString();
                if (!string.IsNullOrEmpty(typeNameStr))
                {
                    metadata["tipoProducto"] = typeNameStr;
                }
            }

            if (origen.TryGetProperty("is_digitalization_required", out var requiresDigit))
            {
                if (requiresDigit.ValueKind == JsonValueKind.True || requiresDigit.ValueKind == JsonValueKind.False)
                {
                    metadata["requiereDigitalizacion"] = requiresDigit.GetBoolean();
                }
            }

            return new PlanDto(
                Id: planId.Value,
                Nombre: nombrePlan,
                Orden: orden,
                ProductoId: productoId,
                NombreProducto: nombreProducto,
                GrupoProductoId: grupoProductoId,
                NombreGrupoProducto: nombreGrupoProducto,
                NombrePersonalizado: null,
                Disponible: true,
                PrecioBase: precioBase,
                Descripcion: descripcion,
                TipoCliente: tipoClientePermitido,
                Metadata: metadata.Any() ? metadata : null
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
