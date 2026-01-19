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
            var nombrePlan = ConvertidorJsonElementBase.ObtenerNombrePlan(origen, planId);
            var (productoId, nombreProducto) = ObtenerDatosProducto(origen);
            var (grupoProductoId, nombreGrupoProducto) = ObtenerDatosGrupoProducto(origen);
            var precioBase = ObtenerPrecioBase(origen);
            var descripcion = ObtenerDescripcion(origen);
            var tipoClientePermitido = ConvertidorJsonElementBase.ObtenerTipoClientePermitido(origen);
            var metadata = ConvertidorJsonElementBase.ObtenerMetadata(origen);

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

        var planId = ConvertidorJsonElementBase.ObtenerValorLong(planIdProp);
        if (!planId.HasValue || planId.Value <= 0)
        {
            throw new AutoMapperMappingException($"plan_id inválido: {planIdProp}");
        }

        return planId.Value;
    }

    private static (long productoId, string? nombreProducto) ObtenerDatosProducto(JsonElement origen)
    {
        return ConvertidorJsonElementBase.ObtenerDatosRelacionados(origen, "product_id", "product_name");
    }

    private static (long grupoProductoId, string? nombreGrupoProducto) ObtenerDatosGrupoProducto(JsonElement origen)
    {
        return ConvertidorJsonElementBase.ObtenerDatosRelacionados(origen, "product_group_id", "product_group_name");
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

}
