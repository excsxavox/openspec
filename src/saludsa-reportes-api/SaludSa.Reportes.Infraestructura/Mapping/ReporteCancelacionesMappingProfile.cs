using AutoMapper;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Helpers;
using SaludSa.Compartido.Utilities.Mapping;

namespace Reportes.Infraestructura.Mapping;

/// <summary>
/// Perfil de AutoMapper para Reporte de Cancelaciones
/// Configura el mapeo de HechoCancelacion y CancelacionVistaRow a ReporteCancelacionesItemDto
/// (sl_rp_hechos_cancelaciones, sl_rp_cancelaciones_automaticas, sl_rp_cancelaciones_retenidas).
/// </summary>
public class ReporteCancelacionesMappingProfile : Profile
{
    public ReporteCancelacionesMappingProfile()
    {
        CreateMap<HechoCancelacion, ReporteCancelacionesItemDto>()
            // Mapeo automático de DateTime? a string? para todas las propiedades con el mismo nombre
            // Esto mapea automáticamente: FechaVenta, FechaRegistro
            .AutoMapDateTimeToString()

            // Cuando el plan es "PRODUCTO SIN PLAN", mostrar el nombre del producto en su lugar
            .ForMember(dest => dest.CmpPlanProducto, opt => opt.MapFrom(src =>
                PlanHelper.NormalizarPlanProducto(src.CmpPlanProducto, src.CmpProducto)))

            // Mapear DescripcionJson para procesamiento de columnas dinámicas en Excel
            .ForMember(dest => dest.DescripcionJson, opt => opt.MapFrom(src => src.DescripcionJson))

            // Ignorar propiedades del destino que no existen en el origen (debe ir antes que Amostrar:
            // si no, Amostrar se ignora al no tener homónimo en origen).
            .IgnoreNonMatchingProperties()
            .ForMember(dest => dest.Amostrar, opt => opt.MapFrom(src => src.Estado));

            // Todos los demás campos se mapean automáticamente porque tienen el mismo nombre:
            // ResponsableCancelacion, Sponsor, CmpNombreGrupoProducto, CmpProducto, CmpPlanProducto,
            // NumeroCertificado, IdentificacionTitular, NombreTitular, CuotasCobradas,
            // IdentificacionVendedor, NombreVendedor, MotivoCancelacion,
            // Observaciones, Canal (Estado origen → Amostrar destino)
            //
            // Nota: FechaDigitalizacion no está en el DTO y no se mapea.
            // DescripcionJson se mapea pero no se serializa en JSON (solo para procesamiento interno)

        CreateMap<CancelacionVistaRow, ReporteCancelacionesItemDto>()
            .AutoMapDateTimeToString()
            .ForMember(dest => dest.CmpPlanProducto, opt => opt.MapFrom(src =>
                PlanHelper.NormalizarPlanProducto(src.CmpPlanProducto, src.CmpProducto)))
            .ForMember(dest => dest.DescripcionJson, opt => opt.MapFrom(src => src.DescripcionJson))
            .IgnoreNonMatchingProperties()
            .ForMember(dest => dest.Amostrar, opt => opt.MapFrom(src => src.Estado));
    }
}

