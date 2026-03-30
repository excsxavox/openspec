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
            .ForMember(dest => dest.EjecutivoAtencion, opt => opt.Ignore())
            .ForMember(dest => dest.SponsorId, opt => opt.Ignore())
            .ForMember(dest => dest.Solicitud, opt => opt.MapFrom(src => src.TipoSolicitud))
            .ForMember(dest => dest.TipoSolicitud, opt => opt.MapFrom(src => ToStr(src.Solicitud)))
            .ConstructUsing(src => new ReporteRequerimientosItemDto(
                Formato.DateTimeToString(src.FechaNotificacionRequerimiento),
                src.IdentificacionTitular,
                src.NombreTutular,
                src.TipoSolicitud,
                src.Producto,
                src.Plan,
                src.NombreSolicitante,
                src.RelacionTitular,
                src.TelefonoSolicitante,
                src.GestorSolicitud,
                null, // EjecutivoAtencion (No disponible en DetalleRequerimiento)
                src.Observacion,
                src.Estado,
                // Campos opcionales
                ToStr(src.Solicitud),
                ToStr(src.IdEstado),
                ToStr(src.IdTipoEvento),
                src.IdentificacionSolicitante,
                ToStr(src.IdSponsor),
                src.Sponsor,
                ToStr(src.IdGestorSolicitud),
                src.ObservacionFechaUsuario,
                Formato.DateTimeToString(src.FechaCarga),
                ToStr(src.IdCliente),
                ToStr(src.IdPlan),
                ToStr(src.IdProducto),
                ToStr(src.IdSponsor) // SponsorId
            ));
    }

    private static string? ToStr(int? value) => value?.ToString();
    private static string? ToStr(short? value) => value?.ToString();
}
