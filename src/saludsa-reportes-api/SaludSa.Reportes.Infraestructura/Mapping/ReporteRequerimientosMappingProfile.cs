using AutoMapper;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Entidades;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Infraestructura.Mapping;

/// <summary>
/// Perfil de AutoMapper para Reporte de Requerimientos
/// Configura el mapeo automático de DetalleRequerimiento a ReporteRequerimientosItemDto
/// </summary>
public class ReporteRequerimientosMappingProfile : Profile
{
    public ReporteRequerimientosMappingProfile()
    {
        CreateMap<DetalleRequerimiento, ReporteRequerimientosItemDto>()
            .ForMember(dest => dest.Solicitud, opt => opt.ConvertUsing(new IntToStringConverter()))
            .ForMember(dest => dest.TipoSolicitud, opt => opt.MapFrom(src => src.TipoSolicitud))
            .ForMember(dest => dest.Estado, opt => opt.MapFrom(src => src.Estado))
            .ForMember(dest => dest.IdEstado, opt => opt.ConvertUsing(new ShortToStringConverter()))
            .ForMember(dest => dest.IdTipoEvento, opt => opt.ConvertUsing(new ShortToStringConverter()))
            .ForMember(dest => dest.IdSolicitante, opt => opt.ConvertUsing(new IntToStringConverter()))
            .ForMember(dest => dest.IdentificacionSolicitante, opt => opt.MapFrom(src => src.IdentificacionSolicitante))
            .ForMember(dest => dest.NombreSolicitante, opt => opt.MapFrom(src => src.NombreSolicitante))
            .ForMember(dest => dest.TelefonoSolicitante, opt => opt.MapFrom(src => src.TelefonoSolicitante))
            .ForMember(dest => dest.RelacionTitular, opt => opt.MapFrom(src => src.RelacionTitular))
            .ForMember(dest => dest.IdSponsor, opt => opt.ConvertUsing(new ShortToStringConverter()))
            .ForMember(dest => dest.Sponsor, opt => opt.MapFrom(src => src.Sponsor))
            .ForMember(dest => dest.FechaNotificacionRequerimiento, opt => opt.ConvertUsing(new DateTimeToStringConverter()))
            .ForMember(dest => dest.IdGestorSolicitud, opt => opt.ConvertUsing(new ShortToStringConverter()))
            .ForMember(dest => dest.GestorSolicitud, opt => opt.MapFrom(src => src.GestorSolicitud))
            .ForMember(dest => dest.Observacion, opt => opt.MapFrom(src => src.Observacion))
            .ForMember(dest => dest.ObservacionFechaUsuario, opt => opt.MapFrom(src => src.ObservacionFechaUsuario));
    }

    /// <summary>
    /// Converter para convertir int? a string?
    /// </summary>
    private sealed class IntToStringConverter : IValueConverter<int?, string?>
    {
        public string? Convert(int? sourceMember, ResolutionContext context)
        {
            return sourceMember.HasValue ? sourceMember.Value.ToString() : null;
        }
    }

    /// <summary>
    /// Converter para convertir short? a string?
    /// </summary>
    private sealed class ShortToStringConverter : IValueConverter<short?, string?>
    {
        public string? Convert(short? sourceMember, ResolutionContext context)
        {
            return sourceMember.HasValue ? sourceMember.Value.ToString() : null;
        }
    }

    /// <summary>
    /// Converter para convertir DateTime? a string? usando Formato.DateTimeToString
    /// </summary>
    private sealed class DateTimeToStringConverter : IValueConverter<DateTime?, string?>
    {
        public string? Convert(DateTime? sourceMember, ResolutionContext context)
        {
            return Formato.DateTimeToString(sourceMember);
        }
    }
}
