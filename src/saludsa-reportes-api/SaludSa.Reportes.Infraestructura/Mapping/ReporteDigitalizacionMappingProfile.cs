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
        // MemberList.None evita que AssertConfigurationIsValid falle: el mapeo completo
        // se realiza en ConstructUsing (incluye Region, Zona, Agencia desde DescripcionJson).
        CreateMap<DetalleDigitalizacion, ReporteDigitalizacionItemDto>(MemberList.None)
            .ConstructUsing(MapearDetalleDigitalizacionADto);
    }

    /// <summary>
    /// Mapea DetalleDigitalizacion a ReporteDigitalizacionItemDto extrayendo campos de zonificación del JSON.
    /// Método auxiliar estático para evitar problemas con expression trees en AutoMapper.
    /// </summary>
    private static ReporteDigitalizacionItemDto MapearDetalleDigitalizacionADto(DetalleDigitalizacion src, ResolutionContext context)
    {
        // Extraer campos de zonificación desde DESCRIPCION_JSON
        var camposDinamicos = DescripcionJsonHelper.ParsearCamposDinamicos(src.DescripcionJson, null);
        string? region = null;
        string? zona = null;
        string? agencia = null;

        if (camposDinamicos != null)
        {
            if (camposDinamicos.TryGetValue("region", out var reg))
                region = reg?.ToString();
            if (camposDinamicos.TryGetValue("zona", out var zon))
                zona = zon?.ToString();
            if (camposDinamicos.TryGetValue("agencia", out var age))
                agencia = age?.ToString();
        }

        return new ReporteDigitalizacionItemDto(
            NumeroCertificado: src.NumeroCertificado,
            IdentificacionTitular: src.IdentificacionTitular,
            NombreTitular: src.NombreTitular,
            FechaDigitalizacion: Formato.DateTimeToString(src.FechaDigitalizacion),
            FechaVenta: Formato.DateTimeToString(src.FechaVenta),
            Estado: src.Estado,
            Sponsor: src.Sponsor,
            Sucursal: src.Sucursal,
            IdProducto: src.IdProducto,
            Producto: src.Producto,
            IdGrupoProducto: src.IdGrupoProducto,
            GrupoProducto: src.GrupoProducto,
            Plan: PlanHelper.NormalizarPlanProducto(src.Plan, src.Producto),
            Region: region,
            Zona: zona,
            Agencia: agencia,
            IdentificacionVendedor: src.IdentificacionVendedor,
            NombreVendedor: src.NombreVendedor,
            DocumentoDigitalizado: src.DocumentoDigitalizado,
            NumeroDocumento: src.NumeroDocumento,
            DescripcionJson: src.DescripcionJson
        );
    }
}
