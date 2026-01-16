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
            var nombreGrupo = ConvertidorJsonElementBase.ObtenerNombrePlan(origen, grupoId, "product_group_name");
            var codigoGrupo = ObtenerCodigoGrupo(origen);
            var tipoClientePermitido = ConvertidorJsonElementBase.ObtenerTipoClientePermitido(origen);
            var metadata = ConvertidorJsonElementBase.ObtenerMetadata(origen);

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

        var grupoId = ConvertidorJsonElementBase.ObtenerValorLong(grupoIdProp);
        if (!grupoId.HasValue || grupoId.Value <= 0)
        {
            throw new AutoMapperMappingException($"product_group_id inválido: {grupoIdProp}");
        }

        return grupoId.Value;
    }

    private static string? ObtenerCodigoGrupo(JsonElement origen)
    {
        if (origen.TryGetProperty("product_code", out var productCode))
        {
            return productCode.GetString();
        }
        return null;
    }
}
