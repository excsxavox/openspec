using AutoMapper;
using Reportes.Aplicacion.DTOs;
using Reportes.Infraestructura.Entidades;
using Reportes.Infraestructura.Helpers;

namespace Reportes.Infraestructura.Mapping;

/// <summary>
/// Perfil de AutoMapper para Reporte de Movimiento de Agencias
/// Configura el mapeo automático de MovimientoAgencia a ReporteMovimientoAgenciasItemDto
/// </summary>
public class ReporteMovimientoAgenciasMappingProfile : Profile
{
    public ReporteMovimientoAgenciasMappingProfile()
    {
        CreateMap<MovimientoAgencia, ReporteMovimientoAgenciasItemDto>()
            // Ignorar campos que se procesarán en AfterMap
            .ForMember(dest => dest.CamposDinamicos, opt => opt.Ignore())
            .AfterMap((src, dest) =>
            {
                // Mapear campos básicos
                dest.Perfil = src.Perfil;
                dest.IdentificacionVendedor = src.IdentificacionVendedor;
                dest.NombreVendedor = src.NombreVendedor;
                dest.Sucursal = src.Sucursal;

                // Formatear DIAS_EN_SUCURSAL a "20 DÍAS"
                if (src.DiasEnSucursal.HasValue)
                {
                    dest.DiasEnSucursal = $"{src.DiasEnSucursal.Value} DÍAS";
                }

                // FECHAS_EN_SUCURSAL ya viene formateado desde BD, usar tal cual
                dest.FechasEnSucursal = src.FechasEnSucursal;

                // Parsear DESCRIPCION_JSON y agregar campos dinámicos
                if (!string.IsNullOrWhiteSpace(src.DescripcionJson))
                {
                    dest.CamposDinamicos = DescripcionJsonHelper.ParsearCamposDinamicos(src.DescripcionJson, null);
                }
            });
    }
}
