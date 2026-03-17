using AutoMapper;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Helpers;
using SaludSa.Compartido.Utilities.Fecha;

namespace Reportes.Infraestructura.Mapping;

/// <summary>
/// Perfil de AutoMapper para Reporte de Siniestros
/// Configura el mapeo automático de DetalleSiniestro a ReporteSiniestrosItemDto
/// </summary>
public class ReporteSiniestrosMappingProfile : Profile
{
    public ReporteSiniestrosMappingProfile()
    {
        CreateMap<DetalleSiniestro, ReporteSiniestrosItemDto>()
            .ConstructUsing(src => new ReporteSiniestrosItemDto(
                src.NumeroSiniestro,
                src.Sponsor,
                null, // Poliza se mapea con ForMember
                src.GrupoProducto,
                src.Producto,
                PlanHelper.NormalizarPlanProducto(src.Plan, src.Producto),
                src.ProvinciaSiniestro,
                src.CiudadSiniestro,
                src.NumeroCertificado,
                src.IdentificacionTitular,
                src.NombreTitular,
                Formato.DateTimeToString(src.FechaNotificacionSiniestro),
                Formato.DateTimeToString(src.FechaSiniestro),
                src.TipoCobertura,
                src.Cobertura,
                src.Diagnostico,
                src.NumeroLiquidacion,
                Formato.DateTimeToString(src.FechaEntregaDocumentos),
                src.ValorSiniestro,
                default, // ValorDeducible se mapea con ForMember
                src.ValorAPagar,
                src.ValorPagado,
                default, // ValorPendientePago se mapea con ForMember
                src.EstadoSiniestro,
                Formato.DateTimeToString(src.FechaUltimoPago),
                null, // NumDiasAseguradora se mapea con ForMember
                src.IdentificacionContratante,
                src.NombreContratante,
                src.IdEstadoSiniestro,
                Formato.DateTimeToString(src.FechaIngresoReclamo),
                src.NombreAseguradora
            ))
            .ForMember(dest => dest.Poliza, opt => opt.ConvertUsing(new PolizaConverter(), src => src.Poliza))
            .ForMember(dest => dest.NumDiasAseguradora, opt => opt.ConvertUsing(new NumeroDiasAseguradoraConverter(), src => src.NumeroDiasAseguradora))
            .ForMember(dest => dest.ValorDeducible, opt => opt.MapFrom(src => src.Deducible))
            .ForMember(dest => dest.ValorPendientePago, opt => opt.MapFrom(src => src.ValorPendienteDePago));
    }

    /// <summary>
    /// Converter para convertir Poliza de int? a string?
    /// </summary>
    private sealed class PolizaConverter : IValueConverter<int?, string?>
    {
        public string? Convert(int? sourceMember, ResolutionContext context)
        {
            return sourceMember.HasValue ? sourceMember.Value.ToString() : null;
        }
    }
    /// <summary>
    /// Converter para convertir NumeroDiasAseguradora de string a int?
    /// </summary>
    private sealed class NumeroDiasAseguradoraConverter : IValueConverter<string?, int?>
    {
        public int? Convert(string? sourceMember, ResolutionContext context)
        {
            if (string.IsNullOrWhiteSpace(sourceMember))
                return null;

            if (int.TryParse(sourceMember, out var dias))
                return dias;

            return null;
        }
    }
}
