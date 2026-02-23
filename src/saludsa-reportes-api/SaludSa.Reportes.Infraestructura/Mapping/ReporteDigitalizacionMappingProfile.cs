using AutoMapper;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Helpers;
using SaludSa.Compartido.Utilities.Mapping;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Infraestructura.Mapping;

/// <summary>
/// Perfil de AutoMapper para Reporte de Digitalización
/// Configura el mapeo automático de DetalleDigitalizacion a ReporteDigitalizacionItemDto
/// </summary>
public class ReporteDigitalizacionMappingProfile : Profile
{
    public ReporteDigitalizacionMappingProfile()
    {
        CreateMap<DetalleDigitalizacion, ReporteDigitalizacionItemDto>()
            .ConstructUsing(src => new ReporteDigitalizacionItemDto(
                NumeroCertificado: src.NumeroCertificado,
                IdentificacionTitular: src.IdentificacionTitular,
                NombreTitular: src.NombreTitular,
                FechaDigitalizacion: Formato.DateTimeToString(src.FechaDigitalizacion),
                FechaVenta: Formato.DateTimeToString(src.FechaVenta),
                Estado: src.Estado,
                Sponsor: src.Sponsor,
                Sucursal: src.Sucursal,
                Producto: src.Producto,
                Plan: PlanHelper.NormalizarPlanProducto(src.Plan, src.Producto)
            ));
    }
}
