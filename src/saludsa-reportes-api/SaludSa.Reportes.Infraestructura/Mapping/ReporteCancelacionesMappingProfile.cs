using AutoMapper;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Entidades;
using SaludSa.Compartido.Utilities.Mapping;
using System.Text.Json;

namespace Reportes.Infraestructura.Mapping;

/// <summary>
/// Perfil de AutoMapper para Reporte de Cancelaciones
/// Configura el mapeo automático de HechoCancelacion a ReporteCancelacionesItemDto
/// </summary>
public class ReporteCancelacionesMappingProfile : Profile
{
    public ReporteCancelacionesMappingProfile()
    {
        CreateMap<HechoCancelacion, ReporteCancelacionesItemDto>()
            // Mapeo automático de DateTime? a string? para todas las propiedades con el mismo nombre
            .AutoMapDateTimeToString()

            // Ignorar propiedades del destino que no existen en el origen
            .IgnoreNonMatchingProperties()

            // Mapeo de campos específicos
            .ForMember(dest => dest.ResponsableCancelacion, opt => opt.MapFrom(src => src.ResponsableCancelacion))
            .ForMember(dest => dest.Sponsor, opt => opt.MapFrom(src => src.Sponsor))
            .ForMember(dest => dest.GrupoProducto, opt => opt.MapFrom(src => src.IdGrupoProducto.HasValue ? src.IdGrupoProducto.Value.ToString() : null))
            .ForMember(dest => dest.Producto, opt => opt.MapFrom(src => src.IdProducto.HasValue ? src.IdProducto.Value.ToString() : null))
            .ForMember(dest => dest.Plan, opt => opt.MapFrom(src => src.Plan))
            .ForMember(dest => dest.NumCertificado, opt => opt.MapFrom(src => src.NumCertificado))
            .ForMember(dest => dest.IdentificacionTitular, opt => opt.MapFrom(src => src.IdentificacionTitular))
            .ForMember(dest => dest.NombreTitular, opt => opt.MapFrom(src => src.NombreTitular))
            .ForMember(dest => dest.CuotasCobradas, opt => opt.MapFrom(src => src.CuotasCobradas))
            .ForMember(dest => dest.IdentificacionVendedor, opt => opt.MapFrom(src => src.IdentificacionVendedor))
            .ForMember(dest => dest.NombreVendedor, opt => opt.MapFrom(src => src.NombreVendedor))
            .ForMember(dest => dest.Estado, opt => opt.MapFrom(src => src.IdEstadoContrato.HasValue ? src.IdEstadoContrato.Value.ToString() : null))
            .ForMember(dest => dest.MotivoCancelacion, opt => opt.MapFrom(src => src.MotivoCancelacion))
            .ForMember(dest => dest.Observaciones, opt => opt.MapFrom(src => src.Observaciones))
            .ForMember(dest => dest.Canal, opt => opt.MapFrom(src => src.Canal))

            // Mapeo de zonificación desde ID_JSON
            .ForMember(dest => dest.Region, opt => opt.MapFrom(src => ExtraerValorJson(src.IdJson, "region")))
            .ForMember(dest => dest.Zona, opt => opt.MapFrom(src => ExtraerValorJson(src.IdJson, "zona")))
            .ForMember(dest => dest.AgenciaZonificacion, opt => opt.MapFrom(src => ExtraerValorJson(src.IdJson, "agencia")));
    }

    private static string? ExtraerValorJson(string? json, string key)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;

        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty(key, out var element))
            {
                return element.GetString();
            }
        }
        catch
        {
            // Si hay error al parsear JSON, retornar null
        }

        return null;
    }
}

