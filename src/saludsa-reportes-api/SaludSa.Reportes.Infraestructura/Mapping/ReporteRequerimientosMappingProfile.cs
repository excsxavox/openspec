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
            .ConstructUsing((src, _) => MapFromDetalle(src));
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
