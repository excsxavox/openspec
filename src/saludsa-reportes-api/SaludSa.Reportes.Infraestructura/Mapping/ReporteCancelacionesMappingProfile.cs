using AutoMapper;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Entidades;
using SaludSa.Compartido.Utilities.Mapping;

namespace Reportes.Infraestructura.Mapping;

/// <summary>
/// Perfil de AutoMapper para Reporte de Cancelaciones
/// Configura el mapeo automático de HechoCancelacion a ReporteCancelacionesItemDto
/// 
/// NOTA: Los nombres de las propiedades del DTO coinciden con los de la entidad,
/// por lo que AutoMapper puede mapear automáticamente la mayoría de campos.
/// Solo se configuran explícitamente las conversiones de tipo (DateTime? → string?).
/// </summary>
public class ReporteCancelacionesMappingProfile : Profile
{
    public ReporteCancelacionesMappingProfile()
    {
        CreateMap<HechoCancelacion, ReporteCancelacionesItemDto>()
            // Mapeo automático de DateTime? a string? para todas las propiedades con el mismo nombre
            // Esto mapea automáticamente: FechaVenta, FechaRegistro
            .AutoMapDateTimeToString()

            // Ignorar propiedades del destino que no existen en el origen
            .IgnoreNonMatchingProperties();
            
            // Todos los demás campos se mapean automáticamente porque tienen el mismo nombre:
            // ResponsableCancelacion, Sponsor, CmpNombreGrupoProducto, CmpProducto, CmpPlanProducto,
            // NumeroCertificado, IdentificacionTitular, NombreTitular, CuotasCobradas,
            // IdentificacionVendedor, NombreVendedor, IdJson, Estado, MotivoCancelacion,
            // Observaciones, Canal
    }
}

