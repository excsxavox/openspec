using AutoMapper;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Helpers;
using SaludSa.Compartido.Utilities.Mapping;

namespace Reportes.Infraestructura.Mapping;

/// <summary>
/// Perfil de AutoMapper para Reporte de Cancelaciones
/// Configura el mapeo automático de HechoCancelacion a ReporteCancelacionesItemDto
/// 
/// NOTA: Los nombres de las propiedades del DTO coinciden con los de la entidad,
/// por lo que AutoMapper puede mapear automáticamente la mayoría de campos.
/// Solo se configuran explícitamente las conversiones de tipo (DateTime? → string?).
/// Los campos de zonificación (region, zona, agencia, etc.) se parsean desde DESCRIPCION_JSON
/// y se agregan dinámicamente al DTO.
/// </summary>
public class ReporteCancelacionesMappingProfile : Profile
{
    public ReporteCancelacionesMappingProfile()
    {
        CreateMap<HechoCancelacion, ReporteCancelacionesItemDto>()
            // Mapeo automático de DateTime? a string? para todas las propiedades con el mismo nombre
            // Esto mapea automáticamente: FechaVenta, FechaRegistro, FechaDigitalizacion, FechaCoberturaDesde, FechaCoberturaHasta
            .AutoMapDateTimeToString()

            // Ignorar propiedades del destino que no existen en el origen
            .IgnoreNonMatchingProperties()

            // Ignorar DescripcionJson en el mapeo directo (se procesará después)
            .ForMember(dest => dest.CamposDinamicos, opt => opt.Ignore())
            
            // Después del mapeo, parsear DESCRIPCION_JSON y agregar campos dinámicos
            .AfterMap((src, dest) =>
            {
                if (!string.IsNullOrWhiteSpace(src.DescripcionJson))
                {
                    dest.CamposDinamicos = DescripcionJsonHelper.ParsearCamposDinamicos(src.DescripcionJson);
                }
            });
            
            // Todos los demás campos se mapean automáticamente porque tienen el mismo nombre:
            // ResponsableCancelacion, Sponsor, CmpNombreGrupoProducto, CmpProducto, CmpPlanProducto,
            // NumeroCertificado, IdentificacionTitular, NombreTitular, CuotasCobradas,
            // IdentificacionVendedor, NombreVendedor, Estado, MotivoCancelacion,
            // Observaciones, Canal, FechaDigitalizacion, FechaCoberturaDesde, FechaCoberturaHasta
    }
}

