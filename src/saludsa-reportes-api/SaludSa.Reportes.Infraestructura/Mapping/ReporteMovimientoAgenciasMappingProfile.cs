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
            .ForMember(dest => dest.CamposDinamicos, opt => opt.Ignore())
            .AfterMap((src, dest, context) =>
            {
                dest.Perfil = src.Perfil;
                dest.IdentificacionVendedor = src.IdentificacionVendedor;
                dest.NombreVendedor = src.NombreVendedor;
                var camposDinamicos = DescripcionJsonHelper.ParsearCamposDinamicos(src.DescripcionJson, null);
                string? agencia = null;
                if (camposDinamicos != null && camposDinamicos.TryGetValue("agencia", out var age))
                {
                    agencia = age?.ToString();
                }

                dest.Sucursal = !string.IsNullOrWhiteSpace(agencia) ? agencia : src.NombreAgencia;

                var (prmFechaIni, prmFechaFin) = ObtenerParametrosConsulta(context);

                if (src.FechaEntrada.HasValue)
                {
                    MapearFechasYCalculos(src, dest, prmFechaIni, prmFechaFin);
                }
                else
                {
                    dest.DiasEnSucursal = null;
                    dest.FechasEnSucursal = null;
                }

                if (!string.IsNullOrWhiteSpace(src.DescripcionJson))
                {
                    dest.CamposDinamicos = DescripcionJsonHelper.ParsearCamposDinamicos(src.DescripcionJson, null);
                }
            });
    }

    private static (DateTime? FechaIni, DateTime FechaFin) ObtenerParametrosConsulta(ResolutionContext context)
    {
        DateTime? prmFechaIni = null;
        DateTime prmFechaFin = DateTime.Now;

        if (context.TryGetItems(out var items))
        {
            if (items.TryGetValue("FechaDesde", out var fDesdeObj) && fDesdeObj is DateTime fDesde)
                prmFechaIni = fDesde;

            if (items.TryGetValue("FechaHasta", out var fHastaObj) && fHastaObj is DateTime fHasta)
                prmFechaFin = fHasta;
        }

        return (prmFechaIni, prmFechaFin);
    }

    private static void MapearFechasYCalculos(MovimientoAgencia src, ReporteMovimientoAgenciasItemDto dest, DateTime? prmFechaIni, DateTime prmFechaFin)
    {
        // El check src.FechaEntrada.HasValue se asume realizado antes de llamar a este método
        var fechaEntrada = src.FechaEntrada!.Value;
        
        var fechaEntradaEfectiva = (prmFechaIni.HasValue && fechaEntrada < prmFechaIni.Value)
            ? prmFechaIni.Value
            : fechaEntrada;

        var fechaNull = new DateTime(1900, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        bool esActualidad = !src.FechaSalida.HasValue || src.FechaSalida.Value <= fechaNull;

        DateTime fechaSalidaEfectiva;
        if (esActualidad)
        {
            fechaSalidaEfectiva = DateTime.Now.Date < prmFechaFin.Date ? DateTime.Now.Date : prmFechaFin.Date;
        }
        else
        {
            fechaSalidaEfectiva = src.FechaSalida!.Value > prmFechaFin ? prmFechaFin.Date : src.FechaSalida.Value;
        }

        var dias = (int)(fechaSalidaEfectiva.Date - fechaEntradaEfectiva.Date).TotalDays + 1;
        dest.DiasEnSucursal = (dias < 0) ? "0" : dias.ToString();

        dest.FechasEnSucursal = $"Del: {fechaEntradaEfectiva:dd/MM/yyyy} al: {fechaSalidaEfectiva:dd/MM/yyyy}";
    }
}
