using AutoMapper;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Entidades;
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
        CreateMap<DetalleVenta, ReporteVentasItemDto>()
            // Mapeo automático de DateTime? a string? para todas las propiedades con el mismo nombre
            // Ejemplo: DetalleVenta.CmpFechaVenta (DateTime?) → ReporteVentasItemDto.CmpFechaVenta (string?)
            .AutoMapDateTimeToString()
            
            // Ignorar propiedades del destino que no existen en el origen
            // Esto evita errores si el DTO tiene campos que no están en la entidad
            .IgnoreNonMatchingProperties();
            
            // EJEMPLOS DE MAPEOS PERSONALIZADOS (descomentar y modificar según necesidad):
            
            // Ejemplo 1: Mapear a otro nombre de campo
            // .ForMember(dest => dest.IdVendedor, opt => opt.MapFrom(src => src.IdentificacionVendedor))
            
            // Ejemplo 2: Conversión personalizada de tipo
            // .ForMember(dest => dest.MontoFormateado, opt => opt.MapFrom(src => src.MontoPago.HasValue ? $"${src.MontoPago:N2}" : null))
            
            // Ejemplo 3: Ignorar un campo específico del destino
            // .ForMember(dest => dest.CampoQueNoQuieroMapear, opt => opt.Ignore())
            
            // Ejemplo 4: Mapeo condicional
            // .ForMember(dest => dest.EstadoTexto, opt => opt.MapFrom(src => src.Estado == "A" ? "Activo" : "Inactivo"))
    }
}

