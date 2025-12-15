using AutoMapper;

namespace SaludSa.Compartido.Utilities.Mapping;

/// <summary>
/// Converter de AutoMapper que convierte DateTime? a string usando Formato.DateTimeToString
/// 
/// Este converter se usa internamente por la extensión AutoMapDateTimeToString()
/// para convertir automáticamente campos DateTime? a string? en los mapeos.
/// 
/// Si necesitas usar este converter manualmente en un mapeo personalizado:
/// 
///   var converter = new DateTimeToStringConverter();
///   .ForMember(dest => dest.FechaTexto, opt => opt.ConvertUsing(converter, src => src.Fecha))
/// 
/// O simplemente usa Formato.DateTimeToString directamente:
///   .ForMember(dest => dest.FechaTexto, opt => opt.MapFrom(src => Formato.DateTimeToString(src.Fecha)))
/// </summary>
public class DateTimeToStringConverter : IValueConverter<DateTime?, string?>
{
    public string? Convert(DateTime? sourceMember, ResolutionContext context)
    {
        return SaludSa.Compartido.Utilities.Fecha.Formato.DateTimeToString(sourceMember);
    }
}

