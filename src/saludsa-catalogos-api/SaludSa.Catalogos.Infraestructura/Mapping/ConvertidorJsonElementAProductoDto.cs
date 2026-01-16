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
            var metadata = ConvertidorJsonElementBase.ObtenerMetadata(origen);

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

        var productId = ConvertidorJsonElementBase.ObtenerValorLong(productIdProp);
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
        return ConvertidorJsonElementBase.ObtenerDatosRelacionados(origen, "product_group_id", "product_group_name");
    }
}
