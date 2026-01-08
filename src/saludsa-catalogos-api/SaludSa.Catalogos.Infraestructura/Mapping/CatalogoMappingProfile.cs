using AutoMapper;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Entidades;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Utilities.Mapping;
using System.Text.Json;

namespace SaludSa.Catalogos.Infraestructura.Mapping;

/// <summary>
/// Perfil de AutoMapper para Catálogos
/// Configura el mapeo automático entre entidades de dominio y DTOs
/// </summary>
public class CatalogoMappingProfile : Profile
{
    public CatalogoMappingProfile()
    {
        // Mapeo: CatalogoMaestro → CatalogoMaestroDto
        CreateMap<CatalogoMaestro, CatalogoMaestroDto>()
            .AutoMapDateTimeToString()
            .IgnoreNonMatchingProperties();

        // Mapeo: CatalogoDetalle → CatalogoDetalleDto
        CreateMap<CatalogoDetalle, CatalogoDetalleDto>()
            .AutoMapDateTimeToString()
            .IgnoreNonMatchingProperties();

        // Mapeo: JsonElement → GrupoProductoDto (desde datos de Affinity)
        CreateMap<JsonElement, GrupoProductoDto>()
            .ConvertUsing<ConvertidorJsonElementAGrupoProductoDto>();

        // Mapeo: JsonElement → ProductoDto (desde datos de Affinity)
        CreateMap<JsonElement, ProductoDto>()
            .ConvertUsing<ConvertidorJsonElementAProductoDto>();

        // Mapeo: JsonElement → PlanDto (desde datos de Affinity)
        CreateMap<JsonElement, PlanDto>()
            .ConvertUsing<ConvertidorJsonElementAPlanDto>();
    }
}
