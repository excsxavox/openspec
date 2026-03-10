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
                NumeroSiniestro: src.NumeroSiniestro,
                Sponsor: src.Sponsor,
                Poliza: null, // Se mapea con ForMember
                GrupoProducto: src.GrupoProducto,
                Producto: src.Producto,
                Plan: PlanHelper.NormalizarPlanProducto(src.Plan, src.Producto),
                ProvinciaSiniestro: src.ProvinciaSiniestro,
                CiudadSiniestro: src.CiudadSiniestro,
                NumeroCertificado: src.NumeroCertificado,
                IdentificacionTitular: src.IdentificacionTitular,
                NombreTitular: src.NombreTitular,
                FechaNotificacionSiniestro: Formato.DateTimeToString(src.FechaNotificacionSiniestro),
                FechaSiniestro: Formato.DateTimeToString(src.FechaSiniestro),
                TipoCobertura: src.TipoCobertura,
                Cobertura: src.Cobertura,
                Diagnostico: src.Diagnostico,
                NumeroLiquidacion: src.NumeroLiquidacion,
                FechaEntregaDocumentos: Formato.DateTimeToString(src.FechaEntregaDocumentos),
                ValorSiniestro: src.ValorSiniestro,
                ValorDeducible: default, // Se mapea con ForMember
                ValorAPagar: src.ValorAPagar,
                ValorPagado: src.ValorPagado,
                ValorPendientePago: default, // Se mapea con ForMember
                EstadoSiniestro: src.EstadoSiniestro,
                FechaUltimoPago: Formato.DateTimeToString(src.FechaUltimoPago),
                NumDiasAseguradora: null, // Se mapea con ForMember
                IdentificacionContratante: src.IdentificacionContratante,
                NombreContratante: src.NombreContratante,
                IdEstadoSiniestro: src.IdEstadoSiniestro,
                FechaIngresoReclamo: Formato.DateTimeToString(src.FechaIngresoReclamo)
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
