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
            var grupoId = ValidarYObtenerGrupoId(origen);
            var nombreGrupo = ObtenerNombreGrupo(origen, grupoId);
            var codigoGrupo = ObtenerCodigoGrupo(origen);
            var tipoClientePermitido = ObtenerTipoClientePermitido(origen);
            var metadata = ObtenerMetadata(origen);

            return new GrupoProductoDto(
                Id: grupoId,
                Codigo: codigoGrupo,
                Nombre: nombreGrupo,
                Descripcion: null,
                Orden: (int)grupoId,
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

    private static long ValidarYObtenerGrupoId(JsonElement origen)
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

        return grupoId.Value;
    }

    private static string ObtenerNombreGrupo(JsonElement origen, long grupoId)
    {
        if (origen.TryGetProperty("product_group_name", out var groupName))
        {
            return groupName.GetString() ?? $"Grupo {grupoId}";
        }
        return "Grupo sin nombre";
    }

    private static string? ObtenerCodigoGrupo(JsonElement origen)
    {
        if (origen.TryGetProperty("product_code", out var productCode))
        {
            return productCode.GetString();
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
