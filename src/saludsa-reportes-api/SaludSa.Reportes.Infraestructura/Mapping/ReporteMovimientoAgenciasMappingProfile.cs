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
                dest.Sucursal = src.NombreAgencia;

                // Formatear DIAS_EN_SUCURSAL y FECHAS_EN_SUCURSAL
                if (src.FechaEntrada.HasValue)
                {
                    var fechaFin = src.FechaSalida ?? DateTime.Now;
                    var dias = (int)(fechaFin - src.FechaEntrada.Value).TotalDays;
                    dest.DiasEnSucursal = dias.ToString();

                    var fechaSalidaStr = src.FechaSalida.HasValue ? src.FechaSalida.Value.ToString("dd/MM/yyyy") : "ACTUALIDAD";
                    dest.FechasEnSucursal = $"Del: {src.FechaEntrada.Value:dd/MM/yyyy} al: {fechaSalidaStr}";
                }
                else
                {
                    dest.DiasEnSucursal = null;
                    dest.FechasEnSucursal = null;
                }

                // Parsear DESCRIPCION_JSON y agregar campos dinámicos
                if (!string.IsNullOrWhiteSpace(src.DescripcionJson))
                {
                    dest.CamposDinamicos = DescripcionJsonHelper.ParsearCamposDinamicos(src.DescripcionJson, null);
                }
            });
    }
}
