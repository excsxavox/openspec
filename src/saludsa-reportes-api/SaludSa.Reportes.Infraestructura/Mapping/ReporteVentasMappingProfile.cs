using AutoMapper;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Helpers;
using SaludSa.Compartido.Utilities.Mapping;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Infraestructura.Mapping;

/// <summary>
/// Perfil de AutoMapper para Reporte de Ventas
/// Configura el mapeo automático de DetalleVenta a ReporteVentasItemDto
/// 
/// EJEMPLOS DE USO:
/// 
/// 1. MAPEO AUTOMÁTICO (por nombre de propiedad):
///    Si las propiedades tienen el mismo nombre, se mapean automáticamente.
///    Ejemplo: DetalleVenta.Sucursal → ReporteVentasItemDto.Sucursal
/// 
/// 2. MAPEO A OTRO NOMBRE DE CAMPO:
///    .ForMember(dest => dest.NombreEnDestino, opt => opt.MapFrom(src => src.NombreEnOrigen))
///    
///    Ejemplo:
///    .ForMember(dest => dest.IdVendedor, opt => opt.MapFrom(src => src.IdentificacionVendedor))
///    Esto mapea: DetalleVenta.IdentificacionVendedor → ReporteVentasItemDto.IdVendedor
/// 
/// 3. CONVERSIÓN DE TIPO DE DATO:
///    .ForMember(dest => dest.CampoDestino, opt => opt.MapFrom(src => Transformacion(src.CampoOrigen)))
///    
///    Ejemplo - Convertir DateTime? a string?:
///    .ForMember(dest => dest.FechaVenta, opt => opt.MapFrom(src => Formato.DateTimeToString(src.CmpFechaVenta)))
///    
///    Ejemplo - Convertir int? a string?:
///    .ForMember(dest => dest.IdCliente, opt => opt.MapFrom(src => src.IdClientePlanProducto.ToString()))
///    
///    Ejemplo - Concatenar campos:
///    .ForMember(dest => dest.NombreCompleto, opt => opt.MapFrom(src => $"{src.Nombre} {src.Apellido}"))
/// 
/// 4. IGNORAR UN CAMPO ESPECÍFICO:
///    .ForMember(dest => dest.CampoAIgnorar, opt => opt.Ignore())
/// 
/// 5. MAPEO CONDICIONAL:
///    .ForMember(dest => dest.Estado, opt => opt.MapFrom(src => src.EsActivo ? "Activo" : "Inactivo"))
/// 
/// NOTA: Las extensiones .AutoMapDateTimeToString() e .IgnoreNonMatchingProperties() 
///       ya manejan automáticamente la mayoría de los casos comunes.
/// </summary>
public class ReporteVentasMappingProfile : Profile
{
    public ReporteVentasMappingProfile()
    {
        CreateMap<DetalleVenta, ReporteVentasItemDto>(MemberList.None)
            .ConstructUsing(src => new ReporteVentasItemDto(
                Sucursal: src.Sucursal,
                IdentificacionVendedor: src.IdentificacionVendedor,
                NombreVendedor: src.NombreVendedor,
                IdentificacionTitular: src.IdentificacionTitular,
                NombreTitular: src.NombreTitular,
                NumeroCertificado: src.NumeroCertificado,
                FechaPrimerPago: src.FechaPrimerPago,
                PrimerPago: src.PrimerPago,
                FormaPago: src.FormaPago,
                TipoDeCuenta: src.TipoDeCuenta,
                FechaVenta: Formato.DateToString(src.FechaVenta),
                TipoVenta: src.TipoVenta,
                Estado: src.Estado,
                MontoPago: src.MontoPago,
                Plan: src.Plan,
                NombrePlanNormalizado: PlanHelper.NormalizarPlanProducto(src.Plan, src.Producto)
            ))
            // Sin esto, AutoMapper reasigna FechaVenta con la conversión por defecto DateTime? → string (formato incorrecto).
            .ForMember(dest => dest.FechaVenta, opt => opt.Ignore());
    }
}

