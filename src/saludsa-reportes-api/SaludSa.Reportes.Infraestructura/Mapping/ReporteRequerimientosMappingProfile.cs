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
            .ForMember(dest => dest.TipoSolicitud, opt => opt.MapFrom(src => src.Solicitud.HasValue ? src.Solicitud.Value.ToString() : null))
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
                src.Solicitud.HasValue ? src.Solicitud.Value.ToString() : null,
                src.IdEstado.HasValue ? src.IdEstado.Value.ToString() : null,
                src.IdTipoEvento.HasValue ? src.IdTipoEvento.Value.ToString() : null,
                src.IdentificacionSolicitante,
                src.IdSponsor.HasValue ? src.IdSponsor.Value.ToString() : null,
                src.Sponsor,
                src.IdGestorSolicitud.HasValue ? src.IdGestorSolicitud.Value.ToString() : null,
                src.ObservacionFechaUsuario,
                Formato.DateTimeToString(src.FechaCarga),
                src.IdCliente.HasValue ? src.IdCliente.Value.ToString() : null,
                src.IdPlan.HasValue ? src.IdPlan.Value.ToString() : null,
                src.IdProducto.HasValue ? src.IdProducto.Value.ToString() : null,
                src.IdSponsor.HasValue ? src.IdSponsor.Value.ToString() : null // SponsorId
            ));
    }

    private static ReporteRequerimientosItemDto MapFromDetalle(DetalleRequerimiento src)
    {
        return new ReporteRequerimientosItemDto(
            Formato.DateTimeToString(src.FechaNotificacionRequerimiento),
            src.IdentificacionTitular,
            src.NombreTutular,
            EnteroNullableATexto(src.Solicitud),
            src.Producto,
            src.Plan,
            src.NombreSolicitante,
            src.RelacionTitular,
            src.TelefonoSolicitante,
            src.GestorSolicitud,
            null,
            src.Observacion,
            src.Estado,
            src.TipoSolicitud,
            CortoNullableATexto(src.IdEstado),
            CortoNullableATexto(src.IdTipoEvento),
            src.IdentificacionSolicitante,
            CortoNullableATexto(src.IdSponsor),
            src.Sponsor,
            CortoNullableATexto(src.IdGestorSolicitud),
            src.ObservacionFechaUsuario,
            Formato.DateTimeToString(src.FechaCarga),
            EnteroNullableATexto(src.IdCliente),
            EnteroNullableATexto(src.IdPlan),
            EnteroNullableATexto(src.IdProducto),
            CortoNullableATexto(src.IdSponsor));
    }

    private static string? EnteroNullableATexto(int? valor) =>
        valor.HasValue ? valor.Value.ToString() : null;

    private static string? CortoNullableATexto(short? valor) =>
        valor.HasValue ? valor.Value.ToString() : null;
}
