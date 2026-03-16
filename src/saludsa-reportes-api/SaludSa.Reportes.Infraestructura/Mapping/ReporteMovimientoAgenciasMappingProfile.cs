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
            .AfterMap((src, dest, context) =>
            {
                // Mapear campos básicos
                dest.Perfil = src.Perfil;
                dest.IdentificacionVendedor = src.IdentificacionVendedor;
                dest.NombreVendedor = src.NombreVendedor;
                dest.Sucursal = src.NombreAgencia;

                // Obtener parámetros de la consulta (Pasados desde el Repositorio via opt.Items)
                var prmFechaIni = context.Items.ContainsKey("FechaDesde") ? (DateTime?)context.Items["FechaDesde"] : null;
                var prmFechaFin = context.Items.ContainsKey("FechaHasta") ? (DateTime)context.Items["FechaHasta"] : DateTime.Now;

                // Implementar lógica de SQL: fecha_entrada_efectiva y fecha_salida_efectiva
                if (src.FechaEntrada.HasValue)
                {
                    // fecha_entrada_efectiva: CASE WHEN FECHA_ENTRADA < prm_fecha_ini THEN prm_fecha_ini ELSE FECHA_ENTRADA END
                    var fechaEntradaEfectiva = (prmFechaIni.HasValue && src.FechaEntrada.Value < prmFechaIni.Value) 
                        ? prmFechaIni.Value 
                        : src.FechaEntrada.Value;

                    // fecha_salida_efectiva logic
                    DateTime fechaSalidaEfectiva;
                    var fechaNull = new DateTime(1900, 1, 1);

                    // CASE WHEN (FECHA_SALIDA IS NULL OR FECHA_SALIDA <= '1900-01-01')
                    if (!src.FechaSalida.HasValue || src.FechaSalida.Value <= fechaNull)
                    {
                        var hoy = DateTime.Now.Date;
                        // THEN CASE WHEN CURRENT_DATE < prm_fecha_fin THEN CURRENT_DATE ELSE prm_fecha_fin END
                        fechaSalidaEfectiva = (hoy < prmFechaFin.Date) ? hoy : prmFechaFin.Date;
                    }
                    // WHEN FECHA_SALIDA > prm_fecha_fin THEN prm_fecha_fin
                    else if (src.FechaSalida.Value > prmFechaFin)
                    {
                        fechaSalidaEfectiva = prmFechaFin.Date;
                    }
                    // ELSE FECHA_SALIDA
                    else
                    {
                        fechaSalidaEfectiva = src.FechaSalida.Value;
                    }

                    // Calcular días (DATEDIFF + 1)
                    var dias = (int)(fechaSalidaEfectiva.Date - fechaEntradaEfectiva.Date).TotalDays + 1;
                    dest.DiasEnSucursal = (dias < 0) ? "0" : dias.ToString();

                    // Formatear rango (params_AGENCIA)
                    dest.FechasEnSucursal = $"Del: {fechaEntradaEfectiva:dd/MM/yyyy} al: {fechaSalidaEfectiva:dd/MM/yyyy}";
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
