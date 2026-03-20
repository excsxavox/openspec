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
            .ConstructUsing(src => new ReporteRequerimientosItemDto(
                Formato.DateTimeToString(src.FechaNotificacionRequerimiento),
                src.IdentificacionTitular,
                src.NombreTutular,
                src.Solicitud.HasValue ? src.Solicitud.Value.ToString() : null,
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
                src.TipoSolicitud,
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
}
