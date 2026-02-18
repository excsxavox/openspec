using AutoMapper;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Entidades;
using SaludSa.Compartido.Utilities.Mapping;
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
            .ConstructUsing(src => new ReporteRequerimientosItemDto(
                Solicitud: src.Solicitud.HasValue ? src.Solicitud.Value.ToString() : null,
                TipoSolicitud: src.TipoSolicitud,
                Estado: src.Estado,
                IdEstado: src.IdEstado,
                IdTipoEvento: src.IdTipoEvento,
                IdSolicitante: src.IdSolicitante,
                IdentificacionSolicitante: src.IdentificacionSolicitante,
                NombreSolicitante: src.NombreSolicitante,
                TelefonoSolicitante: src.TelefonoSolicitante,
                RelacionTitular: src.RelacionTitular,
                IdSponsor: src.IdSponsor.HasValue ? src.IdSponsor.Value.ToString() : null,
                Sponsor: src.Sponsor,
                FechaNotificacionRequerimiento: Formato.DateTimeToString(src.FechaNotificacionRequerimiento),
                IdGestorSolicitud: src.IdGestorSolicitud.HasValue ? src.IdGestorSolicitud.Value.ToString() : null,
                GestorSolicitud: src.GestorSolicitud,
                Observacion: src.Observacion,
                ObservacionFechaUsuario: src.ObservacionFechaUsuario
            ));
    }
}
