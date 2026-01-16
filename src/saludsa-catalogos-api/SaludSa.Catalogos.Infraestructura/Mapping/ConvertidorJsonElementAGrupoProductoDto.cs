using AutoMapper;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using System.Text.Json;

namespace SaludSa.Catalogos.Infraestructura.Mapping;

/// <summary>
/// Convertidor de AutoMapper que transforma JsonElement a GrupoProductoDto
/// </summary>
public class ConvertidorJsonElementAGrupoProductoDto : ITypeConverter<JsonElement, GrupoProductoDto>
{
    public GrupoProductoDto Convert(JsonElement origen, GrupoProductoDto destino, ResolutionContext context)
    {
        try
        {
            if (!origen.TryGetProperty("product_group_id", out var grupoIdProp))
            {
                throw new AutoMapperMappingException("No se encontró product_group_id en el JsonElement");
            }

            var grupoId = ObtenerValorLong(grupoIdProp);
            if (!grupoId.HasValue || grupoId.Value <= 0)
            {
                throw new AutoMapperMappingException($"product_group_id inválido: {grupoIdProp}");
            }

            string nombreGrupo = "Grupo sin nombre";
            if (origen.TryGetProperty("product_group_name", out var groupName))
            {
                nombreGrupo = groupName.GetString() ?? $"Grupo {grupoId}";
            }

            string? codigoGrupo = null;
            if (origen.TryGetProperty("product_code", out var productCode))
            {
                codigoGrupo = productCode.GetString();
            }

            string? descripcion = null;

            int orden = (int)grupoId.Value;

            string? tipoClientePermitido = null;
            if (origen.TryGetProperty("plan_product_type_code", out var typeCode))
            {
                var code = typeCode.GetString();
                tipoClientePermitido = code switch
                {
                    "P" => "NATURAL",
                    "B" => "JURIDICO",
                    _ => null
                };
            }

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
                metadata["requiereDigitalizacion"] = requiresDigit.GetBoolean();

            return new GrupoProductoDto(
                Id: grupoId.Value,
                Codigo: codigoGrupo,
                Nombre: nombreGrupo,
                Descripcion: descripcion,
                Orden: orden,
                Activo: true,
                TipoCliente: tipoClientePermitido,
                CantidadProductos: 0,
                Metadata: metadata.Count > 0 ? metadata : null
            );
        }
        catch (AutoMapperMappingException)
        {
            throw;
        }
        catch
        {
            throw new AutoMapperMappingException("Error al convertir JsonElement a GrupoProductoDto");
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
